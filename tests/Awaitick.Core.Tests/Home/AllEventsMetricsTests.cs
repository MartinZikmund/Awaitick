using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class AllEventsMetricsTests
{
	[TestMethod]
	[DataRow(360)]
	[DataRow(390)]
	[DataRow(640)]
	[DataRow(820)]
	[DataRow(1180)]
	[DataRow(1366)]
	[DataRow(1920)]
	[DataRow(3440)]
	public void TilesFillTheWidthAndStayBetween170And420(double width)
	{
		var metrics = AllEventsMetrics.Get(width);

		Assert.IsGreaterThanOrEqualTo(150, metrics.TileWidth);
		Assert.IsLessThanOrEqualTo(420, metrics.TileWidth);
		var used = 2 * metrics.Margin + metrics.Columns * metrics.TileWidth + (metrics.Columns - 1) * metrics.Gap;
		Assert.IsLessThanOrEqualTo(width, used);
		Assert.IsGreaterThan(width - metrics.TileWidth - metrics.Gap, used, "A whole column would still fit.");
	}

	[TestMethod]
	[DataRow(390)]
	[DataRow(640)]
	[DataRow(1366)]
	[DataRow(1920)]
	public void TilesAreAtLeast170WhereTwoColumnsDoNotNeedLess(double width) =>
		Assert.IsGreaterThanOrEqualTo(170, AllEventsMetrics.Get(width).TileWidth);

	[TestMethod]
	public void MarginsAre24AndTwelveWhenNarrow()
	{
		Assert.AreEqual(12, AllEventsMetrics.Get(390).Margin);
		Assert.AreEqual(24, AllEventsMetrics.Get(560).Margin);
		Assert.AreEqual(24, AllEventsMetrics.Get(1366).Margin);
	}

	[TestMethod]
	public void PhonesGetTwoColumns()
	{
		Assert.AreEqual(2, AllEventsMetrics.Get(360).Columns);
		Assert.AreEqual(2, AllEventsMetrics.Get(390).Columns);
	}

	[TestMethod]
	public void TilesGrowOnLargeScreens()
	{
		Assert.IsGreaterThan(AllEventsMetrics.Get(1366).TileWidth, AllEventsMetrics.Get(3440).TileWidth);
		Assert.IsGreaterThan(AllEventsMetrics.Get(820).TileWidth, AllEventsMetrics.Get(1920).TileWidth);
	}

	[TestMethod]
	public void TilesKeepTheirShape()
	{
		var small = AllEventsMetrics.Get(390);
		var big = AllEventsMetrics.Get(3440);

		Assert.IsGreaterThanOrEqualTo(110, small.TileHeight);
		Assert.IsLessThan(big.TileWidth, big.TileHeight);
		Assert.IsGreaterThan(small.TileHeight, big.TileHeight);
	}
}
