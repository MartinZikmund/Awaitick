using System.Globalization;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// The date under an event's name: just the date for events at midnight, with the time otherwise.
/// </summary>
public static class EventDateText
{
	public static string Format(DateTime local, CultureInfo culture) =>
		local.ToString(local.TimeOfDay == TimeSpan.Zero ? "D" : "f", culture);
}
