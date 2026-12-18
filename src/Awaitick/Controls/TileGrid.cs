using Microsoft.UI.Xaml.Controls.Primitives;

namespace Awaitick.Controls;

internal static class TileGrid
{
	/// <summary>
	/// Sizes the cells of a grid of tiles and spaces the tiles by <paramref name="gap"/>.
	/// </summary>
	public static void Layout(GridView grid, double tileWidth, double tileHeight, double gap)
	{
		if (grid.ItemsPanelRoot is ItemsWrapGrid panel)
		{
			panel.ItemWidth = tileWidth + gap;
			panel.ItemHeight = tileHeight + gap;
		}

		foreach (var container in grid.ItemsPanelRoot?.Children.OfType<GridViewItem>() ?? Enumerable.Empty<GridViewItem>())
		{
			container.Margin = new Thickness(gap / 2);
		}
	}
}
