namespace Awaitick.Core.Services.Display;

/// <summary>
/// When the shown event's effect plays by itself: once when a celebrating event is shown,
/// and when the shown event starts celebrating while it is on screen.
/// </summary>
public sealed class CelebrationCue
{
	private string? _shownId;
	private bool _isCelebrating;

	/// <returns>Whether the effect plays now.</returns>
	public bool Show(string? id, bool isCelebrating)
	{
		var plays = isCelebrating && id is not null && (id != _shownId || !_isCelebrating);
		_shownId = id;
		_isCelebrating = isCelebrating;
		return plays;
	}

	/// <returns>Whether the effect plays now.</returns>
	public bool Update(bool isCelebrating)
	{
		var plays = isCelebrating && !_isCelebrating && _shownId is not null;
		_isCelebrating = isCelebrating;
		return plays;
	}

	public bool IsDue(string? id, DateTimeOffset occurrence, bool isCelebrating) => isCelebrating && id is not null;

	public void Played(string id, DateTimeOffset occurrence)
	{
	}

	/// <summary>
	/// Nothing is shown any more, e.g. the page was left; showing the event again plays again.
	/// </summary>
	public void Forget()
	{
		_shownId = null;
		_isCelebrating = false;
	}
}
