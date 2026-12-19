using System.Globalization;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class TileCountTests
{
	private static readonly DateTimeOffset Target = new(2026, 12, 25, 0, 0, 0, TimeSpan.Zero);

	private static TileCount Count(string culture, CelebrationInfo info, int daysLeft, int daysAgo) =>
		new TileCountFormatter(new ReswStringLocalizer(culture), CultureInfo.GetCultureInfo(culture)).Format(info, daysLeft, daysAgo);

	private static readonly CelebrationInfo Coming = CelebrationInfo.NotYet;
	private static readonly CelebrationInfo Celebrating = new(true, true, Target.AddHours(24), TimeSpan.FromHours(2));
	private static readonly CelebrationInfo Over = new(true, false, Target.AddHours(24), TimeSpan.FromDays(4));

	[TestMethod]
	public void AnEventToComeShowsItsDays()
	{
		var count = Count("en-US", Coming, 12, 0);

		Assert.AreEqual(TileCountKind.DaysLeft, count.Kind);
		Assert.AreEqual(12, count.Number);
		Assert.IsNull(count.Words);
	}

	[TestMethod]
	public void ACelebratingEventShowsAGlyphInsteadOfTheNumber()
	{
		var count = Count("en-US", Celebrating, 0, 0);

		Assert.AreEqual(TileCountKind.Celebrating, count.Kind);
		Assert.IsNull(count.Words);
	}

	[TestMethod]
	[DataRow(1, "day ago", "den zpět")]
	[DataRow(2, "days ago", "dny zpět")]
	[DataRow(3, "days ago", "dny zpět")]
	[DataRow(4, "days ago", "dny zpět")]
	[DataRow(5, "days ago", "dnů zpět")]
	[DataRow(21, "days ago", "dnů zpět")]
	[DataRow(170, "days ago", "dnů zpět")]
	public void AnEventThatIsOverShowsHowLongAgoInShortWords(int days, string english, string czech)
	{
		var en = Count("en-US", Over, 0, days);
		var cs = Count("cs-CZ", Over, 0, days);

		Assert.AreEqual(TileCountKind.DaysAgo, en.Kind);
		Assert.AreEqual(days, en.Number);
		Assert.AreEqual(english, en.Words);
		Assert.AreEqual(czech, cs.Words);
	}

	[TestMethod]
	public void AnEventThatIsOverIsNeverLessThanADayAgo() =>
		Assert.AreEqual(1, Count("en-US", Over, 0, 0).Number);

	[TestMethod]
	public void DaysLeftAreNeverNegative() =>
		Assert.AreEqual(0, Count("en-US", Coming, -170, 0).Number);
}
