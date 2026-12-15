using Awaitick.Services.Localization;
using Microsoft.UI;
using Windows.UI;

namespace Awaitick.Core.Models.Presets;

public abstract class EventPreset
{
	public EventPreset(
		EventCategory category,
		int groupNumber,
		string eventPresetKey,
		TextTheme textTheme,
		double backgroundImageOpacity = 0.8,
		Color? backgroundColor = null)
	{
		Key = eventPresetKey;
		Category = category;
		GroupNumber = groupNumber;
		BackgroundImageOpacity = backgroundImageOpacity;
		BackgroundColor = backgroundColor;
		TextTheme = textTheme;
	}

	public string Key { get; }

	public int GroupNumber { get; }

	public string Name => Localizer.Instance.GetString($"EventPreset_{Key}_Name");

	public Uri BackgroundImageUri => new Uri($"ms-appx:///Assets/EventBackgrounds/{Key}.jpg", UriKind.Absolute);

	public EventCategory Category { get; }

	public double BackgroundImageOpacity { get; }

	public Color? BackgroundColor { get; }

	public TextTheme TextTheme { get; }

	protected abstract DateTimeOffset GetTargetDate();

	protected DateTimeOffset GetDateInFuture(DateTimeOffset date)
	{
		while (date < DateTimeOffset.Now)
		{
			date = date.AddYears(1);
		}

		return date;
	}

	public EventCountdown Create() =>
		CreateCore(Name, Localizer.Instance.GetString($"EventCountdown_{Key}_CelebrationMessage"));

	// Split from Create so it can run without the app's string resources.
	internal EventCountdown CreateCore(string name, string celebrationMessage)
	{
		return new EventCountdown
		{
			Name = name,
			CelebrationMessage = celebrationMessage,
			BackgroundImageUri = BackgroundImageUri,
			BackgroundImageOpacity = BackgroundImageOpacity,
			BackgroundColor = BackgroundColor is not null ? ColorHelper.ToHex(BackgroundColor.Value) : ColorHelper.ToHex(Colors.Transparent),
			TextTheme = TextTheme,
			TargetDateTime = ToLocalWallClock(GetTargetDate()),
		};
	}

	// Presets build their dates with today's UTC offset, which is an hour off for a date on the other side
	// of a daylight-saving change. The date and time are what is meant, so the offset is worked out for that day.
	private static DateTimeOffset ToLocalWallClock(DateTimeOffset date)
	{
		var local = DateTime.SpecifyKind(date.DateTime, DateTimeKind.Unspecified);
		return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
	}
}
