using Awaitick.Core.Services.Display;
using Awaitick.Services.Localization;
using Windows.UI;

namespace Awaitick.Controls.Layouts;

/// <summary>
/// Text helpers for x:Bind in the layouts.
/// </summary>
public static class StageText
{
	public static string DateLine(string? date, string? recurrence) =>
		string.IsNullOrEmpty(recurrence) ? date ?? "" : $"{date} · {recurrence}";

	public static string Label(CountdownUnit unit, int value) => CountdownUnits.Current.Label(unit, value);

	public static string DaysLabel(int days) => Label(CountdownUnit.Days, days);

	/// <summary>
	/// The editable name is as wide as its text, or as its placeholder while empty.
	/// </summary>
	public static string NameOrPlaceholder(string? name) => string.IsNullOrEmpty(name) ? Placeholder : name;

	public static string Placeholder => Localizer.Instance.GetString("EventName");

	public static Brush Faded(Color color) => new SolidColorBrush(Color.FromArgb((byte)(color.A * 0.6), color.R, color.G, color.B));

	public static string HoursShort => CountdownUnits.Current.ShortLabel(CountdownUnit.Hours);

	public static string MinutesShort => CountdownUnits.Current.ShortLabel(CountdownUnit.Minutes);

	public static string SecondsShort => CountdownUnits.Current.ShortLabel(CountdownUnit.Seconds);

	/// <summary>
	/// The sleeps sentence without the name at its end, for editing the name in place.
	/// </summary>
	public static string SleepsPrefix(string? sleepsText, string? name) =>
		sleepsText is not null && name is not null && sleepsText.EndsWith(name, StringComparison.Ordinal)
			? sleepsText[..^name.Length].TrimEnd()
			: sleepsText ?? "";

	public static Thickness Top(double value) => new(0, value, 0, 0);

	public static Thickness DaysTop(StageMetrics metrics) => Top(Math.Round(metrics.DaysSize * 0.1));

	public static Thickness TimeTop(StageMetrics metrics) => Top(Math.Round(metrics.DaysSize * 0.09));

	public static Thickness UnitsTop(StageMetrics metrics) => Top(Math.Round(metrics.Unit * 1.6));

	public static Thickness CardsTop(StageMetrics metrics) => Top(Math.Round(metrics.CardUnit * 1.6));

	public static Thickness DaysLabelTop(double daysSize) => Top(Math.Round(daysSize * 0.06));

	public static double SleepsLineHeight(double size) => Math.Round(size * 1.08);

	// Leaves room for the word "days" beside the number.
	public static double BigDaysWidth(double contentWidth) => contentWidth * 0.72;

	public static double DaysLabelSize(double daysSize) => Math.Max(16, Math.Round(daysSize * 0.2));

	public static Thickness DaysLabelMargin(double daysSize) => new(Math.Round(daysSize * 0.04), 0, 0, 0);

	public static double TimeSpacing(StageMetrics metrics) => Math.Round(metrics.TimeSize * 0.6);

	public static Thickness TimeLabelMargin(StageMetrics metrics) => new(Math.Round(metrics.TimeSize * 0.22), 0, 0, 0);

	public static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

	public static Visibility Hide(bool hidden) => Show(!hidden);

	public static Visibility ShowReadOnly(bool shows, bool isEditable) => Show(shows && !isEditable);

	public static Visibility ShowEditable(bool shows, bool isEditable) => Show(shows && isEditable);
}
