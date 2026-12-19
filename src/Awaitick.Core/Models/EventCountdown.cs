
using System.Text.Json.Serialization;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Microsoft.UI;

namespace Awaitick.Core.Models;

public class EventCountdown
{
	public EventCountdown()
	{
	}

	public string Id { get; set; }

	public string Name { get; set; }

	public string CelebrationMessage { get; set; }

	public DateTimeOffset TargetDateTime { get; set; } = DateTimeOffset.Now.AddDays(1);

	public Uri? BackgroundImageUri { get; set; }

	public TextTheme TextTheme { get; set; }

	public double BackgroundImageOpacity { get; set; } = 0.8;

	/// <summary>
	/// Vertical position of the background image (0 = top, 0.5 = center, 1 = bottom).
	/// </summary>
	public double BackgroundImageVerticalPosition { get; set; } = 0.5;

	public string BackgroundColor { get; set; } = ColorHelper.ToHex(Colors.Transparent);

	/// <summary>
	/// How the event repeats; null for a one-off.
	/// </summary>
	[JsonIgnore]
	public RecurrenceRule? Recurrence { get; set; }

	/// <summary>
	/// <see cref="Recurrence"/> as text, for JSON.
	/// </summary>
	public string? RecurrenceRuleText
	{
		get => Recurrence is null ? null : RecurrenceRuleSerializer.Serialize(Recurrence);
		set => Recurrence = RecurrenceRuleSerializer.TryParse(value, out var rule) ? rule : null;
	}

	/// <summary>
	/// First occurrence of a repeating event, as a wall-clock time: only its date and time matter, not its offset.
	/// <see cref="TargetDateTime"/> is the occurrence being counted down to.
	/// </summary>
	public DateTimeOffset? SeriesStart { get; set; }

	/// <summary>
	/// How long a repeating event celebrates before counting down again.
	/// Null for one-offs, which celebrate until deleted.
	/// </summary>
	public int? CelebrationMinutes { get; set; }

	/// <summary>
	/// Stored as text; an unknown value from a newer version is kept as it is.
	/// </summary>
	public string? LayoutKey { get; set; }

	public string? FontKey { get; set; }

	public string? MovementKey { get; set; }

	public string? EffectKey { get; set; }

	/// <summary>
	/// Position in the user's own order; null until they arrange the events by hand.
	/// </summary>
	public int? MyOrder { get; set; }

	[JsonIgnore]
	public CountdownLayout Layout
	{
		get => DisplayKeys.Parse<CountdownLayout>(LayoutKey);
		set => LayoutKey = value.ToString();
	}

	[JsonIgnore]
	public CountdownFont Font
	{
		get => DisplayKeys.Parse<CountdownFont>(FontKey);
		set => FontKey = value.ToString();
	}

	[JsonIgnore]
	public PhotoMovement Movement
	{
		get => DisplayKeys.Parse<PhotoMovement>(MovementKey);
		set => MovementKey = value.ToString();
	}

	[JsonIgnore]
	public CelebrationEffect Effect
	{
		get => DisplayKeys.Parse<CelebrationEffect>(EffectKey);
		set => EffectKey = value.ToString();
	}

	/// <summary>
	/// What events created from now on look like; existing ones keep Classic, Thin and their photo strength.
	/// </summary>
	public static void ApplyNewEventLook(EventCountdown countdown)
	{
		countdown.Layout = CountdownLayout.BigNumber;
		countdown.Font = CountdownFont.Modern;
		countdown.BackgroundImageOpacity = 1;
	}

	[JsonIgnore]
	public bool IsRecurring => Recurrence is not null && SeriesStart is not null;

	public EventCountdown Copy() => (EventCountdown)MemberwiseClone();
}
