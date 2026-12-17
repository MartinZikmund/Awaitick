using System.Globalization;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class SleepsTextTests
{
	private static string Sleeps(string culture, int sleeps, string name) =>
		new SleepsTextFormatter(new ReswStringLocalizer(culture), CultureInfo.GetCultureInfo(culture)).Format(sleeps, name);

	private static string Ago(string culture, TimeSpan time) =>
		new TimeAgoFormatter(new ReswStringLocalizer(culture), CultureInfo.GetCultureInfo(culture)).Format(time);

	[TestMethod]
	[DataRow(0, "It's today: Christmas")]
	[DataRow(1, "1 sleep until Christmas")]
	[DataRow(2, "2 sleeps until Christmas")]
	[DataRow(7, "7 sleeps until Christmas")]
	public void SaysSleepsInEnglish(int sleeps, string expected) =>
		Assert.AreEqual(expected, Sleeps("en-US", sleeps, "Christmas"));

	[TestMethod]
	[DataRow(0, "Už dnes: Vánoce")]
	[DataRow(1, "Ještě se jednou vyspíš a je to tu: Vánoce")]
	[DataRow(3, "Ještě se 3× vyspíš a je to tu: Vánoce")]
	[DataRow(7, "Ještě se 7× vyspíš a je to tu: Vánoce")]
	public void SaysSleepsInCzech(int sleeps, string expected) =>
		Assert.AreEqual(expected, Sleeps("cs-CZ", sleeps, "Vánoce"));

	[TestMethod]
	[DataRow(0, "1 day ago", "před 1 dnem")]
	[DataRow(0.5, "1 day ago", "před 1 dnem")]
	[DataRow(1, "1 day ago", "před 1 dnem")]
	[DataRow(3, "3 days ago", "před 3 dny")]
	[DataRow(5, "5 days ago", "před 5 dny")]
	[DataRow(30, "30 days ago", "před 30 dny")]
	public void SaysTimeAgo(double days, string english, string czech)
	{
		Assert.AreEqual(english, Ago("en-US", TimeSpan.FromDays(days)));
		Assert.AreEqual(czech, Ago("cs-CZ", TimeSpan.FromDays(days)));
	}
}
