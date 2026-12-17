namespace Awaitick.Core.Services.Home;

/// <summary>
/// Which event is shown, in a loop. Works on ids only.
/// </summary>
public class EventDeck
{
	private List<string> _ids = new();

	public IReadOnlyList<string> Ids => _ids;

	public int CurrentIndex { get; private set; }

	public string? CurrentId => _ids.Count == 0 ? null : _ids[CurrentIndex];

	public void Load(IEnumerable<string> ids)
	{
		var current = CurrentId;
		_ids = ids.ToList();

		if (_ids.Count == 0)
		{
			CurrentIndex = 0;
			return;
		}

		var kept = current is null ? -1 : _ids.IndexOf(current);
		if (kept >= 0)
		{
			CurrentIndex = kept;
		}
		else if (CurrentIndex >= _ids.Count)
		{
			CurrentIndex = 0;
		}
	}

	public bool Select(string id)
	{
		var index = _ids.IndexOf(id);
		if (index < 0)
		{
			return false;
		}

		CurrentIndex = index;
		return true;
	}

	public void Next()
	{
		if (_ids.Count > 0)
		{
			CurrentIndex = (CurrentIndex + 1) % _ids.Count;
		}
	}

	public void Previous()
	{
		if (_ids.Count > 0)
		{
			CurrentIndex = (CurrentIndex - 1 + _ids.Count) % _ids.Count;
		}
	}

	public void Move(string id, int newIndex)
	{
		var index = _ids.IndexOf(id);
		if (index < 0)
		{
			return;
		}

		var current = CurrentId;
		_ids.RemoveAt(index);
		_ids.Insert(Math.Clamp(newIndex, 0, _ids.Count), id);
		CurrentIndex = _ids.IndexOf(current!);
	}
}
