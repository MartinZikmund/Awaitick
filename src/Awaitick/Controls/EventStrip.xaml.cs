using System.ComponentModel;
using Awaitick.Core.Models;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;

namespace Awaitick.Controls;

/// <summary>
/// The previews of all events, along the bottom or down the right side. Selecting one shows it; dragging rearranges.
/// </summary>
public sealed partial class EventStrip : UserControl
{
	private readonly Dictionary<CountdownViewModel, ListViewItem> _containers = new();
	private ScrollViewer? _scroller;
	private double _tileWidth = 190;
	private double _tileHeight = 150;
	private double _gap = 12;

	public EventStrip()
	{
		InitializeComponent();
		Loaded += (_, _) => HookRealized();
		Unloaded += (_, _) => ForgetAll();
	}

	public event EventHandler<CountdownViewModel>? ItemInvoked;

	/// <summary>
	/// An event was dragged to a new place; the items source already has it there.
	/// </summary>
	public event EventHandler<CountdownViewModel>? ItemMoved;

	public event EventHandler<bool>? DraggingChanged;

	public object? ItemsSource
	{
		get => List.ItemsSource;
		set => List.ItemsSource = value;
	}

	/// <summary>
	/// Makes the menu of an event, for a right click, a long press or the menu key.
	/// </summary>
	public Func<CountdownViewModel, MenuFlyout>? ItemMenu { get; set; }

	public CountdownViewModel? Current
	{
		get => (CountdownViewModel?)GetValue(CurrentProperty);
		set => SetValue(CurrentProperty, value);
	}

	public static DependencyProperty CurrentProperty { get; } =
		DependencyProperty.Register(nameof(Current), typeof(CountdownViewModel), typeof(EventStrip), new PropertyMetadata(null, (d, _) => ((EventStrip)d).OnCurrentChanged()));

	public Orientation Orientation { get; private set; } = Orientation.Horizontal;

	public void SetLayout(Orientation orientation, double tileWidth, double tileHeight, double gap, Thickness padding)
	{
		_tileWidth = tileWidth;
		_tileHeight = tileHeight;
		_gap = gap;
		var isAcross = orientation == Orientation.Horizontal;
		if (orientation != Orientation)
		{
			Orientation = orientation;
			List.ItemsPanel = (ItemsPanelTemplate)Resources[isAcross ? "AcrossPanel" : "DownPanel"];
			ScrollViewer.SetHorizontalScrollMode(List, isAcross ? ScrollMode.Enabled : ScrollMode.Disabled);
			ScrollViewer.SetVerticalScrollMode(List, isAcross ? ScrollMode.Disabled : ScrollMode.Enabled);
		}

		var half = gap / 2;
		List.Padding = isAcross
			? new Thickness(Math.Max(0, padding.Left - half), padding.Top, Math.Max(0, padding.Right - half), padding.Bottom)
			: new Thickness(padding.Left, Math.Max(0, padding.Top - half), padding.Right, Math.Max(0, padding.Bottom - half));

		foreach (var container in Realized())
		{
			SizeTile(container);
		}
	}

	/// <summary>
	/// Scrolls so the shown event is in the middle.
	/// </summary>
	public void BringCurrentIntoView(bool animate)
	{
		if (Current is not { } current || ActualWidth <= 0)
		{
			return;
		}

		if (List.ContainerFromItem(current) is not ListViewItem container)
		{
			List.ScrollIntoView(current);
			DispatcherQueue.TryEnqueue(() =>
			{
				if (List.ContainerFromItem(current) is ListViewItem realized)
				{
					Centre(realized, animate: false);
				}
			});
			return;
		}

		Centre(container, animate);
	}

	/// <returns>False when the shown event's preview is not there to take the focus.</returns>
	public bool FocusCurrent() =>
		Current is { } current && List.ContainerFromItem(current) is ListViewItem container && container.Focus(FocusState.Programmatic);

	private void Centre(ListViewItem container, bool animate)
	{
		_scroller ??= FindScroller(List);
		if (_scroller is null)
		{
			return;
		}

		var position = container.TransformToVisual(_scroller).TransformPoint(default);
		if (Orientation == Orientation.Horizontal)
		{
			var offset = _scroller.HorizontalOffset + position.X + container.ActualWidth / 2 - _scroller.ViewportWidth / 2;
			_scroller.ChangeView(Math.Max(0, offset), null, null, !animate);
		}
		else
		{
			var offset = _scroller.VerticalOffset + position.Y + container.ActualHeight / 2 - _scroller.ViewportHeight / 2;
			_scroller.ChangeView(null, Math.Max(0, offset), null, !animate);
		}
	}

	private static ScrollViewer? FindScroller(DependencyObject parent)
	{
		for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
		{
			var child = VisualTreeHelper.GetChild(parent, index);
			if ((child as ScrollViewer ?? FindScroller(child)) is { } found)
			{
				return found;
			}
		}

		return null;
	}

	// Tiles stay realized while the page is away, so they are found in the panel rather than remembered.
	private IEnumerable<ListViewItem> Realized() => List.ItemsPanelRoot?.Children.OfType<ListViewItem>() ?? Enumerable.Empty<ListViewItem>();

	private void OnCurrentChanged()
	{
		foreach (var container in Realized())
		{
			if (List.ItemFromContainer(container) is CountdownViewModel countdown)
			{
				MarkCurrent(container, countdown);
			}
		}
	}

	// Coming back to the page: listen again to the tiles that stayed realized.
	private void HookRealized()
	{
		foreach (var container in Realized())
		{
			if (List.ItemFromContainer(container) is CountdownViewModel countdown && !_containers.ContainsKey(countdown))
			{
				_containers[countdown] = container;
				countdown.PropertyChanged += OnCountdownPropertyChanged;
				Describe(container, countdown);
				SizeTile(container);
				MarkCurrent(container, countdown);
			}
		}
	}

	private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
	{
		var container = (ListViewItem)args.ItemContainer;
		if (args.InRecycleQueue || args.Item is not CountdownViewModel countdown)
		{
			Forget(container);
			return;
		}

		Forget(container);
		_containers[countdown] = container;
		countdown.PropertyChanged += OnCountdownPropertyChanged;
		Describe(container, countdown);
		SizeTile(container);
		MarkCurrent(container, countdown);
	}

	private void Forget(ListViewItem container)
	{
		foreach (var (countdown, _) in _containers.Where(pair => pair.Value == container).ToList())
		{
			countdown.PropertyChanged -= OnCountdownPropertyChanged;
			_containers.Remove(countdown);
		}
	}

	private void ForgetAll()
	{
		foreach (var countdown in _containers.Keys)
		{
			countdown.PropertyChanged -= OnCountdownPropertyChanged;
		}

		_containers.Clear();
	}

	private void OnCountdownPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(CountdownViewModel.SpokenSummary) && sender is CountdownViewModel countdown && _containers.TryGetValue(countdown, out var container))
		{
			Describe(container, countdown);
		}
	}

	private static void Describe(ListViewItem container, CountdownViewModel countdown)
	{
		AutomationProperties.SetName(container, countdown.SpokenSummary);
		AutomationProperties.SetAutomationId(container, $"EventPreview_{countdown.Id}");
	}

	private void SizeTile(ListViewItem container)
	{
		var half = _gap / 2;
		container.Width = _tileWidth;
		container.Height = _tileHeight;
		container.Margin = Orientation == Orientation.Horizontal ? new Thickness(half, 0, half, 0) : new Thickness(0, half, 0, half);
	}

	private void MarkCurrent(ListViewItem container, CountdownViewModel countdown)
	{
		if (container.ContentTemplateRoot is EventTile tile)
		{
			tile.IsCurrent = ReferenceEquals(countdown, Current);
		}
	}

	private void OnItemClick(object sender, ItemClickEventArgs e)
	{
		if (e.ClickedItem is CountdownViewModel countdown)
		{
			ItemInvoked?.Invoke(this, countdown);
		}
	}

	private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
	{
		var container = (args.OriginalSource as DependencyObject) is { } source ? FindContainer(source) : null;
		if (container is null || List.ItemFromContainer(container) is not CountdownViewModel countdown || ItemMenu?.Invoke(countdown) is not { } menu)
		{
			return;
		}

		args.Handled = true;
		FlyoutShowOptions options = new();
		if (args.TryGetPosition(container, out var point))
		{
			options.Position = point;
		}

		menu.ShowAt(container, options);
	}

	private static ListViewItem? FindContainer(DependencyObject element)
	{
		for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
		{
			if (current is ListViewItem container)
			{
				return container;
			}
		}

		return null;
	}

	private void OnDragItemsStarting(object sender, DragItemsStartingEventArgs e) => DraggingChanged?.Invoke(this, true);

	private void OnDragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
	{
		DraggingChanged?.Invoke(this, false);
		if (args.DropResult == DataPackageOperation.Move && args.Items.FirstOrDefault() is CountdownViewModel countdown)
		{
			ItemMoved?.Invoke(this, countdown);
		}
	}
}
