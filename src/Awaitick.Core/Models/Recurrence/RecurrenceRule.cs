namespace Awaitick.Core.Models.Recurrence;

public sealed record RecurrenceRule
{
	public const int MinInterval = 1;
	public const int MaxInterval = 99;

	/// <summary>
	/// Ordinal meaning "the last one in the month".
	/// </summary>
	public const int LastWeekdayOrdinal = -1;

	public RecurrenceFrequency Frequency { get; init; }

	public int Interval { get; init; } = MinInterval;

	/// <summary>
	/// Weekly: the days it happens on (empty = the weekday of the series start).
	/// Monthly on the nth weekday: exactly one day.
	/// </summary>
	public IReadOnlyList<DayOfWeek> DaysOfWeek { get; init; } = [];

	public MonthlyRecurrenceMode MonthlyMode { get; init; }

	/// <summary>
	/// For <see cref="MonthlyRecurrenceMode.NthWeekday"/>: 1-4, or <see cref="LastWeekdayOrdinal"/>.
	/// </summary>
	public int WeekdayOrdinal { get; init; }

	/// <summary>
	/// When set, the event happens yearly on this calculated date.
	/// </summary>
	public CalculatedDate? CalculatedDate { get; init; }

	public RecurrenceEndKind EndKind { get; init; }

	/// <summary>
	/// Last local date an occurrence may fall on (inclusive).
	/// </summary>
	public DateOnly? Until { get; init; }

	/// <summary>
	/// Total number of occurrences, counted from the series start.
	/// </summary>
	public int? Count { get; init; }
}
