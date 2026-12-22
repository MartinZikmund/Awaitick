using Awaitick.Core.Models;
using Awaitick.Core.Models.Presets;

namespace Awaitick.Views.Home;

/// <summary>
/// The ideas of the welcome page as tiles. Holidays count down to their next day; the others show a glyph.
/// </summary>
internal sealed class WelcomeIdeaTiles
{
	private readonly Dictionary<CountdownViewModel, WelcomeIdea> _ideas = new();

	public WelcomeIdeaTiles(DateTimeOffset now)
	{
		foreach (var idea in WelcomeIdeas.Get(now))
		{
			var model = idea.Preset.Create();
			model.Id = $"idea-{idea.Preset.Key}";
			CountdownViewModel tile = new(model, null) { IdeaGlyph = (idea.Preset as PersonalEventPreset)?.Glyph, CountsCalendarDays = true };
			_ideas[tile] = idea;
			Tiles.Add(tile);
		}
	}

	public List<CountdownViewModel> Tiles { get; } = new();

	/// <summary>
	/// The photo behind the welcome text: the soonest holiday, so it changes with the season.
	/// </summary>
	public CountdownViewModel? Backdrop => Tiles.FirstOrDefault(t => _ideas[t].Date is not null);

	public WelcomeIdea? IdeaOf(CountdownViewModel tile) => _ideas.GetValueOrDefault(tile);

	public void Tick()
	{
		foreach (var tile in Tiles)
		{
			tile.UpdateBindings();
		}
	}
}
