using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Services.DeepLink;
using Awaitick.Core.Services.Mail;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.Settings;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using Awaitick.ViewModels;
using Awaitick.Services.Theming;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class SettingsViewModelTests
{
	private readonly RecordingNavigationService _navigation = new();
	private readonly FakePreferences _stored = new();
	private readonly SwitchableStoreService _store = new();
	private readonly RecordingMailService _mail = new();
	private readonly FakeThemeManager _themeManager = new();
	private readonly ReswStringLocalizer _strings = new("en-US");
	private AppPreferences _preferences = null!;

	private SettingsViewModel Opened(bool hasPro = false, params EventCountdown[] events)
	{
		_store.HasPro = hasPro;
		_preferences = new AppPreferences(_stored);
		StrongReferenceMessenger messenger = new();
		InMemoryDataService data = new(events);
		MainViewModel home = new(
			data,
			new QuietCountdownsManager(),
			new ShownEventNotifications(new RecordingNotificationService(), _preferences, new ManualTimeProvider()),
			new DeepLinkService(),
			_navigation,
			messenger,
			_preferences,
			new StillRolloverService(),
			_store,
			TimeProvider.System);
		home.ViewNavigatedTo(null);

		SettingsViewModel viewModel = new(
			_navigation,
			_preferences,
			_themeManager,
			new NoXamlRoot(),
			_store,
			new UnusedDialogService(),
			new RecordingNotificationService(),
			new GrantingPermissionService(),
			data,
			_strings,
			_mail,
			home);
		viewModel.ViewNavigatedTo(null);
		return viewModel;
	}

	[TestMethod]
	public void MovingBackgroundsIsSavedAndAnnounced()
	{
		var viewModel = Opened();
		var announced = 0;
		_preferences.MovingBackgroundsChanged += (_, _) => announced++;
		var changed = new List<string?>();
		viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

		viewModel.MovingBackgrounds = false;

		Assert.IsFalse(_preferences.MovingBackgrounds);
		Assert.IsFalse(_stored.Get("MovingBackgrounds", true));
		Assert.AreEqual(1, announced);
		CollectionAssert.Contains(changed, nameof(SettingsViewModel.MovingBackgrounds));
	}

	[TestMethod]
	public void MovingBackgroundsStartsOnLikeThePreference() =>
		Assert.IsTrue(Opened().MovingBackgrounds);

	[TestMethod]
	public void WithProTheBannerSaysThankYou()
	{
		var viewModel = Opened(hasPro: true);

		Assert.IsFalse(viewModel.ShowsProBanner);
		Assert.IsTrue(viewModel.ShowsThankYou);
		Assert.AreEqual("You have Awaitick Pro. Thank you!", viewModel.ThankYouText);
	}

	[TestMethod]
	public void WithoutProTheBannerOpensGetPro()
	{
		var viewModel = Opened(hasPro: false);

		Assert.IsTrue(viewModel.ShowsProBanner);
		Assert.IsFalse(viewModel.ShowsThankYou);

		viewModel.GoToGetProCommand.Execute(null);

		CollectionAssert.AreEqual(new[] { nameof(GetProViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public void TheBannerUsesThePhotoOfTheShownEvent()
	{
		EventCountdown shown = new()
		{
			Id = "a",
			Name = "Apple",
			CelebrationMessage = "Yay",
			TargetDateTime = DateTimeOffset.Now.AddDays(2),
			BackgroundImageUri = new Uri("ms-appx:///Assets/EventBackgrounds/Beach.jpg"),
		};

		Assert.AreEqual(shown.BackgroundImageUri, Opened(false, shown).BannerPhoto);
	}

	[TestMethod]
	public void WithoutEventsTheBannerUsesChristmas() =>
		StringAssert.EndsWith(Opened().BannerPhoto.ToString(), "Christmas.jpg");

	[TestMethod]
	public void ThemeChangesApplyAtOnce()
	{
		var viewModel = Opened();

		viewModel.Theme = ElementTheme.Dark;

		Assert.AreEqual(ElementTheme.Dark, _preferences.Theme);
		Assert.AreEqual(ElementTheme.Dark, _themeManager.CurrentTheme);
	}

	[TestMethod]
	public void SendFeedbackUsesTheMailService()
	{
		Opened().SendFeedbackCommand.Execute(null);

		Assert.AreEqual(1, _mail.Composed);
	}

	[TestMethod]
	public void CreditsOpenFromSettings()
	{
		Opened().GoToCreditsCommand.Execute(null);

		CollectionAssert.AreEqual(new[] { nameof(CreditsViewModel) }, _navigation.Navigations);
	}
}

internal sealed class FakeThemeManager : IThemeManager
{
	public ElementTheme CurrentTheme { get; private set; }

	public ApplicationTheme ActualTheme => ApplicationTheme.Light;

	public void SetTheme(ElementTheme theme) => CurrentTheme = theme;

	public void SetTitleBarThemeOverride(ApplicationTheme? themeOverride)
	{
	}
}

internal sealed class RecordingMailService : IMailService
{
	public int Composed { get; private set; }

	public Task ComposeMailAsync(string subject, string addressTo)
	{
		Composed++;
		return Task.CompletedTask;
	}
}
