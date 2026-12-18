using System.Reflection;
using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.Countdowns;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.DeepLink;
using Awaitick.Core.Services.Home;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Navigation;
using Awaitick.Services.Store;
using Awaitick.ViewModels;
using CommunityToolkit.Mvvm.Messaging;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class MainViewModelTests
{
	private static readonly DateTimeOffset Now = DateTimeOffset.Now;

	private readonly DeepLinkService _deepLinks = new();
	private readonly StrongReferenceMessenger _messenger = new();
	private readonly FakeAppPreferences _preferences = new();
	private readonly RecordingNavigationService _navigation = new();
	private readonly RecordingNotificationService _notifications = new();
	private readonly ManualTimeProvider _notificationTime = new();
	private readonly SwitchableStoreService _store = new() { HasPro = true };

	private static EventCountdown Event(string id, double days, string? name = null) => new()
	{
		Id = id,
		Name = name ?? id,
		CelebrationMessage = "Yay",
		TargetDateTime = Now.AddDays(days),
	};

	private static InMemoryDataService ThreeEvents() => new(Event("b", 5, "Banana"), Event("a", 2, "Apple"), Event("c", 9, "Cherry"));

	private MainViewModel Create(IDataService data) => new(
		data,
		new QuietCountdownsManager(),
		new ShownEventNotifications(_notifications, _preferences, _notificationTime),
		_deepLinks,
		_navigation,
		_messenger,
		_preferences,
		new StillRolloverService(),
		_store,
		TimeProvider.System);

	private MainViewModel Opened(IDataService data)
	{
		var viewModel = Create(data);
		viewModel.ViewNavigatedTo(null);
		return viewModel;
	}

	private static string[] Ids(MainViewModel viewModel) => viewModel.Events.Select(e => e.Id).ToArray();

	[TestMethod]
	public void OpensOnTheFirstEventInPreviewsMode()
	{
		var viewModel = Opened(ThreeEvents());

		CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Ids(viewModel));
		Assert.AreEqual("a", viewModel.Current?.Id);
		Assert.AreEqual(HomeMode.Previews, viewModel.Home.Mode);
		Assert.IsTrue(viewModel.Home.IsChromeVisible);
	}

	[TestMethod]
	public void ANotificationOpensItsEventInDotsMode()
	{
		_deepLinks.SetPendingNavigation("b");

		var viewModel = Opened(ThreeEvents());

		Assert.AreEqual("b", viewModel.Current?.Id);
		Assert.AreEqual(HomeMode.Dots, viewModel.Home.Mode);
		Assert.IsTrue(viewModel.Home.IsChromeVisible);
	}

	[TestMethod]
	public void ANotificationWhileTheAppIsOpenShowsItsEvent()
	{
		var viewModel = Opened(ThreeEvents());

		_deepLinks.SetPendingNavigation("c");
		_messenger.Send(new DeepLinkReceivedMessage());

		Assert.AreEqual("c", viewModel.Current?.Id);
		Assert.AreEqual(HomeMode.Dots, viewModel.Home.Mode);
		Assert.IsEmpty(_navigation.Navigations);
	}

	[TestMethod]
	public void ANotificationOnAnotherPageGoesBackToTheHomePage()
	{
		var viewModel = Opened(ThreeEvents());
		viewModel.ViewNavigatedFrom();

		_deepLinks.SetPendingNavigation("c");
		_messenger.Send(new DeepLinkReceivedMessage());

		CollectionAssert.AreEqual(new[] { nameof(MainViewModel) }, _navigation.Returns);
		Assert.IsEmpty(_navigation.Navigations);
	}

	[TestMethod]
	public void ANotificationThePageRefusesStaysPendingForTheNextTimeHomeLoads()
	{
		_navigation.ReturnResult = false;
		var viewModel = Opened(ThreeEvents());
		viewModel.ViewNavigatedFrom();

		_deepLinks.SetPendingNavigation("c");
		_messenger.Send(new DeepLinkReceivedMessage());

		Assert.IsTrue(_deepLinks.HasPendingNavigation);
		Assert.IsEmpty(_navigation.Navigations);

		viewModel.ViewNavigatedTo(null);
		Assert.AreEqual("c", viewModel.Current?.Id);
		Assert.IsFalse(_deepLinks.HasPendingNavigation);
	}

	[TestMethod]
	public void AMissingEventFromANotificationIsIgnored()
	{
		_deepLinks.SetPendingNavigation("gone");

		var viewModel = Opened(ThreeEvents());

		Assert.AreEqual("a", viewModel.Current?.Id);
		Assert.AreEqual(HomeMode.Previews, viewModel.Home.Mode);
	}

	[TestMethod]
	public async Task DraggingWhileSortedByDateSwitchesToMyOrder()
	{
		var data = ThreeEvents();
		var viewModel = Opened(data);

		await viewModel.MoveEventAsync("c", 0);

		CollectionAssert.AreEqual(new[] { "c", "a", "b" }, Ids(viewModel));
		Assert.AreEqual(EventSortKey.MyOrder, _preferences.SortKey);
		Assert.AreEqual(new EventSort(EventSortKey.MyOrder, false), viewModel.Sort);
		Assert.AreEqual(0, (await data.GetCountdownAsync("c"))!.MyOrder);
		Assert.AreEqual(1, (await data.GetCountdownAsync("a"))!.MyOrder);
		Assert.AreEqual(2, (await data.GetCountdownAsync("b"))!.MyOrder);
		Assert.AreEqual("a", viewModel.Current?.Id);
	}

	[TestMethod]
	public async Task AMoveKeepsAChangeMadeMeanwhile()
	{
		var data = ThreeEvents();
		var viewModel = Opened(data);
		var edited = (await data.GetCountdownAsync("a"))!;
		edited.Name = "Apricot";
		edited.TargetDateTime = Now.AddDays(3);
		await data.UpdateCountdownAsync(edited);

		await viewModel.MoveEventAsync("c", 0);

		var saved = (await data.GetCountdownAsync("a"))!;
		Assert.AreEqual("Apricot", saved.Name);
		Assert.AreEqual(edited.TargetDateTime, saved.TargetDateTime);
		Assert.AreEqual(1, saved.MyOrder);
	}

	[TestMethod]
	public async Task ComingBackShowsWhatChangedMeanwhile()
	{
		var data = ThreeEvents();
		var viewModel = Opened(data);
		viewModel.ViewNavigatedFrom();
		var edited = (await data.GetCountdownAsync("b"))!;
		edited.Name = "Blueberry";
		await data.UpdateCountdownAsync(edited);

		viewModel.ViewNavigatedTo(null);

		Assert.AreEqual("Blueberry", viewModel.Events.Single(e => e.Id == "b").Name);
	}

	[TestMethod]
	public async Task MyOrderIsUsedNextTime()
	{
		var data = ThreeEvents();
		await Opened(data).MoveEventAsync("c", 0);

		var reopened = Opened(data);

		CollectionAssert.AreEqual(new[] { "c", "a", "b" }, Ids(reopened));
	}

	[TestMethod]
	public void SwitchingSortKeepsTheShownEvent()
	{
		var viewModel = Opened(ThreeEvents());
		viewModel.SelectCommand.Execute(viewModel.Events[1]);

		viewModel.SetSortCommand.Execute(new EventSort(EventSortKey.Name, true));

		CollectionAssert.AreEqual(new[] { "c", "b", "a" }, Ids(viewModel));
		Assert.AreEqual("b", viewModel.Current?.Id);
		Assert.AreEqual(EventSortKey.Name, _preferences.SortKey);
		Assert.IsTrue(_preferences.SortDescending);
	}

	[TestMethod]
	public async Task ARolledOverEventMovesButStaysShown()
	{
		var data = ThreeEvents();
		var viewModel = Opened(data);
		var moved = (await data.GetCountdownAsync("a"))!;
		moved.TargetDateTime = Now.AddDays(20);
		await data.UpdateCountdownAsync(moved);

		_messenger.Send(new CountdownUpdatedMessage("a"));

		CollectionAssert.AreEqual(new[] { "b", "c", "a" }, Ids(viewModel));
		Assert.AreEqual("a", viewModel.Current?.Id);
		Assert.AreEqual(moved.TargetDateTime, viewModel.Current?.TargetDateTime);
	}

	[TestMethod]
	public void FirstLaunchStaysHere()
	{
		var viewModel = Opened(new InMemoryDataService());

		Assert.IsEmpty(_navigation.Navigations);
		Assert.IsTrue(viewModel.IsLoaded);
		Assert.IsNull(viewModel.Current);
	}

	[TestMethod]
	public void IsLoadedOnlyAfterEventsAreRead()
	{
		GatedDataService data = new(ThreeEvents());
		var viewModel = Create(data);

		viewModel.ViewNavigatedTo(null);
		Assert.IsFalse(viewModel.IsLoaded);

		data.Open();
		Assert.IsTrue(viewModel.IsLoaded);
		Assert.AreEqual("a", viewModel.Current?.Id);
	}

	[TestMethod]
	public void NextAndPreviousGoAround()
	{
		var viewModel = Opened(ThreeEvents());

		viewModel.PreviousCommand.Execute(null);
		Assert.AreEqual("c", viewModel.Current?.Id);

		viewModel.NextCommand.Execute(null);
		viewModel.NextCommand.Execute(null);
		Assert.AreEqual("b", viewModel.Current?.Id);
	}

	[TestMethod]
	public async Task MoveEarlierAndLaterRearrangeInMyOrder()
	{
		var viewModel = Opened(ThreeEvents());

		await viewModel.MoveEarlierCommand.ExecuteAsync(viewModel.Events[2]);
		CollectionAssert.AreEqual(new[] { "a", "c", "b" }, Ids(viewModel));

		await viewModel.MoveLaterCommand.ExecuteAsync(viewModel.Events[0]);
		CollectionAssert.AreEqual(new[] { "c", "a", "b" }, Ids(viewModel));
		Assert.AreEqual(EventSortKey.MyOrder, _preferences.SortKey);
		Assert.IsFalse(viewModel.MoveEarlierCommand.CanExecute(viewModel.Events[0]));
		Assert.IsFalse(viewModel.MoveLaterCommand.CanExecute(viewModel.Events[2]));
	}

	[TestMethod]
	public void DeletingTheShownEventShowsTheNextOne()
	{
		var viewModel = Opened(ThreeEvents());

		_messenger.Send(new CountdownDeletedMessage("a"));

		Assert.AreEqual("b", viewModel.Current?.Id);
		Assert.AreEqual(2, viewModel.Home.EventCount);
	}

	[TestMethod]
	public void DeletingTheLastEventShowsNothing()
	{
		var viewModel = Opened(new InMemoryDataService(Event("a", 2)));

		_messenger.Send(new CountdownDeletedMessage("a"));

		Assert.IsNull(viewModel.Current);
		Assert.IsFalse(viewModel.HasEvents);
	}

	[TestMethod]
	public void ShowCountdownMessageShowsThatEvent()
	{
		var viewModel = Opened(ThreeEvents());

		_messenger.Send(new ShowCountdownMessage("c"));

		Assert.AreEqual("c", viewModel.Current?.Id);
	}

	[TestMethod]
	public void ComingBackKeepsTheEventAndTheMode()
	{
		var viewModel = Opened(ThreeEvents());
		viewModel.SelectCommand.Execute(viewModel.Events[1]);
		viewModel.Home.TapStage();

		viewModel.ViewNavigatedFrom();
		viewModel.ViewNavigatedTo(null);

		Assert.AreEqual("b", viewModel.Current?.Id);
		Assert.AreEqual(HomeMode.Dots, viewModel.Home.Mode);
	}

	[TestMethod]
	public async Task ANewEventIsShownWhenComingBack()
	{
		var data = ThreeEvents();
		var viewModel = Opened(data);
		viewModel.ViewNavigatedFrom();
		await data.AddCountdownAsync(Event("d", 7));

		viewModel.ViewNavigatedTo(null);

		Assert.AreEqual("d", viewModel.Current?.Id);
	}

	[TestMethod]
	public void BackLeavesFullScreenThenShowsPreviews()
	{
		var viewModel = Opened(ThreeEvents());
		viewModel.Home.TapStage();
		viewModel.IsFullScreen = true;

		Assert.IsTrue(viewModel.TryHandleBack());
		Assert.IsFalse(viewModel.IsFullScreen);
		Assert.AreEqual(HomeMode.Dots, viewModel.Home.Mode);

		Assert.IsTrue(viewModel.TryHandleBack());
		Assert.AreEqual(HomeMode.Previews, viewModel.Home.Mode);

		Assert.IsFalse(viewModel.TryHandleBack());
	}

	[TestMethod]
	public void OnlyTheShownEventIsSilencedWhileThePageIsShown()
	{
		var viewModel = Opened(ThreeEvents());
		_notificationTime.Advance(TimeSpan.FromSeconds(1));

		viewModel.NextCommand.Execute(null);
		_notificationTime.Advance(TimeSpan.FromSeconds(1));
		viewModel.ViewNavigatedFrom();

		CollectionAssert.AreEqual(new[] { "unsuppress", "suppress a", "unsuppress", "suppress b", "unsuppress" }, _notifications.Calls);
	}

	[TestMethod]
	public void IsEmptyOnlyOnceLoadedWithoutEvents()
	{
		var viewModel = Create(new InMemoryDataService());
		Assert.IsFalse(viewModel.IsEmpty);

		viewModel.ViewNavigatedTo(null);

		Assert.IsTrue(viewModel.IsEmpty);
		Assert.IsFalse(viewModel.HasEvents);
	}

	[TestMethod]
	public void ABirthdayIdeaOpensTheEditorOnWhen()
	{
		var viewModel = Opened(new InMemoryDataService());
		var idea = WelcomeIdeas.Get(DateTimeOffset.Now).First(i => i.Preset.Key == "Birthday");

		viewModel.PickIdeaCommand.Execute(idea);

		CollectionAssert.AreEqual(new[] { nameof(CountdownEditorViewModel) }, _navigation.Navigations);
		var model = (CountdownEditorViewModel.NavigationModel)_navigation.Parameters[0]!;
		Assert.AreEqual("Birthday", model.PresetKey);
		Assert.AreEqual(EditorPanel.When, model.OpenPanel);
		Assert.AreEqual(CountdownEditorViewModel.EditorMode.Add, model.Mode);
	}

	[TestMethod]
	public void AHolidayIdeaOpensTheEditorFilledIn()
	{
		var viewModel = Opened(new InMemoryDataService());
		var idea = WelcomeIdeas.Get(DateTimeOffset.Now).Last();

		viewModel.PickIdeaCommand.Execute(idea);

		var model = (CountdownEditorViewModel.NavigationModel)_navigation.Parameters[0]!;
		Assert.AreEqual(idea.Preset.Key, model.PresetKey);
		Assert.IsNull(model.OpenPanel);
	}

	[TestMethod]
	public void IdeasLeadToGetProWhenThreeEventsExist()
	{
		_store.HasPro = false;
		var viewModel = Opened(ThreeEvents());

		viewModel.PickIdeaCommand.Execute(WelcomeIdeas.Get(DateTimeOffset.Now)[0]);

		CollectionAssert.AreEqual(new[] { nameof(GetProViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public void AllEventsOpensItsPage()
	{
		var viewModel = Opened(ThreeEvents());

		viewModel.GoToAllEventsCommand.Execute(null);

		CollectionAssert.AreEqual(new[] { nameof(AllEventsViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public void FreeUsersCannotAddAFourthEvent()
	{
		_store.HasPro = false;
		var viewModel = Opened(ThreeEvents());

		viewModel.AddCommand.Execute(null);

		CollectionAssert.AreEqual(new[] { nameof(GetProViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public void FreeUsersCanAddUpToTheLimit()
	{
		_store.HasPro = false;
		var viewModel = Opened(new InMemoryDataService(Event("a", 2), Event("b", 5)));

		viewModel.AddCommand.Execute(null);

		CollectionAssert.AreEqual(new[] { nameof(NewCountdownViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public async Task TheLimitHoldsWhileTheStoreIsStillAnswering()
	{
		_store.HasPro = false;
		_store.Gate = new TaskCompletionSource();
		var viewModel = Opened(ThreeEvents());
		Assert.IsTrue(viewModel.IsLoaded);

		viewModel.AddCommand.Execute(null);
		_store.Gate.SetResult();
		for (var wait = 0; wait < 100 && _navigation.Navigations.Count == 0; wait++)
		{
			await Task.Delay(10);
		}

		CollectionAssert.AreEqual(new[] { nameof(GetProViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public void AStoreThatThrowsDoesNotStopTheHomePageFromLoading()
	{
		_store.Throws = true;
		_deepLinks.SetPendingNavigation("c");

		var viewModel = Opened(ThreeEvents());

		Assert.IsTrue(viewModel.IsLoaded);
		Assert.AreEqual("c", viewModel.Current?.Id);
		Assert.IsFalse(viewModel.HasProLicense);
	}

	[TestMethod]
	public void AStoreThatThrowsMeansNoPro()
	{
		_store.Throws = true;
		var viewModel = Opened(ThreeEvents());

		viewModel.AddCommand.Execute(null);

		CollectionAssert.AreEqual(new[] { nameof(GetProViewModel) }, _navigation.Navigations);
	}

	[TestMethod]
	public void ASlowStoreDoesNotHoldTheHomePageBack()
	{
		_store.Gate = new TaskCompletionSource();

		var viewModel = Opened(ThreeEvents());

		Assert.IsTrue(viewModel.IsLoaded);
		Assert.AreEqual("a", viewModel.Current?.Id);
	}

	/// <summary>
	/// Hands out the events only once the test opens the gate.
	/// </summary>
	private sealed class GatedDataService(IDataService inner) : IDataService
	{
		private readonly TaskCompletionSource _gate = new();

		public void Open() => _gate.SetResult();

		public Task InitializeAsync() => inner.InitializeAsync();

		public async Task<List<EventCountdown>> GetCountdownsAsync()
		{
			await _gate.Task;
			return await inner.GetCountdownsAsync();
		}

		public Task UpdateCountdownAsync(EventCountdown eventCountdown) => inner.UpdateCountdownAsync(eventCountdown);

		public Task UpdateCountdownsAsync(params EventCountdown[] eventCountdowns) => inner.UpdateCountdownsAsync(eventCountdowns);

		public Task UpdateMyOrderAsync(IReadOnlyList<string> idsInOrder) => inner.UpdateMyOrderAsync(idsInOrder);

		public Task DeleteCountdownAsync(string id) => inner.DeleteCountdownAsync(id);

		public Task AddCountdownAsync(EventCountdown eventCountdown) => inner.AddCountdownAsync(eventCountdown);

		public Task<EventCountdown?> GetCountdownAsync(string id) => inner.GetCountdownAsync(id);

		public Task AddCountdownsAsync(params EventCountdown[] sampleEvents) => inner.AddCountdownsAsync(sampleEvents);

		public Task DeleteAllCountdownsAsync() => inner.DeleteAllCountdownsAsync();
	}
}
