using Awaitick.Core.Services.Display;
using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class CountdownUnitsTests
{
	private static string Label(string culture, CountdownUnit unit, int value) =>
		new CountdownUnits(new ReswStringLocalizer(culture)).Label(unit, value);

	private static string Short(string culture, CountdownUnit unit) =>
		new CountdownUnits(new ReswStringLocalizer(culture)).ShortLabel(unit);

	[TestMethod]
	[DataRow(CountdownUnit.Days, 1, "day", "den")]
	[DataRow(CountdownUnit.Days, 2, "days", "dny")]
	[DataRow(CountdownUnit.Days, 5, "days", "dní")]
	[DataRow(CountdownUnit.Days, 0, "days", "dní")]
	[DataRow(CountdownUnit.Hours, 1, "hour", "hodina")]
	[DataRow(CountdownUnit.Hours, 3, "hours", "hodiny")]
	[DataRow(CountdownUnit.Hours, 12, "hours", "hodin")]
	[DataRow(CountdownUnit.Minutes, 1, "minute", "minuta")]
	[DataRow(CountdownUnit.Minutes, 4, "minutes", "minuty")]
	[DataRow(CountdownUnit.Minutes, 0, "minutes", "minut")]
	[DataRow(CountdownUnit.Seconds, 1, "second", "sekunda")]
	[DataRow(CountdownUnit.Seconds, 2, "seconds", "sekundy")]
	[DataRow(CountdownUnit.Seconds, 59, "seconds", "sekund")]
	public void UnitsAgreeWithTheirNumbers(CountdownUnit unit, int value, string english, string czech)
	{
		Assert.AreEqual(english, Label("en-US", unit, value));
		Assert.AreEqual(czech, Label("cs-CZ", unit, value));
	}

	[TestMethod]
	[DataRow(CountdownUnit.Hours, "h")]
	[DataRow(CountdownUnit.Minutes, "min")]
	[DataRow(CountdownUnit.Seconds, "s")]
	public void ShortUnitsForTheTimeLine(CountdownUnit unit, string expected)
	{
		Assert.AreEqual(expected, Short("en-US", unit));
		Assert.AreEqual(expected, Short("cs-CZ", unit));
	}

	[TestMethod]
	[DataRow(CountdownUnit.Days, 0, 0)]
	[DataRow(CountdownUnit.Days, 73, 0.2)]
	[DataRow(CountdownUnit.Days, 365, 1)]
	[DataRow(CountdownUnit.Days, 1234, 1)]
	[DataRow(CountdownUnit.Hours, 6, 0.25)]
	[DataRow(CountdownUnit.Minutes, 30, 0.5)]
	[DataRow(CountdownUnit.Seconds, 45, 0.75)]
	public void RingsShowWhatIsLeftOfEachUnit(CountdownUnit unit, int value, double expected) =>
		Assert.AreEqual(expected, CountdownUnits.Progress(unit, value), 1e-9);
}
