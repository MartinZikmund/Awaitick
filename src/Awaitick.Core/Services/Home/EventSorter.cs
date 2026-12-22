using System.Globalization;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Services.Home;

public static class EventSorter
{
	private static readonly TimeSpan FinishedAfter = TimeSpan.FromHours(24);

	public static IReadOnlyList<EventCountdown> Sort(IEnumerable<EventCountdown> events, EventSort sort, DateTimeOffset now, TimeZoneInfo timeZone, CultureInfo culture)
	{
		ArgumentNullException.ThrowIfNull(events);
		ArgumentNullException.ThrowIfNull(sort);
		ArgumentNullException.ThrowIfNull(timeZone);
		ArgumentNullException.ThrowIfNull(culture);

		switch (sort.Key)
		{
			case EventSortKey.Name:
				return Order(events, e => e.Name, StringComparer.Create(culture, ignoreCase: true), sort.Descending);
			case EventSortKey.MyOrder:
				return events
					.OrderBy(e => e.MyOrder is null)
					.ThenBy(e => e.MyOrder ?? 0)
					.ThenBy(e => e.TargetDateTime)
					.ToList();
			default:
				var finished = events.ToLookup(e => IsFinished(e, now, timeZone));
				return Order(finished[false], e => e.TargetDateTime, Comparer<DateTimeOffset>.Default, sort.Descending)
					.Concat(Order(finished[true], e => e.TargetDateTime, Comparer<DateTimeOffset>.Default, sort.Descending))
					.ToList();
		}
	}

	private static IReadOnlyList<EventCountdown> Order<TKey>(IEnumerable<EventCountdown> events, Func<EventCountdown, TKey> key, IComparer<TKey> comparer, bool descending) =>
		(descending ? events.OrderByDescending(key, comparer) : events.OrderBy(key, comparer)).ToList();

	private static bool IsFinished(EventCountdown countdown, DateTimeOffset now, TimeZoneInfo timeZone)
	{
		if (countdown.TargetDateTime + FinishedAfter >= now)
		{
			return false;
		}

		if (countdown.Recurrence is null || countdown.SeriesStart is null)
		{
			return true;
		}

		RecurrenceCalculator calculator = new(timeZone);
		var after = countdown.TargetDateTime.AddMinutes(1);
		return !calculator.GetOccurrences(countdown.Recurrence, countdown.SeriesStart.Value, after).Any();
	}
}
