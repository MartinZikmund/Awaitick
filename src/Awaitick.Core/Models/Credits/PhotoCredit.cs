using System.Text.RegularExpressions;

namespace Awaitick.Core.Models.Credits;

/// <param name="FileName">The photo in Assets/EventBackgrounds.</param>
/// <param name="Source">Where it comes from; null when nobody wrote it down.</param>
public sealed partial record PhotoCredit(string FileName, string? Source)
{
	/// <summary>
	/// "IndependenceDayUSA.jpg" reads as "Independence Day USA".
	/// </summary>
	public string Title => WordBreak().Replace(Path.GetFileNameWithoutExtension(FileName), " ");

	public bool HasSource => Source is not null;

	[GeneratedRegex("(?<=[a-z])(?=[A-Z0-9])")]
	private static partial Regex WordBreak();
}
