using System.Globalization;
using Awaitick.Core.Services.Recurrence;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Awaitick.Core.Services.Display;

public enum TileCountKind
{
	DaysLeft,
	Celebrating,
	DaysAgo,
}

/// <param name="Number">Days left, or days ago; unused while celebrating.</param>
/// <param name="Words">"days ago" beside the number of an event that is over.</param>
public sealed record TileCount(TileCountKind Kind, int Number, string? Words);

/// <summary>
/// What a preview tile shows in place of the days: the days left, a celebration glyph, or how many days ago it was.
/// </summary>
public sealed class TileCountFormatter
{
	private static readonly Lazy<TileCountFormatter> _current =
		new(() => new TileCountFormatter(Ioc.Default.GetRequiredService<IStringLocalizer>()));

	private readonly IStringLocalizer _localizer;
	private readonly CultureInfo? _culture;

	public TileCountFormatter(IStringLocalizer localizer, CultureInfo? culture = null)
	{
		_localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
		_culture = culture;
	}

	public static TileCountFormatter Current => _current.Value;

	/// <param name="daysAgo">Whole local days since the event arrived.</param>
	public TileCount Format(CelebrationInfo info, int daysLeft, int daysAgo)
	{
		ArgumentNullException.ThrowIfNull(info);

		if (!info.HasArrived)
		{
			return new(TileCountKind.DaysLeft, Math.Max(0, daysLeft), null);
		}

		if (info.IsCelebrating)
		{
			return new(TileCountKind.Celebrating, 0, null);
		}

		var days = Math.Max(1, daysAgo);
		var words = DisplayText.Get(_localizer, _culture ?? CultureInfo.CurrentUICulture, $"TileAgo_{PluralForm.Get(days)}");
		return new(TileCountKind.DaysAgo, days, words);
	}
}
