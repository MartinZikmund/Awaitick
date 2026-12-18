using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.EventCountdownManager;
using Awaitick.Services.Store;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class OnboardingViewModelTests
{
	private readonly RecordingNavigationService _navigation = new();
	private readonly FakeAppPreferences _preferences = new() { FirstStart = true };
	private readonly AddedCountdowns _data;
	private readonly AnsweringPermissionService _permission = new();

	public OnboardingViewModelTests() => _data = new(_preferences);

	private OnboardingViewModel Opened(int existing = 0, bool hasPro = false)
	{
		var time = new DateTime(2026, 12, 17, 12, 0, 0);
		var events = Enumerable.Range(0, existing)
			.Select(i => new EventCountdown { Id = $"e{i}", Name = $"E{i}", CelebrationMessage = "Yay", TargetDateTime = DateTimeOffset.Now.AddDays(i + 1) })
			.ToArray();
		OnboardingViewModel viewModel = new(
			_navigation,
			_preferences,
			_data,
			new InMemoryDataService(events),
			new ProOrNot(hasPro),
			_permission,
			new ReswStringLocalizer("en-US"),
			new FixedTimeProvider(new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time)), TimeZoneInfo.Local));
		viewModel.LoadAsync().GetAwaiter().GetResult();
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

	[TestMethod]
	[DataRow(0, 3)]
	[DataRow(2, 1)]
	[DataRow(3, 0)]
	public void ExistingEventsCountAgainstTheFreeLimit(int existing, int room)
	{
		var viewModel = Opened(existing);

		Pick(viewModel, 3);

		Assert.HasCount(room, viewModel.Picked);
		Assert.IsFalse(viewModel.CanPickMore);
	}

	[TestMethod]
	public void WithProThereIsNoLimit()
	{
		var viewModel = Opened(existing: 5, hasPro: true);

		Pick(viewModel, 5);

		Assert.HasCount(5, viewModel.Picked);
		Assert.IsTrue(viewModel.CanPickMore);
	}

	[TestMethod]
	public async Task SkippingKeepsWhatWasPicked()
	{
		var viewModel = Opened();
		Pick(viewModel, 2);

		await viewModel.SkipCommand.ExecuteAsync(null);

		Assert.HasCount(2, _data.Added);
	}

	[TestMethod]
	public async Task FirstStartIsClearedBeforeThePicksAreSaved()
	{
		var viewModel = Opened();
		Pick(viewModel, 1);

		await viewModel.SkipCommand.ExecuteAsync(null);

		CollectionAssert.AreEqual(new[] { false }, _data.FirstStartWhenAdded);
	}

	[TestMethod]
	public async Task AFailedSaveCanBeTriedAgainWithoutSavingTwice()
	{
		var viewModel = Opened();
		Pick(viewModel, 2);
		_data.FailOnce = true;

		await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.SkipCommand.ExecuteAsync(null));
		await viewModel.SkipCommand.ExecuteAsync(null);

		Assert.HasCount(2, _data.Added);
		Assert.AreEqual(1, _navigation.BackStackClears);
	}

	[TestMethod]
	public async Task WhileThePromptIsOpenNothingElseCanBePressedAndTheAnswerStands()
	{
		TaskCompletionSource<bool> answer = new();
		_permission.Pending = answer;
		var viewModel = Opened();

		var allowing = viewModel.AllowNotificationsCommand.ExecuteAsync(null);

		Assert.IsFalse(viewModel.NotNowCommand.CanExecute(null));
		Assert.IsFalse(viewModel.AllowNotificationsCommand.CanExecute(null));
		answer.SetResult(true);
		await allowing;
		Assert.IsTrue(_preferences.NotificationsEnabled);
	}

	private sealed class ProOrNot(bool hasPro) : IStoreService
	{
		public Task<string?> GetPriceAsync() => Task.FromResult<string?>(null);

		public Task<bool> HasProAsync() => Task.FromResult(hasPro);

		public Task<bool> TryPurchaseProAsync() => Task.FromResult(hasPro);
	}

	private sealed class AddedCountdowns(FakeAppPreferences preferences) : ICountdownsDataService
	{
		public List<EventCountdown> Added { get; } = new();

		public List<bool> FirstStartWhenAdded { get; } = new();

		public bool FailOnce { get; set; }

		public Task AddCountdownAsync(EventCountdown eventCountdown)
		{
			if (FailOnce)
			{
				FailOnce = false;
				throw new InvalidOperationException("Disk on fire.");
			}

			FirstStartWhenAdded.Add(preferences.FirstStart);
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

		public TaskCompletionSource<bool>? Pending { get; set; }

		public int Asked { get; private set; }

		public Task<bool> RequestPermissionWithDialogsAsync() => RequestPermissionAsync();

		public Task<bool> RequestPermissionAsync()
		{
			Asked++;
			return Pending?.Task ?? Task.FromResult(Grants);
		}
	}
}
