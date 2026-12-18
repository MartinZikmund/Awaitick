namespace Awaitick.Core.Services.Display;

/// <summary>
/// Remembers whose effect has played by itself: each celebration of an event plays once while the app runs,
/// however often the event is shown again. Celebrate again is not asked.
/// </summary>
public sealed class CelebrationCue
{
	private readonly HashSet<(string Id, DateTimeOffset Occurrence)> _played = new();

	/// <param name="occurrence">The date being celebrated; a repeating event's next one is a new celebration.</param>
	public bool IsDue(string? id, DateTimeOffset occurrence, bool isCelebrating) =>
		isCelebrating && id is not null && !_played.Contains((id, occurrence));

	/// <summary>
	/// The effect really started; until then the celebration stays due.
	/// </summary>
	public void Played(string id, DateTimeOffset occurrence) => _played.Add((id, occurrence));
}
