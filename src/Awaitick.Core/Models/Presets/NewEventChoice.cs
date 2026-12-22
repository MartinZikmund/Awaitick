using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Models.Presets;

/// <param name="DaysLeft">Whole days until the next time it comes; null for ideas the person dates themselves.</param>
public sealed record NewEventChoice(EventPreset Preset, int? DaysLeft)
{
	/// <summary>
	/// The presets with their days left, soonest first.
	/// </summary>
	public static List<NewEventChoice> SoonestFirst(IEnumerable<EventPreset> presets, TimeProvider time)
	{
		var now = time.GetLocalNow();
		return presets
			.Select(p => new NewEventChoice(p, SleepCounter.Count(now, p.NextDate(now), time.LocalTimeZone)))
			.OrderBy(c => c.DaysLeft)
			.ToList();
	}
}
