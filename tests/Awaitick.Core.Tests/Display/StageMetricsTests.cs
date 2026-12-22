using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class StageMetricsTests
{
	[TestMethod]
	public void FullHdFollowsTheMockup()
	{
		var metrics = StageMetrics.Get(1920, 1080);

		Assert.AreEqual(75.6, metrics.NameSize, 0.01);
		Assert.AreEqual(326.4, metrics.DaysSize, 0.01);
		Assert.AreEqual(259.2, metrics.ClassicDaysSize, 0.01);
		Assert.AreEqual(40, metrics.TimeSize, 0.01);
		Assert.AreEqual(16.2, metrics.Unit, 0.01);
		Assert.AreEqual(96, metrics.SideMargin, 0.01);
	}

	[TestMethod]
	public void CardsAndRingsAreLargerOnWideScreens()
	{
		var metrics = StageMetrics.Get(1920, 1080);

		Assert.AreEqual(23.76, metrics.CardUnit, 0.01);
		Assert.AreEqual(26.14, metrics.CardGap, 0.01);
		Assert.AreEqual(308.88, metrics.UnitWidth(metrics.CardUnit), 0.01);
	}

	[TestMethod]
	public void HugeScreensStopAtTheLargestSizes()
	{
		var metrics = StageMetrics.Get(3440, 1440);

		Assert.AreEqual(76, metrics.NameSize);
		Assert.AreEqual(340, metrics.DaysSize);
		Assert.AreEqual(18, metrics.Unit);
		Assert.AreEqual(30, metrics.CardUnit);
	}

	[TestMethod]
	public void SmallPhonesUseFixedSizes()
	{
		var metrics = StageMetrics.Get(360, 640);

		Assert.AreEqual(32, metrics.NameSize);
		Assert.AreEqual(124, metrics.DaysSize);
		Assert.AreEqual(110, metrics.ClassicDaysSize);
		Assert.AreEqual(44, metrics.SleepsSize);
		Assert.AreEqual(5, metrics.Unit);
		Assert.AreEqual(6, metrics.UnitGap);
		Assert.AreEqual(25.2, metrics.SideMargin, 0.01);
	}

	[TestMethod]
	public void ShortWindowsUseASmallUnit()
	{
		var metrics = StageMetrics.Get(844, 390);

		Assert.AreEqual(6, metrics.Unit);
		Assert.AreEqual(6, metrics.CardUnit);
		Assert.AreEqual(90, metrics.ClassicDaysSize);
		Assert.AreEqual(124.8, metrics.DaysSize, 0.01);
		Assert.AreEqual(44, metrics.SleepsSize);
	}

	[TestMethod]
	public void UnitCellsNeverTakeMoreThanAFifthOfTheWidth()
	{
		var metrics = StageMetrics.Get(360, 640);

		Assert.AreEqual(65, metrics.UnitWidth(metrics.Unit), 0.01);
		Assert.IsTrue(4 * metrics.UnitWidth(18) + 3 * metrics.UnitGap <= 360 - 2 * metrics.SideMargin);
	}

	[TestMethod]
	[DataRow(5, 12)]
	[DataRow(10, 14)]
	[DataRow(18, 22)]
	[DataRow(30, 22)]
	public void UnitLabelsStayReadable(double unit, double expected) =>
		Assert.AreEqual(expected, StageMetrics.Get(1366, 768).UnitLabelSize(unit), 0.01);

	[TestMethod]
	public void SizesGrowWithTheWindow()
	{
		var small = StageMetrics.Get(1366, 768);
		var large = StageMetrics.Get(1920, 1080);

		Assert.IsTrue(small.DaysSize < large.DaysSize);
		Assert.IsTrue(small.NameSize < large.NameSize);
		Assert.IsTrue(small.Unit < large.Unit);
	}

	[TestMethod]
	[DataRow(100, 104, 24, 12)]
	[DataRow(190, 150, 30, 12)]
	[DataRow(240, 150, 38, 16)]
	[DataRow(420, 260, 56, 18)]
	public void TilesScaleTheirText(double width, double height, double days, double name)
	{
		Assert.AreEqual(days, StageMetrics.TileDaysSize(width, height));
		Assert.AreEqual(name, StageMetrics.TileNameSize(width));
	}
}
