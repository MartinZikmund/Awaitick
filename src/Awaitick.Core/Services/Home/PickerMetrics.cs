namespace Awaitick.Core.Services.Home;

/// <summary>
/// The tiles of the first start's picker. Follows the approved mockup: about 200 wide, filling the width.
/// </summary>
public sealed record PickerMetrics(int Columns, double TileWidth, double TileHeight, double Margin, double Gap)
{
	private const double Gap10 = 10;

	public static PickerMetrics Get(double width, double height)
	{
		var margin = width < 560 ? 12 : 24;
		var content = Math.Max(0, width - 2 * margin);
		var isShort = height < 520 && width >= 560;
		var minimum = isShort ? 150 : Math.Min(200, 0.44 * content);
		var columns = Math.Max(1, (int)Math.Floor((content + Gap10) / (minimum + Gap10)));
		var tile = Math.Floor((content - (columns - 1) * Gap10) / columns);
		return new PickerMetrics(columns, tile, isShort ? 100 : width < 560 ? 112 : 132, margin, Gap10);
	}
}
