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
	/// When the celebration ends. Repeating events use the rollover rule; one-offs, and the last date of a series, last 24 hours.
	/// Walks the series, so work it out once and keep it.
	/// </summary>
	public static DateTimeOffset GetEnd(EventCountdown countdown, TimeZoneInfo? zone = null)
	{
		ArgumentNullException.ThrowIfNull(countdown);

		DateTimeOffset? repeatingEnd = countdown is { Recurrence: { } rule, SeriesStart: { } seriesStart }
			? new RecurrenceCalculator(zone ?? TimeZoneInfo.Local).GetCelebrationEnd(rule, seriesStart, countdown.CelebrationMinutes, countdown.TargetDateTime)
			: null;
		return repeatingEnd ?? countdown.TargetDateTime + OneOffDuration;
	}

	public static CelebrationInfo Get(EventCountdown countdown, DateTimeOffset now, TimeZoneInfo? zone = null) =>
		Get(countdown.TargetDateTime, GetEnd(countdown, zone), now);

	/// <param name="until">From <see cref="GetEnd"/>.</param>
	public static CelebrationInfo Get(DateTimeOffset target, DateTimeOffset until, DateTimeOffset now) =>
		now < target ? CelebrationInfo.NotYet : new(true, now < until, until, now - target);
}
