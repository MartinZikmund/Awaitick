using System.Globalization;

namespace Awaitick.Core.Services.Display;

internal static class DisplayText
{
	public static string Get(IStringLocalizer localizer, CultureInfo culture, string key, params object[] arguments)
	{
		var text = localizer[key];
		if (text.ResourceNotFound)
		{
			return $"??{key}??";
		}

		return arguments.Length == 0 ? text.Value : string.Format(culture, text.Value, arguments);
	}
}
