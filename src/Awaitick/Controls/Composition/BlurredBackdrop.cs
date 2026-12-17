using Windows.UI;

namespace Awaitick.Controls.Composition;

/// <summary>
/// Frosts whatever is behind a <see cref="Border"/>, <see cref="Panel"/> or <see cref="Control"/>, tinted with <c>Tint</c>,
/// using the built-in in-app acrylic. Off gives the plain tint.
/// </summary>
public static class BlurredBackdrop
{
	public static bool GetIsOn(DependencyObject element) => (bool)element.GetValue(IsOnProperty);

	public static void SetIsOn(DependencyObject element, bool value) => element.SetValue(IsOnProperty, value);

	public static DependencyProperty IsOnProperty { get; } =
		DependencyProperty.RegisterAttached("IsOn", typeof(bool), typeof(BlurredBackdrop), new PropertyMetadata(false, OnChanged));

	public static Color GetTint(DependencyObject element) => (Color)element.GetValue(TintProperty);

	public static void SetTint(DependencyObject element, Color value) => element.SetValue(TintProperty, value);

	public static DependencyProperty TintProperty { get; } =
		DependencyProperty.RegisterAttached("Tint", typeof(Color), typeof(BlurredBackdrop), new PropertyMetadata(Color.FromArgb(0x88, 0, 0, 0), OnChanged));

	private static void OnChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
	{
		var tint = GetTint(element);

		// Uno: Skia desktop draws the acrylic as its tint, without blurring what is behind.
		Brush brush = GetIsOn(element)
			? new AcrylicBrush
			{
				TintColor = Color.FromArgb(0xFF, tint.R, tint.G, tint.B),
				TintOpacity = tint.A / 255.0,
				FallbackColor = tint,
			}
			: new SolidColorBrush(tint);

		switch (element)
		{
			case Border border:
				border.Background = brush;
				break;
			case Panel panel:
				panel.Background = brush;
				break;
			case Control control:
				control.Background = brush;
				break;
		}
	}
}
