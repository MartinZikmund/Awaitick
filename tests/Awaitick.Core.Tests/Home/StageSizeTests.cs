using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class StageSizeTests
{
	[TestMethod]
	[DataRow(360, 640, StageSizeClass.Narrow)]
	[DataRow(390, 844, StageSizeClass.Narrow)]
	[DataRow(844, 390, StageSizeClass.Short)]
	[DataRow(640, 500, StageSizeClass.Short)]
	[DataRow(820, 1180, StageSizeClass.Medium)]
	[DataRow(1180, 820, StageSizeClass.Wide)]
	[DataRow(1366, 768, StageSizeClass.Wide)]
	[DataRow(1920, 1080, StageSizeClass.Wide)]
	[DataRow(3440, 1440, StageSizeClass.VeryWide)]
	public void SizesFallIntoTheirClass(double width, double height, StageSizeClass expected)
	{
		Assert.AreEqual(expected, StageSize.Get(width, height));
	}

	[TestMethod]
	public void OnlyShortWindowsHaveTheSideStrip()
	{
		foreach (var size in Enum.GetValues<StageSizeClass>())
		{
			Assert.AreEqual(size == StageSizeClass.Short, StageSize.HasSideStrip(size));
		}
	}
}
