using SQLite;

namespace Awaitick.Core.Models.Database;

[Table("EventCountdowns")]
public class EventCountdownEntity
{
	[PrimaryKey]
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string CelebrationMessage { get; set; } = string.Empty;

	public DateTimeOffset TargetDateTime { get; set; }

	public string? BackgroundImageUri { get; set; }

	public int TextTheme { get; set; }

	public double BackgroundImageOpacity { get; set; }

	// Nullable so legacy rows (added via CreateTable migration) read as null and fall back to centered.
	public double? BackgroundImageVerticalPosition { get; set; }

	public string BackgroundColor { get; set; } = string.Empty;

	// Nullable so rows from before recurring events read as one-offs.
	public string? RecurrenceRule { get; set; }

	// Local wall-clock time of the first occurrence, deliberately without an offset.
	public DateTime? SeriesStart { get; set; }

	public int? CelebrationMinutes { get; set; }

	// Keys are text so a value from a newer version survives; empty means the first member.
	public string? Layout { get; set; }

	public string? Font { get; set; }

	public string? Movement { get; set; }

	public string? Effect { get; set; }

	public int? MyOrder { get; set; }
}
