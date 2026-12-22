using Awaitick.Core.Models.Display;
using Awaitick.Core.Resources;
using Awaitick.Core.Services.Home;

namespace Awaitick.Controls;

/// <summary>
/// The home page without events: what to look forward to, and a button to add the first one.
/// </summary>
public sealed partial class WelcomePanel : UserControl
{
	public WelcomePanel()
	{
		InitializeComponent();
		TitleText.FontFamily = CountdownFonts.Get(CountdownFont.Modern);
		TitleText.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
	}

	public ICommand? AddCommand
	{
		get => (ICommand?)GetValue(AddCommandProperty);
		set => SetValue(AddCommandProperty, value);
	}

	public static DependencyProperty AddCommandProperty { get; } =
		DependencyProperty.Register(nameof(AddCommand), typeof(ICommand), typeof(WelcomePanel), new PropertyMetadata(null, (d, e) => ((WelcomePanel)d).AddButton.Command = (ICommand?)e.NewValue));

	/// <param name="width">Of the page the panel is on, which sets the sizes of its text.</param>
	public void Apply(double width, double height)
	{
		var metrics = WelcomeMetrics.Get(width, height);
		TitleText.FontSize = metrics.TitleSize;
		TitleText.LineHeight = Math.Round(1.05 * metrics.TitleSize);
		SubtitleText.FontSize = metrics.SubtitleSize;
		BalanceTitle(11 * metrics.TitleSize);
	}

	// The narrowest width that keeps the lines the title has at full width, so they are about as long as each other.
	private void BalanceTitle(double widest)
	{
		int LinesAt(double width)
		{
			TitleText.MaxWidth = width;
			TitleText.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
			return (int)Math.Round(TitleText.DesiredSize.Height / TitleText.LineHeight);
		}

		var lines = LinesAt(widest);
		double low = 0;
		var high = widest;
		for (var step = 0; step < 12; step++)
		{
			var middle = (low + high) / 2;
			if (LinesAt(middle) == lines)
			{
				high = middle;
			}
			else
			{
				low = middle;
			}
		}

		TitleText.MaxWidth = high;
	}

	public bool FocusAddButton() => AddButton.Focus(FocusState.Programmatic);
}
