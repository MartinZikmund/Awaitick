using Awaitick.Core.Models;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// Everything the editor can change on an event, to tell whether anything was changed.
/// </summary>
public sealed record EditorSnapshot(
	string Name,
	DateTimeOffset Target,
	string? Recurrence,
	DateTimeOffset? SeriesStart,
	int? CelebrationMinutes,
	string CelebrationMessage,
	Uri? Photo,
	double PhotoStrength,
	double PhotoPosition,
	string BackgroundColor,
	TextTheme TextTheme,
	string? LayoutKey,
	string? FontKey,
	string? MovementKey,
	string? EffectKey)
{
	// Sliders and dragging leave tiny differences nobody could see.
	public static EditorSnapshot Of(EventCountdown countdown) => new(
		countdown.Name ?? "",
		countdown.TargetDateTime,
		countdown.RecurrenceRuleText,
		countdown.SeriesStart,
		countdown.CelebrationMinutes,
		countdown.CelebrationMessage ?? "",
		countdown.BackgroundImageUri,
		Math.Round(countdown.BackgroundImageOpacity, 2),
		Math.Round(countdown.BackgroundImageVerticalPosition, 3),
		countdown.BackgroundColor,
		countdown.TextTheme,
		countdown.LayoutKey,
		countdown.FontKey,
		countdown.MovementKey,
		countdown.EffectKey);
}
