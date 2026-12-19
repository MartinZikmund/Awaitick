namespace Awaitick.Core.Services.Home;

public enum StageSizeClass
{
	Narrow,
	Short,
	Medium,
	Wide,
	VeryWide,
}

public static class StageSize
{
	public static StageSizeClass Get(double width, double height)
	{
		if (width < 560)
		{
			return StageSizeClass.Narrow;
		}

		if (height <= 520)
		{
			return StageSizeClass.Short;
		}

		if (width <= 1000)
		{
			return StageSizeClass.Medium;
		}

		return width >= 2200 ? StageSizeClass.VeryWide : StageSizeClass.Wide;
	}

	public static bool HasSideStrip(StageSizeClass size) => size == StageSizeClass.Short;
}
