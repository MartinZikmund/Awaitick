using Awaitick.Core.Models;
using Awaitick.Core.Services.ScheduledNotification;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Notifications;

[TestClass]
public class NotificationOccurrencePlannerTests
{
	private static readonly DateTimeOffset _now = P(2026, 12, 15, 10, 0);

	private static EventCountdown OneOff(DateTimeOffset target) => new() { Id = "a", TargetDateTime = target };

	private static EventCountdown Recurring(string rule, DateTimeOffset seriesStart, DateTimeOffset target) => new()
	{
		Id = "a",
		TargetDateTime = target,
		Recurrence = Rule(rule),
		SeriesStart = seriesStart,
		CelebrationMinutes = 1440,
	};

	private static DateTimeOffset[] Plan(EventCountdown countdown) =>
		NotificationOccurrencePlanner.GetTimes(countdown, _now, Prague).ToArray();

	[TestMethod]
	public void FutureOneOffGetsOneNotification() =>
		CollectionAssert.AreEqual(new[] { P(2027, 1, 1, 0, 0) }, Plan(OneOff(P(2027, 1, 1, 0, 0))));

	[TestMethod]
	public void PastOneOffGetsNone() =>
		Assert.AreEqual(0, Plan(OneOff(P(2026, 1, 1, 0, 0))).Length);

	[TestMethod]
	public void OneOffAboutToHappenGetsNone() =>
		Assert.AreEqual(0, Plan(OneOff(_now.AddSeconds(NotificationConstants.MinimumFutureSecondsForScheduling))).Length);

	[TestMethod]
	public void RecurringEventGetsTheNextThree() =>
		CollectionAssert.AreEqual(
			new[] { P(2026, 12, 24, 18, 0), P(2027, 12, 24, 18, 0), P(2028, 12, 24, 18, 0) },
			Plan(Recurring("FREQ=YEARLY", P(2026, 12, 24, 18, 0), P(2026, 12, 24, 18, 0))));

	[TestMethod]
	public void StaleTargetStillPlansFromNow() =>
		CollectionAssert.AreEqual(
			new[] { P(2026, 12, 24, 18, 0), P(2027, 12, 24, 18, 0), P(2028, 12, 24, 18, 0) },
			Plan(Recurring("FREQ=YEARLY", P(2020, 12, 24, 18, 0), P(2021, 12, 24, 18, 0))));

	[TestMethod]
	public void EndingSeriesPlansWhatIsLeft() =>
		CollectionAssert.AreEqual(
			new[] { P(2026, 12, 15, 12, 0) },
			Plan(Recurring("FREQ=DAILY;COUNT=3", P(2026, 12, 13, 12, 0), P(2026, 12, 15, 12, 0))));

	[TestMethod]
	public void FinishedSeriesGetsNone() =>
		Assert.AreEqual(0, Plan(Recurring("FREQ=DAILY;COUNT=3", P(2026, 11, 1, 12, 0), P(2026, 11, 3, 12, 0))).Length);

	[TestMethod]
	public void HasUpcomingFollowsThePlan()
	{
		Assert.IsTrue(NotificationOccurrencePlanner.HasUpcoming(OneOff(DateTimeOffset.Now.AddDays(1))));
		Assert.IsFalse(NotificationOccurrencePlanner.HasUpcoming(OneOff(DateTimeOffset.Now.AddDays(-1))));

		// Celebrating right now, but it comes back: still something to schedule.
		Assert.IsTrue(NotificationOccurrencePlanner.HasUpcoming(
			Recurring("FREQ=YEARLY", DateTimeOffset.Now.AddHours(-1), DateTimeOffset.Now.AddHours(-1))));
	}

	[TestMethod]
	public void SlotZeroKeepsTheIdsOfTheShippedVersion()
	{
		var id = Guid.NewGuid().ToString();

		Assert.AreEqual(NotificationConstants.GetStableId(id), NotificationConstants.GetStableId(id, 0));
		Assert.AreEqual(id, NotificationConstants.GetSlotIdentifier(id, 0));
		Assert.AreEqual($"{id}#2", NotificationConstants.GetSlotIdentifier(id, 2));
	}

	[TestMethod]
	public void SlotsOfOneEventDoNotCollide()
	{
		for (var i = 0; i < 1000; i++)
		{
			var id = Guid.NewGuid().ToString();
			var ids = Enumerable.Range(0, NotificationConstants.RecurringLookAheadCount)
				.Select(slot => NotificationConstants.GetStableId(id, slot))
				.ToArray();

			Assert.AreEqual(ids.Length, ids.Distinct().Count());
		}
	}
}
