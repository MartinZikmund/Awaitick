using Awaitick.Controls;
using Awaitick.Controls.Editor;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.Home;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace Awaitick.Views;

/// <summary>
/// Where an event starts: your own, a birthday or a trip, or one of the presets as a photo tile with its days left.
/// </summary>
public sealed partial class NewCountdownView : NewCountdownViewBase
{
	private const double MaxContentWidth = 1200;
	private const double StartersMinWidth = 560;

	private readonly Dictionary<string, CountdownViewModel> _tiles = new();
	private readonly TileDescriber _describer = new();
	private ChipGroup<PresetFilter>? _filter;

	public NewCountdownView()
	{
		InitializeComponent();
		Loaded += OnLoaded;
		Unloaded += (_, _) => _describer.DetachAll();
		SizeChanged += (_, _) => ApplyMetrics();
	}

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
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		_filter = new ChipGroup<PresetFilter>(() => viewModel.Filter, filter => viewModel.Filter = filter, FilterAll, FilterHolidays, FilterNationalDays);
		_filter.Update();

		Describe(BirthdayButton, BirthdayTile, viewModel.Personal[0]);
		Describe(TripButton, TripTile, viewModel.Personal[1]);
		AutomationProperties.SetName(OwnButton, $"{Localize("NewCountdown_OwnTitle")}. {Localize("NewCountdown_OwnSubtitle")}");

		ApplyMetrics();
		OwnButton.Focus(FocusState.Programmatic);
	}

	private static string Localize(string key) => Localizer.Instance.GetString(key);

	private void Describe(Button button, EventTile tile, NewEventChoice choice)
	{
		button.Tag = choice;
		tile.Countdown = TileOf(choice);
		AutomationProperties.SetName(button, choice.Preset.Name);
	}

	// The tiles are the same look as the home page's, made from the presets.
	private CountdownViewModel TileOf(NewEventChoice choice)
	{
		if (!_tiles.TryGetValue(choice.Preset.Key, out var tile))
		{
			var model = choice.Preset.Create();
			model.Id = $"new-{choice.Preset.Key}";
			tile = new CountdownViewModel(model, null) { IdeaGlyph = (choice.Preset as PersonalEventPreset)?.Glyph, CountsCalendarDays = true };
			_tiles[choice.Preset.Key] = tile;
		}

		return tile;
	}

	private void ApplyMetrics()
	{
		if (ActualWidth <= 0)
		{
			return;
		}

		var content = Math.Min(ActualWidth, MaxContentWidth);
		var metrics = AllEventsMetrics.Get(content);
		var half = metrics.Gap / 2;
		var side = (ActualWidth - content) / 2 + metrics.Margin;

		Header.Margin = new Thickness(side, 8, side, 8);
		ComingUpGrid.Padding = new Thickness(side - half, 0, side - half, 24 - half);
		Top.Margin = new Thickness(half, 0, -half, 0);

		if (ComingUpGrid.ItemsPanelRoot is ItemsWrapGrid panel)
		{
			panel.ItemWidth = metrics.TileWidth + metrics.Gap;
			panel.ItemHeight = metrics.TileHeight + metrics.Gap;
		}

		foreach (var container in ComingUpGrid.ItemsPanelRoot?.Children.OfType<GridViewItem>() ?? Enumerable.Empty<GridViewItem>())
		{
			container.Margin = new Thickness(half);
		}

		LayOutStarters(metrics, content - 2 * metrics.Margin);
	}

	// Wide: your own event is two tiles wide with the others beside it; narrow: it has a row to itself.
	private void LayOutStarters(AllEventsMetrics metrics, double width)
	{
		OwnButton.Height = BirthdayButton.Height = TripButton.Height = metrics.TileHeight;
		Starters.ColumnSpacing = Starters.RowSpacing = metrics.Gap;

		if (width >= StartersMinWidth && metrics.Columns >= 4)
		{
			Starters.HorizontalAlignment = HorizontalAlignment.Left;
			OwnColumn.Width = new GridLength(2 * metrics.TileWidth + metrics.Gap);
			BirthdayColumn.Width = TripColumn.Width = new GridLength(metrics.TileWidth);
			Place(OwnButton, 0, 0, 1);
			Place(BirthdayButton, 0, 1, 1);
			Place(TripButton, 0, 2, 1);
		}
		else
		{
			Starters.HorizontalAlignment = HorizontalAlignment.Stretch;
			OwnColumn.Width = new GridLength(1, GridUnitType.Star);
			BirthdayColumn.Width = new GridLength(1, GridUnitType.Star);
			TripColumn.Width = new GridLength(0);
			Place(OwnButton, 0, 0, 2);
			Place(BirthdayButton, 1, 0, 1);
			Place(TripButton, 1, 1, 1);
		}
	}

	private static void Place(FrameworkElement element, int row, int column, int columnSpan)
	{
		Grid.SetRow(element, row);
		Grid.SetColumn(element, column);
		Grid.SetColumnSpan(element, columnSpan);
	}

	private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
	{
		var container = (GridViewItem)args.ItemContainer;
		if (args.InRecycleQueue || args.Item is not NewEventChoice choice)
		{
			_describer.Detach(container);
			return;
		}

		var tile = TileOf(choice);
		if (container.ContentTemplateRoot is EventTile eventTile)
		{
			eventTile.Countdown = tile;
		}

		_describer.Attach(container, tile);
		container.Margin = new Thickness(AllEventsMetrics.Get(Math.Min(ActualWidth, MaxContentWidth)).Gap / 2);
	}

	private void OnItemClick(object sender, ItemClickEventArgs e) => ViewModel?.ChooseCommand.Execute(e.ClickedItem);

	private void OnPersonalClick(object sender, RoutedEventArgs e) => ViewModel?.ChooseCommand.Execute(((Button)sender).Tag);
}

public abstract partial class NewCountdownViewBase : PageBase<NewCountdownViewModel>
{
}
