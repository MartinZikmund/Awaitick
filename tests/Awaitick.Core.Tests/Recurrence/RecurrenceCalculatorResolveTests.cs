using Awaitick.Core.Services.Recurrence;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Recurrence;

[TestClass]
public class RecurrenceCalculatorResolveTests
{
	private const int OneDay = 1440;
	private const int OneWeek = 10080;

	private static readonly RecurrenceCalculator _calculator = new(Prague);
	private static readonly DateTimeOffset _christmasEve = P(2026, 12, 24, 18, 0);

	private static DateTimeOffset Resolve(DateTimeOffset now, int? celebration = OneDay) =>
		_calculator.ResolveCurrent(Rule("FREQ=YEARLY"), _christmasEve, celebration, now);

	[TestMethod]
	public void BeforeFirstOccurrence() =>
		Assert.AreEqual(_christmasEve, Resolve(P(2026, 12, 15, 12, 0)));

	[TestMethod]
	public void AtTheOccurrence() =>
		Assert.AreEqual(_christmasEve, Resolve(_christmasEve));

	[TestMethod]
	public void DuringCelebration() =>
		Assert.AreEqual(_christmasEve, Resolve(P(2026, 12, 25, 17, 59)));

	[TestMethod]
	public void AfterCelebration() =>
		Assert.AreEqual(P(2027, 12, 24, 18, 0), Resolve(P(2026, 12, 25, 18, 0)));

	[TestMethod]
	public void NotOpenedForYears() =>
		Assert.AreEqual(P(2029, 12, 24, 18, 0), Resolve(P(2029, 6, 1, 12, 0)));

	[TestMethod]
	public void RestOfDayEndsAtMidnight()
	{
		Assert.AreEqual(_christmasEve, Resolve(P(2026, 12, 24, 23, 59), RecurrenceCalculator.RestOfDay));
		Assert.AreEqual(P(2027, 12, 24, 18, 0), Resolve(P(2026, 12, 25, 0, 0), RecurrenceCalculator.RestOfDay));
	}

	[TestMethod]
	public void RestOfDayForLateEvent()
	{
		var start = P(2026, 12, 24, 23, 30);

		var end = _calculator.GetCelebrationEnd(Rule("FREQ=YEARLY"), start, RecurrenceCalculator.RestOfDay, start);

		Assert.AreEqual(P(2026, 12, 25, 0, 0), end);
	}

	[TestMethod]
	public void CelebrationIsCutAtTheNextOccurrence()
	{
		var rule = Rule("FREQ=DAILY");
		var start = P(2027, 1, 1, 9, 0);

		Assert.AreEqual(P(2027, 1, 3, 9, 0), _calculator.GetCelebrationEnd(rule, start, OneWeek, P(2027, 1, 2, 9, 0)));
		Assert.AreEqual(P(2027, 1, 3, 9, 0), _calculator.ResolveCurrent(rule, start, OneWeek, P(2027, 1, 3, 9, 0)));
		Assert.AreEqual(P(2027, 1, 2, 9, 0), _calculator.ResolveCurrent(rule, start, OneWeek, P(2027, 1, 3, 8, 59)));
	}

	[TestMethod]
	public void NoCelebrationLengthRunsToTheNextOccurrence()
	{
		Assert.AreEqual(_christmasEve, Resolve(P(2027, 6, 1, 12, 0), celebration: null));
		Assert.AreEqual(
			P(2027, 12, 24, 18, 0),
			_calculator.GetCelebrationEnd(Rule("FREQ=YEARLY"), _christmasEve, null, _christmasEve));
	}

	[TestMethod]
	public void FinishedSeriesKeepsItsLastOccurrence()
	{
		var rule = Rule("FREQ=DAILY;COUNT=3");
		var start = P(2027, 1, 1, 9, 0);
		var last = P(2027, 1, 3, 9, 0);

		Assert.AreEqual(last, _calculator.ResolveCurrent(rule, start, OneDay, P(2027, 2, 1, 0, 0)));
		Assert.IsNull(_calculator.GetCelebrationEnd(rule, start, OneDay, last));
	}

	[TestMethod]
	public void SeriesWithNoOccurrencesFallsBackToItsStart()
	{
		// "Until" before the start: nothing ever happens, so the event just sits on its start date.
		var start = P(2027, 1, 10, 9, 0);

		Assert.AreEqual(start, _calculator.ResolveCurrent(Rule("FREQ=DAILY;UNTIL=20270101"), start, OneDay, P(2027, 2, 1, 0, 0)));
	}

	[TestMethod]
	public void PastStartResolvesToTheUpcomingOccurrence() =>
		Assert.AreEqual(
			P(2027, 3, 3, 0, 0),
			_calculator.ResolveCurrent(Rule("FREQ=YEARLY"), P(1990, 3, 3, 0, 0), OneDay, P(2026, 12, 15, 10, 0)));

	[TestMethod]
	public void CelebrationEndIsOccurrencePlusLength() =>
		Assert.AreEqual(
			P(2026, 12, 25, 18, 0),
			_calculator.GetCelebrationEnd(Rule("FREQ=YEARLY"), _christmasEve, OneDay, _christmasEve));
}
