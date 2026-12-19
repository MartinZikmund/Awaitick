using Awaitick.Core.Models.Presets;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Tests.Presets;

[TestClass]
public class EventPresetTests
{
	public static IEnumerable<object[]> PresetKeys => EventPresets.Presets.Select(p => new object[] { p.Key });

	private static EventPreset Preset(string key) => EventPresets.GetByKey(key)!;

	[TestMethod]
	[DynamicData(nameof(PresetKeys))]
	public void PresetDateIsLocalMidnightOfItsDay(string key)
	{
		var countdown = Preset(key).CreateCore("Name", "Message");

		Assert.AreEqual(TimeSpan.Zero, countdown.TargetDateTime.TimeOfDay);
		Assert.AreEqual(TimeZoneInfo.Local.GetUtcOffset(countdown.TargetDateTime.DateTime), countdown.TargetDateTime.Offset);
		Assert.IsTrue(countdown.TargetDateTime > DateTimeOffset.Now.AddDays(-1));
	}

	[TestMethod]
	[DynamicData(nameof(PresetKeys))]
	public void PresetsShowTheirPhotoAtFullStrength(string key) =>
		Assert.AreEqual(1, Preset(key).CreateCore("Name", "Message").BackgroundImageOpacity);

	[TestMethod]
	[DynamicData(nameof(PresetKeys))]
	public void RepeatingPresetCountsDownToItsFirstOccurrence(string key)
	{
		var countdown = Preset(key).CreateCore("Name", "Message", repeating: true);

		Assert.IsTrue(countdown.IsRecurring);
		Assert.AreEqual(RecurrenceCalculator.DefaultCelebrationMinutes, countdown.CelebrationMinutes);
		Assert.AreEqual(countdown.TargetDateTime.DateTime, countdown.SeriesStart!.Value.DateTime);

		var first = new RecurrenceCalculator(TimeZoneInfo.Local)
			.GetOccurrences(countdown.Recurrence!, countdown.SeriesStart.Value, countdown.SeriesStart.Value)
			.First();
		Assert.AreEqual(countdown.TargetDateTime, first);
	}

	[TestMethod]
	public void FixedDatePresetsRepeatYearly() =>
		Assert.AreEqual("FREQ=YEARLY", RuleOf("Halloween"));

	[TestMethod]
	public void EasterFollowsTheCalendar()
	{
		var countdown = Preset("Easter").CreateCore("Name", "Message", repeating: true);

		Assert.AreEqual("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY", RuleOf("Easter"));
		Assert.AreEqual(
			CalculatedDates.Get(CalculatedDate.EasterSunday, countdown.TargetDateTime.Year),
			DateOnly.FromDateTime(countdown.TargetDateTime.DateTime));
	}

	[TestMethod]
	[DynamicData(nameof(PresetKeys))]
	public void PresetIsAOneOffUnlessAsked(string key)
	{
		var countdown = Preset(key).CreateCore("Name", "Message");

		Assert.IsNull(countdown.Recurrence);
		Assert.IsNull(countdown.SeriesStart);
		Assert.IsNull(countdown.CelebrationMinutes);
	}

	private static string RuleOf(string key) =>
		RecurrenceRuleSerializer.Serialize(Preset(key).CreateCore("Name", "Message", repeating: true).Recurrence!);

	private static DateTimeOffset At(int year, int month, int day, int hour)
	{
		var time = new DateTime(year, month, day, hour, 0, 0);
		return new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time));
	}

	[TestMethod]
	[DataRow("Christmas", 2026, 12, 25, 2027)]
	[DataRow("NewYearsEve", 2026, 12, 31, 2027)]
	[DataRow("Easter", 2027, 3, 28, 2028)]
	public void OnTheDayItselfTheEventIsCreatedForToday(string key, int year, int month, int day, int nextYear)
	{
		foreach (var repeating in new[] { false, true })
		{
			var today = Preset(key).CreateCore("Name", "Message", repeating, At(year, month, day, 10));
			Assert.AreEqual(new DateTime(year, month, day), today.TargetDateTime.Date, key);
			if (repeating)
			{
				Assert.AreEqual(today.TargetDateTime, today.SeriesStart);
			}

			var next = Preset(key).CreateCore("Name", "Message", repeating, At(year, month, day, 10).AddDays(1));
			Assert.AreEqual(nextYear, next.TargetDateTime.Year, key);
			if (repeating)
			{
				Assert.AreEqual(next.TargetDateTime, next.SeriesStart);
			}
		}
	}
}
