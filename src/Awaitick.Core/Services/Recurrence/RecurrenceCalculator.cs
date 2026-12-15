using Awaitick.Core.Models.Recurrence;

namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Works out when a repeating event happens. Pure: the time zone and "now" come from the caller.
/// </summary>
public sealed class RecurrenceCalculator
{
	// Keeps never-ending series from running into DateTime.MaxValue.
	/// <summary>
	/// Celebration length meaning "until the end of the day the event happens on".
	/// </summary>
	public const int RestOfDay = -1;

	public const int DefaultCelebrationMinutes = 1440;

	private const int MaxYear = 9000;

	private readonly TimeZoneInfo _timeZone;

	public RecurrenceCalculator(TimeZoneInfo timeZone)
	{
		_timeZone = timeZone ?? throw new ArgumentNullException(nameof(timeZone));
	}

	/// <summary>
	/// Occurrences at or after <paramref name="from"/>, in order.
	/// </summary>
	/// <remarks>
	/// The series keeps the wall-clock time of <paramref name="seriesStart"/> in the calculator's time zone,
	/// whatever offset the start was saved with.
	/// </remarks>
	public IEnumerable<DateTimeOffset> GetOccurrences(RecurrenceRule rule, DateTimeOffset seriesStart, DateTimeOffset from)
	{
		ArgumentNullException.ThrowIfNull(rule);

		var skipBefore = GetSkipDate(from);

		foreach (var local in EnumerateBounded(rule, TrimToMinutes(seriesStart.DateTime)))
		{
			// Far from the window: not worth a time zone conversion.
			if (local.Date < skipBefore)
			{
				continue;
			}

			var occurrence = ToDateTimeOffset(local);
			if (occurrence >= from)
			{
				yield return occurrence;
			}
		}
	}

	/// <summary>
	/// The occurrence the event should be showing at <paramref name="now"/>: the latest one while its celebration
	/// lasts, otherwise the next one. A finished series stays on its last occurrence.
	/// </summary>
	public DateTimeOffset ResolveCurrent(RecurrenceRule rule, DateTimeOffset seriesStart, int? celebrationMinutes, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(rule);

		var localStart = TrimToMinutes(seriesStart.DateTime);
		var skipBefore = GetSkipDate(now);
		DateTime? previousLocal = null;
		DateTimeOffset? next = null;

		foreach (var local in EnumerateBounded(rule, localStart))
		{
			if (local.Date < skipBefore)
			{
				previousLocal = local;
				continue;
			}

			var occurrence = ToDateTimeOffset(local);
			if (occurrence > now)
			{
				next = occurrence;
				break;
			}

			previousLocal = local;
		}

		if (previousLocal is null)
		{
			return next ?? ToDateTimeOffset(localStart);
		}

		var previous = ToDateTimeOffset(previousLocal.Value);
		if (next is null)
		{
			return previous;
		}

		return now < Earlier(GetCelebrationLimit(previous, celebrationMinutes), next.Value) ? previous : next.Value;
	}

	/// <summary>
	/// When the celebration of <paramref name="occurrence"/> ends and the countdown to the next one starts.
	/// Null when nothing follows: the celebration then stays.
	/// </summary>
	public DateTimeOffset? GetCelebrationEnd(RecurrenceRule rule, DateTimeOffset seriesStart, int? celebrationMinutes, DateTimeOffset occurrence)
	{
		foreach (var next in GetOccurrences(rule, seriesStart, occurrence))
		{
			if (next > occurrence)
			{
				return Earlier(GetCelebrationLimit(occurrence, celebrationMinutes), next);
			}
		}

		return null;
	}

	private DateTimeOffset GetCelebrationLimit(DateTimeOffset occurrence, int? celebrationMinutes) => celebrationMinutes switch
	{
		null => DateTimeOffset.MaxValue,
		RestOfDay => ToDateTimeOffset(TimeZoneInfo.ConvertTime(occurrence, _timeZone).Date.AddDays(1)),
		_ => occurrence.AddMinutes(Math.Max(0, celebrationMinutes.Value)),
	};

	private static DateTimeOffset Earlier(DateTimeOffset first, DateTimeOffset second) => first < second ? first : second;

	// Local occurrences from the series start, with "after N times" and "until" applied.
	private static IEnumerable<DateTime> EnumerateBounded(RecurrenceRule rule, DateTime localStart)
	{
		var index = 0;
		foreach (var local in EnumerateLocal(rule, localStart))
		{
			index++;
			if (rule.EndKind == RecurrenceEndKind.Count && index > rule.Count)
			{
				yield break;
			}

			if (rule.EndKind == RecurrenceEndKind.Until && DateOnly.FromDateTime(local) > rule.Until)
			{
				yield break;
			}

			yield return local;
		}
	}

	private static IEnumerable<DateTime> EnumerateLocal(RecurrenceRule rule, DateTime localStart)
	{
		var candidates = rule switch
		{
			{ CalculatedDate: { } calculatedDate } => EnumerateCalculated(calculatedDate, rule.Interval, localStart),
			{ Frequency: RecurrenceFrequency.Daily } => EnumerateDaily(rule.Interval, localStart),
			{ Frequency: RecurrenceFrequency.Weekly } => EnumerateWeekly(rule, localStart),
			{ Frequency: RecurrenceFrequency.Monthly, MonthlyMode: MonthlyRecurrenceMode.NthWeekday, DaysOfWeek.Count: > 0 } => EnumerateNthWeekday(rule, localStart),
			{ Frequency: RecurrenceFrequency.Monthly } => EnumerateMonths(rule.Interval, localStart),
			_ => EnumerateMonths(rule.Interval * 12, localStart),
		};

		return candidates.Where(c => c >= localStart);
	}

	private static IEnumerable<DateTime> EnumerateDaily(int interval, DateTime localStart)
	{
		for (var date = localStart; date.Year < MaxYear; date = date.AddDays(interval))
		{
			yield return date;
		}
	}

	private static IEnumerable<DateTime> EnumerateWeekly(RecurrenceRule rule, DateTime localStart)
	{
		var days = rule.DaysOfWeek.Count > 0 ? rule.DaysOfWeek : [localStart.DayOfWeek];
		var offsets = days.Select(MondayBasedIndex).Distinct().Order().ToArray();
		var weekStart = localStart.AddDays(-MondayBasedIndex(localStart.DayOfWeek));

		for (; weekStart.Year < MaxYear; weekStart = weekStart.AddDays(7 * rule.Interval))
		{
			foreach (var offset in offsets)
			{
				yield return weekStart.AddDays(offset);
			}
		}
	}

	// Same day each period; shorter months use their last day (so does 29 February in other years).
	private static IEnumerable<DateTime> EnumerateMonths(int monthInterval, DateTime localStart)
	{
		for (var step = 0; ; step += monthInterval)
		{
			var month = new DateTime(localStart.Year, localStart.Month, 1).AddMonths(step);
			if (month.Year >= MaxYear)
			{
				yield break;
			}

			var day = Math.Min(localStart.Day, DateTime.DaysInMonth(month.Year, month.Month));
			yield return new DateTime(month.Year, month.Month, day) + localStart.TimeOfDay;
		}
	}

	private static IEnumerable<DateTime> EnumerateNthWeekday(RecurrenceRule rule, DateTime localStart)
	{
		for (var step = 0; ; step += rule.Interval)
		{
			var month = new DateTime(localStart.Year, localStart.Month, 1).AddMonths(step);
			if (month.Year >= MaxYear)
			{
				yield break;
			}

			var date = CalculatedDates.NthWeekday(month.Year, month.Month, rule.DaysOfWeek[0], rule.WeekdayOrdinal);
			yield return date.ToDateTime(TimeOnly.FromTimeSpan(localStart.TimeOfDay));
		}
	}

	private static IEnumerable<DateTime> EnumerateCalculated(CalculatedDate calculatedDate, int interval, DateTime localStart)
	{
		for (var year = localStart.Year; year < MaxYear; year += interval)
		{
			yield return CalculatedDates.Get(calculatedDate, year).ToDateTime(TimeOnly.FromTimeSpan(localStart.TimeOfDay));
		}
	}

	private DateTimeOffset ToDateTimeOffset(DateTime local)
	{
		if (_timeZone.IsInvalidTime(local))
		{
			// The clocks jumped over this time: keep the instant it would have been, which lands after the gap.
			var offsetBeforeGap = _timeZone.GetUtcOffset(local.AddHours(-3));
			DateTimeOffset instant = new(DateTime.SpecifyKind(local - offsetBeforeGap, DateTimeKind.Utc));
			return TimeZoneInfo.ConvertTime(instant, _timeZone);
		}

		if (_timeZone.IsAmbiguousTime(local))
		{
			return new DateTimeOffset(local, _timeZone.GetAmbiguousTimeOffsets(local).Max());
		}

		return new DateTimeOffset(local, _timeZone.GetUtcOffset(local));
	}

	private DateTime GetSkipDate(DateTimeOffset from)
	{
		// Too close to the ends of the range to convert safely; nothing to skip there anyway.
		if (from.Year < 3 || from.Year >= MaxYear)
		{
			return DateTime.MinValue;
		}

		return TimeZoneInfo.ConvertTime(from, _timeZone).Date.AddDays(-2);
	}

	private static int MondayBasedIndex(DayOfWeek day) => ((int)day + 6) % 7;

	private static DateTime TrimToMinutes(DateTime value) =>
		new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified);
}
