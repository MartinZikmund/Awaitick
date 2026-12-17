using System.Collections.ObjectModel;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// The Repeat and "Show celebration for" parts of the countdown editor.
/// </summary>
public partial class RecurrenceEditorViewModel : ObservableObject
{
	private const int UpcomingCount = 4;
	private const int GapLookAhead = 9;
	private const int MinutesPerHour = 60;
	private const int MinutesPerDay = 1440;

	private static readonly DayOfWeek[] _workWeek =
		[DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

	private readonly RecurrenceCalculator _calculator;
	private readonly RecurrenceSummaryFormatter _formatter;
	private readonly IStringLocalizer _localizer;
	private readonly TimeProvider _timeProvider;
	private readonly CelebrationChoice[] _allCelebrationChoices;
	private readonly CelebrationChoice _defaultCelebration;

	private DateTime _start;
	private RecurrenceRule? _customRule;
	private RepeatChoice? _choiceBeforeCustom;
	private bool _isLoading;

	// What the edited event had, to tell "renamed it" from "changed when it happens".
	private DateTime _loadedStart;
	private DateTimeOffset? _loadedSeriesStart;
	private RecurrenceRule? _loadedRule;
	private RepeatOption _loadedOption;
	private CelebrationChoice? _loadedCelebration;

	public RecurrenceEditorViewModel(
		RecurrenceCalculator calculator,
		RecurrenceSummaryFormatter formatter,
		IStringLocalizer localizer,
		TimeProvider timeProvider)
	{
		_calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
		_formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

		RepeatChoices = Enum.GetValues<RepeatOption>().Select(option => new RepeatChoice(option, "")).ToArray();
		SelectedRepeatChoice = RepeatChoices[0];

		CalculatedDateChoices = Enum.GetValues<CalculatedDate>()
			.Select(date => new CalculatedDateChoice(date, _formatter.GetCalculatedDateName(date)))
			.ToArray();

		_defaultCelebration = new(RecurrenceCalculator.DefaultCelebrationMinutes, Text("Celebration_OneDay"));
		_allCelebrationChoices =
		[
			new(MinutesPerHour, Text("Celebration_OneHour")),
			new(RecurrenceCalculator.RestOfDay, Text("Celebration_RestOfDay")),
			_defaultCelebration,
			new(3 * MinutesPerDay, Text("Celebration_ThreeDays")),
			new(7 * MinutesPerDay, Text("Celebration_OneWeek")),
			new(null, Text("Celebration_Custom"), IsCustom: true),
		];
		CelebrationChoices = new(_allCelebrationChoices);
		SelectedCelebration = _defaultCelebration;

		CelebrationUnits =
		[
			new(MinutesPerHour, "Celebration_Unit_Hours"),
			new(MinutesPerDay, "Celebration_Unit_Days"),
		];
		SelectedCelebrationUnit = CelebrationUnits[0];
		UpdateCelebrationUnitLabels();

		_start = TrimToMinutes(_timeProvider.GetLocalNow().DateTime);
		Refresh();
	}

	/// <summary>
	/// A user without Pro picked a repeating option. The choice has already been put back.
	/// </summary>
	public event EventHandler? ProRequired;

	/// <summary>
	/// The host should show the custom pattern dialog, then call <see cref="ApplyCustomRule"/> or <see cref="CancelCustom"/>.
	/// </summary>
	public event EventHandler? CustomRequested;

	public bool HasProLicense { get; set; }

	public IReadOnlyList<RepeatChoice> RepeatChoices { get; }

	[ObservableProperty]
	public partial RepeatChoice SelectedRepeatChoice { get; set; }

	public IReadOnlyList<CalculatedDateChoice> CalculatedDateChoices { get; }

	[ObservableProperty]
	public partial CalculatedDateChoice? SelectedCalculatedDate { get; set; }

	public ObservableCollection<CelebrationChoice> CelebrationChoices { get; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsCustomCelebration))]
	public partial CelebrationChoice SelectedCelebration { get; set; }

	[ObservableProperty]
	public partial double CustomCelebrationValue { get; set; } = 2;

	public IReadOnlyList<CelebrationUnit> CelebrationUnits { get; }

	[ObservableProperty]
	public partial CelebrationUnit SelectedCelebrationUnit { get; set; }

	[ObservableProperty]
	public partial string Summary { get; private set; } = "";

	[ObservableProperty]
	public partial IReadOnlyList<string> UpcomingOccurrences { get; private set; } = [];

	public bool IsRepeating => SelectedRepeatChoice.Option != RepeatOption.None;

	public bool IsMovingDate => SelectedRepeatChoice.Option == RepeatOption.MovingDate;

	public bool IsCustomRepeat => SelectedRepeatChoice.Option == RepeatOption.Custom;

	public bool IsCustomCelebration => SelectedCelebration.IsCustom;

	public bool HasUpcomingOccurrences => UpcomingOccurrences.Count > 0;

	/// <summary>
	/// The picked date and time, for the custom pattern dialog.
	/// </summary>
	public DateTimeOffset Start => ToOffset(_start);

	public RecurrenceRule? CustomRule => _customRule;

	public RecurrenceRule? CurrentRule => SelectedRepeatChoice.Option switch
	{
		RepeatOption.None => null,
		RepeatOption.Custom => _customRule,
		RepeatOption.MovingDate => SelectedCalculatedDate is { } choice
			? new RecurrenceRule { Frequency = RecurrenceFrequency.Yearly, CalculatedDate = choice.Date }
			: null,
		// Untouched, the loaded rule is kept as it was written (it may lack parts we would add).
		var option when option == _loadedOption && _loadedRule is not null && _start.Date == _loadedStart.Date => _loadedRule,
		var option => BuildSimpleRule(option, _start),
	};

	public void Load(EventCountdown countdown, bool hasProLicense)
	{
		ArgumentNullException.ThrowIfNull(countdown);

		_isLoading = true;
		try
		{
			HasProLicense = hasProLicense;
			_start = TrimToMinutes(TimeZoneInfo.ConvertTime(countdown.TargetDateTime, _timeProvider.LocalTimeZone).DateTime);
			_loadedStart = _start;
			_loadedRule = countdown.IsRecurring ? countdown.Recurrence : null;
			_loadedSeriesStart = _loadedRule is null ? null : countdown.SeriesStart;
			_loadedOption = GetOption(_loadedRule, _start);
			_customRule = _loadedOption == RepeatOption.Custom ? _loadedRule : null;

			if (_loadedRule?.CalculatedDate is { } calculatedDate && _loadedOption == RepeatOption.MovingDate)
			{
				SelectedCalculatedDate = CalculatedDateChoices.First(c => c.Date == calculatedDate);
			}

			SelectedRepeatChoice = RepeatChoices.First(c => c.Option == _loadedOption);
			LoadCelebration(_loadedRule is null ? null : countdown.CelebrationMinutes);
			_loadedCelebration = _loadedRule is null ? null : SelectedCelebration;
		}
		finally
		{
			_isLoading = false;
		}

		Refresh();
	}

	/// <summary>
	/// Takes the date and time from the editor's pickers.
	/// </summary>
	public void SetStart(DateTimeOffset date, TimeSpan time)
	{
		var start = date.Date + new TimeSpan(time.Hours, time.Minutes, 0);
		if (start != _start)
		{
			_start = start;
			Refresh();
		}
	}

	public void ApplyCustomRule(RecurrenceRule rule)
	{
		_customRule = rule ?? throw new ArgumentNullException(nameof(rule));
		_choiceBeforeCustom = null;
		Refresh();
	}

	public void CancelCustom()
	{
		var previous = _choiceBeforeCustom;
		_choiceBeforeCustom = null;
		if (previous is not null && previous != SelectedRepeatChoice)
		{
			_isLoading = true;
			SelectedRepeatChoice = previous;
			_isLoading = false;
		}

		Refresh();
	}

	/// <summary>
	/// Writes the repeat settings to the event. For a repeating event this also sets
	/// <see cref="EventCountdown.TargetDateTime"/> to the occurrence to count down to.
	/// </summary>
	public void ApplyTo(EventCountdown countdown)
	{
		ArgumentNullException.ThrowIfNull(countdown);

		if (CurrentRule is not { } rule)
		{
			countdown.Recurrence = null;
			countdown.SeriesStart = null;
			countdown.CelebrationMinutes = null;
			return;
		}

		var seriesStart = GetSeriesStart(rule);
		var celebrationMinutes = GetCelebrationMinutes();

		countdown.Recurrence = rule;
		countdown.SeriesStart = seriesStart;
		countdown.CelebrationMinutes = celebrationMinutes;
		countdown.TargetDateTime = _calculator.ResolveCurrent(rule, seriesStart, celebrationMinutes, _timeProvider.GetLocalNow());
	}

	[RelayCommand]
	private void EditCustom()
	{
		if (!HasProLicense)
		{
			ProRequired?.Invoke(this, EventArgs.Empty);
			return;
		}

		_choiceBeforeCustom = SelectedRepeatChoice;
		CustomRequested?.Invoke(this, EventArgs.Empty);
	}

	partial void OnSelectedRepeatChoiceChanged(RepeatChoice? oldValue, RepeatChoice newValue)
	{
		// A ComboBox pushes null while its items change; that is never a choice.
		if (newValue is null)
		{
			if (oldValue is not null)
			{
				SelectedRepeatChoice = oldValue;
			}

			return;
		}

		if (_isLoading || oldValue is null)
		{
			return;
		}

		// Repeating is Pro. An event that already repeats may keep, or go back to, the option it came with.
		if (!HasProLicense && newValue.Option != RepeatOption.None && !(newValue.Option == _loadedOption && _loadedRule is not null))
		{
			_isLoading = true;
			SelectedRepeatChoice = oldValue;
			_isLoading = false;
			ProRequired?.Invoke(this, EventArgs.Empty);
			return;
		}

		if (newValue.Option == RepeatOption.MovingDate && SelectedCalculatedDate is null)
		{
			SelectedCalculatedDate = CalculatedDateChoices[0];
		}

		Refresh();

		if (newValue.Option == RepeatOption.Custom)
		{
			_choiceBeforeCustom = oldValue;
			CustomRequested?.Invoke(this, EventArgs.Empty);
		}
	}

	partial void OnSelectedCalculatedDateChanged(CalculatedDateChoice? oldValue, CalculatedDateChoice? newValue)
	{
		if (_isLoading)
		{
			return;
		}

		// Swapping the date is a new pattern, which needs Pro like any other.
		if (!HasProLicense && oldValue is not null && newValue?.Date != _loadedRule?.CalculatedDate)
		{
			_isLoading = true;
			SelectedCalculatedDate = oldValue;
			_isLoading = false;
			ProRequired?.Invoke(this, EventArgs.Empty);
			return;
		}

		Refresh();
	}

	partial void OnSelectedCelebrationChanged(CelebrationChoice? oldValue, CelebrationChoice newValue)
	{
		if (newValue is null && oldValue is not null)
		{
			SelectedCelebration = oldValue;
		}
	}

	partial void OnCustomCelebrationValueChanged(double value) => UpdateCelebrationUnitLabels();

	private void UpdateCelebrationUnitLabels()
	{
		foreach (var unit in CelebrationUnits)
		{
			unit.Label = Text($"{unit.Key}_{PluralForm.Get(CustomCelebrationValue)}");
		}
	}

	partial void OnSelectedCelebrationUnitChanged(CelebrationUnit? oldValue, CelebrationUnit newValue)
	{
		if (newValue is null && oldValue is not null)
		{
			SelectedCelebrationUnit = oldValue;
		}
	}

	private void Refresh()
	{
		UpdateRepeatLabels();

		var rule = CurrentRule;
		if (rule is null)
		{
			Summary = "";
			UpcomingOccurrences = [];
		}
		else
		{
			var seriesStart = GetSeriesStart(rule);
			var upcoming = _calculator.GetOccurrences(rule, seriesStart, _timeProvider.GetLocalNow()).Take(UpcomingCount).ToArray();
			Summary = _formatter.Format(rule, seriesStart);
			UpcomingOccurrences = upcoming.Select(_formatter.FormatOccurrence).ToArray();
			UpdateCelebrationChoices(rule, seriesStart);
		}

		OnPropertyChanged(nameof(IsRepeating));
		OnPropertyChanged(nameof(IsMovingDate));
		OnPropertyChanged(nameof(IsCustomRepeat));
		OnPropertyChanged(nameof(HasUpcomingOccurrences));
		OnPropertyChanged(nameof(CurrentRule));
	}

	private void UpdateRepeatLabels()
	{
		var start = ToOffset(_start);
		var keepsLoadedRule = _loadedRule is not null && _loadedSeriesStart is not null && _start.Date == _loadedStart.Date;
		foreach (var choice in RepeatChoices)
		{
			choice.Label = choice.Option switch
			{
				RepeatOption.None => Text("Repeat_None"),
				RepeatOption.MovingDate => Text("Repeat_MovingDate"),
				RepeatOption.Custom => _customRule is not null && IsCustomRepeat ? _formatter.Format(_customRule, start) : Text("Repeat_Custom"),
				// A series on day 31 may be showing 30 April; it is still "day 31".
				var option when keepsLoadedRule && option == _loadedOption => _formatter.Format(_loadedRule!, _loadedSeriesStart!.Value),
				var option => _formatter.Format(BuildSimpleRule(option, _start), start),
			};
		}
	}

	// A celebration as long as the wait for the next occurrence would never show a countdown, so those are not offered.
	private void UpdateCelebrationChoices(RecurrenceRule rule, DateTimeOffset seriesStart)
	{
		var gapMinutes = GetShortestGapMinutes(rule, seriesStart);
		var allowed = _allCelebrationChoices
			// What the event was saved with always stays: opening the editor must never change it.
			.Where(c => c.IsCustom || c == _loadedCelebration ||
				(c.Minutes == RecurrenceCalculator.RestOfDay ? gapMinutes >= MinutesPerDay : c.Minutes < gapMinutes))
			.ToArray();

		if (!allowed.Contains(SelectedCelebration))
		{
			SelectedCelebration = allowed.LastOrDefault(c => !c.IsCustom) ?? allowed[^1];
		}

		for (var index = CelebrationChoices.Count - 1; index >= 0; index--)
		{
			if (!allowed.Contains(CelebrationChoices[index]))
			{
				CelebrationChoices.RemoveAt(index);
			}
		}

		for (var index = 0; index < allowed.Length; index++)
		{
			if (index >= CelebrationChoices.Count || CelebrationChoices[index] != allowed[index])
			{
				CelebrationChoices.Insert(index, allowed[index]);
			}
		}
	}

	// Looks a few occurrences ahead, as gaps can be uneven (Wednesday and Friday). Measured on the wall clock,
	// so a daily event still has a 24-hour gap on the night the clocks change.
	private double GetShortestGapMinutes(RecurrenceRule rule, DateTimeOffset seriesStart)
	{
		var occurrences = _calculator.GetOccurrences(rule, seriesStart, _timeProvider.GetLocalNow()).Take(GapLookAhead).ToArray();
		var shortest = double.MaxValue;
		for (var index = 1; index < occurrences.Length; index++)
		{
			shortest = Math.Min(shortest, (occurrences[index].DateTime - occurrences[index - 1].DateTime).TotalMinutes);
		}

		return shortest;
	}

	private void LoadCelebration(int? minutes)
	{
		if (minutes is null)
		{
			SelectedCelebration = _defaultCelebration;
			return;
		}

		if (_allCelebrationChoices.FirstOrDefault(c => !c.IsCustom && c.Minutes == minutes) is { } choice)
		{
			SelectedCelebration = choice;
			return;
		}

		var inDays = minutes.Value % MinutesPerDay == 0;
		SelectedCelebrationUnit = CelebrationUnits[inDays ? 1 : 0];
		CustomCelebrationValue = Math.Max(1, Math.Ceiling(minutes.Value / (double)SelectedCelebrationUnit.Minutes));
		SelectedCelebration = _allCelebrationChoices[^1];
	}

	private int GetCelebrationMinutes()
	{
		if (!SelectedCelebration.IsCustom)
		{
			return SelectedCelebration.Minutes ?? RecurrenceCalculator.DefaultCelebrationMinutes;
		}

		// An emptied NumberBox reports NaN.
		var value = double.IsNaN(CustomCelebrationValue) ? 1 : Math.Clamp(Math.Round(CustomCelebrationValue), 1, 999);
		return (int)value * SelectedCelebrationUnit.Minutes;
	}

	// The series keeps its start unless the user changed when the event happens; then it starts over from the pickers.
	private DateTimeOffset GetSeriesStart(RecurrenceRule rule)
	{
		var isMovingDate = rule.CalculatedDate is not null;
		if (_loadedSeriesStart is { } loadedSeriesStart && _loadedRule is not null &&
			RecurrenceRuleSerializer.Serialize(rule) == RecurrenceRuleSerializer.Serialize(_loadedRule) &&
			(isMovingDate || _start.Date == _loadedStart.Date))
		{
			// Same pattern, same day: at most the time moved. Keep the first day, so "day 31" stays 31
			// and "after N times" keeps counting.
			return _start.TimeOfDay == _loadedStart.TimeOfDay
				? loadedSeriesStart
				: ToOffset(loadedSeriesStart.Date + _start.TimeOfDay);
		}

		// The date of a moving event comes from the calendar, not the picker.
		return ToOffset(isMovingDate ? _timeProvider.GetLocalNow().Date + _start.TimeOfDay : _start);
	}

	private static RecurrenceRule BuildSimpleRule(RepeatOption option, DateTime start) => option switch
	{
		RepeatOption.Daily => new() { Frequency = RecurrenceFrequency.Daily },
		RepeatOption.Weekly => new() { Frequency = RecurrenceFrequency.Weekly, DaysOfWeek = [start.DayOfWeek] },
		RepeatOption.Weekdays => new() { Frequency = RecurrenceFrequency.Weekly, DaysOfWeek = _workWeek },
		RepeatOption.Monthly => new() { Frequency = RecurrenceFrequency.Monthly },
		_ => new() { Frequency = RecurrenceFrequency.Yearly },
	};

	private static RepeatOption GetOption(RecurrenceRule? rule, DateTime start)
	{
		if (rule is null)
		{
			return RepeatOption.None;
		}

		var text = RecurrenceRuleSerializer.Serialize(rule);
		if (rule.CalculatedDate is not null)
		{
			return rule.Interval == 1 && rule.EndKind == RecurrenceEndKind.Never ? RepeatOption.MovingDate : RepeatOption.Custom;
		}

		if (text == "FREQ=WEEKLY")
		{
			return RepeatOption.Weekly;
		}

		RepeatOption[] simple = [RepeatOption.Daily, RepeatOption.Weekly, RepeatOption.Weekdays, RepeatOption.Monthly, RepeatOption.Yearly];
		foreach (var option in simple)
		{
			if (RecurrenceRuleSerializer.Serialize(BuildSimpleRule(option, start)) == text)
			{
				return option;
			}
		}

		return RepeatOption.Custom;
	}

	private DateTimeOffset ToOffset(DateTime local) => new(local, _timeProvider.LocalTimeZone.GetUtcOffset(local));

	private string Text(string key) => _localizer[key].Value;

	private static DateTime TrimToMinutes(DateTime value) =>
		new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified);
}
