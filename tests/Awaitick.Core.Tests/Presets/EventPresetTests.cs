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
}
