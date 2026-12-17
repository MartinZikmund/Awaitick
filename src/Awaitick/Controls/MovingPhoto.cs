using System.Numerics;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Services.Settings;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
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

	private readonly Canvas _mover = new();
	private readonly DispatcherQueueTimer _releaseTimer;
	private Image _front = NewImage();
	private Image _back = NewImage();
	private BitmapImage? _pending;
	private Uri? _pendingSource;
	private int _pendingHeight;
	private bool _pendingFades;
	private Uri? _shownSource;
	private double _aspect = GuessedAspect;
	private int _decodedHeight;
	private PhotoMovement? _runningMovement;
	private bool _isPaused;
	private XamlRoot? _xamlRoot;

	public MovingPhoto()
	{
		IsTabStop = false;
		IsHitTestVisible = false;
		_mover.Children.Add(_back);
		_mover.Children.Add(_front);
		Content = _mover;
		_releaseTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_releaseTimer.Interval = FadeDuration + TimeSpan.FromMilliseconds(100);
		_releaseTimer.IsRepeating = false;
		_releaseTimer.Tick += (_, _) => Hide(_back);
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
		DependencyProperty.Register(nameof(Source), typeof(Uri), typeof(MovingPhoto), new PropertyMetadata(null, (d, _) => ((MovingPhoto)d).Load(fade: true)));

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

	private static bool AnimationsEnabled => new UISettings().AnimationsEnabled;

	private static Image NewImage() => new() { Stretch = Stretch.Fill, Opacity = 0 };

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		_xamlRoot = XamlRoot;
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed += OnXamlRootChanged;
		}

		Load(fade: false);
		UpdateMotion();
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed -= OnXamlRootChanged;
			_xamlRoot = null;
		}

		_releaseTimer.Stop();
		StopMotion();
	}

	private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
	{
		UpdateMotion();
		LoadSharperIfNeeded();
	}

	private void OnSizeChanged(object sender, SizeChangedEventArgs e)
	{
		Clip = new RectangleGeometry { Rect = new Rect(0, 0, ActualWidth, ActualHeight) };
		_mover.Width = ActualWidth;
		_mover.Height = ActualHeight;
		var motion = PhotoFrame.GetMotion(Movement);
		ElementCompositionPreview.GetElementVisual(_mover).CenterPoint =
			new Vector3((float)(ActualWidth * motion.CenterX), (float)(ActualHeight / 2), 0);
		Arrange();

		if (_shownSource is null && _pending is null)
		{
			Load(fade: false);
		}
		else
		{
			LoadSharperIfNeeded();
		}
	}

	private int NeededHeight() => PhotoFrame.DecodeHeight(
		_aspect,
		ActualWidth,
		ActualHeight,
		XamlRoot?.RasterizationScale ?? 1,
		PhotoFrame.GetMotion(Movement).Scale);

	private void LoadSharperIfNeeded()
	{
		if (_shownSource is not null && _pending is null && Source == _shownSource && PhotoFrame.NeedsSharper(_decodedHeight, NeededHeight()))
		{
			Load(fade: false);
		}
	}

	private void Load(bool fade)
	{
		if (_pending is not null)
		{
			_pending.ImageOpened -= OnImageOpened;
			_pending.ImageFailed -= OnImageFailed;
			_pending = null;
		}

		var source = Source;
		if (source is null)
		{
			_shownSource = null;
			_front.OpacityTransition = fade && AnimationsEnabled ? new ScalarTransition { Duration = FadeDuration } : null;
			_front.Opacity = 0;
			UpdateMotion();
			return;
		}

		if (ActualWidth <= 0 || ActualHeight <= 0)
		{
			return;
		}

		var decodeHeight = NeededHeight();
		_pending = new BitmapImage { DecodePixelHeight = decodeHeight };
		_pending.ImageOpened += OnImageOpened;
		_pending.ImageFailed += OnImageFailed;
		_pendingSource = source;
		_pendingHeight = decodeHeight;
		_pendingFades = fade && source != _shownSource && AnimationsEnabled;
		_releaseTimer.Stop();
		Hide(_back);
		_back.Source = _pending;
		_pending.UriSource = source;
	}

	private void OnImageOpened(object sender, RoutedEventArgs e)
	{
		if (sender != _pending || _pending is not { } opened)
		{
			return;
		}

		opened.ImageOpened -= OnImageOpened;
		opened.ImageFailed -= OnImageFailed;
		if (opened.PixelWidth > 0 && opened.PixelHeight > 0)
		{
			_aspect = (double)opened.PixelWidth / opened.PixelHeight;
		}

		_pending = null;
		_decodedHeight = _pendingHeight;
		_shownSource = _pendingSource;
		var fade = _pendingFades;

		// Both fade, as opacity is applied to each photo: a see-through photo would show the old one behind it.
		(_front, _back) = (_back, _front);
		Canvas.SetZIndex(_front, 1);
		Canvas.SetZIndex(_back, 0);
		Arrange();
		foreach (var (image, opacity) in new[] { (_front, 1.0), (_back, 0.0) })
		{
			image.OpacityTransition = fade ? new ScalarTransition { Duration = FadeDuration } : null;
			image.Opacity = opacity;
		}

		_releaseTimer.Interval = (fade ? FadeDuration : TimeSpan.Zero) + TimeSpan.FromMilliseconds(100);
		_releaseTimer.Start();
		UpdateMotion();
		LoadSharperIfNeeded();
	}

	private void OnImageFailed(object sender, ExceptionRoutedEventArgs e)
	{
		if (sender == _pending && _pending is { } failed)
		{
			failed.ImageOpened -= OnImageOpened;
			failed.ImageFailed -= OnImageFailed;
			_pending = null;
			if (_pendingSource != _shownSource)
			{
				_shownSource = null;
				Hide(_front);
				UpdateMotion();
			}
		}
	}

	private static void Hide(Image image)
	{
		image.OpacityTransition = null;
		image.Opacity = 0;
		image.Source = null;
	}

	private void Arrange()
	{
		foreach (var image in new[] { _front, _back })
		{
			var placement = PhotoFrame.Place(_aspect, ActualWidth, ActualHeight, VerticalPosition);
			image.Width = placement.Width;
			image.Height = placement.Height;
			Canvas.SetLeft(image, placement.Left);
			Canvas.SetTop(image, placement.Top);
		}
	}

	private bool CanMove() =>
		IsMoving
		&& Movement != PhotoMovement.Still
		&& _shownSource is not null
		&& IsLoaded
		&& IoC.GetService<IAppPreferences>()?.MovingBackgrounds != false
		&& AnimationsEnabled;

	private void UpdateMotion()
	{
		if (!CanMove())
		{
			StopMotion();
			return;
		}

		var visual = ElementCompositionPreview.GetElementVisual(_mover);
		var isHidden = XamlRoot?.IsHostVisible == false;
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
}
