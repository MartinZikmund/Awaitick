using System.Globalization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Windows.Foundation;
using Windows.UI.Text;

namespace Awaitick.Controls;

/// <summary>
/// A number with each digit in a cell as wide as the font's widest digit, so it does not wobble while it ticks.
/// </summary>
public sealed partial class DigitText : UserControl
{
	private const double ProbeSize = 100;

	// Width of each digit per font and weight, as a fraction of the font size.
	private static readonly Dictionary<(string Font, ushort Weight), double[]> DigitWidths = new();

	private readonly StackPanel _cells = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

	public DigitText()
	{
		IsTabStop = false;
		AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);
		Content = _cells;
		RegisterPropertyChangedCallback(FontFamilyProperty, (_, _) => Update());
		RegisterPropertyChangedCallback(FontWeightProperty, (_, _) => Update());
		RegisterPropertyChangedCallback(FontSizeProperty, (_, _) => Update());
		Update();
	}

	public int Value
	{
		get => (int)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	public static DependencyProperty ValueProperty { get; } =
		DependencyProperty.Register(nameof(Value), typeof(int), typeof(DigitText), new PropertyMetadata(0, OnChanged));

	public int MinDigits
	{
		get => (int)GetValue(MinDigitsProperty);
		set => SetValue(MinDigitsProperty, value);
	}

	public static DependencyProperty MinDigitsProperty { get; } =
		DependencyProperty.Register(nameof(MinDigits), typeof(int), typeof(DigitText), new PropertyMetadata(1, OnChanged));

	/// <summary>
	/// The font shrinks when the number would be wider than this (four-digit days in a card).
	/// </summary>
	public double MaxTextWidth
	{
		get => (double)GetValue(MaxTextWidthProperty);
		set => SetValue(MaxTextWidthProperty, value);
	}

	public static DependencyProperty MaxTextWidthProperty { get; } =
		DependencyProperty.Register(nameof(MaxTextWidth), typeof(double), typeof(DigitText), new PropertyMetadata(double.PositiveInfinity, OnChanged));

	/// <summary>
	/// Drops the spare space beside the first and last digit, so the number lines up with the text above
	/// and beside it. For numbers that change rarely, such as days.
	/// </summary>
	public bool HugsOuterDigits
	{
		get => (bool)GetValue(HugsOuterDigitsProperty);
		set => SetValue(HugsOuterDigitsProperty, value);
	}

	public static DependencyProperty HugsOuterDigitsProperty { get; } =
		DependencyProperty.Register(nameof(HugsOuterDigits), typeof(bool), typeof(DigitText), new PropertyMetadata(false, OnChanged));

	public TextLineBounds LineBounds
	{
		get => (TextLineBounds)GetValue(LineBoundsProperty);
		set => SetValue(LineBoundsProperty, value);
	}

	public static DependencyProperty LineBoundsProperty { get; } =
		DependencyProperty.Register(nameof(LineBounds), typeof(TextLineBounds), typeof(DigitText), new PropertyMetadata(TextLineBounds.Full, OnChanged));

	protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

	private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((DigitText)sender).Update();

	private void Update()
	{
		var text = Math.Max(0, Value).ToString(CultureInfo.InvariantCulture).PadLeft(Math.Max(1, MinDigits), '0');
		var widths = GetDigitWidths(FontFamily, FontWeight);
		var ratio = widths.Max();
		// A text size must be positive, also while a window is too small for the digits.
		var size = Math.Max(1, Math.Min(FontSize, MaxTextWidth / (text.Length * ratio)));

		while (_cells.Children.Count > text.Length)
		{
			_cells.Children.RemoveAt(_cells.Children.Count - 1);
		}

		while (_cells.Children.Count < text.Length)
		{
			TextBlock cell = new() { TextAlignment = TextAlignment.Center, IsTextScaleFactorEnabled = false };
			AutomationProperties.SetAccessibilityView(cell, AccessibilityView.Raw);
			_cells.Children.Add(cell);
		}

		for (var i = 0; i < text.Length; i++)
		{
			var cell = (TextBlock)_cells.Children[i];
			cell.Text = text[i].ToString();
			cell.FontSize = size;
			cell.Width = Math.Ceiling(ratio * size);
			cell.TextLineBounds = LineBounds;
		}

		double Spare(char digit) => HugsOuterDigits ? (ratio - widths[digit - '0']) * size / 2 : 0;
		_cells.Margin = new Thickness(-Spare(text[0]), 0, -Spare(text[^1]), 0);
	}

	private static double[] GetDigitWidths(FontFamily font, FontWeight weight)
	{
		var key = (font.Source, weight.Weight);
		if (DigitWidths.TryGetValue(key, out var widths))
		{
			return widths;
		}

		TextBlock probe = new() { FontFamily = font, FontWeight = weight, FontSize = ProbeSize, IsTextScaleFactorEnabled = false };
		widths = new double[10];
		for (var digit = 0; digit < 10; digit++)
		{
			probe.Text = digit.ToString(CultureInfo.InvariantCulture);
			probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			widths[digit] = probe.DesiredSize.Width / ProbeSize;
		}

		// Nothing measured (font not ready): a safe guess that is not remembered.
		if (widths.Max() <= 0)
		{
			return Enumerable.Repeat(0.62, 10).ToArray();
		}

		DigitWidths[key] = widths;
		return widths;
	}
}
