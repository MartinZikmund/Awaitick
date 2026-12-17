using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Recurrence;

[TestClass]
public class RecurrenceCalculatorOccurrencesTests
{
	private static readonly RecurrenceCalculator _calculator = new(Prague);

	private static DateTimeOffset[] Take(string ruleText, DateTimeOffset seriesStart, DateTimeOffset from, int count) =>
		_calculator.GetOccurrences(Rule(ruleText), seriesStart, from).Take(count).ToArray();

	private static void AssertOccurrences(DateTimeOffset[] expected, DateTimeOffset[] actual)
	{
		CollectionAssert.AreEqual(expected, actual, $"Got: {string.Join(", ", actual.Select(a => a.ToString("u")))}");

		// DateTimeOffset equality ignores the offset; the local wall clock matters here.
		CollectionAssert.AreEqual(expected.Select(e => e.Offset).ToArray(), actual.Select(a => a.Offset).ToArray());
	}

	[TestMethod]
	public void Daily()
	{
		var start = P(2027, 1, 1, 9, 0);
		AssertOccurrences([start, P(2027, 1, 2, 9, 0), P(2027, 1, 3, 9, 0)], Take("FREQ=DAILY", start, start, 3));
	}

	[TestMethod]
	public void EveryThirdDay() =>
		AssertOccurrences(
			[P(2027, 1, 4, 9, 0), P(2027, 1, 7, 9, 0)],
			Take("FREQ=DAILY;INTERVAL=3", P(2027, 1, 1, 9, 0), P(2027, 1, 2, 0, 0), 2));

	[TestMethod]
	public void WeeklyDefaultsToStartWeekday()
	{
		var start = P(2027, 3, 19, 17, 0);
		AssertOccurrences([start, P(2027, 3, 26, 17, 0), P(2027, 4, 2, 17, 0)], Take("FREQ=WEEKLY", start, start, 3));
	}

	[TestMethod]
	public void BiweeklyTuesdayAndThursday()
	{
		var start = P(2027, 1, 5, 8, 0);
		AssertOccurrences(
			[start, P(2027, 1, 7, 8, 0), P(2027, 1, 19, 8, 0), P(2027, 1, 21, 8, 0)],
			Take("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH", start, start, 4));
	}

	[TestMethod]
	public void WeeklyStartNotOnListedDay()
	{
		var start = P(2027, 1, 6, 8, 0);
		AssertOccurrences([P(2027, 1, 8, 8, 0), P(2027, 1, 15, 8, 0)], Take("FREQ=WEEKLY;BYDAY=FR", start, start, 2));
	}

	[TestMethod]
	public void BiweeklyStartLateInTheWeekKeepsItsWeek()
	{
		// Start on Thursday with Tuesday also listed: Tuesday of the start week is before the start, so it is skipped.
		var start = P(2027, 1, 7, 8, 0);
		AssertOccurrences(
			[start, P(2027, 1, 19, 8, 0), P(2027, 1, 21, 8, 0)],
			Take("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH", start, start, 3));
	}

	[TestMethod]
	public void MonthlyDay31Clamps()
	{
		var start = P(2027, 1, 31, 12, 0);
		AssertOccurrences(
			[start, P(2027, 2, 28, 12, 0), P(2027, 3, 31, 12, 0), P(2027, 4, 30, 12, 0)],
			Take("FREQ=MONTHLY", start, start, 4));
	}

	[TestMethod]
	public void EverySecondMonth()
	{
		var start = P(2027, 1, 15, 12, 0);
		AssertOccurrences([start, P(2027, 3, 15, 12, 0), P(2027, 5, 15, 12, 0)], Take("FREQ=MONTHLY;INTERVAL=2", start, start, 3));
	}

	[TestMethod]
	public void MonthlyThirdFriday()
	{
		var start = P(2027, 1, 15, 12, 0);
		AssertOccurrences([start, P(2027, 2, 19, 12, 0), P(2027, 3, 19, 12, 0)], Take("FREQ=MONTHLY;BYDAY=3FR", start, start, 3));
	}

	[TestMethod]
	public void MonthlyLastFriday()
	{
		var start = P(2027, 1, 29, 12, 0);
		AssertOccurrences([start, P(2027, 2, 26, 12, 0), P(2027, 3, 26, 12, 0)], Take("FREQ=MONTHLY;BYDAY=-1FR", start, start, 3));
	}

	[TestMethod]
	public void YearlyLeapDayClamps()
	{
		var start = P(2028, 2, 29, 10, 0);
		AssertOccurrences(
			[start, P(2029, 2, 28, 10, 0), P(2030, 2, 28, 10, 0), P(2031, 2, 28, 10, 0), P(2032, 2, 29, 10, 0)],
			Take("FREQ=YEARLY", start, start, 5));
	}

	[TestMethod]
	public void YearlyEaster()
	{
		var start = P(2026, 12, 15, 8, 0);
		AssertOccurrences(
			[P(2027, 3, 28, 8, 0), P(2028, 4, 16, 8, 0), P(2029, 4, 1, 8, 0)],
			Take("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY", start, start, 3));
	}

	[TestMethod]
	public void CalculatedDateLaterInTheStartYearCounts()
	{
		var start = P(2027, 1, 10, 8, 0);
		AssertOccurrences(
			[P(2027, 3, 28, 8, 0)],
			Take("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY", start, start, 1));
	}

	[TestMethod]
	public void CountLimits()
	{
		var start = P(2027, 1, 1, 9, 0);
		AssertOccurrences([start, P(2027, 1, 2, 9, 0), P(2027, 1, 3, 9, 0)], Take("FREQ=DAILY;COUNT=3", start, start, 10));
	}

	[TestMethod]
	public void CountCountsFromStart() =>
		AssertOccurrences(
			[P(2027, 1, 3, 9, 0)],
			Take("FREQ=DAILY;COUNT=3", P(2027, 1, 1, 9, 0), P(2027, 1, 3, 0, 0), 10));

	[TestMethod]
	public void CountExhausted() =>
		AssertOccurrences([], Take("FREQ=DAILY;COUNT=3", P(2027, 1, 1, 9, 0), P(2027, 2, 1, 0, 0), 10));

	[TestMethod]
	public void UntilIsInclusive()
	{
		var start = P(2027, 1, 1, 9, 0);
		AssertOccurrences([start, P(2027, 1, 2, 9, 0)], Take("FREQ=DAILY;UNTIL=20270102", start, start, 10));
	}

	[TestMethod]
	public void KeepsWallClockAcrossDaylightSaving()
	{
		var start = P(2027, 3, 19, 17, 0);
		var occurrences = Take("FREQ=WEEKLY", start, start, 3);

		Assert.AreEqual(new DateTimeOffset(2027, 3, 19, 17, 0, 0, TimeSpan.FromHours(1)), occurrences[0]);
		Assert.AreEqual(new DateTimeOffset(2027, 3, 26, 17, 0, 0, TimeSpan.FromHours(1)), occurrences[1]);
		Assert.AreEqual(new DateTimeOffset(2027, 4, 2, 17, 0, 0, TimeSpan.FromHours(2)), occurrences[2]);
		Assert.AreEqual(TimeSpan.FromHours(2), occurrences[2].Offset);
	}

	[TestMethod]
	public void DaylightSavingGapShiftsForward()
	{
		var start = P(2027, 3, 27, 2, 30);
		var occurrences = Take("FREQ=DAILY", start, start, 3);

		Assert.AreEqual(new DateTimeOffset(2027, 3, 27, 2, 30, 0, TimeSpan.FromHours(1)), occurrences[0]);
		Assert.AreEqual(new DateTimeOffset(2027, 3, 28, 3, 30, 0, TimeSpan.FromHours(2)), occurrences[1]);
		Assert.AreEqual(new DateTimeOffset(2027, 3, 29, 2, 30, 0, TimeSpan.FromHours(2)), occurrences[2]);
	}

	[TestMethod]
	public void AmbiguousTimeUsesTheEarlierInstant()
	{
		// 02:30 happens twice on 31 October 2027 in Prague.
		var start = P(2027, 10, 30, 2, 30);
		var occurrences = Take("FREQ=DAILY", start, start, 2);

		Assert.AreEqual(new DateTimeOffset(2027, 10, 31, 2, 30, 0, TimeSpan.FromHours(2)), occurrences[1]);
	}

	[TestMethod]
	public void UsesWallClockInTheCurrentZone()
	{
		RecurrenceCalculator newYork = new(TimeZoneInfo.FindSystemTimeZoneById("America/New_York"));
		DateTimeOffset savedInPrague = new(2027, 1, 1, 17, 0, 0, TimeSpan.FromHours(1));

		var first = newYork.GetOccurrences(Rule("FREQ=DAILY"), savedInPrague, DateTimeOffset.MinValue).First();

		Assert.AreEqual(new DateTimeOffset(2027, 1, 1, 17, 0, 0, TimeSpan.FromHours(-5)), first);
	}

	[TestMethod]
	[Timeout(2000)]
	[DataRow("FREQ=DAILY")]
	[DataRow("FREQ=WEEKLY")]
	[DataRow("FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR")]
	public void OldStartIsFast(string ruleText)
	{
		var first = Take(ruleText, P(1990, 1, 1, 9, 0), P(2027, 1, 1, 0, 0), 1)[0];

		Assert.IsTrue(first >= P(2027, 1, 1, 0, 0) && first < P(2027, 1, 8, 9, 1));
	}

	[TestMethod]
	public void SecondsAreDropped()
	{
		DateTimeOffset start = new(2027, 1, 1, 9, 0, 42, TimeSpan.FromHours(1));

		Assert.AreEqual(P(2027, 1, 1, 9, 0), Take("FREQ=DAILY", start, DateTimeOffset.MinValue, 1)[0]);
	}
}
