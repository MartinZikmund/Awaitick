using System.Globalization;
using Awaitick.Core.Services.Recurrence;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// One sentence per event for screen readers: "Christmas, 7 days, 7 hours left, Friday, December 25, 2026".
/// Minutes and seconds are left out so the reader is not interrupted every second.
/// </summary>
public sealed class SpokenSummaryFormatter
{
	private static readonly Lazy<SpokenSummaryFormatter> _current =
		new(() => new SpokenSummaryFormatter(Ioc.Default.GetRequiredService<IStringLocalizer>()));

	private readonly IStringLocalizer _localizer;
	private readonly CultureInfo? _culture;

	public SpokenSummaryFormatter(IStringLocalizer localizer, CultureInfo? culture = null)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_culture = culture;
	}

	public static SpokenSummaryFormatter Current => _current.Value;

	public string Format(string name, TimeSpan timeLeft, DateTimeOffset target)
	{
		var culture = _culture ?? CultureInfo.CurrentUICulture;
		var date = target.ToLocalTime().ToString("D", culture);
		if (timeLeft <= TimeSpan.Zero)
		{
			return DisplayText.Get(_localizer, culture, "Spoken_Summary_Arrived", name, date);
		}

		var parts = new List<string>(2);
		if (timeLeft.Days > 0)
		{
			parts.Add(DisplayText.Get(_localizer, culture, $"Spoken_Days_{PluralForm.Get(timeLeft.Days)}", timeLeft.Days));
		}

		if (timeLeft.Hours > 0 || parts.Count == 0)
		{
			parts.Add(timeLeft.Hours > 0
				? DisplayText.Get(_localizer, culture, $"Spoken_Hours_{PluralForm.Get(timeLeft.Hours)}", timeLeft.Hours)
				: DisplayText.Get(_localizer, culture, "Spoken_Less_Than_Hour"));
		}

		return DisplayText.Get(_localizer, culture, "Spoken_Summary", name, string.Join(", ", parts), date);
	}
}
