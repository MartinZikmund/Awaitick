namespace Awaitick.Core.Models.Presets;

/// <param name="Date">When the idea comes next; null for ideas the person dates themselves.</param>
public sealed record WelcomeIdea(EventPreset Preset, DateTimeOffset? Date);

/// <summary>
/// What the welcome page suggests: a birthday, a trip, then the next few general and religious holidays.
/// </summary>
public static class WelcomeIdeas
{
	private const int HolidayCount = 4;

	public static IReadOnlyList<WelcomeIdea> Get(DateTimeOffset now)
	{
		var holidays = EventPresets.Presets
			.Where(p => p.Category != EventCategory.NationalHoliday)
			.Select(p => new WelcomeIdea(p, p.NextDate(now)))
			.OrderBy(i => i.Date)
			.Take(HolidayCount);

		return EventPresets.Personal
			.Select(p => new WelcomeIdea(p, null))
			.Concat(holidays)
			.ToList();
	}
}
