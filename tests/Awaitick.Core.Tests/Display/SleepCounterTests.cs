using Awaitick.Core.Services.Display;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class SleepCounterTests
{
	[TestMethod]
	[DataRow("2026-12-17 23:50", "2026-12-18 00:10", 1)]
	[DataRow("2026-12-18 00:10", "2026-12-18 09:00", 0)]
	[DataRow("2027-03-27 12:00", "2027-03-29 08:00", 2)]
	[DataRow("2026-12-17 09:00", "2026-12-25 00:00", 8)]
	[DataRow("2026-12-20 09:00", "2026-12-18 09:00", 0)]
	public void CountsMidnights(string now, string target, int expected) =>
		Assert.AreEqual(expected, SleepCounter.Count(Local(now), Local(target), Prague));

	private static DateTimeOffset Local(string text)
	{
		var time = DateTime.ParseExact(text, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
		return P(time.Year, time.Month, time.Day, time.Hour, time.Minute);
	}
}
