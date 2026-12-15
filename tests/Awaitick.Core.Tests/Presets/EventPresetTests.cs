using Awaitick.Core.Models.Presets;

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
}
