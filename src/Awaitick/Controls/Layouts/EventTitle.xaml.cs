namespace Awaitick.Controls.Layouts;

/// <summary>
/// The event's name and date. While editing, the name is a text box and the date a button.
/// </summary>
public sealed partial class EventTitle : UserControl
{
	public EventTitle()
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
		DependencyProperty.Register(nameof(State), typeof(StageState), typeof(EventTitle), new PropertyMetadata(null));

	public double NameSize
	{
		get => (double)GetValue(NameSizeProperty);
		set => SetValue(NameSizeProperty, value);
	}

	public static DependencyProperty NameSizeProperty { get; } =
		DependencyProperty.Register(nameof(NameSize), typeof(double), typeof(EventTitle), new PropertyMetadata(32.0, OnNameSizeChanged));

	public double NameLineHeight
	{
		get => (double)GetValue(NameLineHeightProperty);
		private set => SetValue(NameLineHeightProperty, value);
	}

	public static DependencyProperty NameLineHeightProperty { get; } =
		DependencyProperty.Register(nameof(NameLineHeight), typeof(double), typeof(EventTitle), new PropertyMetadata(35.2));

	public int NameMaxLines
	{
		get => (int)GetValue(NameMaxLinesProperty);
		set => SetValue(NameMaxLinesProperty, value);
	}

	public static DependencyProperty NameMaxLinesProperty { get; } =
		DependencyProperty.Register(nameof(NameMaxLines), typeof(int), typeof(EventTitle), new PropertyMetadata(2));

	public double DateSize
	{
		get => (double)GetValue(DateSizeProperty);
		set => SetValue(DateSizeProperty, value);
	}

	public static DependencyProperty DateSizeProperty { get; } =
		DependencyProperty.Register(nameof(DateSize), typeof(double), typeof(EventTitle), new PropertyMetadata(14.0));

	public bool ShowsName
	{
		get => (bool)GetValue(ShowsNameProperty);
		set => SetValue(ShowsNameProperty, value);
	}

	public static DependencyProperty ShowsNameProperty { get; } =
		DependencyProperty.Register(nameof(ShowsName), typeof(bool), typeof(EventTitle), new PropertyMetadata(true));

	public bool ShowsDate
	{
		get => (bool)GetValue(ShowsDateProperty);
		set => SetValue(ShowsDateProperty, value);
	}

	public static DependencyProperty ShowsDateProperty { get; } =
		DependencyProperty.Register(nameof(ShowsDate), typeof(bool), typeof(EventTitle), new PropertyMetadata(true));

	public TextAlignment TextAlignment
	{
		get => (TextAlignment)GetValue(TextAlignmentProperty);
		set => SetValue(TextAlignmentProperty, value);
	}

	public static DependencyProperty TextAlignmentProperty { get; } =
		DependencyProperty.Register(nameof(TextAlignment), typeof(TextAlignment), typeof(EventTitle), new PropertyMetadata(TextAlignment.Left, OnTextAlignmentChanged));

	public HorizontalAlignment EditorAlignment
	{
		get => (HorizontalAlignment)GetValue(EditorAlignmentProperty);
		private set => SetValue(EditorAlignmentProperty, value);
	}

	public static DependencyProperty EditorAlignmentProperty { get; } =
		DependencyProperty.Register(nameof(EditorAlignment), typeof(HorizontalAlignment), typeof(EventTitle), new PropertyMetadata(HorizontalAlignment.Left));

	private static void OnNameSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
		((EventTitle)sender).NameLineHeight = Math.Round((double)args.NewValue * 1.15);

	private static void OnTextAlignmentChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
		((EventTitle)sender).EditorAlignment = (TextAlignment)args.NewValue == TextAlignment.Center ? HorizontalAlignment.Center : HorizontalAlignment.Left;

	private void OnDateClick(object sender, RoutedEventArgs e) => State?.RequestDate();

	// A wrapping text box and a stretched line would take all the width; both follow the text instead.
	private void OnNameSizerSizeChanged(object sender, SizeChangedEventArgs e)
	{
		NameBox.Width = Math.Max(NameBox.MinWidth, e.NewSize.Width + 4);
		NameLine.X2 = NameBox.Width;
	}

	private void OnDateSizeChanged(object sender, SizeChangedEventArgs e) => DateLine.X2 = e.NewSize.Width;
}
