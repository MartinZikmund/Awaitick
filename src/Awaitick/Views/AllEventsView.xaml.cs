using System.ComponentModel;
using Awaitick.Controls;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Home;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace Awaitick.Views;

/// <summary>
/// All events as a grid of tiles with days, hours and minutes, ticking. Selecting one shows it on the home page.
/// </summary>
public sealed partial class AllEventsView : AllEventsViewBase
{
	private readonly DispatcherQueueTimer _clock;
	private readonly TileDescriber _describer = new();
	private AllEventsMetrics? _metrics;

	public AllEventsView()
	{
		InitializeComponent();
		_clock = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_clock.Interval = TimeSpan.FromSeconds(1);
		_clock.Tick += (_, _) => ViewModel?.Tick();
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		SizeChanged += (_, _) => ApplyMetrics();
	}

	public static string SortLabel(EventSort? sort) => Localizer.Instance.GetString((sort ?? new EventSort(EventSortKey.Date, false)).LabelKey);

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (!e.Handled && e.Key == VirtualKey.Escape)
		{
			ViewModel?.GoBack();
			e.Handled = true;
		}
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (ViewModel is { } viewModel)
		{
			viewModel.PropertyChanged -= OnViewModelPropertyChanged;
			viewModel.PropertyChanged += OnViewModelPropertyChanged;
		}

		_clock.Start();
		ApplyMetrics();
		FocusCurrent();
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		if (ViewModel is { } viewModel)
		{
			viewModel.PropertyChanged -= OnViewModelPropertyChanged;
		}

		_clock.Stop();
		_describer.DetachAll();
	}

	// Arrows, Enter and Escape need the focus in the grid, on the event that is shown.
	private void FocusCurrent()
	{
		if (ViewModel?.Current is not { } current)
		{
			return;
		}

		EventGrid.ScrollIntoView(current);
		DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
		{
			if (EventGrid.ContainerFromItem(current) is GridViewItem container)
			{
				container.Focus(FocusState.Programmatic);
			}
		});
	}

	private void ApplyMetrics()
	{
		if (ActualWidth <= 0)
		{
			return;
		}

		_metrics = AllEventsMetrics.Get(ActualWidth);
		var half = _metrics.Gap / 2;
		Header.Margin = new Thickness(_metrics.Margin, 8, _metrics.Margin, 8);
		EventGrid.Padding = new Thickness(_metrics.Margin - half, 0, _metrics.Margin - half, 24 - half);
		if (EventGrid.ItemsPanelRoot is ItemsWrapGrid panel)
		{
			panel.ItemWidth = _metrics.TileWidth + _metrics.Gap;
			panel.ItemHeight = _metrics.TileHeight + _metrics.Gap;
		}

		foreach (var container in EventGrid.ItemsPanelRoot?.Children.OfType<GridViewItem>() ?? Enumerable.Empty<GridViewItem>())
		{
			container.Margin = new Thickness(half);
		}
	}

	private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
	{
		var container = (GridViewItem)args.ItemContainer;
		if (args.InRecycleQueue || args.Item is not CountdownViewModel countdown)
		{
			_describer.Detach(container);
			return;
		}

		_describer.Attach(container, countdown);
		container.Margin = new Thickness((_metrics?.Gap ?? 12) / 2);
		MarkCurrent(container, countdown);
	}

	// The marker follows the shown event, also when it is deleted or changed from here.
	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName != nameof(AllEventsViewModel.Current))
		{
			return;
		}

		foreach (var container in EventGrid.ItemsPanelRoot?.Children.OfType<GridViewItem>() ?? Enumerable.Empty<GridViewItem>())
		{
			if (EventGrid.ItemFromContainer(container) is CountdownViewModel countdown)
			{
				MarkCurrent(container, countdown);
			}
		}
	}

	private void MarkCurrent(GridViewItem container, CountdownViewModel countdown)
	{
		if (container.ContentTemplateRoot is EventTile tile)
		{
			tile.IsCurrent = ReferenceEquals(countdown, ViewModel?.Current);
		}
	}

	private void OnItemClick(object sender, ItemClickEventArgs e) => ViewModel?.SelectCommand.Execute(e.ClickedItem);

	private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
	{
		var container = args.OriginalSource is DependencyObject source ? FindContainer(source) : null;
		if (ViewModel is not { } viewModel || container is null || EventGrid.ItemFromContainer(container) is not CountdownViewModel countdown)
		{
			return;
		}

		EventMenu.Show(EventMenu.Create(countdown, viewModel.Events.Count > 1, viewModel.MoveEarlierCommand, viewModel.MoveLaterCommand, Orientation.Horizontal), container, args);
	}

	private static GridViewItem? FindContainer(DependencyObject element)
	{
		for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
		{
			if (current is GridViewItem container)
			{
				return container;
			}
		}

		return null;
	}

	private void OnDragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
	{
		if (EventMenu.GetMoved(args) is { } countdown && ViewModel is { } viewModel)
		{
			_ = viewModel.MoveEventAsync(countdown.Id, viewModel.Events.IndexOf(countdown));
		}
	}
}

public abstract partial class AllEventsViewBase : PageBase<AllEventsViewModel>
{
}
