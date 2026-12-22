using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class HomeMetricsTests
{
	private const double TopBar = 54;

	[TestMethod]
	public void LaptopHasALowStripWithTilesAsInTheMockup()
	{
		var metrics = HomeMetrics.Get(1366, 768, TopBar);

		Assert.IsFalse(metrics.HasSideStrip);
		Assert.AreEqual(190, metrics.TileWidth);
		Assert.AreEqual(150, metrics.TileHeight);
		Assert.AreEqual(186, metrics.StripExtent);
		Assert.AreEqual(202, metrics.PreviewsInset.Bottom);
		Assert.AreEqual(TopBar, metrics.PreviewsInset.Top);
	}

	[TestMethod]
	public void LargeScreensGetWiderTiles()
	{
		Assert.AreEqual(240, HomeMetrics.Get(1920, 1080, TopBar).TileWidth);
	}

	[TestMethod]
	public void TilesGrowWithTheWindowHeight()
	{
		Assert.AreEqual(112, HomeMetrics.Get(1180, 560, TopBar).TileHeight);
	}

	[TestMethod]
	public void PhonesShowAboutThreeTiles()
	{
		var metrics = HomeMetrics.Get(390, 844, TopBar);

		Assert.IsFalse(metrics.HasSideStrip);
		Assert.AreEqual(104, metrics.TileHeight);
		Assert.IsTrue(metrics.TileWidth * 3 + 2 * metrics.TileGap < 390 - 28, "three fit");
		Assert.IsTrue(metrics.TileWidth * 4 + 3 * metrics.TileGap > 390 - 28, "the fourth peeks out");
		Assert.IsFalse(metrics.ShowsSort);
		Assert.IsTrue(metrics.CentresEventButtons);
	}

	[TestMethod]
	public void SmallPhonesKeepTheTileReadable()
	{
		Assert.IsTrue(HomeMetrics.Get(320, 640, TopBar).TileWidth >= 100);
	}

	[TestMethod]
	public void ShortWindowsHaveTheStripOnTheRight()
	{
		var metrics = HomeMetrics.Get(844, 390, TopBar);

		Assert.IsTrue(metrics.HasSideStrip);
		Assert.AreEqual(172, metrics.StripExtent);
		Assert.AreEqual(78, metrics.TileHeight);
		Assert.AreEqual(140, metrics.TileWidth);
		Assert.AreEqual(172, metrics.PreviewsInset.Right);
		Assert.AreEqual(0, metrics.PreviewsInset.Bottom);
		Assert.IsTrue(metrics.ShowsSort);
		Assert.IsFalse(metrics.CentresEventButtons);
	}

	[TestMethod]
	public void ASmallWindowCountsAsShort()
	{
		Assert.IsTrue(HomeMetrics.Get(640, 500, TopBar).HasSideStrip);
	}

	[TestMethod]
	public void DotsLeaveRoomForTheEventButtons()
	{
		var phone = HomeMetrics.Get(390, 844, TopBar);
		var wide = HomeMetrics.Get(1366, 768, TopBar);
		var low = HomeMetrics.Get(844, 390, TopBar);

		Assert.AreEqual(104, phone.DotsInset.Bottom);
		Assert.AreEqual(56, wide.DotsInset.Bottom);
		Assert.AreEqual(48, low.DotsInset.Right);
		Assert.AreEqual(0, low.DotsInset.Bottom);
	}

	[TestMethod]
	public void OneEventHasNoDots()
	{
		var phone = HomeMetrics.Get(390, 844, TopBar);

		Assert.AreEqual(70, phone.SoloInset.Bottom);
		Assert.AreEqual(0, HomeMetrics.Get(844, 390, TopBar).SoloInset.Right);
	}

	[TestMethod]
	public void EventButtonsSitAboveTheDotsOnPhones()
	{
		var phone = HomeMetrics.Get(390, 844, TopBar);

		Assert.AreEqual(56, phone.EventButtonsBottom);
		Assert.AreEqual(22, phone.SoloEventButtonsBottom);
		Assert.AreEqual(18, HomeMetrics.Get(1366, 768, TopBar).EventButtonsBottom);
	}
}
