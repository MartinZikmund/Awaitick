using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Store;
using Awaitick.ViewModels;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class GetProViewModelTests
{
	private readonly RecordingNavigationService _navigation = new();
	private readonly FakeStore _store = new();
	private InMemoryDataService _data;
	private readonly EventCountdown _birthday = new()
	{
		Id = "b1",
		Name = "Birthday",
		CelebrationMessage = "Yay",
		TargetDateTime = DateTimeOffset.Now.AddDays(20),
		LayoutKey = nameof(CountdownLayout.Classic),
	};

	public GetProViewModelTests() => _data = new(_birthday);

	private GetProViewModel Create(IDataService? data = null, int day = 17)
	{
		var time = new DateTime(2026, 12, day, 12, 0, 0);
		return new(
			_navigation,
			_store,
			data ?? _data,
			new ReswStringLocalizer("en-US"),
			new FixedTimeProvider(new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time)), TimeZoneInfo.Local))
		{
			ThankYouTime = TimeSpan.Zero,
		};
	}

	private static GetProViewModel.NavigationModel Showing(string? id) => new(id);

	[TestMethod]
	public async Task ThePreviewIsTheEventThatWasShowing()
	{
		var viewModel = Create();

		await viewModel.LoadAsync(Showing("b1"));

		Assert.AreEqual("b1", viewModel.Preview!.Id);
		Assert.AreEqual("Birthday", viewModel.Preview.Name);
		Assert.AreEqual(CountdownLayout.Cards, viewModel.Preview.Layout);
	}

	[TestMethod]
	public async Task WithNoEventsThePreviewIsChristmas()
	{
		var viewModel = Create(new InMemoryDataService());

		await viewModel.LoadAsync(Showing(null));

		Assert.AreEqual("Christmas", viewModel.Preview!.Name);
		Assert.AreEqual(CountdownLayout.Cards, viewModel.Preview.Layout);
	}

	[TestMethod]
	public async Task TheEditInProgressIsThePreviewNotTheSavedEvent()
	{
		var viewModel = Create();
		var draft = _birthday.Copy();
		draft.Name = "Birthday, edited";

		await viewModel.LoadAsync(new GetProViewModel.NavigationModel("b1", draft));

		Assert.AreEqual("Birthday, edited", viewModel.Preview!.Name);
	}

	[TestMethod]
	public async Task AnEditOfANewEventIsThePreviewToo()
	{
		var viewModel = Create();
		var draft = _birthday.Copy();
		draft.Id = "new";
		draft.Name = "Not saved yet";

		await viewModel.LoadAsync(new GetProViewModel.NavigationModel("new", draft));

		Assert.AreEqual("Not saved yet", viewModel.Preview!.Name);
	}

	[TestMethod]
	public async Task OnChristmasDayThePreviewCountsToNextChristmas()
	{
		var viewModel = Create(new InMemoryDataService(), day: 25);

		await viewModel.LoadAsync(Showing(null));

		Assert.AreEqual("Christmas", viewModel.Preview!.Name);
		Assert.AreEqual(2027, viewModel.Preview.Model.TargetDateTime.Year);
	}

	[TestMethod]
	public async Task AnEventThatIsGoneMeansChristmasToo()
	{
		var viewModel = Create();

		await viewModel.LoadAsync(Showing("gone"));

		Assert.AreEqual("Christmas", viewModel.Preview!.Name);
	}

	[TestMethod]
	public async Task LayoutsTakeTurnsUntilOneIsChosen()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		var seen = new List<CountdownLayout> { viewModel.PreviewLayout };

		for (var i = 0; i < 3; i++)
		{
			viewModel.AdvancePreview();
			seen.Add(viewModel.PreviewLayout);
		}

		CollectionAssert.AreEqual(new[] { CountdownLayout.Cards, CountdownLayout.Rings, CountdownLayout.Sleeps, CountdownLayout.Cards }, seen);
		Assert.AreEqual(CountdownLayout.Cards, viewModel.Preview!.Layout);

		viewModel.SelectPreviewCommand.Execute(CountdownLayout.Rings);
		viewModel.AdvancePreview();

		Assert.AreEqual(CountdownLayout.Rings, viewModel.PreviewLayout);
		Assert.AreEqual(CountdownLayout.Rings, viewModel.Preview.Layout);
	}

	[TestMethod]
	public async Task TheButtonNamesThePriceOnceKnown()
	{
		var viewModel = Create();
		var price = new TaskCompletionSource<string?>();
		_store.Price = price.Task;

		var loading = viewModel.LoadAsync(Showing("b1"));
		Assert.AreEqual("Get Pro", viewModel.BuyText);

		price.SetResult("$0.99");
		await loading;

		Assert.AreEqual("Get Pro for $0.99", viewModel.BuyText);
	}

	[TestMethod]
	public async Task BuyingSaysThankYouThenGoesBack()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		_store.Buys = true;
		TaskCompletionSource thankYou = new();
		TaskCompletionSource waiting = new();
		viewModel.Wait = _ =>
		{
			waiting.SetResult();
			return thankYou.Task;
		};

		var buying = viewModel.GetProCommand.ExecuteAsync(null);
		await waiting.Task;

		Assert.IsTrue(viewModel.JustBought);
		Assert.IsTrue(viewModel.HasPro);
		Assert.AreEqual("Thank you! Awaitick Pro is yours.", viewModel.ThankYouText);
		Assert.AreEqual(0, _navigation.GoBacks);

		thankYou.SetResult();
		await buying;

		Assert.AreEqual(1, _navigation.GoBacks);
	}

	[TestMethod]
	public async Task TheButtonIsOffWhileThePurchaseRuns()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		TaskCompletionSource<bool> purchase = new();
		_store.Purchase = purchase.Task;

		var buying = viewModel.GetProCommand.ExecuteAsync(null);

		Assert.IsFalse(viewModel.GetProCommand.CanExecute(null));

		purchase.SetResult(false);
		await buying;

		Assert.IsTrue(viewModel.GetProCommand.CanExecute(null));
	}

	[TestMethod]
	public async Task ACancelledPurchaseStaysOnThePage()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		_store.Buys = false;

		await viewModel.GetProCommand.ExecuteAsync(null);

		Assert.AreEqual(0, _navigation.GoBacks);
		Assert.IsFalse(viewModel.HasPro);
		Assert.IsFalse(viewModel.JustBought);
		Assert.IsTrue(viewModel.GetProCommand.CanExecute(null));
	}

	[TestMethod]
	public async Task AFailedPurchaseStaysOnThePageToo()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		_store.Purchase = Task.FromException<bool>(new InvalidOperationException("Store on fire."));

		await viewModel.GetProCommand.ExecuteAsync(null);

		Assert.AreEqual(0, _navigation.GoBacks);
		Assert.IsFalse(viewModel.HasPro);
		Assert.IsTrue(viewModel.GetProCommand.CanExecute(null));
	}

	[TestMethod]
	public async Task WithProThereIsNoButton()
	{
		_store.HasProNow = true;
		var viewModel = Create();

		await viewModel.LoadAsync(Showing("b1"));

		Assert.IsTrue(viewModel.HasPro);
		Assert.IsFalse(viewModel.JustBought);
		Assert.IsFalse(viewModel.ShowsBuyButton);
		Assert.AreEqual("You have Awaitick Pro. Thank you!", viewModel.ThankYouText);

		viewModel.AdvancePreview();

		Assert.AreEqual(CountdownLayout.Rings, viewModel.PreviewLayout);
	}

	[TestMethod]
	public async Task ThePreviewNeverChangesTheSavedEvent()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));

		viewModel.AdvancePreview();
		viewModel.SelectPreviewCommand.Execute(CountdownLayout.Sleeps);

		var saved = await _data.GetCountdownAsync("b1");
		Assert.AreEqual(CountdownLayout.Classic, saved!.Layout);
		Assert.AreEqual(CountdownLayout.Sleeps, viewModel.Preview!.Layout);
	}

	[TestMethod]
	public async Task ThePageCannotBeLeftForAnotherWhileThePurchaseRuns()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		TaskCompletionSource<bool> purchase = new();
		_store.Purchase = purchase.Task;

		var buying = viewModel.GetProCommand.ExecuteAsync(null);

		Assert.IsFalse(await viewModel.CanLeaveAsync());

		purchase.SetResult(false);
		await buying;
		Assert.IsTrue(await viewModel.CanLeaveAsync());
	}

	[TestMethod]
	public async Task GoingBackWhileThePurchaseRunsDoesNothing()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		TaskCompletionSource<bool> purchase = new();
		_store.Purchase = purchase.Task;

		var buying = viewModel.GetProCommand.ExecuteAsync(null);
		viewModel.GoBackCommand.Execute(null);

		Assert.AreEqual(0, _navigation.GoBacks);

		purchase.SetResult(false);
		await buying;
		viewModel.GoBackCommand.Execute(null);

		Assert.AreEqual(1, _navigation.GoBacks);
	}

	[TestMethod]
	public async Task GoingBackDuringTheThankYouGoesBackOnlyOnce()
	{
		var viewModel = Create();
		await viewModel.LoadAsync(Showing("b1"));
		_store.Buys = true;
		TaskCompletionSource thankYou = new();
		TaskCompletionSource waiting = new();
		viewModel.Wait = _ =>
		{
			waiting.SetResult();
			return thankYou.Task;
		};

		var buying = viewModel.GetProCommand.ExecuteAsync(null);
		await waiting.Task;
		viewModel.GoBackCommand.Execute(null);
		thankYou.SetResult();
		await buying;

		Assert.AreEqual(1, _navigation.GoBacks);
	}

	[TestMethod]
	public async Task AFinishedEventIsNotThePreview()
	{
		_data = new(new EventCountdown { Id = "old", Name = "Old", CelebrationMessage = "Yay", TargetDateTime = TestTime.P(2026, 12, 14, 12, 0) });
		var viewModel = Create();

		await viewModel.LoadAsync(Showing("old"));

		Assert.AreEqual("Christmas", viewModel.Preview!.Name);
	}

	[TestMethod]
	public async Task ARepeatingEventIsNeverFinished()
	{
		var start = TestTime.P(2026, 12, 14, 12, 0);
		_data = new(new EventCountdown
		{
			Id = "weekly",
			Name = "Game night",
			CelebrationMessage = "Yay",
			TargetDateTime = start,
			SeriesStart = start,
			Recurrence = new() { Frequency = Awaitick.Core.Models.Recurrence.RecurrenceFrequency.Weekly },
		});
		var viewModel = Create();

		await viewModel.LoadAsync(Showing("weekly"));

		Assert.AreEqual("Game night", viewModel.Preview!.Name);
	}

	[TestMethod]
	public async Task AStoreErrorStillLeavesThePreview()
	{
		var viewModel = Create();
		_store.ProCheck = Task.FromException<bool>(new InvalidOperationException("Store on fire."));

		await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => viewModel.LoadAsync(Showing("b1")));

		Assert.AreEqual("Birthday", viewModel.Preview!.Name);
	}

	private sealed class FakeStore : IStoreService
	{
		public Task<string?> Price { get; set; } = Task.FromResult<string?>(null);

		public bool HasProNow { get; set; }

		public bool Buys { get; set; }

		public Task<bool>? Purchase { get; set; }

		public Task<bool>? ProCheck { get; set; }

		public Task<string?> GetPriceAsync() => Price;

		public Task<bool> HasProAsync() => ProCheck ?? Task.FromResult(HasProNow);

		public Task<bool> TryPurchaseProAsync() => Purchase ?? Task.FromResult(Buys);
	}
}
