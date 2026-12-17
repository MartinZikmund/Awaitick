using System.Globalization;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// The quiet line under the message: when a repeating event stops celebrating, or how long ago a one-off arrived.
/// </summary>
public sealed class CelebrationCaptionFormatter
{
	private static readonly Lazy<CelebrationCaptionFormatter> _current =
		new(() => new CelebrationCaptionFormatter(Ioc.Default.GetRequiredService<IStringLocalizer>(), TimeAgoFormatter.Current));

	private readonly IStringLocalizer _localizer;
	private readonly TimeAgoFormatter _timeAgo;
	private readonly CultureInfo? _culture;

	public CelebrationCaptionFormatter(IStringLocalizer localizer, TimeAgoFormatter timeAgo, CultureInfo? culture = null)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_timeAgo = timeAgo ?? throw new ArgumentNullException(nameof(timeAgo));
		_culture = culture;
	}

	public static CelebrationCaptionFormatter Current => _current.Value;

	/// <param name="daysAgo">Whole local days since the event arrived.</param>
	public string? Format(CelebrationInfo info, bool isRecurring, int daysAgo)
	{
		ArgumentNullException.ThrowIfNull(info);

		var culture = _culture ?? CultureInfo.CurrentUICulture;
		return info switch
		{
			{ HasArrived: false } => null,
			{ IsCelebrating: true, Until: { } until } when isRecurring =>
				DisplayText.Get(_localizer, culture, "Celebration_Caption_Repeating", until.ToLocalTime().ToString("M", culture), until.ToLocalTime().ToString("t", culture)),
			{ IsCelebrating: true } => null,
			_ => _timeAgo.Format(TimeSpan.FromDays(daysAgo)),
		};
	}
}
