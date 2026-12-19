using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// Text sizes of an event drawn full size, from the size of the stage. Follows the approved mockup.
/// </summary>
public sealed record StageMetrics(
	double Width,
	double NameSize,
	double DaysSize,
	double ClassicDaysSize,
	double TimeSize,
	double Unit,
	double CardUnit,
	double UnitGap,
	double CardGap,
	double SleepsSize,
	double SideMargin)
{
	public const double CaptionSize = 14;

	public static StageMetrics Get(double width, double height)
	{
		var size = StageSize.Get(width, height);
		var isNarrow = size == StageSizeClass.Narrow;
		var isShort = size == StageSizeClass.Short;
		var isWide = size is StageSizeClass.Wide or StageSizeClass.VeryWide;

		var unit = isShort ? 6 : Clamp(5, Math.Min(0.009 * width, 0.015 * height), 18);
		var cardUnit = isWide ? Clamp(8, Math.Min(0.013 * width, 0.022 * height), 30) : unit;

		return new StageMetrics(
			Width: width,
			NameSize: isNarrow ? 32 : Clamp(24, Math.Min(0.04 * width, 0.07 * height), 76),
			DaysSize: isNarrow ? 124 : Clamp(70, Math.Min(0.17 * width, 0.32 * height), 340),
			ClassicDaysSize: isNarrow ? 110 : isShort ? 90 : Clamp(70, Math.Min(0.14 * width, 0.24 * height), 260),
			TimeSize: Clamp(16, Math.Min(0.022 * width, 0.04 * height), 40),
			Unit: unit,
			CardUnit: cardUnit,
			UnitGap: isNarrow ? 6 : 1.1 * unit,
			CardGap: isNarrow ? 6 : 1.1 * cardUnit,
			SleepsSize: isNarrow || isShort ? 44 : 7 * unit,
			SideMargin: (isNarrow ? 0.07 : 0.05) * width);
	}

	public double UnitWidth(double unit) => Math.Min(13 * unit, 0.195 * Width);

	public double UnitNumberSize(double unit) => 5.4 * unit;

	public double RingNumberSize(double unit) => 4 * unit;

	public double UnitLabelSize(double unit) => Clamp(12, 1.4 * unit, 22);

	public double SleepsMaxWidth => Math.Min(62 * Unit, Width - 2 * SideMargin);

	public double TagSize => Clamp(16, 1.8 * Unit, 30);

	/// <summary>
	/// Days on a preview tile: 24 on the smallest tile, growing with it up to 56.
	/// </summary>
	public static double TileDaysSize(double width, double height) => Math.Round(Clamp(24, Math.Min(0.16 * width, 0.3 * height), 56));

	public static double TileNameSize(double width) => Math.Round(Clamp(12, 0.065 * width, 18));

	private static double Clamp(double min, double value, double max) => Math.Max(min, Math.Min(value, max));
}
