using Awaitick.Core.Services.Display;

namespace Awaitick.Controls.Layouts;

public enum UnitCellKind
{
	Plain,
	Card,
	Ring,
}

/// <summary>
/// One unit of time left: its number and word, on its own, on a frosted card or inside a ring.
/// </summary>
public sealed partial class UnitCell : UserControl
{
	public UnitCell()
	{
		InitializeComponent();
		Loaded += (_, _) => Bindings.Update();
		Unloaded += (_, _) => Bindings.StopTracking();
	}

	public StageState? State
	{
		get => (StageState?)GetValue(StateProperty);
		set => SetValue(StateProperty, value);
	}

	public static DependencyProperty StateProperty { get; } =
		DependencyProperty.Register(nameof(State), typeof(StageState), typeof(UnitCell), new PropertyMetadata(null));

	public StageMetrics? Metrics
	{
		get => (StageMetrics?)GetValue(MetricsProperty);
		set => SetValue(MetricsProperty, value);
	}

	public static DependencyProperty MetricsProperty { get; } =
		DependencyProperty.Register(nameof(Metrics), typeof(StageMetrics), typeof(UnitCell), new PropertyMetadata(null, OnLookChanged));

	public CountdownUnit Unit
	{
		get => (CountdownUnit)GetValue(UnitProperty);
		set => SetValue(UnitProperty, value);
	}

	public static DependencyProperty UnitProperty { get; } =
		DependencyProperty.Register(nameof(Unit), typeof(CountdownUnit), typeof(UnitCell), new PropertyMetadata(CountdownUnit.Days, OnLookChanged));

	public int Value
	{
		get => (int)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	public static DependencyProperty ValueProperty { get; } =
		DependencyProperty.Register(nameof(Value), typeof(int), typeof(UnitCell), new PropertyMetadata(0, (d, _) => ((UnitCell)d).UpdateValue()));

	public UnitCellKind Kind
	{
		get => (UnitCellKind)GetValue(KindProperty);
		set => SetValue(KindProperty, value);
	}

	public static DependencyProperty KindProperty { get; } =
		DependencyProperty.Register(nameof(Kind), typeof(UnitCellKind), typeof(UnitCell), new PropertyMetadata(UnitCellKind.Plain, OnLookChanged));

	private static void OnLookChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((UnitCell)sender).UpdateLook();

	private void UpdateLook()
	{
		if (Metrics is not { } metrics)
		{
			return;
		}

		var unit = Kind == UnitCellKind.Plain ? metrics.Unit : metrics.CardUnit;
		var width = metrics.UnitWidth(unit);
		var isRing = Kind == UnitCellKind.Ring;

		Root.Width = width;
		Root.Height = isRing ? width : double.NaN;
		Card.Visibility = Kind == UnitCellKind.Card ? Visibility.Visible : Visibility.Collapsed;
		Disc.Visibility = Ring.Visibility = isRing ? Visibility.Visible : Visibility.Collapsed;
		Disc.Margin = new Thickness(width * 0.06);
		Ring.Thickness = width * 0.055;
		Texts.Padding = Kind == UnitCellKind.Card ? new Thickness(0, unit * 1.2, 0, unit * 1.2) : new Thickness(0);

		Number.MinDigits = Unit == CountdownUnit.Days ? 1 : 2;
		Number.FontSize = isRing ? metrics.RingNumberSize(unit) : metrics.UnitNumberSize(unit);

		// Same height when four-digit days shrink, so the words line up across the units.
		Number.Height = Math.Round(Number.FontSize * 1.25);
		Number.MaxTextWidth = width * (isRing ? 0.7 : 0.88);
		Label.FontSize = metrics.UnitLabelSize(unit);
		Label.MaxWidth = width * (isRing ? 0.75 : 0.95);
		UpdateValue();
	}

	private void UpdateValue()
	{
		Number.Value = Value;
		Ring.Progress = CountdownUnits.Progress(Unit, Value);
		var label = StageText.Label(Unit, Value);
		if (Label.Text != label)
		{
			Label.Text = label;
		}
	}
}
