namespace Awaitick.Core.Services.Home;

public enum ProPanelPlacement
{
	/// <summary>Across the width at the bottom, the event above it.</summary>
	Sheet,

	/// <summary>Full height on the right, the event on the left.</summary>
	Column,
}

/// <summary>
/// Where the Get Pro panel goes, by the spec's size table and the approved mockup.
/// </summary>
public sealed record GetProMetrics(StageSizeClass Size, ProPanelPlacement Placement, double PanelWidth, double SheetHeight)
{
	private const double NarrowSheet = 0.63;
	private const double MediumSheet = 0.46;
	private const double ColumnWidth = 400;
	private const double VeryWideColumnWidth = 500;
	private const double ShortColumnWidth = 340;

	public static GetProMetrics Get(double width, double height)
	{
		var size = StageSize.Get(width, height);
		return size switch
		{
			StageSizeClass.Narrow => new(size, ProPanelPlacement.Sheet, double.NaN, Math.Round(NarrowSheet * height)),
			StageSizeClass.Medium => new(size, ProPanelPlacement.Sheet, double.NaN, Math.Round(MediumSheet * height)),
			StageSizeClass.Short => new(size, ProPanelPlacement.Column, Math.Min(ShortColumnWidth, 0.5 * width), height),
			StageSizeClass.VeryWide => new(size, ProPanelPlacement.Column, VeryWideColumnWidth, height),
			_ => new(size, ProPanelPlacement.Column, ColumnWidth, height),
		};
	}

	/// <summary>
	/// The space the event's text keeps clear of: the panel and the buttons at the top.
	/// </summary>
	public Thickness ContentInset(double topBarBottom) => Placement == ProPanelPlacement.Sheet
		? new Thickness(0, topBarBottom, 0, SheetHeight)
		: new Thickness(0, topBarBottom, PanelWidth, 0);
}
