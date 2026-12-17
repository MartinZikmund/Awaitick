namespace Awaitick.Core.Services.Home;

/// <summary>
/// Where the previews, dots and buttons of the home page go, and the space they take from the event's text.
/// Follows the approved mockup.
/// </summary>
public sealed record HomeMetrics(
	StageSizeClass Size,
	bool HasSideStrip,
	double TileWidth,
	double TileHeight,
	double TileGap,
	Thickness StripPadding,
	double StripExtent,
	Thickness PreviewsInset,
	Thickness DotsInset,
	Thickness SoloInset,
	bool CentresEventButtons,
	double EventButtonsBottom,
	double SoloEventButtonsBottom)
{
	private const double SideStripWidth = 172;
	private const double DotsWidth = 48;
	private const double EventButtonsHeight = 40;

	/// <param name="topBarBottom">Where the buttons at the top end; text stays below it.</param>
	public static HomeMetrics Get(double width, double height, double topBarBottom)
	{
		var size = StageSize.Get(width, height);
		switch (size)
		{
			case StageSizeClass.Narrow:
				return new HomeMetrics(
					size,
					HasSideStrip: false,
					TileWidth: Math.Max(100, Math.Round(0.3 * (width - 28))),
					TileHeight: 104,
					TileGap: 8,
					StripPadding: new Thickness(14, 10, 14, 18),
					StripExtent: 132,
					PreviewsInset: new Thickness(0, topBarBottom, 0, 126),
					DotsInset: new Thickness(0, topBarBottom, 0, 104),
					SoloInset: new Thickness(0, topBarBottom, 0, 70),
					CentresEventButtons: true,
					EventButtonsBottom: 56,
					SoloEventButtonsBottom: 22);
			case StageSizeClass.Short:
				return new HomeMetrics(
					size,
					HasSideStrip: true,
					TileWidth: SideStripWidth - 32,
					TileHeight: 78,
					TileGap: 8,
					StripPadding: new Thickness(16, topBarBottom + 4, 16, 14),
					StripExtent: SideStripWidth,
					PreviewsInset: new Thickness(0, topBarBottom, SideStripWidth, 0),
					DotsInset: new Thickness(0, topBarBottom, DotsWidth, 0),
					SoloInset: new Thickness(0, topBarBottom, 0, 0),
					CentresEventButtons: false,
					EventButtonsBottom: 18,
					SoloEventButtonsBottom: 18);
			default:
				var tileHeight = Math.Round(Math.Min(0.2 * height, 150));
				var strip = 16 + tileHeight + 20;
				var buttons = 18 + EventButtonsHeight;
				return new HomeMetrics(
					size,
					HasSideStrip: false,
					TileWidth: width >= 1600 ? 240 : 190,
					TileHeight: tileHeight,
					TileGap: 12,
					StripPadding: new Thickness(Math.Round(0.05 * width), 16, Math.Round(0.05 * width), 20),
					StripExtent: strip,
					PreviewsInset: new Thickness(0, topBarBottom, 0, strip + 16),
					DotsInset: new Thickness(0, topBarBottom, 0, buttons - 2),
					SoloInset: new Thickness(0, topBarBottom, 0, buttons - 2),
					CentresEventButtons: false,
					EventButtonsBottom: 18,
					SoloEventButtonsBottom: 18);
		}
	}

	public bool ShowsSort => Size != StageSizeClass.Narrow;

	public bool ShowsButtonLabels => Size != StageSizeClass.Narrow;
}
