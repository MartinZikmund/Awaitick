using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Resources;
using Awaitick.Core.Services.Display;
using Windows.UI;
using Windows.UI.Text;

namespace Awaitick.Controls;

/// <summary>
/// A small still preview of an event: photo, days in the event's font and the name.
/// </summary>
public sealed partial class EventTile : UserControl
{
	public EventTile()
	{
		InitializeComponent();
		Loaded += (_, _) => Bindings.Update();
		Unloaded += (_, _) => Bindings.StopTracking();
		SizeChanged += (_, _) => ApplySize();
	}

	public CountdownViewModel? Countdown
	{
		get => (CountdownViewModel?)GetValue(CountdownProperty);
		set => SetValue(CountdownProperty, value);
	}

	public static DependencyProperty CountdownProperty { get; } =
		DependencyProperty.Register(nameof(Countdown), typeof(CountdownViewModel), typeof(EventTile), new PropertyMetadata(null, (d, _) => ((EventTile)d).Bindings?.Update()));

	public bool IsCurrent
	{
		get => (bool)GetValue(IsCurrentProperty);
		set => SetValue(IsCurrentProperty, value);
	}

	public static DependencyProperty IsCurrentProperty { get; } =
		DependencyProperty.Register(nameof(IsCurrent), typeof(bool), typeof(EventTile), new PropertyMetadata(false));

	public bool ShowsTime
	{
		get => (bool)GetValue(ShowsTimeProperty);
		set => SetValue(ShowsTimeProperty, value);
	}

	public static DependencyProperty ShowsTimeProperty { get; } =
		DependencyProperty.Register(nameof(ShowsTime), typeof(bool), typeof(EventTile), new PropertyMetadata(false));

	public static FontFamily FontOf(CountdownFont font) => CountdownFonts.Get(font);

	public static FontWeight WeightOf(CountdownFont font) => CountdownFonts.GetWeight(font);

	public static Brush Fill(Color color) => new SolidColorBrush(color);

	public static string GlyphOf(string? glyph) => glyph ?? "";

	// Hours and minutes only count down to something still to come.
	public static bool ShowsTimeFor(bool showsTime, TileCountKind kind) => showsTime && kind == TileCountKind.DaysLeft;

	public static Visibility ShowWhen(string? text) => string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;

	public static Visibility HideWhen(string? text) => string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;

	private void ApplySize()
	{
		DaysText.FontSize = StageMetrics.TileDaysSize(ActualWidth, ActualHeight);
		GlyphIcon.FontSize = Math.Round(0.8 * DaysText.FontSize);
		NameText.FontSize = StageMetrics.TileNameSize(ActualWidth);
		NameText.MaxLines = ActualHeight < 100 ? 1 : 2;
		Texts.Margin = ActualWidth < 160 ? new Thickness(9, 0, 8, 7) : new Thickness(12, 0, 10, 8);
	}
}
