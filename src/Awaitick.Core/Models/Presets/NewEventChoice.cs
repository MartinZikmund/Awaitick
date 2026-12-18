namespace Awaitick.Core.Models.Presets;

/// <param name="DaysLeft">Whole days until the next time it comes; null for ideas the person dates themselves.</param>
public sealed record NewEventChoice(EventPreset Preset, int? DaysLeft);
