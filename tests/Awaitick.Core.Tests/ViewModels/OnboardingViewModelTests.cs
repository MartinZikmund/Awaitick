using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.EventCountdownManager;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class OnboardingViewModelTests
{
	private readonly RecordingNavigationService _navigation = new();
	private readonly FakeAppPreferences _preferences = new() { FirstStart = true };
	private readonly AddedCountdowns _data = new();
	private readonly AnsweringPermissionService _permission = new();

	private OnboardingViewModel Opened()
	{
		var time = new DateTime(2026, 12, 17, 12, 0, 0);
		OnboardingViewModel viewModel = new(
			_navigation,
			_preferences,
			_data,
			_permission,
			new ReswStringLocalizer("en-US"),
			new FixedTimeProvider(new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time)), TimeZoneInfo.Local));
		viewModel.ViewNavigatedTo(null);
		return viewModel;
	}

	private static void Pick(OnboardingViewModel viewModel, int count)
	{
		foreach (var choice in viewModel.Choices.Take(count))
		{
			viewModel.TogglePickCommand.Execute(choice);
		}
	}

	[TestMethod]
	public void ChoicesAreThePresetsSoonestFirst()
	{
		var viewModel = Opened();

		Assert.HasCount(EventPresets.Presets.Length, viewModel.Choices);
		Assert.AreEqual("Christmas", viewModel.Choices[0].Preset.Key);
		Assert.AreEqual(8, viewModel.Choices[0].DaysLeft);
	}

	[TestMethod]
	public void AFourthPickIsRefused()
	{
		var viewModel = Opened();
		Pick(viewModel, 3);

		viewModel.TogglePickCommand.Execute(viewModel.Choices[3]);

		Assert.HasCount(3, viewModel.Picked);
		Assert.IsFalse(viewModel.Picked.Contains(viewModel.Choices[3]));
		Assert.IsFalse(viewModel.CanPickMore);
	}

	[TestMethod]
	public void PickingAgainTakesThePickBack()
	{
		var viewModel = Opened();
		Pick(viewModel, 3);

		viewModel.TogglePickCommand.Execute(viewModel.Choices[1]);

		Assert.HasCount(2, viewModel.Picked);
		Assert.IsTrue(viewModel.CanPickMore);
	}

	[TestMethod]
	public void ContinueNamesTheNumberPicked()
	{
		var viewModel = Opened();
		Assert.AreEqual("Continue", viewModel.ContinueText);

		Pick(viewModel, 2);

		Assert.AreEqual("Continue with 2", viewModel.ContinueText);
	}

	[TestMethod]
	public void TheHintChangesAtThree()
	{
		var viewModel = Opened();
		Pick(viewModel, 2);
		Assert.AreEqual("Your own events come right after", viewModel.PickHint);

		viewModel.TogglePickCommand.Execute(viewModel.Choices[2]);

		Assert.AreEqual("That's three, the free limit", viewModel.PickHint);
	}

	[TestMethod]
	public void NextMovesOnAndStopsAtTheLastStep()
	{
		var viewModel = Opened();

		viewModel.NextCommand.Execute(null);
		viewModel.NextCommand.Execute(null);
		viewModel.NextCommand.Execute(null);

		Assert.AreEqual(2, viewModel.Step);
	}

	[TestMethod]
	public void BackGoesOneStepAndIsLeftToThePlatformOnTheFirst()
	{
		var viewModel = Opened();
		viewModel.NextCommand.Execute(null);

		Assert.IsTrue(viewModel.TryGoBackOneStep());
		Assert.AreEqual(0, viewModel.Step);
		Assert.IsFalse(viewModel.TryGoBackOneStep());
	}

	[TestMethod]
	public void ThePhotoFollowsTheStepAndTheLastPick()
	{
		var viewModel = Opened();
		Assert.EndsWith("NewYearsEve.jpg", viewModel.Photo.AbsoluteUri);

		viewModel.NextCommand.Execute(null);
		Assert.EndsWith("Beach.jpg", viewModel.Photo.AbsoluteUri);

		Pick(viewModel, 2);
		Assert.AreEqual(viewModel.Picked[1].Preset.BackgroundImageUri, viewModel.Photo);

		viewModel.NextCommand.Execute(null);
		Assert.EndsWith("Concert.jpg", viewModel.Photo.AbsoluteUri);
	}

	[TestMethod]
	public async Task YesAsksForPermissionAndSwitchesNotificationsOn()
	{
		_preferences.NotificationsEnabled = false;
		var viewModel = Opened();

		await viewModel.AllowNotificationsCommand.ExecuteAsync(null);

		Assert.AreEqual(1, _permission.Asked);
		Assert.IsTrue(_preferences.NotificationsEnabled);
	}

	[TestMethod]
	public async Task YesLeavesNotificationsOffWhenThePermissionIsRefused()
	{
		_permission.Grants = false;
		var viewModel = Opened();

		await viewModel.AllowNotificationsCommand.ExecuteAsync(null);

		Assert.IsFalse(_preferences.NotificationsEnabled);
		Assert.IsFalse(_preferences.FirstStart);
	}

	[TestMethod]
	public async Task NotNowSwitchesThemOff()
	{
		var viewModel = Opened();

		await viewModel.NotNowCommand.ExecuteAsync(null);

		Assert.AreEqual(0, _permission.Asked);
		Assert.IsFalse(_preferences.NotificationsEnabled);
	}

	[TestMethod]
	[DataRow(true)]
	[DataRow(false)]
	public async Task SkipLeavesNotificationsAlone(bool before)
	{
		_preferences.NotificationsEnabled = before;
		var viewModel = Opened();

		await viewModel.SkipCommand.ExecuteAsync(null);

		Assert.AreEqual(0, _permission.Asked);
		Assert.AreEqual(before, _preferences.NotificationsEnabled);
	}

	[TestMethod]
	public async Task PickedEventsAreSavedOnceAsOneOffs()
	{
		var viewModel = Opened();
		Pick(viewModel, 2);

		await viewModel.AllowNotificationsCommand.ExecuteAsync(null);
		await viewModel.SkipCommand.ExecuteAsync(null);

		Assert.HasCount(2, _data.Added);
		CollectionAssert.AreEqual(
			viewModel.Picked.Select(p => p.Preset.BackgroundImageUri).ToArray(),
			_data.Added.Select(a => a.BackgroundImageUri).ToArray());
		Assert.IsTrue(_data.Added.All(a => a.Recurrence is null));
		Assert.IsTrue(_data.Added.All(a => a.Layout == CountdownLayout.BigNumber));
	}

	[TestMethod]
	public async Task FinishingClearsTheBackStackAndFirstStart()
	{
		var viewModel = Opened();

		await viewModel.SkipCommand.ExecuteAsync(null);

		Assert.IsFalse(_preferences.FirstStart);
		Assert.AreEqual(1, _navigation.BackStackClears);
		CollectionAssert.AreEqual(new[] { nameof(MainViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public async Task NoPicksEndsOnTheHomePageWithNoEvents()
	{
		var viewModel = Opened();

		await viewModel.NotNowCommand.ExecuteAsync(null);

		Assert.IsEmpty(_data.Added);
		CollectionAssert.AreEqual(new[] { nameof(MainViewModel) }, _navigation.Navigations);
	}

	private sealed class AddedCountdowns : ICountdownsDataService
	{
		public List<EventCountdown> Added { get; } = new();

		public Task AddCountdownAsync(EventCountdown eventCountdown)
		{
			Added.Add(eventCountdown);
			return Task.CompletedTask;
		}

		public Task AddCountdownsAsync(params EventCountdown[] eventCountdowns) => throw new NotSupportedException();

		public Task UpdateCountdownAsync(EventCountdown eventCountdown) => throw new NotSupportedException();

		public Task DeleteCountdownAsync(EventCountdown eventCountdown) => throw new NotSupportedException();
	}

	private sealed class AnsweringPermissionService : INotificationPermissionService
	{
		public bool Grants { get; set; } = true;

		public int Asked { get; private set; }

		public Task<bool> RequestPermissionWithDialogsAsync() => RequestPermissionAsync();

		public Task<bool> RequestPermissionAsync()
		{
			Asked++;
			return Task.FromResult(Grants);
		}
	}
}
