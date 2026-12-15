using System.Globalization;
using Awaitick.Core.Models.Recurrence;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Describes a recurrence in plain language, e.g. "Every 2 weeks on Tuesday and Thursday, 10 times".
/// </summary>
public sealed class RecurrenceSummaryFormatter
{
	private static readonly Lazy<RecurrenceSummaryFormatter> _current =
		new(() => new RecurrenceSummaryFormatter(Ioc.Default.GetRequiredService<IStringLocalizer>()));

	private static readonly DayOfWeek[] _mondayFirst =
	[
		DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
		DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
	];

	private readonly IStringLocalizer _localizer;
	private readonly CultureInfo? _culture;

	/// <param name="culture">Used for dates and numbers; the current UI culture when null.</param>
	public RecurrenceSummaryFormatter(IStringLocalizer localizer, CultureInfo? culture = null)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_culture = culture;
	}

	/// <summary>
	/// The app-wide instance, for code that has no dependency injection at hand.
	/// </summary>
	public static RecurrenceSummaryFormatter Current => _current.Value;

	private CultureInfo Culture => _culture ?? CultureInfo.CurrentUICulture;

	public string Format(RecurrenceRule rule, DateTimeOffset seriesStart)
	{
		ArgumentNullException.ThrowIfNull(rule);

		var pattern = FormatPattern(rule, seriesStart.DateTime);
		var end = rule.EndKind switch
		{
			RecurrenceEndKind.Count when rule.Count is { } count => Plural("Recurrence_End_Count", count),
			RecurrenceEndKind.Until when rule.Until is { } until => Get("Recurrence_End_Until", until.ToString(Get("Recurrence_Date_Format"), Culture)),
			_ => null,
		};

		return end is null ? pattern : Get("Recurrence_With_End", pattern, end);
	}

	public string GetCalculatedDateName(CalculatedDate date) => Get($"CalculatedDate_{date}");

	/// <summary>
	/// "third Friday", "last Friday".
	/// </summary>
	public string GetOrdinalWeekday(int ordinal, DayOfWeek day) =>
		Get($"Recurrence_Nth_{(ordinal == RecurrenceRule.LastWeekdayOrdinal ? "Last" : ordinal.ToString(CultureInfo.InvariantCulture))}_{day}");

	/// <summary>
	/// "March 3" or "3. března", as the culture writes a day of the year.
	/// </summary>
	public string FormatMonthDay(DateTime date) => date.ToString("M", Culture);

	/// <summary>
	/// A short date for the list of upcoming occurrences, e.g. "Fri, Dec 24, 2027".
	/// </summary>
	public string FormatOccurrence(DateTimeOffset occurrence) => occurrence.ToString(Get("Recurrence_Occurrence_Format"), Culture);

	private string FormatPattern(RecurrenceRule rule, DateTime localStart)
	{
		if (rule.CalculatedDate is { } calculatedDate)
		{
			return $"{Plural("Recurrence_Every_Year", rule.Interval)} {Get($"CalculatedDate_On_{calculatedDate}")}";
		}

		switch (rule.Frequency)
		{
			case RecurrenceFrequency.Daily:
				return Plural("Recurrence_Every_Day", rule.Interval);

			case RecurrenceFrequency.Weekly:
				var days = rule.DaysOfWeek.Count > 0
					? _mondayFirst.Where(rule.DaysOfWeek.Contains).ToArray()
					: [localStart.DayOfWeek];
				if (rule.Interval == 1 && IsWorkWeek(days))
				{
					return Get("Recurrence_Weekdays");
				}

				return $"{Plural("Recurrence_Every_Week", rule.Interval)} {FormatDays(days)}";

			case RecurrenceFrequency.Monthly:
				var every = Plural("Recurrence_Every_Month", rule.Interval);
				return rule.MonthlyMode == MonthlyRecurrenceMode.NthWeekday && rule.DaysOfWeek.Count > 0
					? $"{every} {Get("Recurrence_Monthly_Nth", GetOrdinalWeekday(rule.WeekdayOrdinal, rule.DaysOfWeek[0]))}"
					: $"{every} {Get("Recurrence_Monthly_Day", localStart.Day)}";

			default:
				return $"{Plural("Recurrence_Every_Year", rule.Interval)} {Get("Recurrence_Yearly_On", FormatMonthDay(localStart))}";
		}
	}

	// "on Monday, Wednesday and Sunday": only the first day carries the preposition.
	private string FormatDays(DayOfWeek[] days)
	{
		var names = days
			.Select((day, index) => Get(index == 0 ? $"Recurrence_Weekday_On_{day}" : $"Recurrence_Weekday_{day}"))
			.ToArray();

		return names.Length == 1
			? names[0]
			: Get("Recurrence_List_And", string.Join(", ", names[..^1]), names[^1]);
	}

	private static bool IsWorkWeek(DayOfWeek[] days) =>
		days.Length == 5 && !days.Contains(DayOfWeek.Saturday) && !days.Contains(DayOfWeek.Sunday);

	// Three forms cover the languages we ship: 1, 2-4, and the rest (Czech needs all three).
	private string Plural(string keyPrefix, int number)
	{
		var form = number switch
		{
			1 => "One",
			>= 2 and <= 4 => "Few",
			_ => "Many",
		};

		return Get($"{keyPrefix}_{form}", number);
	}

	private string Get(string key, params object[] arguments)
	{
		var text = _localizer[key];
		if (text.ResourceNotFound)
		{
			return $"??{key}??";
		}

		return arguments.Length == 0 ? text.Value : string.Format(Culture, text.Value, arguments);
	}
}
