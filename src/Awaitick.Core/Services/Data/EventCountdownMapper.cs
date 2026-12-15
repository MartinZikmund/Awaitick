using Awaitick.Core.Models;
using Awaitick.Core.Models.Database;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Services.Data;

internal static class EventCountdownMapper
{
	public static EventCountdownEntity ToEntity(EventCountdown source) => new()
	{
		Id = source.Id,
		Name = source.Name,
		CelebrationMessage = source.CelebrationMessage,
		TargetDateTime = source.TargetDateTime,
		BackgroundImageUri = source.BackgroundImageUri?.ToString(),
		TextTheme = (int)source.TextTheme,
		BackgroundImageOpacity = source.BackgroundImageOpacity,
		BackgroundImageVerticalPosition = source.BackgroundImageVerticalPosition,
		BackgroundColor = source.BackgroundColor,
		RecurrenceRule = source.RecurrenceRuleText,
		SeriesStart = source.SeriesStart,
		CelebrationMinutes = source.CelebrationMinutes,
	};

	public static EventCountdown ToModel(EventCountdownEntity entity) => new()
	{
		Id = entity.Id,
		Name = entity.Name,
		CelebrationMessage = entity.CelebrationMessage,
		// SQLite hands dates back in UTC; the app reads their date and time parts as local.
		TargetDateTime = entity.TargetDateTime.ToLocalTime(),
		BackgroundImageUri = string.IsNullOrEmpty(entity.BackgroundImageUri) ? null : new Uri(entity.BackgroundImageUri),
		TextTheme = (TextTheme)entity.TextTheme,
		BackgroundImageOpacity = entity.BackgroundImageOpacity,
		// Legacy rows have no stored value; clamp to [0,1] and fall back to centered (0.5).
		BackgroundImageVerticalPosition = entity.BackgroundImageVerticalPosition is double position && position >= 0 && position <= 1 ? position : 0.5,
		BackgroundColor = entity.BackgroundColor,
		Recurrence = ParseRecurrence(entity),
		SeriesStart = entity.SeriesStart,
		CelebrationMinutes = entity.CelebrationMinutes,
	};

	// A rule we cannot read must never cost the user the event: it becomes a one-off.
	private static RecurrenceRule? ParseRecurrence(EventCountdownEntity entity)
	{
		if (string.IsNullOrEmpty(entity.RecurrenceRule))
		{
			return null;
		}

		if (RecurrenceRuleSerializer.TryParse(entity.RecurrenceRule, out var rule))
		{
			return rule;
		}

		typeof(EventCountdownMapper).Log().LogWarning("Countdown {CountdownId} has an unreadable recurrence rule '{Rule}'; treating it as a one-off.", entity.Id, entity.RecurrenceRule);
		return null;
	}
}
