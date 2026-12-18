using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class PickerMetricsTests
{
	[TestMethod]
	[DataRow(1366, 768, 6, 132)]
	[DataRow(1920, 1080, 8, 132)]
	[DataRow(390, 844, 2, 112)]
	[DataRow(360, 640, 2, 112)]
	[DataRow(844, 390, 5, 100)]
	[DataRow(640, 500, 3, 100)]
	public void TilesAreAboutTwoHundredWideAndFillTheWidth(int width, int height, int columns, double tileHeight)
	{
		var metrics = PickerMetrics.Get(width, height);

		Assert.AreEqual(columns, metrics.Columns);
		Assert.AreEqual(tileHeight, metrics.TileHeight);
		var used = metrics.Columns * metrics.TileWidth + (metrics.Columns - 1) * metrics.Gap;
		var content = width - 2 * metrics.Margin;
		Assert.IsTrue(used <= content && used > content - metrics.Columns, $"{used} of {content}");
	}

	[TestMethod]
	[DataRow(1366, 768)]
	[DataRow(390, 844)]
	[DataRow(844, 390)]
	public void TilesAreNeverNarrowerThanTheMockupAllows(int width, int height) =>
		Assert.IsGreaterThanOrEqualTo(150, PickerMetrics.Get(width, height).TileWidth);
}
