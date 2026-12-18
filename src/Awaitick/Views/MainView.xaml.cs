using System.Collections.Specialized;
using System.ComponentModel;
using Awaitick.Controls;
using Awaitick.Controls.Composition;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Home;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;
using Awaitick.Views.Home;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;
#if HAS_UNO
using WindowActivationState = Windows.UI.Core.CoreWindowActivationState;
#endif

namespace Awaitick.Views;

/// <summary>
/// The home page: one event full size, with previews of the others or dots, and buttons that fade when not needed.
/// </summary>
public sealed partial class MainView : MainViewBase, IHandlesBack
{
	private readonly DispatcherQueueTimer _clock;
	private readonly StageSwiper _swiper;
	private readonly IMessenger _messenger = IoC.GetRequiredService<IMessenger>();
	private HomeIdle? _idle;
	private HomeChrome? _chrome;
	private CaptionButtonsArea? _caption;
	private WelcomeIdeaTiles? _ideas;
	private DateOnly _ideasDay;
	private MainViewModel? _listeningTo;
	private Window? _window;
	private bool _isShown;

	public MainView()
	{
		InitializeComponent();
		NavigationCacheMode = NavigationCacheMode.Required;
		_clock = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_clock.Interval = TimeSpan.FromSeconds(1);
		_clock.Tick += (_, _) =>
		{
			ViewModel?.Tick(_chrome?.IsStripShown == true && ViewModel.Home.IsChromeVisible);
			_ideas?.Tick();
			if (_ideas is not null && _ideasDay != Today)
			{
				UpdateStage();
			}
		};
		_swiper = new StageSwiper(StageHost, Stage.PhotoLayer, Stage.TextLayer);
		_swiper.Swiped += OnSwiped;
		Stage.RegisterPropertyChangedCallback(EventStage.TextElementThemeProperty, (_, _) => OnTextThemeChanged());
#if HAS_UNO
		FullScreenButton.Visibility = Visibility.Collapsed;
#endif
		IdeasStrip.ListName = Localizer.Instance.GetString("Welcome_Ideas");
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		SizeChanged += (_, _) => ApplyLayout(animate: false);
		TopBar.SizeChanged += (_, _) => ReserveTitleBar();
		Root.GotFocus += (_, _) => _chrome?.UpdateFocusHold(XamlRoot);
		Root.LostFocus += (_, _) => _chrome?.UpdateFocusHold(XamlRoot);
	}

	public override bool BlendsInTitleBar => true;

	public static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

	public static Visibility Hide(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

	// Get Pro waits for the events: the welcome page has only Settings.
	public static Visibility ShowGetPro(bool hasEvents, bool hasProLicense) => Show(hasEvents && !hasProLicense);

	// While the event celebrates, if it has an effect and effects can play.
	public static Visibility ShowCelebrateAgain(bool isCelebrating, CelebrationEffect effect, bool canCelebrate) =>
		Show(isCelebrating && effect != CelebrationEffect.None && canCelebrate);

	public static string FullScreenText(bool isFullScreen) => Localizer.Instance.GetString(isFullScreen ? "ExitFullScreen" : "FullScreen");

	public static string FullScreenGlyph(bool isFullScreen) => isFullScreen ? "" : "";

	private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

	public bool TryHandleBack() => ViewModel?.TryHandleBack() == true;

	protected override void OnNavigatedTo(NavigationEventArgs e)
	{
		base.OnNavigatedTo(e);
		_isShown = true;
		_clock.Start();
		UpdateStage(refreshIdeas: true);
		OnTextThemeChanged();
	}

	protected override void OnNavigatedFrom(NavigationEventArgs e)
	{
		base.OnNavigatedFrom(e);
		_isShown = false;
		_clock.Stop();
		_chrome?.Reset();
		_caption?.SetPassthrough(false);
	}

	// While the buttons are faded a key only brings them back, so it cannot press a button nobody sees.
	protected override void OnPreviewKeyDown(KeyRoutedEventArgs e)
	{
		base.OnPreviewKeyDown(e);
		if (ViewModel?.Home.WakeUp() == true)
		{
			e.Handled = true;
		}
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (ViewModel is not { } viewModel || e.Handled)
		{
			return;
		}

		switch (e.Key)
		{
			case VirtualKey.Left or VirtualKey.Up when viewModel.HasSeveralEvents:
				_swiper.Go(-1);
				e.Handled = true;
				break;
			case VirtualKey.Right or VirtualKey.Down when viewModel.HasSeveralEvents:
				_swiper.Go(1);
				e.Handled = true;
				break;
			case VirtualKey.Enter when viewModel.HasSeveralEvents:
				if (viewModel.Home.Mode == HomeMode.Previews)
				{
					viewModel.Home.TapStage();
				}
				else
				{
					viewModel.Home.TapDots();
				}

				e.Handled = true;
				break;
			case VirtualKey.Escape:
				e.Handled = viewModel.TryHandleBack();
				break;
		}
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		Listen(viewModel);
		Strip.ItemsSource = viewModel.Events;
		Strip.ItemMenu = CreateMenu;
		_chrome = new HomeChrome(viewModel.Home, Chrome, Strip, Dots, EventButtons, _messenger);
		_idle?.Stop();
		_idle = new HomeIdle(viewModel.Home, this, Dots, IsSomethingOpen);
		_idle.Start();
		_caption?.Stop();
		_caption = new CaptionButtonsArea((Application.Current as CountdownsApp)?.MainWindow, Shell?.HasCustomTitleBar == true, TopBar);
		_caption.Changed += OnCaptionChanged;
		_caption.Start();
		UpdateEvents();
		UpdateStage();
		ApplyLayout(animate: false);
		Strip.BringCurrentIntoView(animate: false);
		OnTextThemeChanged();

		_window = (Application.Current as CountdownsApp)?.MainWindow;
		if (_window is not null)
		{
			_window.Activated -= OnWindowActivated;
			_window.Activated += OnWindowActivated;
		}

		TakeFocus();
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		Listen(null);
		if (_window is not null)
		{
			_window.Activated -= OnWindowActivated;
			_window = null;
		}

		_idle?.Stop();
		if (_caption is not null)
		{
			_caption.Changed -= OnCaptionChanged;
			_caption.Stop();
		}
	}

	// Arrows, Enter and Escape need the focus on the page; after loading or coming back to the window nothing may have it.
	private void TakeFocus() => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
	{
		if (XamlRoot is { } root && !IsWithin(FocusManager.GetFocusedElement(root) as DependencyObject, this))
		{
			if (ViewModel?.IsEmpty != true || !Welcome.FocusAddButton())
			{
				Focus(FocusState.Programmatic);
			}
		}
	});

	private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
	{
		if (args.WindowActivationState != WindowActivationState.Deactivated)
		{
			TakeFocus();
		}
	}

	private void Listen(MainViewModel? viewModel)
	{
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged -= OnViewModelPropertyChanged;
			_listeningTo.Events.CollectionChanged -= OnEventsChanged;
			_listeningTo.Home.Changed -= OnHomeChanged;
		}

		_listeningTo = viewModel;
		if (viewModel is not null)
		{
			viewModel.PropertyChanged += OnViewModelPropertyChanged;
			viewModel.Events.CollectionChanged += OnEventsChanged;
			viewModel.Home.Changed += OnHomeChanged;
		}
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(MainViewModel.Current):
				UpdateEvents();
				UpdateStage();
				Strip.BringCurrentIntoView(animate: true);
				break;
			case nameof(MainViewModel.IsEmpty):
				UpdateStage();
				ApplyLayout(animate: false);
				OnTextThemeChanged();
				TakeFocus();
				break;
			case nameof(MainViewModel.HasSeveralEvents):
				ApplyLayout(animate: true);
				break;
		}
	}

	private void OnEventsChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateEvents();

	private void OnHomeChanged(object? sender, EventArgs e) => ApplyLayout(animate: true);

	private void OnCaptionChanged(object? sender, EventArgs e) => ApplyLayout(animate: false);

	private void UpdateEvents()
	{
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		Dots.Count = viewModel.Events.Count;
		Dots.CurrentIndex = viewModel.Current is { } current ? viewModel.Events.IndexOf(current) : 0;
		_swiper.IsEnabled = viewModel.HasSeveralEvents;
	}

	// With no events the stage shows the welcome page on the photo of the soonest holiday.
	private void UpdateStage(bool refreshIdeas = false)
	{
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		var isWelcome = viewModel.IsEmpty;
		if (isWelcome && (_ideas is null || refreshIdeas || _ideasDay != Today))
		{
			_ideasDay = Today;
			_ideas = new WelcomeIdeaTiles(DateTimeOffset.Now);
			IdeasStrip.ItemsSource = _ideas.Tiles;
		}
		else if (!isWelcome)
		{
			_ideas = null;
			IdeasStrip.ItemsSource = null;
		}

		IdeasStrip.Visibility = Show(isWelcome);
		Stage.UsesCustomContent = isWelcome;
		Stage.Countdown = viewModel.Current ?? _ideas?.Backdrop;
	}

	private void ApplyLayout(bool animate)
	{
		if (ViewModel is not { } viewModel || _chrome is null || _caption is null || ActualWidth <= 0)
		{
			return;
		}

		var titleBarHeight = (double)Application.Current.Resources["TitleBarHeight"];
		var inTitleBar = _caption.HasCaptionButtons;
		var top = inTitleBar ? (titleBarHeight - 40) / 2 : 14;
		var right = inTitleBar ? _caption.RightInset + 4 : 18;
		var topBarBottom = inTitleBar ? titleBarHeight + 8 : top + 44;
		TopBar.Margin = new Thickness(0, top, right, 0);
		AppNameText.Visibility = Hide(inTitleBar);
		AppNameText.Margin = new Thickness(18, top + 10, 0, 0);

		var metrics = HomeMetrics.Get(ActualWidth, ActualHeight, topBarBottom);
		var home = viewModel.Home;
		var onSide = metrics.HasSideStrip;
		SortButton.Visibility = Show(metrics.ShowsSort && viewModel.HasSeveralEvents);
		EditLabel.Visibility = Show(metrics.ShowsButtonLabels);
		CelebrateAgainLabel.Visibility = Show(metrics.ShowsButtonLabels);

		// New event keeps its label unless the buttons would reach the left edge.
		NewEventLabel.Visibility = Visibility.Visible;
		TopBar.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
		NewEventLabel.Visibility = Show(TopBar.DesiredSize.Width <= ActualWidth - right - 12);

		PlaceStrip(Strip, metrics);
		PlaceStrip(IdeasStrip, metrics);
		Welcome.Apply(ActualWidth, ActualHeight);

		Dots.Orientation = onSide ? Orientation.Vertical : Orientation.Horizontal;
		Dots.HorizontalAlignment = onSide ? HorizontalAlignment.Right : HorizontalAlignment.Center;
		Dots.VerticalAlignment = onSide ? VerticalAlignment.Center : VerticalAlignment.Bottom;
		Dots.Margin = onSide ? new Thickness(0, 0, 8, 0) : new Thickness(0, 0, 0, 8);

		var isSolo = home.EventCount == 1;
		EventButtons.HorizontalAlignment = metrics.CentresEventButtons ? HorizontalAlignment.Center : HorizontalAlignment.Right;
		EventButtons.VerticalAlignment = VerticalAlignment.Bottom;
		EventButtons.Margin = new Thickness(0, 0, metrics.CentresEventButtons ? 0 : 18, isSolo ? metrics.SoloEventButtonsBottom : metrics.EventButtonsBottom);

		Stage.ContentInset = home.EventCount switch
		{
			0 => viewModel.IsEmpty ? metrics.PreviewsInset : new Thickness(0, topBarBottom, 0, 0),
			1 => metrics.SoloInset,
			_ => home.Mode == HomeMode.Previews ? metrics.PreviewsInset : metrics.DotsInset,
		};

		_swiper.Orientation = onSide ? Orientation.Vertical : Orientation.Horizontal;
		var wasStripShown = _chrome.IsStripShown;
		_chrome.IsStripOnSide = onSide;
		_chrome.Apply(animate);
		_caption.SetPassthrough(_isShown && home.IsChromeVisible);
		ReserveTitleBar();
		KeepFocusOnWhatShows();
		if (_chrome.IsStripShown && !wasStripShown)
		{
			Strip.BringCurrentIntoView(animate: false);
		}
	}

	private static void PlaceStrip(EventStrip strip, HomeMetrics metrics)
	{
		var onSide = metrics.HasSideStrip;
		strip.SetLayout(onSide ? Orientation.Vertical : Orientation.Horizontal, metrics.TileWidth, metrics.TileHeight, metrics.TileGap, metrics.StripPadding);
		strip.HorizontalAlignment = onSide ? HorizontalAlignment.Right : HorizontalAlignment.Stretch;
		strip.VerticalAlignment = onSide ? VerticalAlignment.Stretch : VerticalAlignment.Bottom;
		strip.Width = onSide ? metrics.StripExtent : double.NaN;
		strip.Height = onSide ? double.NaN : metrics.StripExtent;
	}

	// Focus never stays on a faded or hidden button: it goes to the shown event's preview, or to the page.
	private void KeepFocusOnWhatShows()
	{
		if (XamlRoot is not { } root || FocusManager.GetFocusedElement(root) is not DependencyObject focused || !IsWithin(focused, Chrome))
		{
			return;
		}

		var isHidden = !Chrome.IsHitTestVisible
			|| (IsWithin(focused, Strip) && !Strip.IsHitTestVisible)
			|| (IsWithin(focused, Dots) && !Dots.IsHitTestVisible)
			|| (IsWithin(focused, EventButtons) && !EventButtons.IsHitTestVisible);
		if (!isHidden)
		{
			return;
		}

		if (!(Chrome.IsHitTestVisible && Strip.IsHitTestVisible && Strip.FocusCurrent()))
		{
			Focus(FocusState.Programmatic);
		}
	}

	private static bool IsWithin(DependencyObject? element, DependencyObject container)
	{
		for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
		{
			if (current == container)
			{
				return true;
			}
		}

		return false;
	}

	private void ReserveTitleBar()
	{
		if (_caption?.HasCaptionButtons == true)
		{
			Shell?.ReserveTitleBarRight(TopBar.Margin.Right + TopBar.ActualWidth + 8);
		}
	}

	// Title bar buttons, the dots and the app name are on the photo, so they follow the event's text.
	private void OnTextThemeChanged()
	{
		var theme = ViewModel?.Current is null && ViewModel?.IsEmpty != true ? ElementTheme.Default : Stage.TextElementTheme;
		Dots.RequestedTheme = theme;
		AppNameText.RequestedTheme = theme;
		if (_isShown)
		{
			_messenger.Send(new TitleBarThemeOverrideMessage(theme switch
			{
				ElementTheme.Dark => ApplicationTheme.Dark,
				ElementTheme.Light => ApplicationTheme.Light,
				_ => null,
			}));
		}
	}

	private bool IsSomethingOpen() =>
		XamlRoot is { } root && VisualTreeHelper.GetOpenPopupsForXamlRoot(root).Any(popup => popup.Child is not ToolTip);

	private void OnSwiped(object? sender, int direction)
	{
		if (direction > 0)
		{
			ViewModel?.NextCommand.Execute(null);
		}
		else
		{
			ViewModel?.PreviousCommand.Execute(null);
		}

		_idle?.Wake();
	}

	private void OnStageTapped(object sender, TappedRoutedEventArgs e)
	{
		Focus(FocusState.Pointer);
		if (_idle?.IsTapSwallowed != false || ViewModel is not { HasEvents: true } viewModel)
		{
			return;
		}

		viewModel.Home.TapStage();
	}

	private void OnStageContextRequested(UIElement sender, ContextRequestedEventArgs args)
	{
		if (ViewModel?.Current is not { } current)
		{
			return;
		}

		EventMenu.Show(CreateMenu(current), StageHost, args);
	}

	private MenuFlyout CreateMenu(CountdownViewModel countdown)
	{
		var menu = EventMenu.Create(countdown, ViewModel!.HasSeveralEvents, ViewModel.MoveEarlierCommand, ViewModel.MoveLaterCommand, Strip.Orientation);
		menu.Opened += OnMenuOpened;
		menu.Closed += OnMenuClosed;
		return menu;
	}

	private void OnMenuOpened(object? sender, object e) => _chrome?.SetHeld("menu", true);

	private void OnMenuClosed(object? sender, object e) => _chrome?.SetHeld("menu", false);

	private void OnNewEventAccelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
	{
		args.Handled = true;
		ViewModel?.AddCommand.Execute(null);
	}

	private void OnIdeaInvoked(object? sender, CountdownViewModel tile)
	{
		if (_ideas?.IdeaOf(tile) is { } idea)
		{
			ViewModel?.PickIdeaCommand.Execute(idea);
		}
	}

	private void OnDotsClick(object sender, RoutedEventArgs e) => ViewModel?.Home.TapDots();

	private void OnCelebrateAgainClick(object sender, RoutedEventArgs e) => Stage.Celebrate();

	private void OnStripItemInvoked(object? sender, CountdownViewModel countdown) => ViewModel?.SelectCommand.Execute(countdown);

	private void OnStripItemMoved(object? sender, CountdownViewModel countdown)
	{
		if (ViewModel is { } viewModel)
		{
			_ = viewModel.MoveEventAsync(countdown.Id, viewModel.Events.IndexOf(countdown));
		}
	}

	private void OnStripDraggingChanged(object? sender, bool isDragging) => _chrome?.SetHeld("drag", isDragging);
}

public abstract partial class MainViewBase : PageBase<MainViewModel>
{
}
