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
	private const string CelebrationGlyph = "\uEC24";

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

	public int DaysLeft => Math.Max(0, _cachedTimeLeft.Days);

	public int HoursLeft => Math.Max(0, _cachedTimeLeft.Hours);

	public int MinutesLeft => Math.Max(0, _cachedTimeLeft.Minutes);

	public int SecondsLeft => Math.Max(0, _cachedTimeLeft.Seconds);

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

	/// <summary>
	/// Shown on a preview tile where the days go; set for ideas that have no date yet.
	/// </summary>
	public string? IdeaGlyph { get; init; }

	public string? TileGlyph => IdeaGlyph ?? (_celebration.IsCelebrating ? CelebrationGlyph : null);

	/// <summary>
	/// Set for preview tiles of presets and ideas, which show whole calendar days instead of 24-hour blocks.
	/// </summary>
	public bool CountsCalendarDays { get; init; }

	public TileCount Tile => TileCountFormatter.Current.Format(_celebration, CountsCalendarDays ? _cachedSleeps : DaysLeft, _cachedDaysAgo);

	public string SpokenSummary => SpokenSummaryFormatter.Current.Format(Name, _cachedTimeLeft, TargetDateTime);

	[RelayCommand]
	public Task ShareAsync() => _countdownsManager is not null ? _countdownsManager.ShareAsync(this) : Task.CompletedTask;

	[RelayCommand]
	public void GoToEdit() => _countdownsManager?.GoToEdit(this);

	[RelayCommand]
	public Task DuplicateAsync() => _countdownsManager is not null ? _countdownsManager.DuplicateAsync(this) : Task.CompletedTask;

	[RelayCommand]
	public Task<bool> DeleteAsync() => _countdownsManager is not null ? _countdownsManager.DeleteAsync(this) : Task.FromResult(false);

	/// <summary>
	/// Takes a fresh copy of the event. Only what differs is announced, so a preview with the same photo does not reload.
	/// </summary>
	public void UpdateModel(EventCountdown model)
	{
		var before = ReadLook();
		_eventCountdown = model ?? throw new ArgumentNullException(nameof(model));
		_rolloverAt = _countdownsManager?.GetRolloverTime(_eventCountdown);
		_celebrationEnd = CelebrationClock.GetEnd(_eventCountdown);
		ReadClock(DateTimeOffset.Now);
		AnnounceChanges(before, ReadLook());
		UpdateBindings();
	}

	private Look ReadLook() => new(
		_eventCountdown.Name,
		_eventCountdown.BackgroundImageUri,
		_eventCountdown.BackgroundImageOpacity,
		_eventCountdown.BackgroundImageVerticalPosition,
		_eventCountdown.TextTheme,
		_eventCountdown.BackgroundColor,
		_eventCountdown.TargetDateTime,
		_eventCountdown.CelebrationMessage,
		_eventCountdown.IsRecurring,
		_eventCountdown.RecurrenceRuleText,
		_eventCountdown.SeriesStart,
		_eventCountdown.Layout,
		_eventCountdown.Font,
		_eventCountdown.Movement,
		_eventCountdown.Effect,
		_cachedSleeps,
		_cachedDaysAgo,
		_celebration.HasArrived,
		_celebration.IsCelebrating,
		_celebration.Until);

	private void AnnounceChanges(Look before, Look after)
	{
		var targetChanged = before.Target != after.Target;
		var nameChanged = before.Name != after.Name;
		var recurrenceChanged = before.IsRecurring != after.IsRecurring || before.Rule != after.Rule || before.SeriesStart != after.SeriesStart;
		var captionChanged = before.HasArrived != after.HasArrived || before.IsCelebrating != after.IsCelebrating
			|| before.Until != after.Until || before.DaysAgo != after.DaysAgo || before.IsRecurring != after.IsRecurring;

		Announce(nameChanged, nameof(Name));
		Announce(before.Photo != after.Photo, nameof(BackgroundImageUri));
		Announce(before.Opacity != after.Opacity, nameof(BackgroundImageOpacity));
		Announce(before.Position != after.Position, nameof(BackgroundImageVerticalPosition), nameof(BackgroundImageVerticalAlignment));
		Announce(before.TextTheme != after.TextTheme, nameof(Theme));
		Announce(before.Color != after.Color, nameof(BackgroundColor));
		Announce(targetChanged, nameof(TargetDateTime), nameof(TargetDateString), nameof(DateText));
		Announce(before.Message != after.Message, nameof(CelebrationMessage));
		Announce(before.IsRecurring != after.IsRecurring, nameof(IsRecurring));
		Announce(recurrenceChanged, nameof(RecurrenceSummary));
		Announce(before.Layout != after.Layout, nameof(Layout));
		Announce(before.Font != after.Font, nameof(Font));
		Announce(before.Movement != after.Movement, nameof(Movement));
		Announce(before.Effect != after.Effect, nameof(Effect));
		Announce(nameChanged || before.Sleeps != after.Sleeps, nameof(SleepsText));
		Announce(captionChanged, nameof(CelebrationCaption));
		Announce(before.IsCelebrating != after.IsCelebrating, nameof(IsCelebrating));
		Announce(nameChanged || targetChanged, nameof(SpokenSummary));
		Announce(targetChanged || captionChanged, nameof(Tile), nameof(TileGlyph));
	}

	private void Announce(bool changed, params string[] properties)
	{
		if (!changed)
		{
			return;
		}

		foreach (var property in properties)
		{
			OnPropertyChanged(property);
		}
	}

	private sealed record Look(
		string Name,
		Uri? Photo,
		double Opacity,
		double Position,
		TextTheme TextTheme,
		string Color,
		DateTimeOffset Target,
		string Message,
		bool IsRecurring,
		string? Rule,
		DateTimeOffset? SeriesStart,
		CountdownLayout Layout,
		CountdownFont Font,
		PhotoMovement Movement,
		CelebrationEffect Effect,
		int Sleeps,
		int DaysAgo,
		bool HasArrived,
		bool IsCelebrating,
		DateTimeOffset? Until);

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
			OnPropertyChanged(nameof(Tile));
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
			OnPropertyChanged(nameof(Tile));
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
			OnPropertyChanged(nameof(Tile));
			OnPropertyChanged(nameof(TileGlyph));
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
