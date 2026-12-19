using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class WelcomeMetricsTests
{
	[TestMethod]
	public void PhonesAndShortWindowsUseTheSmallerTitle()
	{
		Assert.AreEqual(38, WelcomeMetrics.Get(390, 844).TitleSize);
		Assert.AreEqual(38, WelcomeMetrics.Get(360, 640).TitleSize);
		Assert.AreEqual(38, WelcomeMetrics.Get(844, 390).TitleSize);
		Assert.AreEqual(38, WelcomeMetrics.Get(640, 500).TitleSize);
	}

	[TestMethod]
	public void TheTitleGrowsWithTheWindowUpToALimit()
	{
		Assert.AreEqual(74, WelcomeMetrics.Get(1366, 768).TitleSize);
		Assert.AreEqual(92, WelcomeMetrics.Get(3440, 1440).TitleSize);
		Assert.IsGreaterThan(WelcomeMetrics.Get(820, 1180).TitleSize, WelcomeMetrics.Get(1366, 768).TitleSize);
	}

	[TestMethod]
	public void TheTitleNeverGetsSmallerThan34()
	{
		Assert.IsGreaterThanOrEqualTo(34, WelcomeMetrics.Get(600, 600).TitleSize);
	}

	[TestMethod]
	public void TheLineUnderTheTitleStaysBetween15And24()
	{
		Assert.AreEqual(15, WelcomeMetrics.Get(360, 640).SubtitleSize);
		Assert.AreEqual(20, WelcomeMetrics.Get(1366, 768).SubtitleSize);
		Assert.AreEqual(24, WelcomeMetrics.Get(3440, 1440).SubtitleSize);
	}
}
