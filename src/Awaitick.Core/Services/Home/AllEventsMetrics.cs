namespace Awaitick.Core.Services.Home;

/// <summary>
/// The tiles of the All events grid: they fill the width and grow with it, from 170 to 420 wide.
/// </summary>
public sealed record AllEventsMetrics(int Columns, double TileWidth, double TileHeight, double Margin, double Gap)
{
	private const double Gap12 = 12;
	private const double MinTile = 170;
	private const double MaxTile = 420;

	// Phones fit two columns even where that is a little under the usual minimum.
	private const double MinTileWhenTwoColumns = 150;

	public static AllEventsMetrics Get(double width)
	{
		var margin = width < 560 ? 12 : 24;
		var content = Math.Max(0, width - 2 * margin);
		var wanted = Math.Clamp(0.2 * content, MinTile, MaxTile);

		var columns = Math.Max(1, (int)Math.Round((content + Gap12) / (wanted + Gap12)));
		while (columns > 1 && TileFor(content, columns) < (columns == 2 ? MinTileWhenTwoColumns : MinTile))
		{
			columns--;
		}

		while (TileFor(content, columns) > MaxTile)
		{
			columns++;
		}

		var tile = Math.Floor(TileFor(content, columns));
		return new AllEventsMetrics(columns, tile, Math.Round(Math.Clamp(0.65 * tile, 110, 260)), margin, Gap12);
	}

	private static double TileFor(double content, int columns) => (content - (columns - 1) * Gap12) / columns;
}
