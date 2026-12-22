using System.Globalization;
using Awaitick.Core.Services.Recurrence;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Display;

public enum CountdownUnit
{
	Days,
	Hours,
	Minutes,
	Seconds,
}

/// <summary>
/// Words under the numbers ("1 day", "2 dny", "5 dní") and how full each ring is.
/// </summary>
public sealed class CountdownUnits
{
	private const int FullDaysRing = 365;

	private static readonly Lazy<CountdownUnits> _current =
		new(() => new CountdownUnits(Ioc.Default.GetRequiredService<IStringLocalizer>()));

	private readonly IStringLocalizer _localizer;

	public CountdownUnits(IStringLocalizer localizer)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
	}

	public static CountdownUnits Current => _current.Value;

	public string Label(CountdownUnit unit, int value) => unit switch
	{
		// The celebration's day words are the same ones in both languages.
		CountdownUnit.Days => Get($"Celebration_Unit_Days_{PluralForm.Get(value)}"),
		_ => Get($"Unit_{unit}_{PluralForm.Get(value)}"),
	};

	public string ShortLabel(CountdownUnit unit) => Get($"Unit_{unit}_Short");

	public static double Progress(CountdownUnit unit, int value) => unit switch
	{
		CountdownUnit.Days => Math.Min(1, (double)value / FullDaysRing),
		CountdownUnit.Hours => value / 24.0,
		_ => value / 60.0,
	};

	private string Get(string key) => DisplayText.Get(_localizer, CultureInfo.CurrentUICulture, key);
}
