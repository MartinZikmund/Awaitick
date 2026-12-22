using Awaitick.Controls;
using Awaitick.Services.Dialogs;
using CommunityToolkit.Mvvm.DependencyInjection;
using Awaitick.Core.Configuration;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Navigation;
using Awaitick.ViewModels;
using MZikmund.Services.Loading;
using MZikmund.Services.Dialogs;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Services.Tiles;
using Awaitick.Core.Services;
using Awaitick.Core.Services.InAppPurchases;
using Awaitick.Core.Services.Mail;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.StoreLauncher;
using Awaitick.Core.Services.Settings;
using Awaitick.Core.Services.EventCountdownManager;
using Awaitick.Core.DefaultData;
using CommunityToolkit.Mvvm.Messaging;
using Uno.Resizetizer;
using MZikmund.Toolkit.WinUI.Infrastructure;
using Awaitick.Core.Services.Countdowns;
using Awaitick.Core.Services.Display;
using Awaitick.Services.Display;
using MZikmund.Toolkit.WinUI.Services;
using Awaitick.Services.Theming;
using Awaitick.Services.Store;
using Microsoft.Extensions.DependencyInjection;
using Awaitick.Services;
using Windows.Devices.WiFiDirect.Services;
using Awaitick.Core.Models;
using System.Text.Json;
using Awaitick.Core.Services.DeepLink;
#if WINDOWS
using AppActivationArguments = Microsoft.Windows.AppLifecycle.AppActivationArguments;
using AppInstance = Microsoft.Windows.AppLifecycle.AppInstance;
#endif

namespace Awaitick;

public partial class CountdownsApp : Application, IApplication
{
	/// <summary>
	/// Initializes the singleton application object. This is the first line of authored code
	/// executed, and as such is the logical equivalent of main() or WinMain().
	/// </summary>
	public CountdownsApp()
	{
		this.InitializeComponent();
		UnhandledException += OnUnhandledException;
	}

	/// <summary>
	/// Global last-resort guard. Logs every unhandled exception, and keeps the app
	/// alive only for the known transient picker/popup glitch that can surface when
	/// the window is deactivated/reactivated while a light-dismiss flyout
	/// (TimePicker/CalendarDatePicker/ComboBox) is open (#479). Everything else is
	/// left unhandled so genuine crashes stay visible and reportable.
	/// </summary>
	private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
	{
		var exception = e.Exception;
		var logger = Host?.Services?.GetService<ILogger<CountdownsApp>>();
		logger?.LogError(exception, "Unhandled exception: {Message}", e.Message);
		System.Diagnostics.Debug.WriteLine($"Unhandled exception: {e.Message}\n{exception}");

		if (IsTransientPopupGlitch(exception))
		{
			e.Handled = true;
		}
	}

	private static bool IsTransientPopupGlitch(Exception? exception)
	{
		if (exception is null)
		{
			return false;
		}

		var details = $"{exception.GetType().FullName} {exception.Message} {exception.StackTrace}";
		return details.Contains("Popup", StringComparison.OrdinalIgnoreCase)
			|| details.Contains("Flyout", StringComparison.OrdinalIgnoreCase);
	}

	internal string? LaunchArgs { get; private set; }

#if WINDOWS
	private const string MainInstanceKey = "main";

	// A click on a notification starts the app with the notification's launch text.
	private static string? GetCountdownId(AppActivationArguments activation) => DeepLinkArguments.GetCountdownId(activation.Data switch
	{
		Windows.ApplicationModel.Activation.IToastNotificationActivatedEventArgs toast => toast.Argument,
		Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs launch => launch.Arguments,
		_ => null,
	});

	/// <returns>True when the app already runs and took over this notification, so this instance closes.</returns>
	private static async Task<bool> RedirectToRunningAppAsync(AppActivationArguments activation)
	{
		var main = AppInstance.FindOrRegisterForKey(MainInstanceKey);
		if (main.IsCurrent || GetCountdownId(activation) is null)
		{
			return false;
		}

		await main.RedirectActivationToAsync(activation);
		return true;
	}

	// Raised off the UI thread when a later launch handed its notification to this instance.
	private void OnRedirected(object? sender, AppActivationArguments activation) =>
		MainWindow?.DispatcherQueue.TryEnqueue(() =>
		{
			ShowNotifiedEvent(GetCountdownId(activation));
			MainWindow.Activate();
		});
#endif

	// The home page opens the event when it loads, or right away when it is already open.
	private void ShowNotifiedEvent(string? countdownId)
	{
		if (countdownId is null)
		{
			return;
		}

		Host?.Services.GetService<IDeepLinkService>()?.SetPendingNavigation(countdownId);
		Host?.Services.GetService<IMessenger>()?.Send(new Core.Messages.DeepLinkReceivedMessage());
	}

	public Window? MainWindow { get; private set; }

	protected IHost? Host { get; private set; }

	protected override async void OnLaunched(LaunchActivatedEventArgs args)
	{
#if WINDOWS
		AppActivationArguments? activation = null;
		try
		{
			activation = AppInstance.GetCurrent().GetActivatedEventArgs();
			if (await RedirectToRunningAppAsync(activation))
			{
				Exit();
				return;
			}
		}
		catch (Exception ex)
		{
			// A broken hand-over must not stop a normal start.
			this.Log().LogError(ex, "Failed to hand the activation to the running app.");
		}

		AppInstance.GetCurrent().Activated += OnRedirected;
#endif

		var builder = this.CreateBuilder(args)
			.Configure(host => host
#if DEBUG
				// Switch to Development environment when running in DEBUG
				.UseEnvironment(Environments.Development)
#endif
				.UseConfiguration(configure: configBuilder =>
					configBuilder
						.EmbeddedSource<CountdownsApp>()
						.Section<AppConfig>()
				)
				.UseSerialization(services =>
				{
					services.AddSingleton(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
					services
						.AddJsonTypeInfo(EventCountdownSerializerContext.Default.EventCountdown);
				})
				// Enable localization (see appsettings.json for supported languages)
				.UseLocalization()
				.ConfigureServices((context, services) => ConfigureServices(services))
			);
		MainWindow = builder.Window;

#if DEBUG
		MainWindow.UseStudio();
#endif

		MainWindow.SetWindowIcon();

		Host = builder.Build();
		Ioc.Default.ConfigureServices(Host.Services);
		IoC.SetProvider(Host.Services);

#if __IOS__
		if (!string.IsNullOrEmpty(Awaitick.iOS.NotificationDelegate.PendingCountdownId))
		{
			var deepLinkService = Host.Services.GetService<IDeepLinkService>();
			deepLinkService?.SetPendingNavigation(Awaitick.iOS.NotificationDelegate.PendingCountdownId);
			Awaitick.iOS.NotificationDelegate.PendingCountdownId = null;
		}
#elif __ANDROID__
		if (!string.IsNullOrEmpty(Awaitick.Droid.MainActivity.PendingCountdownId))
		{
			var deepLinkService = Host.Services.GetService<IDeepLinkService>();
			deepLinkService?.SetPendingNavigation(Awaitick.Droid.MainActivity.PendingCountdownId);
			Awaitick.Droid.MainActivity.PendingCountdownId = null;
		}
#endif

		var dataService = Host.Services.GetRequiredService<IDataService>();
		await dataService.InitializeAsync();

		// Repeating events whose celebration ended while the app was closed move on to their next occurrence.
		try
		{
			await Host.Services.GetRequiredService<ICountdownRolloverService>().RollOverAllAsync();
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to roll over repeating countdowns at start-up.");
		}

		// Reschedule all notifications on startup to ensure they persist after device restart or app updates
		var appPreferencesStartup = Host.Services.GetRequiredService<IAppPreferences>();
#if __ANDROID__
		// Keeps the copy the boot receiver reads in step, also for users who set the switch before this version.
		AndroidBootSettings.SetNotificationsEnabled(appPreferencesStartup.NotificationsEnabled);
#endif
		if (appPreferencesStartup.NotificationsEnabled)
		{
			var notificationService = Host.Services.GetRequiredService<IScheduledNotificationService>();
			var countdowns = await dataService.GetCountdownsAsync();
			// Past one-offs are left alone, so a notification the user has not read yet is not cleared.
			await notificationService.RescheduleAllNotificationsAsync(countdowns.Where(NotificationOccurrencePlanner.HasUpcoming));
		}

#if WINDOWS
		// WinUI leaves args.Arguments empty in the packaged app; the activation itself carries the notification.
		ShowNotifiedEvent(activation is null ? null : GetCountdownId(activation));
#endif

		var appPreferences = Host.Services.GetRequiredService<IAppPreferences>();
		LaunchArgs = args.Arguments;

		// Do not repeat app initialization when the Window already has content,
		// just ensure that the window is active
		if (MainWindow.Content is not WindowShell windowShell)
		{
			// Create a Frame to act as the navigation context and navigate to the first page
			windowShell = new WindowShell(Host.Services, MainWindow);

			// Place the frame in the current Window
			MainWindow.Content = windowShell;
		}

		// Ensure the current window is active
		MainWindow.Activate();
	}

	private void ConfigureServices(IServiceCollection services)
	{
		services.AddScoped<WindowShellViewModel>();
		services.AddScoped<SettingsViewModel>();
		services.AddScoped<MainViewModel>();
		services.AddTransient<OnboardingViewModel>();
		services.AddScoped<GetProViewModel>();
		services.AddTransient<CountdownEditorViewModel>();
		services.AddTransient<RecurrenceEditorViewModel>();
		services.AddTransient<NewCountdownViewModel>();
		services.AddTransient<AllEventsViewModel>();
		services.AddTransient<CreditsViewModel>();

		services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

		services.AddSingleton<IApplication>(this);
		services.AddSingleton<WindowShellProvider>();
		services.AddScoped<IXamlRootProvider>(services => services.GetRequiredService<WindowShellProvider>());
		services.AddScoped<IWindowShellProvider>(services => services.GetRequiredService<WindowShellProvider>());
		services.AddScoped<IFrameProvider, FrameProvider>();
		services.AddScoped<INavigationService, NavigationService>();
		services.AddScoped<ILoadingIndicator, LoadingIndicator>();
		services.AddScoped<IDialogCoordinator, DialogCoordinator>();
		services.AddScoped<IDialogService, DialogService>();

		services.AddScoped<ISystemSharingService, SystemSharingService>();
		services.AddSingleton<IProHintPreview, ProHintPreview>();
		services.AddScoped<ICountdownsManager, CountdownsManager>();
		services.AddSingleton<ICountdownsDataService, CountdownsDataService>();
		services.AddSingleton(TimeProvider.System);
		services.AddSingleton(_ => new RecurrenceCalculator(TimeZoneInfo.Local));
		services.AddSingleton(provider => new RecurrenceSummaryFormatter(provider.GetRequiredService<IStringLocalizer>()));
		services.AddSingleton<ICountdownRolloverService, CountdownRolloverService>();
		services.AddScoped<IImagePickerService, ImagePickerService>();
		services.AddSingleton<IDefaultBackgrounds, DefaultBackgrounds>();
		services.AddSingleton<IPhotoToneReader, PhotoToneReader>();
		services.AddSingleton<CelebrationCue>();
		services.AddSingleton<IFileService, FileService>();
		services.AddSingleton<ITileService, TileService>();
		services.AddSingleton<IMailService, MailService>();
		services.AddSingleton<IDeepLinkService, DeepLinkService>();
#if WINDOWS || __ANDROID__ || __IOS__
		services.AddSingleton<IScheduledNotificationService, Awaitick.Services.ScheduledNotification.ScheduledNotificationService>();
#else
		services.AddSingleton<IScheduledNotificationService, Awaitick.Core.Services.ScheduledNotification.ScheduledNotificationService>();
#endif
		services.AddSingleton<ShownEventNotifications>();
		services.AddScoped<INotificationPermissionService, NotificationPermissionService>();
		services.AddSingleton<IStoreLauncherService, StoreLauncherService>();
		services.AddSingleton<IPreferences, Preferences>();
		services.AddSingleton<IAppPreferences, AppPreferences>();
		services.AddScoped<IThemeManager, ThemeManager>();
#if HAS_UNO
		services.AddScoped<IStoreService, ProStoreService>();
#elif DEBUG
		services.AddScoped<IStoreService, FakeStoreService>();
#else
		services.AddScoped<IStoreService, StoreService>();
#endif
		services.AddSingleton<IDataService, SqliteDataService>();
	}

	/// <summary>
	/// Configures global Uno Platform logging
	/// </summary>
	public static void InitializeLogging()
	{
#if DEBUG
		// Logging is disabled by default for release builds, as it incurs a significant
		// initialization cost from Microsoft.Extensions.Logging setup. If startup performance
		// is a concern for your application, keep this disabled. If you're running on the web or
		// desktop targets, you can use URL or command line parameters to enable it.
		//
		// For more performance documentation: https://platform.uno/docs/articles/Uno-UI-Performance.html

		var factory = LoggerFactory.Create(builder =>
		{
#if __WASM__
            builder.AddProvider(new global::Uno.Extensions.Logging.WebAssembly.WebAssemblyConsoleLoggerProvider());
#elif __IOS__ || __MACCATALYST__
            builder.AddProvider(new global::Uno.Extensions.Logging.OSLogLoggerProvider());
#else
			builder.AddConsole();
#endif

			// Exclude logs below this level
			builder.SetMinimumLevel(LogLevel.Information);

			// Default filters for Uno Platform namespaces
			builder.AddFilter("Uno", LogLevel.Warning);
			builder.AddFilter("Windows", LogLevel.Warning);
			builder.AddFilter("Microsoft", LogLevel.Warning);

			// Generic Xaml events
			// builder.AddFilter("Microsoft.UI.Xaml", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.VisualStateGroup", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.StateTriggerBase", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.UIElement", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.FrameworkElement", LogLevel.Trace );

			// Layouter specific messages
			// builder.AddFilter("Microsoft.UI.Xaml.Controls", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.Controls.Layouter", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.Controls.Panel", LogLevel.Debug );

			// builder.AddFilter("Windows.Storage", LogLevel.Debug );

			// Binding related messages
			// builder.AddFilter("Microsoft.UI.Xaml.Data", LogLevel.Debug );
			// builder.AddFilter("Microsoft.UI.Xaml.Data", LogLevel.Debug );

			// Binder memory references tracking
			// builder.AddFilter("Uno.UI.DataBinding.BinderReferenceHolder", LogLevel.Debug );

			// DevServer and HotReload related
			// builder.AddFilter("Uno.UI.RemoteControl", LogLevel.Information);

			// Debug JS interop
			// builder.AddFilter("Uno.Foundation.WebAssemblyRuntime", LogLevel.Debug );
		});

		global::Uno.Extensions.LogExtensionPoint.AmbientLoggerFactory = factory;

#if HAS_UNO
        global::Uno.UI.Adapter.Microsoft.Extensions.Logging.LoggingAdapter.Initialize();
#endif
#endif
	}
}
