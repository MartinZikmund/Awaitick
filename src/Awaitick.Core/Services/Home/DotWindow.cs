namespace Awaitick.Core.Services.Home;

public record struct Dot(int Index, bool IsCurrent, bool IsEdge);

public static class DotWindow
{
	/// <summary>
	/// The dots to draw: all of them, or a window of <paramref name="max"/> around the current one.
	/// Edge dots are the ones at a cut end, where more events continue.
	/// </summary>
	public static IReadOnlyList<Dot> Get(int count, int current, int max = 7)
	{
		var shown = Math.Min(count, max);
		var start = Math.Clamp(current - shown / 2, 0, count - shown);

		List<Dot> dots = new(shown);
		for (var i = 0; i < shown; i++)
		{
			var index = start + i;
			var isEdge = (i == 0 && start > 0) || (i == shown - 1 && index < count - 1);
			dots.Add(new Dot(index, index == current, isEdge));
		}

		return dots;
	}
}
