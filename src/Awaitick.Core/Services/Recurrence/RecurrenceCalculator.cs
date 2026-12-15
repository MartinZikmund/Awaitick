using Awaitick.Core.Models.Recurrence;

namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Works out when a repeating event happens. Pure: the time zone and "now" come from the caller.
/// </summary>
public sealed class RecurrenceCalculator
{
	// Keeps never-ending series from running into DateTime.MaxValue.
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

		var localStart = TrimToMinutes(seriesStart.DateTime);
		var skipBefore = GetSkipDate(from);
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
