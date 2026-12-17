using Awaitick.Core.Models;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Services.Display;

public sealed record CelebrationInfo(bool HasArrived, bool IsCelebrating, DateTimeOffset? Until, TimeSpan Since)
{
	public static CelebrationInfo NotYet { get; } = new(false, false, null, TimeSpan.Zero);
}

public static class CelebrationClock
{
	public static readonly TimeSpan OneOffDuration = TimeSpan.FromHours(24);

	/// <summary>
	/// Repeating events celebrate as long as the rollover service waits; one-offs, and the last date of a series, for 24 hours.
	/// </summary>
	public static CelebrationInfo Get(EventCountdown countdown, DateTimeOffset now, TimeZoneInfo? zone = null)
	{
		ArgumentNullException.ThrowIfNull(countdown);

		var target = countdown.TargetDateTime;
		if (now < target)
		{
			return CelebrationInfo.NotYet;
		}

		DateTimeOffset? repeatingEnd = countdown is { Recurrence: { } rule, SeriesStart: { } seriesStart }
			? new RecurrenceCalculator(zone ?? TimeZoneInfo.Local).GetCelebrationEnd(rule, seriesStart, countdown.CelebrationMinutes, target)
			: null;
		var until = repeatingEnd ?? target + OneOffDuration;
		return new(true, now < until, until, now - target);
	}
}
