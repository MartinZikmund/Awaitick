using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Services.Localization;
using Microsoft.UI;
using Windows.UI;

namespace Awaitick.Core.Models.Presets;

public abstract class EventPreset
{
	private readonly string _photo;

	public EventPreset(
		EventCategory category,
		int groupNumber,
		string eventPresetKey,
		TextTheme textTheme,
		double backgroundImageOpacity = 0.8,
		Color? backgroundColor = null,
		string? photo = null)
	{
		Key = eventPresetKey;
		Category = category;
		GroupNumber = groupNumber;
		BackgroundImageOpacity = backgroundImageOpacity;
		BackgroundColor = backgroundColor;
		TextTheme = textTheme;
		_photo = photo ?? eventPresetKey;
	}

	public string Key { get; }

	public int GroupNumber { get; }

	public string Name => Localizer.Instance.GetString($"EventPreset_{Key}_Name");

	public Uri BackgroundImageUri => new Uri($"ms-appx:///Assets/EventBackgrounds/{_photo}.jpg", UriKind.Absolute);

	public EventCategory Category { get; }

	public double BackgroundImageOpacity { get; }

	public Color? BackgroundColor { get; }

	public TextTheme TextTheme { get; }

	protected abstract DateTimeOffset GetTargetDate(DateTimeOffset now);

	/// <summary>
	/// Whether the event can come back every year when asked to.
	/// </summary>
	protected virtual bool CanRepeat => true;

	/// <summary>
	/// The next time this day comes, counted from <paramref name="now"/>; today counts while it lasts.
	/// </summary>
	internal DateTimeOffset NextDate(DateTimeOffset now) => GetTargetDate(new DateTimeOffset(now.Date, now.Offset));

	/// <summary>
	/// How the event repeats when created as a repeating one. Same date every year unless overridden.
	/// </summary>
	protected virtual RecurrenceRule GetRecurrence() => new() { Frequency = RecurrenceFrequency.Yearly };

	/// <param name="repeating">True to make the event come back every year (a Pro feature).</param>
	public EventCountdown Create(bool repeating = false) =>
		CreateCore(Name, Localizer.Instance.GetString($"EventCountdown_{Key}_CelebrationMessage"), repeating);

	// Split from Create so it can run without the app's string resources.
	internal EventCountdown CreateCore(string name, string celebrationMessage, bool repeating = false, DateTimeOffset? now = null)
	{
		var repeats = repeating && CanRepeat;
		var targetDate = ToLocalWallClock(GetTargetDate(now ?? DateTimeOffset.Now));

		EventCountdown countdown = new()
		{
			Name = name,
			CelebrationMessage = celebrationMessage,
			BackgroundImageUri = BackgroundImageUri,
			BackgroundImageOpacity = BackgroundImageOpacity,
			BackgroundColor = BackgroundColor is not null ? ColorHelper.ToHex(BackgroundColor.Value) : ColorHelper.ToHex(Colors.Transparent),
			TextTheme = TextTheme,
			TargetDateTime = targetDate,
			Recurrence = repeats ? GetRecurrence() : null,
			SeriesStart = repeats ? targetDate : null,
			CelebrationMinutes = repeats ? RecurrenceCalculator.DefaultCelebrationMinutes : null,
		};
		EventCountdown.ApplyNewEventLook(countdown);
		return countdown;
	}

	// Presets build their dates with today's UTC offset, which is an hour off for a date on the other side
	// of a daylight-saving change. The date and time are what is meant, so the offset is worked out for that day.
	private static DateTimeOffset ToLocalWallClock(DateTimeOffset date)
	{
		var local = DateTime.SpecifyKind(date.DateTime, DateTimeKind.Unspecified);
		return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
	}
}
