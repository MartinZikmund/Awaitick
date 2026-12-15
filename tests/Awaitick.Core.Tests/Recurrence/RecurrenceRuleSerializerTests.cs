using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Tests.Recurrence;

[TestClass]
public class RecurrenceRuleSerializerTests
{
	[TestMethod]
	[DataRow("FREQ=DAILY")]
	[DataRow("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10")]
	[DataRow("FREQ=MONTHLY;BYDAY=3FR")]
	[DataRow("FREQ=MONTHLY;BYDAY=-1FR;UNTIL=20271231")]
	[DataRow("FREQ=YEARLY")]
	[DataRow("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY")]
	public void RoundTrips(string text)
	{
		Assert.IsTrue(RecurrenceRuleSerializer.TryParse(text, out var rule));
		Assert.AreEqual(text, RecurrenceRuleSerializer.Serialize(rule));
	}

	[TestMethod]
	public void ParsesFields()
	{
		Assert.IsTrue(RecurrenceRuleSerializer.TryParse("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10", out var rule));
		Assert.AreEqual(RecurrenceFrequency.Weekly, rule.Frequency);
		Assert.AreEqual(2, rule.Interval);
		CollectionAssert.AreEqual(new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }, rule.DaysOfWeek.ToArray());
		Assert.AreEqual(RecurrenceEndKind.Count, rule.EndKind);
		Assert.AreEqual(10, rule.Count);
	}

	[TestMethod]
	public void ParsesNthWeekdayAndUntil()
	{
		Assert.IsTrue(RecurrenceRuleSerializer.TryParse("FREQ=MONTHLY;BYDAY=-1FR;UNTIL=20271231", out var rule));
		Assert.AreEqual(MonthlyRecurrenceMode.NthWeekday, rule.MonthlyMode);
		Assert.AreEqual(-1, rule.WeekdayOrdinal);
		CollectionAssert.AreEqual(new[] { DayOfWeek.Friday }, rule.DaysOfWeek.ToArray());
		Assert.AreEqual(RecurrenceEndKind.Until, rule.EndKind);
		Assert.AreEqual(new DateOnly(2027, 12, 31), rule.Until);
	}

	[TestMethod]
	public void ParsesCalculatedDate()
	{
		Assert.IsTrue(RecurrenceRuleSerializer.TryParse("FREQ=YEARLY;X-AWAITICK-DATE=FIRST_ADVENT_SUNDAY", out var rule));
		Assert.AreEqual(CalculatedDate.FirstAdventSunday, rule.CalculatedDate);
	}

	[TestMethod]
	public void WritesDaysMondayFirst()
	{
		RecurrenceRule rule = new()
		{
			Frequency = RecurrenceFrequency.Weekly,
			DaysOfWeek = [DayOfWeek.Sunday, DayOfWeek.Thursday, DayOfWeek.Monday],
		};

		Assert.AreEqual("FREQ=WEEKLY;BYDAY=MO,TH,SU", RecurrenceRuleSerializer.Serialize(rule));
	}

	[TestMethod]
	[DataRow(null)]
	[DataRow("")]
	[DataRow("garbage")]
	[DataRow("FREQ=HOURLY")]
	[DataRow("INTERVAL=2")]
	[DataRow("FREQ=DAILY;INTERVAL=0")]
	[DataRow("FREQ=DAILY;INTERVAL=100")]
	[DataRow("FREQ=DAILY;INTERVAL=x")]
	[DataRow("FREQ=DAILY;COUNT=0")]
	[DataRow("FREQ=WEEKLY;BYDAY=")]
	[DataRow("FREQ=WEEKLY;BYDAY=XX")]
	[DataRow("FREQ=MONTHLY;BYDAY=5FR")]
	[DataRow("FREQ=MONTHLY;BYDAY=3FR,2MO")]
	[DataRow("FREQ=DAILY;UNTIL=notadate")]
	[DataRow("FREQ=YEARLY;X-AWAITICK-DATE=PANCAKE_DAY")]
	[DataRow("FREQ=WEEKLY;X-AWAITICK-DATE=EASTER_SUNDAY")]
	[DataRow("FREQ=DAILY;COUNT=3;UNTIL=20270101")]
	public void RejectsInvalid(string? text)
	{
		Assert.IsFalse(RecurrenceRuleSerializer.TryParse(text, out var rule));
		Assert.IsNull(rule);
	}

	[TestMethod]
	public void IsCaseInsensitiveAndIgnoresUnknownParts() =>
		Assert.IsTrue(RecurrenceRuleSerializer.TryParse("freq=daily;WKST=MO", out _));
}
