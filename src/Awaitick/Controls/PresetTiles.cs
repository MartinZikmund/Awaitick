using Awaitick.Core.Models;
using Awaitick.Core.Models.Presets;

namespace Awaitick.Controls;

/// <summary>
/// The presets as tiles of the same look as the home page's, made once each.
/// </summary>
internal sealed class PresetTiles
{
	private readonly Dictionary<string, CountdownViewModel> _tiles = new();

	public CountdownViewModel Of(NewEventChoice choice)
	{
		if (!_tiles.TryGetValue(choice.Preset.Key, out var tile))
		{
			var model = choice.Preset.Create();
			model.Id = $"new-{choice.Preset.Key}";
			tile = new CountdownViewModel(model, null) { IdeaGlyph = (choice.Preset as PersonalEventPreset)?.Glyph, CountsCalendarDays = true };
			_tiles[choice.Preset.Key] = tile;
		}

		return tile;
	}
}
