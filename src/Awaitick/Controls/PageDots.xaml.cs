using Awaitick.Core.Services.Home;

namespace Awaitick.Controls;

/// <summary>
/// One button that stands for all events: a dot each, the shown one longer. With many events only some dots show.
/// </summary>
public sealed partial class PageDots : Button
{
	private const double DotSize = 9;
	private const double EdgeDotSize = 6;
	private const double CurrentDotLength = 24;

	public PageDots()
	{
		InitializeComponent();
	}

	public int Count
	{
		get => (int)GetValue(CountProperty);
		set => SetValue(CountProperty, value);
	}

	public static DependencyProperty CountProperty { get; } =
		DependencyProperty.Register(nameof(Count), typeof(int), typeof(PageDots), new PropertyMetadata(0, (d, _) => ((PageDots)d).Draw()));

	public int CurrentIndex
	{
		get => (int)GetValue(CurrentIndexProperty);
		set => SetValue(CurrentIndexProperty, value);
	}

	public static DependencyProperty CurrentIndexProperty { get; } =
		DependencyProperty.Register(nameof(CurrentIndex), typeof(int), typeof(PageDots), new PropertyMetadata(0, (d, _) => ((PageDots)d).Draw()));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public static DependencyProperty OrientationProperty { get; } =
		DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(PageDots), new PropertyMetadata(Orientation.Horizontal, (d, _) => ((PageDots)d).Draw()));

	private void Draw()
	{
		var isVertical = Orientation == Orientation.Vertical;
		DotsPanel.Orientation = Orientation;
		Padding = isVertical ? new Thickness(14, 18, 14, 18) : new Thickness(22, 16, 22, 16);
		DotsPanel.Children.Clear();
		if (Count < 2)
		{
			return;
		}

		foreach (var dot in DotWindow.Get(Count, Math.Clamp(CurrentIndex, 0, Count - 1)))
		{
			var size = dot.IsEdge ? EdgeDotSize : DotSize;
			var length = dot.IsCurrent ? CurrentDotLength : size;
			DotsPanel.Children.Add(new Border
			{
				Width = isVertical ? size : length,
				Height = isVertical ? length : size,
				CornerRadius = new CornerRadius(size / 2),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Style = (Style)Resources[dot.IsCurrent ? "CurrentDotStyle" : "DotStyle"],
			});
		}
	}
}
