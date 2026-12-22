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
		SeriesStart = source.SeriesStart?.DateTime,
		CelebrationMinutes = source.CelebrationMinutes,
		Layout = source.LayoutKey,
		Font = source.FontKey,
		Movement = source.MovementKey,
		Effect = source.EffectKey,
		MyOrder = source.MyOrder,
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
		SeriesStart = ToLocalWallClock(entity.SeriesStart),
		CelebrationMinutes = entity.CelebrationMinutes,
		LayoutKey = entity.Layout,
		FontKey = entity.Font,
		MovementKey = entity.Movement,
		EffectKey = entity.Effect,
		MyOrder = entity.MyOrder,
	};

	// A series runs on wall-clock time ("Friday 17:00"), so only the date and time are stored.
	private static DateTimeOffset? ToLocalWallClock(DateTime? stored)
	{
		if (stored is not { } value)
		{
			return null;
		}

		var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
		return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
	}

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
