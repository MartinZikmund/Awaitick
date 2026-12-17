using System.Xml.Linq;
using Microsoft.Extensions.Localization;

namespace Awaitick.Core.Tests.Helpers;

/// <summary>
/// Serves the app's real strings from a Resources.resw copied next to the tests.
/// </summary>
internal sealed class ReswStringLocalizer : IStringLocalizer
{
	private readonly Dictionary<string, string> _strings;

	public ReswStringLocalizer(string culture)
	{
		var path = Path.Combine(AppContext.BaseDirectory, "Strings", culture, "Resources.resw");
		_strings = XDocument.Load(path).Root!
			.Elements("data")
			.ToDictionary(e => e.Attribute("name")!.Value, e => e.Element("value")?.Value ?? "");
	}

	public IEnumerable<string> Keys => _strings.Keys;

	public LocalizedString this[string name] =>
		_strings.TryGetValue(name, out var value) ? new(name, value) : new(name, name, resourceNotFound: true);

	public LocalizedString this[string name, params object[] arguments]
	{
		get
		{
			var text = this[name];
			return text.ResourceNotFound ? text : new(name, string.Format(text.Value, arguments));
		}
	}

	public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
		_strings.Select(s => new LocalizedString(s.Key, s.Value));
}
