using Awaitick.Core.Models.Recurrence;
using Windows.UI;

namespace Awaitick.Core.Models.Presets;

/// <summary>
/// An idea without a date, like a birthday or a trip: it fills in the name and photo, and the person picks the day.
/// </summary>
public class PersonalEventPreset : EventPreset
{
	private readonly bool _repeatsYearly;

	public PersonalEventPreset(string eventPresetKey, string photo, string glyph, bool repeatsYearly)
		: base(EventCategory.PersonalMilestone, 0, eventPresetKey, TextTheme.Light, backgroundColor: Color.FromArgb(255, 20, 20, 30), photo: photo)
	{
		Glyph = glyph;
		_repeatsYearly = repeatsYearly;
	}

	/// <summary>
	/// Shown where a holiday shows its days left.
	/// </summary>
	public string Glyph { get; }

	protected override bool CanRepeat => _repeatsYearly;

	// Tomorrow is only a start; the editor opens on When.
	protected override DateTimeOffset GetTargetDate(DateTimeOffset now) => new(now.Date.AddDays(1), now.Offset);
}
