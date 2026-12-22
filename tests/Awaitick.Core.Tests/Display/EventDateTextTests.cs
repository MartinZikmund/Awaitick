using System.Globalization;
using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class EventDateTextTests
{
	private static string Format(string culture, int hour, int minute) =>
		EventDateText.Format(new DateTime(2026, 12, 25, hour, minute, 0), CultureInfo.GetCultureInfo(culture));

	[TestMethod]
	public void MidnightShowsOnlyTheDate()
	{
		Assert.AreEqual("Friday, December 25, 2026", Format("en-US", 0, 0));
		Assert.AreEqual("pátek 25. prosince 2026", Format("cs-CZ", 0, 0));
	}

	[TestMethod]
	[DataRow("en-US")]
	[DataRow("cs-CZ")]
	public void AnyOtherTimeIsShownAsBefore(string culture) =>
		Assert.AreEqual(
			new DateTime(2026, 12, 25, 18, 30, 0).ToString("f", CultureInfo.GetCultureInfo(culture)),
			Format(culture, 18, 30));

	[TestMethod]
	public void TheTimeIsReallyThere() => StringAssert.Contains(Format("cs-CZ", 18, 30), "18:30");
}
