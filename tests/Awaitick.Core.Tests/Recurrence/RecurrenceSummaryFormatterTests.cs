using System.Globalization;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Tests.Helpers;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Recurrence;

[TestClass]
public class RecurrenceSummaryFormatterTests
{
	private static RecurrenceSummaryFormatter Formatter(string culture) =>
		new(new ReswStringLocalizer(culture), CultureInfo.GetCultureInfo(culture));

	// Starts: Fri 24 Dec 2027 for most; the monthly ones say their own.
	[TestMethod]
	[DataRow("FREQ=DAILY", "Every day", "Každý den")]
	[DataRow("FREQ=DAILY;INTERVAL=2", "Every 2 days", "Každé 2 dny")]
	[DataRow("FREQ=DAILY;INTERVAL=5", "Every 5 days", "Každých 5 dní")]
	[DataRow("FREQ=WEEKLY", "Every week on Friday", "Každý týden v pátek")]
	[DataRow("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH", "Every 2 weeks on Tuesday and Thursday", "Každé 2 týdny v úterý a čtvrtek")]
	[DataRow("FREQ=WEEKLY;BYDAY=MO,WE,SU", "Every week on Monday, Wednesday and Sunday", "Každý týden v pondělí, středu a neděli")]
	[DataRow("FREQ=WEEKLY;BYDAY=WE", "Every week on Wednesday", "Každý týden ve středu")]
	[DataRow("FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR", "Every weekday (Mon-Fri)", "Každý pracovní den (Po-Pá)")]
	[DataRow("FREQ=WEEKLY;INTERVAL=5", "Every 5 weeks on Friday", "Každých 5 týdnů v pátek")]
	[DataRow("FREQ=MONTHLY", "Every month on day 24", "Každý měsíc 24. dne")]
	[DataRow("FREQ=MONTHLY;INTERVAL=3", "Every 3 months on day 24", "Každé 3 měsíce 24. dne")]
	[DataRow("FREQ=MONTHLY;BYDAY=3FR", "Every month on the third Friday", "Každý měsíc třetí pátek")]
	[DataRow("FREQ=MONTHLY;BYDAY=-1FR", "Every month on the last Friday", "Každý měsíc poslední pátek")]
	[DataRow("FREQ=MONTHLY;BYDAY=2SA", "Every month on the second Saturday", "Každý měsíc druhou sobotu")]
	[DataRow("FREQ=YEARLY", "Every year on December 24", "Každý rok 24. prosince")]
	[DataRow("FREQ=YEARLY;INTERVAL=5", "Every 5 years on December 24", "Každých 5 let 24. prosince")]
	[DataRow("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY", "Every year on Easter Sunday", "Každý rok na Velikonoční neděli")]
	[DataRow("FREQ=DAILY;COUNT=10", "Every day, 10 times", "Každý den, 10krát")]
	[DataRow("FREQ=DAILY;COUNT=1", "Every day, once", "Každý den, jednou")]
	[DataRow("FREQ=DAILY;UNTIL=20271231", "Every day, until December 31, 2027", "Každý den, do 31. prosince 2027")]
	public void Formats(string ruleText, string english, string czech)
	{
		var start = P(2027, 12, 24, 18, 0);

		Assert.AreEqual(english, Formatter("en-US").Format(Rule(ruleText), start));
		Assert.AreEqual(czech, Formatter("cs-CZ").Format(Rule(ruleText), start));
	}

	[TestMethod]
	[DataRow("en-US")]
	[DataRow("cs-CZ")]
	public void EveryStringExists(string culture)
	{
		var formatter = Formatter(culture);
		var start = P(2027, 12, 24, 18, 0);

		foreach (var date in Enum.GetValues<CalculatedDate>())
		{
			AssertFound(formatter.GetCalculatedDateName(date));
			AssertFound(formatter.Format(new RecurrenceRule { Frequency = RecurrenceFrequency.Yearly, CalculatedDate = date }, start));
		}

		foreach (var day in Enum.GetValues<DayOfWeek>())
		{
			foreach (var ordinal in new[] { 1, 2, 3, 4, RecurrenceRule.LastWeekdayOrdinal })
			{
				AssertFound(formatter.GetOrdinalWeekday(ordinal, day));
			}

			AssertFound(formatter.Format(new RecurrenceRule { Frequency = RecurrenceFrequency.Weekly, Interval = 3, DaysOfWeek = [day, DayOfWeek.Monday] }, start));
		}

		foreach (var frequency in Enum.GetValues<RecurrenceFrequency>())
		{
			foreach (var interval in new[] { 1, 2, 5 })
			{
				AssertFound(formatter.Format(new RecurrenceRule { Frequency = frequency, Interval = interval, EndKind = RecurrenceEndKind.Count, Count = interval }, start));
			}
		}
	}

	[TestMethod]
	public void BothLanguagesHaveTheSameKeys()
	{
		var english = new ReswStringLocalizer("en-US").Keys.Order().ToArray();
		var czech = new ReswStringLocalizer("cs-CZ").Keys.Order().ToArray();

		var missingInCzech = english.Except(czech).Where(IsRecurrenceKey).ToArray();
		var missingInEnglish = czech.Except(english).Where(IsRecurrenceKey).ToArray();

		Assert.AreEqual(0, missingInCzech.Length, $"Missing in cs-CZ: {string.Join(", ", missingInCzech)}");
		Assert.AreEqual(0, missingInEnglish.Length, $"Missing in en-US: {string.Join(", ", missingInEnglish)}");
	}

	private static bool IsRecurrenceKey(string key) =>
		key.StartsWith("Recurrence_") || key.StartsWith("CalculatedDate_") || key.StartsWith("Celebration_") ||
		key.StartsWith("Repeat") || key.StartsWith("CustomRecurrence");

	private static void AssertFound(string text)
	{
		Assert.IsFalse(string.IsNullOrWhiteSpace(text));
		Assert.IsFalse(text.Contains("??"), text);
	}
}
