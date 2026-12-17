using Awaitick.Core.Models;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Services.ScheduledNotification;

/// <summary>
/// Decides which times an event gets notifications for. The index of a time is its slot.
/// </summary>
public static class NotificationOccurrencePlanner
{
	/// <summary>
	/// True when the event has anything left to notify about.
	/// </summary>
	public static bool HasUpcoming(EventCountdown countdown) => GetTimes(countdown).Count > 0;

	public static IReadOnlyList<DateTimeOffset> GetTimes(EventCountdown countdown) =>
		GetTimes(countdown, DateTimeOffset.Now, TimeZoneInfo.Local);

	public static IReadOnlyList<DateTimeOffset> GetTimes(EventCountdown countdown, DateTimeOffset now, TimeZoneInfo timeZone)
	{
		ArgumentNullException.ThrowIfNull(countdown);

		var earliest = now.AddSeconds(NotificationConstants.MinimumFutureSecondsForScheduling);

		// Planned from the rule, not from TargetDateTime: that may be stale if the app has not run for a while.
		if (countdown is { Recurrence: { } rule, SeriesStart: { } seriesStart })
		{
			return new RecurrenceCalculator(timeZone)
				.GetOccurrences(rule, seriesStart, earliest)
				.Where(occurrence => occurrence > earliest)
				.Take(NotificationConstants.RecurringLookAheadCount)
				.ToArray();
		}

		return countdown.TargetDateTime > earliest ? [countdown.TargetDateTime] : [];
	}
}
