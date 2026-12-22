using System.ComponentModel;
using Awaitick.Controls.Layouts;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Resources;
using Awaitick.Core.Services.Display;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Awaitick.Controls;

/// <summary>
/// One event drawn full size: colour, moving photo, a shade where the text is, and the text in the event's layout and font.
/// </summary>
public sealed partial class EventStage : UserControl
{
	private static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(320);
	private static readonly TimeSpan RevealDuration = TimeSpan.FromMilliseconds(200);
	private static readonly TimeSpan ToneWait = TimeSpan.FromMilliseconds(300);
	private static readonly TimeSpan PopDuration = TimeSpan.FromMilliseconds(700);
	private static readonly Color LightText = Microsoft.UI.Colors.White;
	private static readonly Color DarkText = Microsoft.UI.Colors.Black;

	private readonly StageState _state = new();
	private readonly AccessibilitySettings _accessibility = new();
	private readonly UISettings _uiSettings = new();
	private readonly DispatcherQueueTimer _speechTimer;
	private readonly DispatcherQueueTimer _toneTimeout;
	private CountdownViewModel? _listeningTo;
	private CountdownLayout? _shownLayout;
	private PhotoTone? _tone;
	private Uri? _toneSource;
	private Storyboard? _slide;
	private Storyboard? _pop;
	private XamlRoot? _xamlRoot;
	private Color _shadeColor = Microsoft.UI.Colors.Black;
	private double _shadeStrength;
	private bool _isShadeOutdated;
	private bool _hasLook;
	private Uri? _toneBeingRead;
	private bool _isToneLate;

	public EventStage()
	{
		InitializeComponent();
		_speechTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_speechTimer.Interval = TimeSpan.FromMinutes(1);
		_speechTimer.Tick += (_, _) => UpdateSpokenSummary();
		_toneTimeout = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_toneTimeout.IsRepeating = false;
		_toneTimeout.Interval = ToneWait;
		_toneTimeout.Tick += (_, _) =>
		{
			_isToneLate = true;
			UpdateLook();
		};
		_state.DateRequested += (_, _) => DateRequested?.Invoke(this, EventArgs.Empty);
		_state.PropertyChanged += OnStatePropertyChanged;
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		SizeChanged += (_, _) =>
		{
			Place();
			CueCelebration();
		};
		ActualThemeChanged += (_, _) => UpdateLook();
		LayoutBox.SizeChanged += (_, _) => _isShadeOutdated = true;
		CelebrationPanel.SizeChanged += (_, _) => _isShadeOutdated = true;
		Effects.IsPlayingChanged += (_, _) => UpdateWatching();
		Photo.AnimationsChanged += (_, _) => UpdateCanCelebrate();
	}

	public event EventHandler? DateRequested;

	public CountdownViewModel? Countdown
	{
		get => (CountdownViewModel?)GetValue(CountdownProperty);
		set => SetValue(CountdownProperty, value);
	}

	public static DependencyProperty CountdownProperty { get; } =
		DependencyProperty.Register(nameof(Countdown), typeof(CountdownViewModel), typeof(EventStage), new PropertyMetadata(null, (d, e) => ((EventStage)d).OnCountdownChanged((CountdownViewModel?)e.OldValue)));

	/// <summary>
	/// Shown instead of the countdown while <see cref="UsesCustomContent"/> is on; the welcome page. It sits where the countdown sits,
	/// on the photo of <see cref="Countdown"/>, with the same shade and text colour.
	/// </summary>
	public UIElement? CustomContent
	{
		get => (UIElement?)GetValue(CustomContentProperty);
		set => SetValue(CustomContentProperty, value);
	}

	public static DependencyProperty CustomContentProperty { get; } =
		DependencyProperty.Register(nameof(CustomContent), typeof(UIElement), typeof(EventStage), new PropertyMetadata(null, (d, _) => ((EventStage)d).OnCustomContentChanged()));

	public bool UsesCustomContent
	{
		get => (bool)GetValue(UsesCustomContentProperty);
		set => SetValue(UsesCustomContentProperty, value);
	}

	public static DependencyProperty UsesCustomContentProperty { get; } =
		DependencyProperty.Register(nameof(UsesCustomContent), typeof(bool), typeof(EventStage), new PropertyMetadata(false, (d, _) => ((EventStage)d).OnCustomContentChanged()));

	/// <summary>
	/// Space taken by the strip, the dots or a panel. The text moves out of it; the photo stays.
	/// </summary>
	public Thickness ContentInset
	{
		get => (Thickness)GetValue(ContentInsetProperty);
		set => SetValue(ContentInsetProperty, value);
	}

	public static DependencyProperty ContentInsetProperty { get; } =
		DependencyProperty.Register(nameof(ContentInset), typeof(Thickness), typeof(EventStage), new PropertyMetadata(default(Thickness), (d, _) => ((EventStage)d).SlideToInset()));

	/// <summary>
	/// Sizes the text for the space left after <see cref="ContentInset"/> instead of the whole stage,
	/// so it fits beside the editor's panels.
	/// </summary>
	public bool SizesToContent
	{
		get => (bool)GetValue(SizesToContentProperty);
		set => SetValue(SizesToContentProperty, value);
	}

	public static DependencyProperty SizesToContentProperty { get; } =
		DependencyProperty.Register(nameof(SizesToContent), typeof(bool), typeof(EventStage), new PropertyMetadata(false, (d, _) => ((EventStage)d).Place()));

	public bool IsPhotoMoving
	{
		get => (bool)GetValue(IsPhotoMovingProperty);
		set => SetValue(IsPhotoMovingProperty, value);
	}

	public static DependencyProperty IsPhotoMovingProperty { get; } =
		DependencyProperty.Register(nameof(IsPhotoMoving), typeof(bool), typeof(EventStage), new PropertyMetadata(false, (d, e) => ((EventStage)d).Photo.IsMoving = (bool)e.NewValue));

	/// <summary>
	/// Plays the effect by itself when a celebrating event is shown and when the shown event starts celebrating.
	/// </summary>
	public bool PlaysCelebrations
	{
		get => (bool)GetValue(PlaysCelebrationsProperty);
		set => SetValue(PlaysCelebrationsProperty, value);
	}

	public static DependencyProperty PlaysCelebrationsProperty { get; } =
		DependencyProperty.Register(nameof(PlaysCelebrations), typeof(bool), typeof(EventStage), new PropertyMetadata(false));

	public bool IsNameEditable
	{
		get => (bool)GetValue(IsNameEditableProperty);
		set => SetValue(IsNameEditableProperty, value);
	}

	public static DependencyProperty IsNameEditableProperty { get; } =
		DependencyProperty.Register(nameof(IsNameEditable), typeof(bool), typeof(EventStage), new PropertyMetadata(false, (d, e) => ((EventStage)d)._state.IsNameEditable = (bool)e.NewValue));

	public string EditableName
	{
		get => (string)GetValue(EditableNameProperty);
		set => SetValue(EditableNameProperty, value);
	}

	public static DependencyProperty EditableNameProperty { get; } =
		DependencyProperty.Register(nameof(EditableName), typeof(string), typeof(EventStage), new PropertyMetadata("", (d, e) => ((EventStage)d)._state.EditableName = (string?)e.NewValue ?? ""));

	/// <summary>
	/// Dark when the text is light and the other way round, for the title bar buttons.
	/// </summary>
	public ElementTheme TextElementTheme
	{
		get => (ElementTheme)GetValue(TextElementThemeProperty);
		private set => SetValue(TextElementThemeProperty, value);
	}

	public static DependencyProperty TextElementThemeProperty { get; } =
		DependencyProperty.Register(nameof(TextElementTheme), typeof(ElementTheme), typeof(EventStage), new PropertyMetadata(ElementTheme.Dark));

	/// <summary>
	/// Effects can play: the system allows animations and high contrast is off. Checked live.
	/// </summary>
	public bool CanCelebrate
	{
		get => (bool)GetValue(CanCelebrateProperty);
		private set => SetValue(CanCelebrateProperty, value);
	}

	public static DependencyProperty CanCelebrateProperty { get; } =
		DependencyProperty.Register(nameof(CanCelebrate), typeof(bool), typeof(EventStage), new PropertyMetadata(false));

	/// <summary>
	/// The colour, photo and high contrast veil, for a swipe to move.
	/// </summary>
	public UIElement PhotoLayer => PhotoLayerRoot;

	/// <summary>
	/// The text and the shade under it.
	/// </summary>
	public UIElement TextLayer => TextLayerRoot;

	private static bool AnimationsEnabled => new UISettings().AnimationsEnabled;

	private static CelebrationCue Cue => IoC.GetRequiredService<CelebrationCue>();

	private bool IsCentred => _shownLayout is CountdownLayout.Classic or CountdownLayout.Cards or CountdownLayout.Rings || (!UsesCustomContent && Countdown?.HasFinished == true);

	/// <summary>
	/// Plays the shown event's effect from the start, with its message popping up.
	/// </summary>
	/// <returns>Whether the effect started.</returns>
	public bool Celebrate()
	{
		if (UsesCustomContent || Countdown is not { } countdown || !Effects.Play(countdown.Effect))
		{
			return false;
		}

		if (CelebrationPanel.Visibility == Visibility.Visible)
		{
			PopMessage();
		}

		return true;
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		_uiSettings.ColorValuesChanged += OnColorValuesChanged;
		LayoutUpdated += OnLayoutUpdated;
		HookXamlRoot(XamlRoot);
		_speechTimer.Start();
		Listen(Countdown);
		Refresh();
		UpdateWatching();
		UpdateCanCelebrate();
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		_uiSettings.ColorValuesChanged -= OnColorValuesChanged;
		LayoutUpdated -= OnLayoutUpdated;
		HookXamlRoot(null);
		_speechTimer.Stop();
		_toneTimeout.Stop();
		_slide?.Stop();
		_pop?.Stop();
		Listen(null);
	}

	private void HookXamlRoot(XamlRoot? xamlRoot)
	{
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed -= OnXamlRootChanged;
		}

		_xamlRoot = xamlRoot;
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed += OnXamlRootChanged;
		}
	}

	// A celebration that could not play while the window was hidden plays when it is shown again.
	private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
	{
		if (sender.IsHostVisible)
		{
			CueCelebration();
		}
	}

	// The shade follows the text once layout has placed it.
	private void OnLayoutUpdated(object? sender, object e)
	{
		if (_isShadeOutdated)
		{
			_isShadeOutdated = false;
			UpdateShade();
		}
	}

	// Also raised when high contrast is switched on or off.
	private void OnColorValuesChanged(UISettings sender, object args) => DispatcherQueue.TryEnqueue(() =>
	{
		UpdateLook();
		UpdateCanCelebrate();
	});

	private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(StageState.EditableName) && EditableName != _state.EditableName)
		{
			EditableName = _state.EditableName;
		}
	}

	private void OnCustomContentChanged()
	{
		if (IsLoaded)
		{
			ShowLayout();
			UpdateSpokenSummary();
		}
	}

	private void OnCountdownChanged(CountdownViewModel? previous)
	{
		// A refreshed copy of the same event keeps its effect going.
		if (previous?.Id != Countdown?.Id)
		{
			Effects.Stop();
		}

		if (IsLoaded)
		{
			Listen(Countdown);
			Refresh();
			UpdateWatching();
			CueCelebration();
		}
	}

	// Each celebration plays by itself once while the app runs; one that cannot play yet stays due.
	private void CueCelebration()
	{
		if (!PlaysCelebrations || !IsLoaded || UsesCustomContent || Countdown is not { } countdown
			|| !Cue.IsDue(countdown.Id, countdown.TargetDateTime, countdown.IsCelebrating))
		{
			return;
		}

		if (countdown.Effect == CelebrationEffect.None || Celebrate())
		{
			Cue.Played(countdown.Id, countdown.TargetDateTime);
		}
	}

	// The system animation setting is checked while an effect plays, or while Celebrate again may show.
	private void UpdateWatching() =>
		Photo.WatchesAnimations = Effects.IsPlaying || (PlaysCelebrations && Countdown?.IsCelebrating == true);

	private void UpdateCanCelebrate()
	{
		var canCelebrate = Effects.CanPlay;
		if (!canCelebrate)
		{
			Effects.Stop();
		}

		CanCelebrate = canCelebrate;
		CueCelebration();
	}

	private void PopMessage()
	{
		if (_pop is not null)
		{
			_pop.Stop();
			_pop.Begin();
			return;
		}

		Storyboard pop = new();
		foreach (var property in new[] { nameof(ScaleTransform.ScaleX), nameof(ScaleTransform.ScaleY) })
		{
			DoubleAnimation grow = new()
			{
				From = 0.3,
				To = 1,
				Duration = PopDuration,
				EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 },
			};
			Storyboard.SetTarget(grow, CelebrationScale);
			Storyboard.SetTargetProperty(grow, property);
			pop.Children.Add(grow);
		}

		DoubleAnimation fade = new() { From = 0, To = 1, Duration = RevealDuration };
		Storyboard.SetTarget(fade, CelebrationText);
		Storyboard.SetTargetProperty(fade, nameof(Opacity));
		pop.Children.Add(fade);
		_pop = pop;
		pop.Begin();
	}

	private void Listen(CountdownViewModel? countdown)
	{
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged -= OnCountdownPropertyChanged;
		}

		_listeningTo = countdown;
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged += OnCountdownPropertyChanged;
		}
	}

	private void OnCountdownPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(CountdownViewModel.Layout):
				ShowLayout();
				break;
			case nameof(CountdownViewModel.HasFinished):
			case nameof(CountdownViewModel.CelebrationMessage):
			case nameof(CountdownViewModel.CelebrationCaption):
				ShowLayout();
				UpdateSpokenSummary();
				break;
			case nameof(CountdownViewModel.IsCelebrating):
				UpdateWatching();
				CueCelebration();
				break;
			case nameof(CountdownViewModel.Font):
				ApplyFont();
				break;
			case nameof(CountdownViewModel.Movement):
			case nameof(CountdownViewModel.BackgroundImageVerticalPosition):
				ApplyPhoto();
				break;
			case nameof(CountdownViewModel.BackgroundImageUri):
				ApplyPhoto();
				_ = ReadToneAsync();
				break;
			case nameof(CountdownViewModel.BackgroundImageOpacity):
			case nameof(CountdownViewModel.BackgroundColor):
			case nameof(CountdownViewModel.Theme):
				ApplyPhoto();
				UpdateLook();
				break;
			case nameof(CountdownViewModel.Name):
				UpdateSpokenSummary();
				break;
		}
	}

	private void Refresh()
	{
		_state.Countdown = Countdown;
		ApplyFont();
		ApplyPhoto();
		ShowLayout();
		UpdateSpokenSummary();
		_ = ReadToneAsync();
		UpdateLook();
	}

	private void ApplyFont()
	{
		var font = Countdown?.Font ?? CountdownFont.Modern;
		_state.EventFont = CountdownFonts.Get(font);
		_state.EventFontWeight = CountdownFonts.GetWeight(font);
		CelebrationText.FontFamily = _state.EventFont;
		CelebrationText.FontWeight = _state.EventFontWeight;
	}

	private void ApplyPhoto()
	{
		var countdown = Countdown;
		Backdrop.Background = new SolidColorBrush(countdown?.BackgroundColor ?? Microsoft.UI.Colors.Transparent);
		Photo.Source = countdown?.BackgroundImageUri;
		Photo.Opacity = countdown?.BackgroundImageOpacity ?? 1;
		Photo.VerticalPosition = countdown?.BackgroundImageVerticalPosition ?? 0.5;
		Photo.Movement = countdown?.Movement ?? PhotoMovement.Still;
	}

	private void ShowLayout()
	{
		var countdown = Countdown;
		var custom = UsesCustomContent ? CustomContent : null;
		var hasFinished = custom is null && countdown?.HasFinished == true;
		CelebrationPanel.Visibility = hasFinished ? Visibility.Visible : Visibility.Collapsed;
		LayoutBox.Visibility = hasFinished || countdown is null ? Visibility.Collapsed : Visibility.Visible;
		CelebrationText.Text = countdown?.CelebrationMessage ?? "";
		CelebrationCaptionText.Text = countdown?.CelebrationCaption ?? "";
		CelebrationCaptionText.Visibility = string.IsNullOrEmpty(CelebrationCaptionText.Text) ? Visibility.Collapsed : Visibility.Visible;

		if (custom is not null)
		{
			_shownLayout = null;
			if (LayoutBox.Child != custom)
			{
				LayoutBox.Child = custom;
			}

			Place();
			return;
		}

		var layout = countdown?.Layout ?? CountdownLayout.BigNumber;
		if (layout != _shownLayout)
		{
			_shownLayout = layout;
			LayoutBox.Child = layout switch
			{
				CountdownLayout.Classic => new ClassicLayout(_state),
				CountdownLayout.PhotoFirst => new PhotoFirstLayout(_state),
				CountdownLayout.Cards => new CardsLayout(_state),
				CountdownLayout.Rings => new RingsLayout(_state),
				CountdownLayout.Sleeps => new SleepsLayout(_state),
				_ => new BigNumberLayout(_state),
			};
		}

		Place();
	}

	private void Place()
	{
		var width = ActualWidth;
		var height = ActualHeight;
		if (width <= 0 || height <= 0)
		{
			return;
		}

		var inset = ContentInset;
		var metrics = SizesToContent
			? StageMetrics.Get(Math.Max(1, width - inset.Left - inset.Right), Math.Max(1, height - inset.Top - inset.Bottom))
			: StageMetrics.Get(width, height);
		_state.Metrics = metrics;
		_state.ContentWidth = Math.Max(0, width - inset.Left - inset.Right - 2 * metrics.SideMargin);

		ContentArea.Margin = inset;
		if (LayoutBox.Child is FrameworkElement layout)
		{
			layout.MaxWidth = _state.ContentWidth;
		}

		// Text on the left sits low, a little above whatever is below it; centred text sits in the middle.
		var bottom = Math.Max(24, 0.12 * height - inset.Bottom);
		LayoutBox.HorizontalAlignment = IsCentred ? HorizontalAlignment.Center : HorizontalAlignment.Left;
		LayoutBox.VerticalAlignment = IsCentred ? VerticalAlignment.Center : VerticalAlignment.Bottom;
		LayoutBox.Margin = new Thickness(metrics.SideMargin, 16, metrics.SideMargin, IsCentred ? 16 : bottom);

		CelebrationText.FontSize = Math.Clamp(0.1 * width, 44, 120);
		CelebrationText.LineHeight = Math.Round(CelebrationText.FontSize * 1.05);
		CelebrationPanel.MaxWidth = _state.ContentWidth;
		CelebrationPanel.Margin = new Thickness(metrics.SideMargin, 16, metrics.SideMargin, 16);
		_isShadeOutdated = true;
	}

	private void SlideToInset()
	{
		if (!IsLoaded || ActualWidth <= 0)
		{
			Place();
			return;
		}

		var before = TextArea();
		_slide?.Stop();
		Place();
		UpdateLayout();
		var after = TextArea();
		if (before.IsEmpty || after.IsEmpty)
		{
			return;
		}

		UpdateShade();
		var dx = before.X - after.X;
		var dy = before.Y - after.Y;
		if (!AnimationsEnabled || (Math.Abs(dx) < 1 && Math.Abs(dy) < 1))
		{
			return;
		}

		_slide = new Storyboard();
		foreach (var shift in new[] { ContentShift, ShadeShift })
		{
			_slide.Children.Add(Slide(shift, "X", dx));
			_slide.Children.Add(Slide(shift, "Y", dy));
		}

		_slide.Begin();
	}

	private static DoubleAnimation Slide(TranslateTransform target, string property, double from)
	{
		DoubleAnimation animation = new()
		{
			From = from,
			To = 0,
			Duration = SlideDuration,
			EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
		};
		Storyboard.SetTarget(animation, target);
		Storyboard.SetTargetProperty(animation, property);
		return animation;
	}

	// Where layout put the text, leaving out the slide that is moving it there.
	private Rect TextArea()
	{
		FrameworkElement text = CelebrationPanel.Visibility == Visibility.Visible ? CelebrationPanel : LayoutBox;
		if (text.ActualWidth <= 0 || text.ActualHeight <= 0)
		{
			return Rect.Empty;
		}

		var area = text.TransformToVisual(ContentArea).TransformBounds(new Rect(0, 0, text.ActualWidth, text.ActualHeight));
		return new Rect(area.X + ContentArea.Margin.Left, area.Y + ContentArea.Margin.Top, area.Width, area.Height);
	}

	private async Task ReadToneAsync()
	{
		var source = Countdown?.BackgroundImageUri;
		if (source is null || source == _toneSource)
		{
			return;
		}

		_toneBeingRead = source;
		_isToneLate = false;
		var tone = await IoC.GetRequiredService<IPhotoToneReader>().ReadAsync(source);
		if (Countdown?.BackgroundImageUri == source)
		{
			_toneBeingRead = null;
			_tone = tone;
			_toneSource = source;
			UpdateLook();
		}
	}

	private void UpdateLook()
	{
		if (_accessibility.HighContrast)
		{
			ApplyHighContrastLook();
			return;
		}

		var countdown = Countdown;

		// A new photo keeps the old look for the moment its tone is being read, instead of flashing a strong shade.
		// The very first look has nothing to keep, so the text waits for the tone, but not for long: then it shows with the safe look.
		if (countdown?.BackgroundImageUri is { } photo && photo == _toneBeingRead && !_isToneLate)
		{
			if (!_hasLook)
			{
				SetTextShown(false);
				if (!_toneTimeout.IsRunning)
				{
					_toneTimeout.Start();
				}
			}

			return;
		}

		_toneTimeout.Stop();
		_hasLook = true;
		SetTextShown(true);
		HighContrastVeil.Visibility = Visibility.Collapsed;
		var strength = countdown?.BackgroundImageUri is null ? 0 : countdown.BackgroundImageOpacity;
		var tone = countdown?.BackgroundImageUri is { } source && source == _toneSource ? _tone : null;
		var look = TextLegibility.Choose(tone, strength, BackdropColor(countdown), countdown?.Model.TextTheme ?? TextTheme.Default);

		var text = look.IsLight ? LightText : DarkText;
		var glass = look.IsLight ? Microsoft.UI.Colors.Black : Microsoft.UI.Colors.White;
		_state.TextColor = text;
		_state.TextBrush = new SolidColorBrush(text);
		_state.GlassColor = WithAlpha(glass, 0x88);
		_state.IsGlassFrosted = true;
		_state.GlassBorderBrush = new SolidColorBrush(WithAlpha(text, 0x2E));
		_state.RingTrackColor = WithAlpha(text, 0x38);
		_state.DiscBrush = new SolidColorBrush(WithAlpha(glass, 0x66));
		CelebrationText.Foreground = CelebrationCaptionText.Foreground = _state.TextBrush;
		_shadeColor = glass;
		_shadeStrength = look.Shade;

		TextElementTheme = look.IsLight ? ElementTheme.Dark : ElementTheme.Light;
		ContentArea.RequestedTheme = TextElementTheme;
		_isShadeOutdated = true;
	}

	private void ApplyHighContrastLook()
	{
		SetTextShown(true);
		var window = SystemColor("SystemColorWindowColor");
		var windowText = SystemColor("SystemColorWindowTextColor");
		HighContrastVeil.Fill = new SolidColorBrush(window);
		HighContrastVeil.Visibility = Visibility.Visible;
		Shade.Hide();
		Effects.Stop();
		_shadeStrength = 0;

		_state.TextColor = windowText;
		_state.TextBrush = new SolidColorBrush(windowText);
		_state.GlassColor = window;
		_state.IsGlassFrosted = false;
		_state.GlassBorderBrush = new SolidColorBrush(windowText);
		_state.RingTrackColor = SystemColor("SystemColorGrayTextColor");
		_state.DiscBrush = new SolidColorBrush(window);
		CelebrationText.Foreground = CelebrationCaptionText.Foreground = _state.TextBrush;
		TextElementTheme = ElementTheme.Default;
		ContentArea.RequestedTheme = ElementTheme.Default;
	}

	// A storyboard rather than an opacity transition, as both have render transforms for the inset slide.
	private void SetTextShown(bool isShown)
	{
		var opacity = isShown ? 1 : 0;
		if (ContentArea.Opacity == opacity)
		{
			return;
		}

		ContentArea.Opacity = Shade.Opacity = opacity;
		if (!isShown || !AnimationsEnabled)
		{
			return;
		}

		Storyboard reveal = new();
		foreach (var element in new UIElement[] { ContentArea, Shade })
		{
			DoubleAnimation fade = new() { From = 0, To = 1, Duration = RevealDuration };
			Storyboard.SetTarget(fade, element);
			Storyboard.SetTargetProperty(fade, nameof(Opacity));
			reveal.Children.Add(fade);
		}

		reveal.Begin();
	}

	private void UpdateShade()
	{
		if (_shadeStrength <= 0 || Countdown is null)
		{
			Shade.Hide();
			return;
		}

		var area = TextArea();
		if (area.IsEmpty)
		{
			Shade.Hide();
			return;
		}

		Shade.Show(area, _shadeColor, _shadeStrength, IsCentred);
	}

	private Color BackdropColor(CountdownViewModel? countdown)
	{
		var page = ResourceAccessor.GetThemeResource<Color>("PageBackgroundSolidColor", ActualTheme);
		var color = countdown?.BackgroundColor ?? Microsoft.UI.Colors.Transparent;
		var alpha = color.A / 255.0;
		byte Mix(byte top, byte bottom) => (byte)Math.Round(top * alpha + bottom * (1 - alpha));
		return Color.FromArgb(0xFF, Mix(color.R, page.R), Mix(color.G, page.G), Mix(color.B, page.B));
	}

	// A finished event's message and caption are said here once; their text blocks are hidden from screen readers.
	private void UpdateSpokenSummary()
	{
		var countdown = UsesCustomContent ? null : Countdown;
		var name = countdown?.SpokenSummary ?? "";
		if (countdown?.HasFinished == true)
		{
			name = string.Join(" ", new[] { name, countdown.CelebrationMessage, countdown.CelebrationCaption }
				.OfType<string>()
				.Where(text => text.Trim().Length > 0)
				.Select(EndSentence));
		}

		AutomationProperties.SetName(this, name);
	}

	private static string EndSentence(string text) => text.TrimEnd() is var trimmed && ".!?".Contains(trimmed[^1]) ? trimmed : trimmed + ".";

	private static Color WithAlpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

	private static Color SystemColor(string key) => (Color)Application.Current.Resources[key];
}
