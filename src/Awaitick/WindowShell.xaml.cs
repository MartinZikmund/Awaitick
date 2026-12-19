using Awaitick.Core.Infrastructure;
using Awaitick.Core.Messages;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.Settings;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Navigation;
using Awaitick.Services.Theming;
using Awaitick.ViewModels;
using Awaitick.Views;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Composition.SystemBackdrops;
using Windows.Foundation.Metadata;
#if HAS_UNO
using WindowActivationState = Windows.UI.Core.CoreWindowActivationState;
#endif

namespace Awaitick;

public sealed partial class WindowShell : Page, IWindowShell
{
	private readonly IServiceScope _windowScope;
	private readonly Window _associatedWindow;
	private bool _titleBarVisible = true;
	private double _titleBarReservedRight;

	public WindowShell(IServiceProvider serviceProvider, Window associatedWindow)
	{
		InitializeComponent();
		Loaded += WindowShell_Loaded;
		_windowScope = serviceProvider.CreateScope();

		var windowShellProvider = (WindowShellProvider)ServiceProvider.GetRequiredService<IWindowShellProvider>();
		windowShellProvider.SetShell(this, associatedWindow);
		var navigationService = ServiceProvider.GetRequiredService<INavigationService>();
		navigationService.RegisterViewsFromAssembly(typeof(CountdownsApp).Assembly);
		navigationService.Initialize();

		var settings = ServiceProvider.GetRequiredService<IAppPreferences>();
		var themeService = ServiceProvider.GetRequiredService<IThemeManager>();
		themeService.SetTheme(settings.Theme);

		ViewModel = ServiceProvider.GetRequiredService<WindowShellViewModel>();

		_associatedWindow = associatedWindow;
		CustomizeWindow();

		InnerFrame.Navigated += OnFrameNavigated;
		TitleBar.SizeChanged += (_, _) => UpdateTitleContent();

		// Only the event on screen in the active window keeps its notification quiet.
		var shownEventNotifications = ServiceProvider.GetRequiredService<ShownEventNotifications>();
		associatedWindow.Activated += (_, args) => shownEventNotifications.SetWindowActive(args.WindowActivationState != WindowActivationState.Deactivated);

		var messenger = ServiceProvider.GetRequiredService<IMessenger>();
		messenger.Register<FullScreenChangedMessage>(this, OnFullScreenChanged);
		messenger.Register<OverlayVisibilityChangedMessage>(this, OnOverlayVisibilityChanged);
		messenger.Register<TitleBarThemeOverrideMessage>(this, OnTitleBarThemeOverride);
	}

	private void WindowShell_Loaded(object sender, RoutedEventArgs e)
	{
		if (RootFrame.Content is null)
		{
			var appPreferences = ServiceProvider.GetRequiredService<IAppPreferences>();
			var navigationService = ServiceProvider.GetRequiredService<INavigationService>();
			if (appPreferences.FirstStart)
			{
				navigationService.Navigate<OnboardingViewModel>((Application.Current as CountdownsApp)?.LaunchArgs);
			}
			else
			{
				navigationService.Navigate<MainViewModel>((Application.Current as CountdownsApp)?.LaunchArgs);
			}
		}
	}

	public IServiceProvider ServiceProvider => _windowScope.ServiceProvider;

	public WindowShellViewModel ViewModel { get; }

	public Frame RootFrame => InnerFrame;

	public bool HasCustomTitleBar { get; private set; }

	/// <summary>
	/// A page that blends into the title bar has its own buttons on the right; the app name hides where it would touch them.
	/// </summary>
	public void ReserveTitleBarRight(double width)
	{
		_titleBarReservedRight = width;
		UpdateTitleContent();
	}

	// Hidden by opacity, so its width still says whether it would fit.
	private void UpdateTitleContent()
	{
		var titleRight = (TitleBar.ActualWidth + TitleContent.ActualWidth) / 2;
		TitleContent.Opacity = _titleBarReservedRight > 0 && titleRight + 8 > TitleBar.ActualWidth - _titleBarReservedRight ? 0 : 1;
	}

	private void OnFrameNavigated(object sender, NavigationEventArgs e)
	{
		var blendsInTitleBar = InnerFrame.Content is IBlendsInTitleBar page && page.BlendsInTitleBar;

		// A page that blends into the title bar brings its own way back.
		BackButton.Visibility = blendsInTitleBar ? Visibility.Collapsed : Visibility.Visible;

		if (blendsInTitleBar)
		{
			// No brush at all: a transparent one would swallow clicks meant for the page's own buttons up there.
			TitleBar.Background = null;
		}
		else
		{
			TitleBar.ClearValue(Panel.BackgroundProperty);

			if (HasCustomTitleBar)
			{
				TitleBar.Opacity = 1;
				TitleBar.IsHitTestVisible = true;
				_titleBarVisible = true;
			}
		}

		// Reset title bar button theming to app theme when navigating to a
		// non-blending page.  Pages that blend into the title bar (e.g.,
		// MainView) set their own override via
		// TitleBarThemeOverrideMessage once their data loads — resetting
		// here would race with that (OnNavigatedTo fires before Navigated).
		if (!blendsInTitleBar)
		{
			ServiceProvider.GetRequiredService<IThemeManager>().SetTitleBarThemeOverride(null);
			TitleBar.RequestedTheme = ElementTheme.Default;
			ReserveTitleBarRight(0);
		}
	}

	private void OnFullScreenChanged(object recipient, FullScreenChangedMessage message)
	{
#if !HAS_UNO
		var presenter = message.IsFullScreen
			? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen
			: Microsoft.UI.Windowing.AppWindowPresenterKind.Default;
		_associatedWindow.AppWindow.SetPresenter(presenter);
#endif
	}

	private void OnTitleBarThemeOverride(object recipient, TitleBarThemeOverrideMessage message)
	{
		ServiceProvider.GetRequiredService<IThemeManager>().SetTitleBarThemeOverride(message.ThemeOverride);
		TitleBar.RequestedTheme = message.ThemeOverride switch
		{
			ApplicationTheme.Dark => ElementTheme.Dark,
			ApplicationTheme.Light => ElementTheme.Light,
			_ => ElementTheme.Default,
		};
	}

	private void OnOverlayVisibilityChanged(object recipient, OverlayVisibilityChangedMessage message)
	{
		if (!HasCustomTitleBar)
		{
			return;
		}

		if (message.IsVisible)
		{
			TitleBar.Opacity = 1;
			TitleBar.IsHitTestVisible = true;
			_titleBarVisible = true;
		}
		else
		{
			TitleBar.Opacity = 0;
			TitleBar.IsHitTestVisible = false;
			_titleBarVisible = false;
		}
	}

	private void CustomizeWindow()
	{
		if (ApiInformation.IsPropertyPresent("Microsoft.UI.Xaml.Window", "ExtendsContentIntoTitleBar"))
		{
#if !HAS_UNO
			_associatedWindow.ExtendsContentIntoTitleBar = true;
			_associatedWindow.AppWindow.TitleBar.PreferredHeightOption = Microsoft.UI.Windowing.TitleBarHeightOption.Tall;
			_associatedWindow.SetTitleBar(DraggableTitleBar);
			HasCustomTitleBar = true;
#endif
		}

		if (MicaController.IsSupported())
		{
			_associatedWindow.SystemBackdrop = new MicaBackdrop();
			Background = null;
		}
	}
}
