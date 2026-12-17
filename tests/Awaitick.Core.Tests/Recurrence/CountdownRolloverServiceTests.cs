using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Tests.Helpers;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Recurrence;

[TestClass]
public class CountdownRolloverServiceTests
{
	private sealed class Harness
	{
		public Harness(DateTimeOffset now, params EventCountdown[] countdowns)
		{
			Data = new InMemoryDataService(countdowns);
			Saves = new RecordingCountdownsDataService(Data);
			Time = new FixedTimeProvider(now, Prague);
			Messenger.Register<CountdownUpdatedMessage>(this, (_, message) => UpdatedIds.Add(message.Id));
			Service = new CountdownRolloverService(
				Data, Saves, new RecurrenceCalculator(Prague), Messenger, Time, NullLogger<CountdownRolloverService>.Instance);
		}

		public InMemoryDataService Data { get; }

		public RecordingCountdownsDataService Saves { get; }

		public FixedTimeProvider Time { get; }

		public WeakReferenceMessenger Messenger { get; } = new();

		public List<string> UpdatedIds { get; } = new();

		public CountdownRolloverService Service { get; }

		public async Task<DateTimeOffset> TargetOfAsync(string id) => (await Data.GetCountdownAsync(id))!.TargetDateTime;
	}

	private static EventCountdown ChristmasEve(string id = "xmas") => new()
	{
		Id = id,
		Name = "Christmas Eve",
		CelebrationMessage = "Merry Christmas",
		TargetDateTime = P(2026, 12, 24, 18, 0),
		Recurrence = Rule("FREQ=YEARLY"),
		SeriesStart = P(2026, 12, 24, 18, 0),
		CelebrationMinutes = 1440,
	};

	private static EventCountdown OneOff() => new()
	{
		Id = "once",
		Name = "Once",
		CelebrationMessage = "Done",
		TargetDateTime = P(2026, 1, 1, 0, 0),
	};

	[TestMethod]
	public async Task MovesAPassedRecurringEvent()
	{
		Harness harness = new(P(2026, 12, 26, 9, 0), ChristmasEve());

		var moved = await harness.Service.RollOverAllAsync();

		Assert.AreEqual(1, moved);
		Assert.AreEqual(P(2027, 12, 24, 18, 0), await harness.TargetOfAsync("xmas"));
		Assert.AreEqual(1, harness.Saves.Updated.Count);
		CollectionAssert.AreEqual(new[] { "xmas" }, harness.UpdatedIds);
	}

	[TestMethod]
	public async Task KeepsTheSeriesStart()
	{
		Harness harness = new(P(2026, 12, 26, 9, 0), ChristmasEve());

		await harness.Service.RollOverAllAsync();

		Assert.AreEqual(P(2026, 12, 24, 18, 0), (await harness.Data.GetCountdownAsync("xmas"))!.SeriesStart);
	}

	[TestMethod]
	public async Task LeavesAnEventInsideItsCelebration()
	{
		Harness harness = new(P(2026, 12, 25, 12, 0), ChristmasEve());

		Assert.AreEqual(0, await harness.Service.RollOverAllAsync());
		Assert.AreEqual(0, harness.Saves.Updated.Count);
		Assert.AreEqual(0, harness.UpdatedIds.Count);
	}

	[TestMethod]
	public async Task LeavesOneOffsAlone()
	{
		Harness harness = new(P(2026, 12, 26, 9, 0), OneOff());

		Assert.AreEqual(0, await harness.Service.RollOverAllAsync());
		Assert.AreEqual(P(2026, 1, 1, 0, 0), await harness.TargetOfAsync("once"));
	}

	[TestMethod]
	public async Task CatchesUpAfterALongAbsence()
	{
		Harness harness = new(P(2029, 6, 1, 12, 0), ChristmasEve());

		await harness.Service.RollOverAllAsync();

		Assert.AreEqual(P(2029, 12, 24, 18, 0), await harness.TargetOfAsync("xmas"));
		Assert.AreEqual(1, harness.Saves.Updated.Count);
	}

	[TestMethod]
	public async Task FinishedSeriesSettlesOnItsLastOccurrence()
	{
		var daily = ChristmasEve("daily");
		daily.Recurrence = Rule("FREQ=DAILY;COUNT=3");
		daily.SeriesStart = daily.TargetDateTime = P(2027, 1, 1, 9, 0);
		Harness harness = new(P(2027, 2, 1, 0, 0), daily);

		Assert.AreEqual(1, await harness.Service.RollOverAllAsync());
		Assert.AreEqual(0, await harness.Service.RollOverAllAsync());

		Assert.AreEqual(P(2027, 1, 3, 9, 0), await harness.TargetOfAsync("daily"));
		Assert.AreEqual(1, harness.Saves.Updated.Count);
	}

	[TestMethod]
	public async Task OneFailingSaveDoesNotStopTheOthers()
	{
		Harness harness = new(P(2026, 12, 26, 9, 0), ChristmasEve("a"), ChristmasEve("b"));
		harness.Saves.FailForId = "a";

		var moved = await harness.Service.RollOverAllAsync();

		Assert.AreEqual(1, moved);
		Assert.AreEqual(P(2027, 12, 24, 18, 0), await harness.TargetOfAsync("b"));
		Assert.AreEqual(P(2026, 12, 24, 18, 0), await harness.TargetOfAsync("a"));
	}

	[TestMethod]
	public async Task SingleRollOver()
	{
		Harness harness = new(P(2026, 12, 26, 9, 0), ChristmasEve(), OneOff());

		Assert.IsTrue(await harness.Service.RollOverAsync("xmas"));
		Assert.IsFalse(await harness.Service.RollOverAsync("xmas"));
		Assert.IsFalse(await harness.Service.RollOverAsync("once"));
		Assert.IsFalse(await harness.Service.RollOverAsync("deleted-meanwhile"));
	}

	[TestMethod]
	public void RolloverTimeIsTheCelebrationEnd()
	{
		Harness harness = new(P(2026, 12, 15, 9, 0));

		Assert.AreEqual(P(2026, 12, 25, 18, 0), harness.Service.GetRolloverTime(ChristmasEve()));
		Assert.IsNull(harness.Service.GetRolloverTime(OneOff()));
	}

	[TestMethod]
	public void FinishedSeriesHasNoRolloverTime()
	{
		var daily = ChristmasEve();
		daily.Recurrence = Rule("FREQ=DAILY;COUNT=3");
		daily.SeriesStart = P(2027, 1, 1, 9, 0);
		daily.TargetDateTime = P(2027, 1, 3, 9, 0);
		Harness harness = new(P(2027, 2, 1, 0, 0));

		Assert.IsNull(harness.Service.GetRolloverTime(daily));
	}
}
