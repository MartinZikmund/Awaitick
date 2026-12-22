using System.Globalization;
using Awaitick.Core.Services.Recurrence;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// "3 days ago", never less than a day.
/// </summary>
public sealed class TimeAgoFormatter
{
	private static readonly Lazy<TimeAgoFormatter> _current =
		new(() => new TimeAgoFormatter(Ioc.Default.GetRequiredService<IStringLocalizer>()));

	private readonly IStringLocalizer _localizer;
	private readonly CultureInfo? _culture;

	public TimeAgoFormatter(IStringLocalizer localizer, CultureInfo? culture = null)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_culture = culture;
	}

	public static TimeAgoFormatter Current => _current.Value;

	public string Format(TimeSpan time)
	{
		var days = Math.Max(1, (int)time.TotalDays);
		return DisplayText.Get(_localizer, _culture ?? CultureInfo.CurrentUICulture, $"TimeAgo_{PluralForm.Get(days)}", days);
	}
}
