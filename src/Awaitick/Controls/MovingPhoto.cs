using System.Numerics;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Services.Settings;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace Awaitick.Controls;

/// <summary>
/// A photo that fills its space at any vertical position, decoded as sharp as the screen needs,
/// cross-fading when it changes and slowly drifting or zooming on the compositor.
/// </summary>
public sealed partial class MovingPhoto : UserControl
{
	private static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(500);
	private const double GuessedAspect = 1.5;

	// Tall enough for any photo from square to very wide, so previews decode once.
	private const double PreviewDecodeAspect = 0.75;

	private readonly Canvas _mover = new();
	private readonly DispatcherQueueTimer _fadeTimer;
	private readonly DispatcherQueueTimer _motionCheck;
	// Counts colour and high contrast changes: a photo shown before one can come back blank after the page was out of the tree.
	private static readonly UISettings ColorSettings = CreateColorSettings();
	private static int _colorChanges;

	private readonly UISettings _uiSettings = new();
	private Layer _front = new();
	private Layer _back = new();
	private BitmapImage? _pending;
	private Uri? _pendingSource;
	private int _pendingHeight;
	private bool _pendingFades;
	private Uri? _shownSource;
	private Uri? _failedSource;
	private int _decodedHeight;
	private bool _isFading;
	private int _openedAtColorChange;
	private PhotoMovement? _runningMovement;
	private bool _isPaused;
	private bool _watchesAnimations;
	private bool _wereAnimationsEnabled;
	private XamlRoot? _xamlRoot;
	private IAppPreferences? _preferences;

	public MovingPhoto()
	{
		IsTabStop = false;
		IsHitTestVisible = false;
		_mover.Children.Add(_back.Image);
		_mover.Children.Add(_front.Image);
		Content = _mover;
		_fadeTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_fadeTimer.IsRepeating = false;
		_fadeTimer.Tick += (_, _) => OnFadeFinished();

		_motionCheck = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_motionCheck.Interval = TimeSpan.FromSeconds(2);
		_motionCheck.Tick += (_, _) => OnMotionCheck();
		SizeChanged += OnSizeChanged;
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
	}

	public Uri? Source
	{
		get => (Uri?)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public static DependencyProperty SourceProperty { get; } =
		DependencyProperty.Register(nameof(Source), typeof(Uri), typeof(MovingPhoto), new PropertyMetadata(null, (d, e) => ((MovingPhoto)d).OnSourceChanged(Equals(e.OldValue, e.NewValue))));

	/// <summary>
	/// 0 shows the top of the photo, 1 the bottom; anything in between works.
	/// </summary>
	public double VerticalPosition
	{
		get => (double)GetValue(VerticalPositionProperty);
		set => SetValue(VerticalPositionProperty, value);
	}

	public static DependencyProperty VerticalPositionProperty { get; } =
		DependencyProperty.Register(nameof(VerticalPosition), typeof(double), typeof(MovingPhoto), new PropertyMetadata(0.5, (d, _) => ((MovingPhoto)d).Arrange()));

	public PhotoMovement Movement
	{
		get => (PhotoMovement)GetValue(MovementProperty);
		set => SetValue(MovementProperty, value);
	}

	public static DependencyProperty MovementProperty { get; } =
		DependencyProperty.Register(nameof(Movement), typeof(PhotoMovement), typeof(MovingPhoto), new PropertyMetadata(PhotoMovement.Still, (d, _) => ((MovingPhoto)d).UpdateMotion()));

	public bool IsMoving
	{
		get => (bool)GetValue(IsMovingProperty);
		set => SetValue(IsMovingProperty, value);
	}

	public static DependencyProperty IsMovingProperty { get; } =
		DependencyProperty.Register(nameof(IsMoving), typeof(bool), typeof(MovingPhoto), new PropertyMetadata(false, (d, _) => ((MovingPhoto)d).UpdateMotion()));

	/// <summary>
	/// A small preview: never fades or moves, and is decoded once.
	/// </summary>
	public bool IsPreview { get; set; }

	/// <summary>
	/// Keeps checking the system animation setting while something else on the stage moves, such as a celebration.
	/// </summary>
	public bool WatchesAnimations
	{
		get => _watchesAnimations;
		set
		{
			_watchesAnimations = value;
			UpdateMotion();
		}
	}

	/// <summary>
	/// Raised when a check finds the system animation setting switched on or off.
	/// </summary>
	public event EventHandler? AnimationsChanged;

	private static UISettings CreateColorSettings()
	{
		UISettings settings = new();
		settings.ColorValuesChanged += (_, _) => Interlocked.Increment(ref _colorChanges);
		return settings;
	}

	private bool AnimationsEnabled => _uiSettings.AnimationsEnabled;

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (!IsPreview)
		{
			// Loaded can come twice without Unloaded in between, so handlers are never added twice.
			Unhook();
			_xamlRoot = XamlRoot;
			if (_xamlRoot is not null)
			{
				_xamlRoot.Changed += OnXamlRootChanged;
			}

			_preferences = IoC.GetService<IAppPreferences>();
			if (_preferences is not null)
			{
				_preferences.MovingBackgroundsChanged += OnMovingBackgroundsChanged;
			}
		}

		_wereAnimationsEnabled = AnimationsEnabled;
		if (_shownSource is { } shown && _openedAtColorChange != Volatile.Read(ref _colorChanges))
		{
			Load(shown, _decodedHeight, fade: false);
		}

		LoadIfNeeded();
		UpdateMotion();
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		Unhook();
		_motionCheck.Stop();
		_fadeTimer.Stop();
		_isFading = false;
		StopMotion();
	}

	private void Unhook()
	{
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed -= OnXamlRootChanged;
			_xamlRoot = null;
		}

		if (_preferences is not null)
		{
			_preferences.MovingBackgroundsChanged -= OnMovingBackgroundsChanged;
			_preferences = null;
		}
	}

	private void OnMotionCheck()
	{
		var animationsEnabled = AnimationsEnabled;
		if (animationsEnabled != _wereAnimationsEnabled)
		{
			_wereAnimationsEnabled = animationsEnabled;
			AnimationsChanged?.Invoke(this, EventArgs.Empty);
		}

		UpdateMotion();
	}

	private void OnMovingBackgroundsChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(UpdateMotion);

	private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
	{
		UpdateMotion();
		LoadIfNeeded();
	}

	private void OnSizeChanged(object sender, SizeChangedEventArgs e)
	{
		Clip = new RectangleGeometry { Rect = new Rect(0, 0, ActualWidth, ActualHeight) };
		var motion = PhotoFrame.GetMotion(Movement);
		ElementCompositionPreview.GetElementVisual(_mover).CenterPoint =
			new Vector3((float)(ActualWidth * motion.CenterX), (float)(ActualHeight / 2), 0);
		Arrange();
		LoadIfNeeded();
	}

	private void OnSourceChanged(bool isSame)
	{
		if (isSame)
		{
			return;
		}

		CancelPending();
		if (Source is null)
		{
			_shownSource = null;
			FadeOut(_front, IsLoaded && !IsPreview && AnimationsEnabled);
			UpdateMotion();
			return;
		}

		LoadIfNeeded();
	}

	private int NeededHeight(double aspect) => PhotoFrame.DecodeHeight(
		aspect,
		ActualWidth,
		ActualHeight,
		XamlRoot?.RasterizationScale ?? 1,
		PhotoFrame.GetMotion(Movement).Scale);

	private void LoadIfNeeded()
	{
		if (ActualWidth <= 0 || ActualHeight <= 0)
		{
			return;
		}

		var state = new PhotoLoadState(
			Source,
			_shownSource,
			_failedSource,
			_pending is not null && _pendingSource == Source,
			_isFading,
			_decodedHeight,
			IsPreview ? 0 : NeededHeight(_front.Aspect));

		switch (PhotoLoads.Decide(state))
		{
			case PhotoLoad.New:
				Load(Source!, NeededHeight(IsPreview ? PreviewDecodeAspect : GuessedAspect), fade: !IsPreview && _shownSource is not null && AnimationsEnabled);
				break;
			case PhotoLoad.Sharper:
				Load(Source!, NeededHeight(_front.Aspect), fade: false);
				break;
		}
	}

	private void Load(Uri source, int decodeHeight, bool fade)
	{
		CancelPending();
		_pending = new BitmapImage { DecodePixelHeight = decodeHeight };
		_pending.ImageOpened += OnImageOpened;
		_pending.ImageFailed += OnImageFailed;
		_pendingSource = source;
		_pendingHeight = decodeHeight;
		_pendingFades = fade;
		Hide(_back);
		_back.Image.Source = _pending;
		_pending.UriSource = source;
	}

	private void CancelPending()
	{
		if (_pending is not null)
		{
			_pending.ImageOpened -= OnImageOpened;
			_pending.ImageFailed -= OnImageFailed;
			_pending = null;
		}
	}

	private void OnImageOpened(object sender, RoutedEventArgs e)
	{
		if (sender != _pending || _pending is not { } opened)
		{
			return;
		}

		CancelPending();
		_back.Aspect = opened.PixelWidth > 0 && opened.PixelHeight > 0 ? (double)opened.PixelWidth / opened.PixelHeight : GuessedAspect;
		_decodedHeight = _pendingHeight;
		_openedAtColorChange = Volatile.Read(ref _colorChanges);
		_shownSource = _pendingSource;
		_failedSource = null;

		// Both fade, as opacity is applied to each photo: a see-through photo would show the old one behind it.
		(_front, _back) = (_back, _front);
		Canvas.SetZIndex(_front.Image, 1);
		Canvas.SetZIndex(_back.Image, 0);
		Arrange();
		_front.Image.OpacityTransition = _pendingFades ? new ScalarTransition { Duration = FadeDuration } : null;
		_front.Image.Opacity = 1;
		FadeOut(_back, _pendingFades);
		UpdateMotion();
	}

	private void OnImageFailed(object sender, ExceptionRoutedEventArgs e)
	{
		if (sender != _pending)
		{
			return;
		}

		var fade = _pendingFades;
		_failedSource = _pendingSource;
		CancelPending();
		if (_failedSource != _shownSource)
		{
			_shownSource = null;
			FadeOut(_front, fade);
			UpdateMotion();
		}
	}

	// The faded layer is let go once the fade is over; only then may a sharper copy load.
	private void FadeOut(Layer layer, bool fade)
	{
		layer.Image.OpacityTransition = fade ? new ScalarTransition { Duration = FadeDuration } : null;
		layer.Image.Opacity = 0;
		_isFading = fade;
		_fadeTimer.Stop();
		_fadeTimer.Interval = fade ? FadeDuration + TimeSpan.FromMilliseconds(100) : TimeSpan.Zero;
		_fadeTimer.Start();
	}

	private void OnFadeFinished()
	{
		_isFading = false;
		if (_back.Image.Opacity == 0)
		{
			Hide(_back);
		}

		if (_front.Image.Opacity == 0)
		{
			Hide(_front);
		}

		LoadIfNeeded();
	}

	private static void Hide(Layer layer)
	{
		layer.Image.OpacityTransition = null;
		layer.Image.Opacity = 0;
		layer.Image.Source = null;
	}

	private void Arrange()
	{
		foreach (var layer in new[] { _front, _back })
		{
			var placement = PhotoFrame.Place(layer.Aspect, ActualWidth, ActualHeight, VerticalPosition);
			layer.Image.Width = placement.Width;
			layer.Image.Height = placement.Height;
			Canvas.SetLeft(layer.Image, placement.Left);
			Canvas.SetTop(layer.Image, placement.Top);
		}
	}

	private bool MayMove() =>
		IsMoving
		&& !IsPreview
		&& Movement != PhotoMovement.Still
		&& _shownSource is not null
		&& IsLoaded
		&& _preferences?.MovingBackgrounds != false;

	private void UpdateMotion()
	{
		var mayMove = MayMove();
		var isHidden = XamlRoot?.IsHostVisible == false;

		// The system animation setting raises no event in a desktop app: it is checked now and then,
		// only while a shown photo may move or something else is watching.
		if ((mayMove || (WatchesAnimations && IsLoaded)) && !isHidden)
		{
			if (!_motionCheck.IsRunning)
			{
				_motionCheck.Start();
			}
		}
		else
		{
			_motionCheck.Stop();
		}

		if (!mayMove || !AnimationsEnabled)
		{
			StopMotion();
			return;
		}

		var visual = ElementCompositionPreview.GetElementVisual(_mover);
		if (_runningMovement == Movement)
		{
			// Hidden windows keep their place and carry on where they were when shown again.
			var controller = visual.TryGetAnimationController("Scale");
			if (isHidden && !_isPaused)
			{
				controller?.Pause();
				_isPaused = true;
			}
			else if (!isHidden && _isPaused)
			{
				controller?.Resume();
				_isPaused = false;
			}

			return;
		}

		StopMotion();
		if (isHidden)
		{
			return;
		}

		var motion = PhotoFrame.GetMotion(Movement);
		var compositor = visual.Compositor;
		visual.CenterPoint = new Vector3((float)(ActualWidth * motion.CenterX), (float)(ActualHeight / 2), 0);
		var animation = compositor.CreateVector3KeyFrameAnimation();
		var easeInOut = compositor.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0), new Vector2(0.58f, 1));
		animation.InsertKeyFrame(0, Vector3.One);
		animation.InsertKeyFrame(1, new Vector3((float)motion.Scale, (float)motion.Scale, 1), easeInOut);
		animation.Duration = motion.Duration;
		animation.Direction = AnimationDirection.Alternate;
		animation.IterationBehavior = AnimationIterationBehavior.Forever;
		visual.StartAnimation("Scale", animation);
		_runningMovement = Movement;
	}

	private void StopMotion()
	{
		if (_runningMovement is null)
		{
			return;
		}

		var visual = ElementCompositionPreview.GetElementVisual(_mover);
		visual.StopAnimation("Scale");
		visual.Scale = Vector3.One;
		_runningMovement = null;
		_isPaused = false;
	}

	/// <summary>
	/// One of the two photos and the shape it really has.
	/// </summary>
	private sealed class Layer
	{
		public Layer() => AutomationProperties.SetAccessibilityView(Image, AccessibilityView.Raw);

		public Image Image { get; } = new() { Stretch = Stretch.Fill, Opacity = 0 };

		public double Aspect { get; set; } = GuessedAspect;
	}
}
