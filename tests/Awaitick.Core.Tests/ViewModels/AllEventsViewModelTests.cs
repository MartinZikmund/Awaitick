using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Services.DeepLink;
using Awaitick.Core.Services.Home;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using CommunityToolkit.Mvvm.Messaging;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class AllEventsViewModelTests
{
	private static readonly DateTimeOffset Now = DateTimeOffset.Now;

	private readonly StrongReferenceMessenger _messenger = new();
	private readonly FakeAppPreferences _preferences = new();
	private readonly RecordingNavigationService _navigation = new();
	private readonly ManualTimeProvider _time = new();
	private MainViewModel _home = null!;

	private static EventCountdown Event(string id, double days, string name) => new()
	{
		Id = id,
		Name = name,
		CelebrationMessage = "Yay",
		TargetDateTime = Now.AddDays(days),
	};

	private AllEventsViewModel Opened()
	{
		InMemoryDataService data = new(Event("b", 5, "Banana"), Event("a", 2, "Apple"), Event("c", 9, "Cherry"));
		_home = new MainViewModel(
			data,
			new QuietCountdownsManager(),
			new ShownEventNotifications(new RecordingNotificationService(), _preferences, _time),
			new DeepLinkService(),
			_navigation,
			_messenger,
			_preferences,
			new StillRolloverService(),
			new FixedStoreService(),
			TimeProvider.System);
		_home.ViewNavigatedTo(null);
		AllEventsViewModel viewModel = new(_navigation, _home, _messenger);
		viewModel.ViewNavigatedTo(null);
		return viewModel;
	}

	[TestMethod]
	public void ListsTheEventsOfTheHomePageInTheirOrder()
	{
		var viewModel = Opened();

		CollectionAssert.AreEqual(new[] { "a", "b", "c" }, viewModel.Events.Select(e => e.Id).ToArray());
		Assert.AreEqual("a", viewModel.Current?.Id);
	}

	[TestMethod]
	public void SelectingAnEventShowsItOnTheHomePageAndGoesBack()
	{
		var viewModel = Opened();

		viewModel.SelectCommand.Execute(viewModel.Events[2]);

		Assert.AreEqual(1, _navigation.GoBacks);
		Assert.AreEqual("c", _home.Current?.Id);
	}

	[TestMethod]
	public void DraggingSwitchesToMyOrderLikeOnTheHomePage()
	{
		var viewModel = Opened();

		viewModel.MoveEventAsync("c", 0).GetAwaiter().GetResult();

		CollectionAssert.AreEqual(new[] { "c", "a", "b" }, _home.Events.Select(e => e.Id).ToArray());
		Assert.AreEqual(EventSortKey.MyOrder, viewModel.Sort.Key);
	}

	[TestMethod]
	public void SortingChangesTheOrderAndAnnouncesIt()
	{
		var viewModel = Opened();
		List<string?> changed = new();
		viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

		viewModel.SetSortCommand.Execute(new EventSort(EventSortKey.Name, true));

		CollectionAssert.AreEqual(new[] { "c", "b", "a" }, viewModel.Events.Select(e => e.Id).ToArray());
		CollectionAssert.Contains(changed, nameof(AllEventsViewModel.Sort));
	}

	[TestMethod]
	public void MovingEarlierAndLaterWorksOnTheSameList()
	{
		var viewModel = Opened();

		viewModel.MoveEarlierCommand.Execute(viewModel.Events[2]);

		CollectionAssert.AreEqual(new[] { "a", "c", "b" }, viewModel.Events.Select(e => e.Id).ToArray());
		Assert.IsFalse(viewModel.MoveLaterCommand.CanExecute(viewModel.Events[2]));
	}

	private static List<string?> Watch(AllEventsViewModel viewModel)
	{
		List<string?> changed = new();
		viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
		return changed;
	}

	[TestMethod]
	public void StopsListeningToTheHomePageWhenTheUserLeaves()
	{
		var viewModel = Opened();
		var changed = Watch(viewModel);

		viewModel.ViewNavigatedFrom();
		_home.SetSortCommand.Execute(new EventSort(EventSortKey.Name, false));

		CollectionAssert.DoesNotContain(changed, nameof(AllEventsViewModel.Sort));
	}

	[TestMethod]
	public void ListensAgainWhenTheUserComesBack()
	{
		var viewModel = Opened();
		viewModel.ViewNavigatedFrom();
		var changed = Watch(viewModel);

		viewModel.ViewNavigatedTo(null);
		_home.SetSortCommand.Execute(new EventSort(EventSortKey.Name, false));

		CollectionAssert.Contains(changed, nameof(AllEventsViewModel.Sort));
	}

	[TestMethod]
	public void ListensOnlyOnceHoweverOftenItIsShown()
	{
		var viewModel = Opened();
		viewModel.ViewNavigatedTo(null);
		var changed = Watch(viewModel);

		_home.SetSortCommand.Execute(new EventSort(EventSortKey.Name, false));

		Assert.AreEqual(1, changed.Count(name => name == nameof(AllEventsViewModel.Sort)));
	}
}
