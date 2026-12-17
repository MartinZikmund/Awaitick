using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// The "Custom..." repeat dialog: every N days/weeks/months/years, on which days, and when it ends.
/// </summary>
public partial class CustomRecurrenceViewModel : ObservableObject
{
	private const int EndNever = 0;
	private const int EndUntil = 1;
	private const int EndCount = 2;
	private const int MaxCount = 999;

	private readonly RecurrenceSummaryFormatter _formatter;
	private readonly IStringLocalizer _localizer;

	private DateTimeOffset _start;
	private DayOfWeek _nthDay;
	private int _nthOrdinal;

	public CustomRecurrenceViewModel(RecurrenceSummaryFormatter formatter, IStringLocalizer localizer)
	{
		_formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));

		Frequencies = Enum.GetValues<RecurrenceFrequency>()
			.Select(frequency => new FrequencyChoice(frequency))
			.ToArray();
		SelectedFrequency = Frequencies[1];
		UpdateFrequencyLabels();
	}

	public IReadOnlyList<FrequencyChoice> Frequencies { get; }

	[ObservableProperty]
	public partial double Interval { get; set; } = 1;

	[ObservableProperty]
	public partial FrequencyChoice SelectedFrequency { get; set; }

	[ObservableProperty]
	public partial bool Monday { get; set; }

	[ObservableProperty]
	public partial bool Tuesday { get; set; }

	[ObservableProperty]
	public partial bool Wednesday { get; set; }

	[ObservableProperty]
	public partial bool Thursday { get; set; }

	[ObservableProperty]
	public partial bool Friday { get; set; }

	[ObservableProperty]
	public partial bool Saturday { get; set; }

	[ObservableProperty]
	public partial bool Sunday { get; set; }

	/// <summary>
	/// 0 = on the day of the month, 1 = on the nth weekday.
	/// </summary>
	[ObservableProperty]
	public partial int MonthlyModeIndex { get; set; }

	/// <summary>
	/// 0 = never, 1 = on a date, 2 = after a number of times.
	/// </summary>
	[ObservableProperty]
	public partial int EndKindIndex { get; set; }

	[ObservableProperty]
	public partial DateTimeOffset UntilDate { get; set; }

	[ObservableProperty]
	public partial double Count { get; set; } = 10;

	[ObservableProperty]
	public partial string DayOfMonthLabel { get; private set; } = "";

	[ObservableProperty]
	public partial string NthWeekdayLabel { get; private set; } = "";

	public bool IsWeekly => SelectedFrequency.Frequency == RecurrenceFrequency.Weekly;

	public bool IsMonthly => SelectedFrequency.Frequency == RecurrenceFrequency.Monthly;

	public bool IsUntil => EndKindIndex == EndUntil;

	public bool IsCount => EndKindIndex == EndCount;

	public bool IsValid => !IsWeekly || SelectedDays().Count > 0;

	public string Summary => IsValid ? _formatter.Format(ToRule(), _start) : "";

	public void Load(RecurrenceRule? rule, DateTimeOffset start)
	{
		_start = start;
		_nthDay = start.DayOfWeek;
		_nthOrdinal = GetOrdinal(start);
		UntilDate = start.AddYears(1);

		if (rule is null)
		{
			SetDays([start.DayOfWeek]);
		}
		else
		{
			Interval = rule.Interval;
			SelectedFrequency = Frequencies.First(f => f.Frequency == rule.Frequency);
			SetDays(rule.Frequency == RecurrenceFrequency.Weekly && rule.DaysOfWeek.Count > 0 ? rule.DaysOfWeek : [start.DayOfWeek]);

			if (rule is { Frequency: RecurrenceFrequency.Monthly, MonthlyMode: MonthlyRecurrenceMode.NthWeekday, DaysOfWeek.Count: > 0 })
			{
				// Keep the weekday the rule names, even if the picked date has moved off it since.
				_nthDay = rule.DaysOfWeek[0];
				_nthOrdinal = rule.WeekdayOrdinal;
				MonthlyModeIndex = 1;
			}

			EndKindIndex = rule.EndKind switch
			{
				RecurrenceEndKind.Until => EndUntil,
				RecurrenceEndKind.Count => EndCount,
				_ => EndNever,
			};
			if (rule.Until is { } until)
			{
				UntilDate = new DateTimeOffset(until.ToDateTime(TimeOnly.MinValue), start.Offset);
			}

			if (rule.Count is { } count)
			{
				Count = count;
			}
		}

		DayOfMonthLabel = string.Format(_localizer["CustomRecurrence_OnDay"].Value, start.Day);
		NthWeekdayLabel = string.Format(_localizer["CustomRecurrence_OnThe"].Value, _formatter.GetOrdinalWeekday(_nthOrdinal, _nthDay));
		NotifyDerived();
	}

	public RecurrenceRule ToRule()
	{
		var frequency = SelectedFrequency.Frequency;
		var isNthWeekday = frequency == RecurrenceFrequency.Monthly && MonthlyModeIndex == 1;

		return new RecurrenceRule
		{
			Frequency = frequency,
			Interval = ToWholeNumber(Interval, RecurrenceRule.MaxInterval),
			DaysOfWeek = frequency == RecurrenceFrequency.Weekly ? SelectedDays() : isNthWeekday ? [_nthDay] : [],
			MonthlyMode = isNthWeekday ? MonthlyRecurrenceMode.NthWeekday : MonthlyRecurrenceMode.DayOfMonth,
			WeekdayOrdinal = isNthWeekday ? _nthOrdinal : 0,
			EndKind = EndKindIndex switch
			{
				EndUntil => RecurrenceEndKind.Until,
				EndCount => RecurrenceEndKind.Count,
				_ => RecurrenceEndKind.Never,
			},
			Until = IsUntil ? DateOnly.FromDateTime(UntilDate.Date) : null,
			Count = IsCount ? ToWholeNumber(Count, MaxCount) : null,
		};
	}

	protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);

		if (e.PropertyName is not (nameof(Summary) or nameof(IsValid) or nameof(IsWeekly) or nameof(IsMonthly) or nameof(IsUntil) or nameof(IsCount)))
		{
			NotifyDerived();
		}
	}

	partial void OnIntervalChanged(double value) => UpdateFrequencyLabels();

	private void UpdateFrequencyLabels()
	{
		foreach (var choice in Frequencies)
		{
			choice.Label = _localizer[$"CustomRecurrence_Unit_{choice.Frequency}_{PluralForm.Get(Interval)}"].Value;
		}
	}

	private void NotifyDerived()
	{
		base.OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(IsWeekly)));
		base.OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(IsMonthly)));
		base.OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(IsUntil)));
		base.OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(IsCount)));
		base.OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(IsValid)));
		base.OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(Summary)));
	}

	private List<DayOfWeek> SelectedDays()
	{
		List<DayOfWeek> days = new();
		void Add(bool selected, DayOfWeek day)
		{
			if (selected)
			{
				days.Add(day);
			}
		}

		Add(Monday, DayOfWeek.Monday);
		Add(Tuesday, DayOfWeek.Tuesday);
		Add(Wednesday, DayOfWeek.Wednesday);
		Add(Thursday, DayOfWeek.Thursday);
		Add(Friday, DayOfWeek.Friday);
		Add(Saturday, DayOfWeek.Saturday);
		Add(Sunday, DayOfWeek.Sunday);
		return days;
	}

	private void SetDays(IReadOnlyList<DayOfWeek> days)
	{
		Monday = days.Contains(DayOfWeek.Monday);
		Tuesday = days.Contains(DayOfWeek.Tuesday);
		Wednesday = days.Contains(DayOfWeek.Wednesday);
		Thursday = days.Contains(DayOfWeek.Thursday);
		Friday = days.Contains(DayOfWeek.Friday);
		Saturday = days.Contains(DayOfWeek.Saturday);
		Sunday = days.Contains(DayOfWeek.Sunday);
	}

	// The fifth Friday of a month is offered as "the last Friday": not every month has five.
	private static int GetOrdinal(DateTimeOffset date)
	{
		var ordinal = (date.Day - 1) / 7 + 1;
		return ordinal > 4 ? RecurrenceRule.LastWeekdayOrdinal : ordinal;
	}

	// An emptied NumberBox reports NaN.
	private static int ToWholeNumber(double value, int max) =>
		double.IsNaN(value) ? 1 : (int)Math.Clamp(Math.Round(value), 1, max);
}
