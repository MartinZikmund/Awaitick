using System.Globalization;
using Awaitick.Core.Services.Recurrence;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// "7 sleeps until Christmas". The name goes last so Czech never needs a case ending.
/// </summary>
public sealed class SleepsTextFormatter
{
	private static readonly Lazy<SleepsTextFormatter> _current =
		new(() => new SleepsTextFormatter(Ioc.Default.GetRequiredService<IStringLocalizer>()));

	private readonly IStringLocalizer _localizer;
	private readonly CultureInfo? _culture;

	public SleepsTextFormatter(IStringLocalizer localizer, CultureInfo? culture = null)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_culture = culture;
	}

	public static SleepsTextFormatter Current => _current.Value;

	public string Format(int sleeps, string name)
	{
		var culture = _culture ?? CultureInfo.CurrentUICulture;
		return sleeps switch
		{
			<= 0 => DisplayText.Get(_localizer, culture, "Sleeps_Today", name),
			1 => DisplayText.Get(_localizer, culture, "Sleeps_One", name),
			_ => DisplayText.Get(_localizer, culture, $"Sleeps_{PluralForm.Get(sleeps)}", sleeps, name),
		};
	}
}
