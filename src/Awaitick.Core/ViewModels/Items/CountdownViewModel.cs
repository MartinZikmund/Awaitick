using System.Diagnostics;
using System.Globalization;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Countdowns;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Services.Recurrence;
using Microsoft.UI.Xaml.Media;

namespace Awaitick.Core.Models;

public partial class CountdownViewModel : ObservableObject
{
	private EventCountdown _eventCountdown;
	private readonly ICountdownsManager? _countdownsManager;

	private TimeSpan _cachedTimeLeft;
	private bool _cachedHasFinished;
	private DateTimeOffset? _rolloverAt;
	private int _cachedSleeps;
	private int _cachedDaysAgo;
	private DateTimeOffset _celebrationEnd;
	private CelebrationInfo _celebration = CelebrationInfo.NotYet;

	public CountdownViewModel(EventCountdown eventCountdown, ICountdownsManager? countdownsManager)
	{
		_eventCountdown = eventCountdown ?? throw new ArgumentNullException(nameof(eventCountdown));
		_countdownsManager = countdownsManager;

		var now = DateTimeOffset.Now;
		_cachedTimeLeft = _eventCountdown.TargetDateTime - now;
		_cachedHasFinished = _eventCountdown.TargetDateTime < now;
		_rolloverAt = _countdownsManager?.GetRolloverTime(_eventCountdown);
		_celebrationEnd = CelebrationClock.GetEnd(_eventCountdown);
		ReadClock(now);
	}

	public EventCountdown Model => _eventCountdown;

	public string Id => _eventCountdown.Id;

	public string Name => _eventCountdown.Name;

	public Uri? BackgroundImageUri => _eventCountdown.BackgroundImageUri;

	public double BackgroundImageOpacity => _eventCountdown.BackgroundImageOpacity;

	public double BackgroundImageVerticalPosition => _eventCountdown.BackgroundImageVerticalPosition;

	public AlignmentY BackgroundImageVerticalAlignment => _eventCountdown.BackgroundImageVerticalPosition switch
	{
		<= 0.34 => AlignmentY.Top,
		>= 0.66 => AlignmentY.Bottom,
		_ => AlignmentY.Center,
	};

	public ElementTheme Theme => _eventCountdown.TextTheme switch
	{
		TextTheme.Light => ElementTheme.Dark,
		TextTheme.Dark => ElementTheme.Light,
		_ => ElementTheme.Default,
	};

	public Windows.UI.Color BackgroundColor => ColorHelper.ToColor(_eventCountdown.BackgroundColor);

	public bool HasFinished => _cachedHasFinished;

	public TimeSpan TimeLeft => _cachedTimeLeft;

	public int DaysLeft => _cachedTimeLeft.Days;

	public int HoursLeft => _cachedTimeLeft.Hours;

	public int MinutesLeft => _cachedTimeLeft.Minutes;

	public int SecondsLeft => _cachedTimeLeft.Seconds;

	public DateTimeOffset TargetDateTime => _eventCountdown.TargetDateTime;

	public string TargetDateString => TargetDateTime.ToLocalTime().ToString("f", CultureInfo.CurrentCulture);

	/// <summary>
	/// The date as the event shows it: without the time when it is midnight.
	/// </summary>
	public string DateText => EventDateText.Format(TargetDateTime.ToLocalTime().DateTime, CultureInfo.CurrentCulture);

	public string CelebrationMessage => _eventCountdown.CelebrationMessage;

	public bool IsRecurring => _eventCountdown.IsRecurring;

	public string? RecurrenceSummary => _eventCountdown is { Recurrence: { } rule, SeriesStart: { } seriesStart }
		? RecurrenceSummaryFormatter.Current.Format(rule, seriesStart)
		: null;

	public CountdownLayout Layout => _eventCountdown.Layout;

	public CountdownFont Font => _eventCountdown.Font;

	public PhotoMovement Movement => _eventCountdown.Movement;

	public CelebrationEffect Effect => _eventCountdown.Effect;

	public string SleepsText => SleepsTextFormatter.Current.Format(_cachedSleeps, Name);

	public bool IsCelebrating => _celebration.IsCelebrating;

	public string? CelebrationCaption => CelebrationCaptionFormatter.Current.Format(_celebration, IsRecurring, _cachedDaysAgo);

	public string SpokenSummary => SpokenSummaryFormatter.Current.Format(Name, _cachedTimeLeft, TargetDateTime);

	[RelayCommand]
	public void GoToDetail() => _countdownsManager?.GoToDetail(this);

	[RelayCommand]
	public Task ShareAsync() => _countdownsManager is not null ? _countdownsManager.ShareAsync(this) : Task.CompletedTask;

	[RelayCommand]
	public void GoToEdit() => _countdownsManager?.GoToEdit(this);

	[RelayCommand]
	public Task DuplicateAsync() => _countdownsManager is not null ? _countdownsManager.DuplicateAsync(this) : Task.CompletedTask;

	[RelayCommand]
	public Task<bool> DeleteAsync() => _countdownsManager is not null ? _countdownsManager.DeleteAsync(this) : Task.FromResult(false);

	public void UpdateModel(EventCountdown model)
	{
		_eventCountdown = model ?? throw new ArgumentNullException(nameof(model));
		_rolloverAt = _countdownsManager?.GetRolloverTime(_eventCountdown);
		RefreshFromModel();
	}

	public void RefreshFromModel()
	{
		_celebrationEnd = CelebrationClock.GetEnd(_eventCountdown);
		OnPropertyChanged(nameof(Name));
		OnPropertyChanged(nameof(BackgroundImageUri));
		OnPropertyChanged(nameof(BackgroundImageOpacity));
		OnPropertyChanged(nameof(BackgroundImageVerticalPosition));
		OnPropertyChanged(nameof(BackgroundImageVerticalAlignment));
		OnPropertyChanged(nameof(Theme));
		OnPropertyChanged(nameof(BackgroundColor));
		OnPropertyChanged(nameof(TargetDateTime));
		OnPropertyChanged(nameof(TargetDateString));
		OnPropertyChanged(nameof(DateText));
		OnPropertyChanged(nameof(CelebrationMessage));
		OnPropertyChanged(nameof(IsRecurring));
		OnPropertyChanged(nameof(RecurrenceSummary));
		OnPropertyChanged(nameof(Layout));
		OnPropertyChanged(nameof(Font));
		OnPropertyChanged(nameof(Movement));
		OnPropertyChanged(nameof(Effect));
		OnPropertyChanged(nameof(SleepsText));
		OnPropertyChanged(nameof(CelebrationCaption));
		OnPropertyChanged(nameof(IsCelebrating));
		OnPropertyChanged(nameof(SpokenSummary));
		UpdateBindings();
	}

	public void UpdateBindings()
	{
		var now = DateTimeOffset.Now;
		var timeLeft = _eventCountdown.TargetDateTime - now;
		var previousTimeLeft = _cachedTimeLeft;
		_cachedTimeLeft = timeLeft;

		if (previousTimeLeft.Seconds != timeLeft.Seconds)
		{
			OnPropertyChanged(nameof(SecondsLeft));
		}

		if (previousTimeLeft.Minutes != timeLeft.Minutes)
		{
			OnPropertyChanged(nameof(MinutesLeft));
		}

		if (previousTimeLeft.Hours != timeLeft.Hours)
		{
			OnPropertyChanged(nameof(HoursLeft));
		}

		if (previousTimeLeft.Days != timeLeft.Days)
		{
			OnPropertyChanged(nameof(DaysLeft));
		}

		if (previousTimeLeft != timeLeft)
		{
			OnPropertyChanged(nameof(TimeLeft));
		}

		var hasFinished = _eventCountdown.TargetDateTime < now;
		if (_cachedHasFinished != hasFinished)
		{
			_cachedHasFinished = hasFinished;
			OnPropertyChanged(nameof(HasFinished));
		}

		var previousSleeps = _cachedSleeps;
		var previousDaysAgo = _cachedDaysAgo;
		var previousCelebration = _celebration;
		ReadClock(now);

		if (previousSleeps != _cachedSleeps)
		{
			OnPropertyChanged(nameof(SleepsText));
		}

		if (previousCelebration.IsCelebrating != _celebration.IsCelebrating)
		{
			OnPropertyChanged(nameof(IsCelebrating));
		}

		if (previousCelebration.HasArrived != _celebration.HasArrived
			|| previousCelebration.IsCelebrating != _celebration.IsCelebrating
			|| previousDaysAgo != _cachedDaysAgo)
		{
			OnPropertyChanged(nameof(CelebrationCaption));
		}

		if (previousTimeLeft.Days != timeLeft.Days || previousTimeLeft.Hours != timeLeft.Hours || previousTimeLeft.Ticks > 0 != timeLeft.Ticks > 0)
		{
			OnPropertyChanged(nameof(SpokenSummary));
		}

		// The celebration of a repeating event is over: move on to the next occurrence, once.
		if (_rolloverAt is { } rolloverAt && now >= rolloverAt)
		{
			_rolloverAt = null;
			_ = _countdownsManager?.RollOverAsync(this);
		}
	}

	private void ReadClock(DateTimeOffset now)
	{
		_cachedSleeps = SleepCounter.Count(now, _eventCountdown.TargetDateTime, TimeZoneInfo.Local);
		_celebration = CelebrationClock.Get(_eventCountdown.TargetDateTime, _celebrationEnd, now);
		_cachedDaysAgo = _celebration.HasArrived ? SleepCounter.Count(_eventCountdown.TargetDateTime, now, TimeZoneInfo.Local) : 0;
	}
}
