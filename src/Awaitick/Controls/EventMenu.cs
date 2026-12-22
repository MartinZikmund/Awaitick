using System.Windows.Input;
using Awaitick.Core.Models;
using Awaitick.Services.Localization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;

namespace Awaitick.Controls;

/// <summary>
/// The menu of an event: edit, share, duplicate, delete, and moving it in My order.
/// </summary>
public static class EventMenu
{
	/// <param name="moveEarlier">Leave out, with <paramref name="moveLater"/>, when there is nothing to move it past.</param>
	public static MenuFlyout Create(CountdownViewModel countdown, ICommand? moveEarlier, ICommand? moveLater, Orientation orientation)
	{
		MenuFlyout menu = new();
		menu.Items.Add(Item("Edit", "", countdown.GoToEditCommand, null));
		menu.Items.Add(Item("Share", "", countdown.ShareCommand, null));
		menu.Items.Add(Item("Duplicate", "", countdown.DuplicateCommand, null));
		menu.Items.Add(Item("Delete", "", countdown.DeleteCommand, null));
		if (moveEarlier is not null && moveLater is not null)
		{
			var isAcross = orientation == Orientation.Horizontal;
			menu.Items.Add(new MenuFlyoutSeparator());
			menu.Items.Add(Item("MoveEarlier", isAcross ? "" : "", moveEarlier, countdown));
			menu.Items.Add(Item("MoveLater", isAcross ? "" : "", moveLater, countdown));
		}

		return menu;
	}

	/// <param name="canMove">False with a single event, which has nothing to move past.</param>
	public static MenuFlyout Create(CountdownViewModel countdown, bool canMove, ICommand moveEarlier, ICommand moveLater, Orientation orientation) =>
		Create(countdown, canMove ? moveEarlier : null, canMove ? moveLater : null, orientation);

	/// <summary>
	/// Opens the menu where the click or press was, or at the element for the menu key.
	/// </summary>
	public static void Show(MenuFlyout menu, FrameworkElement target, ContextRequestedEventArgs args)
	{
		args.Handled = true;
		FlyoutShowOptions options = new();
		if (args.TryGetPosition(target, out var point))
		{
			options.Position = point;
		}

		menu.ShowAt(target, options);
	}

	/// <returns>The event that was dragged to a new place, or null when the drag did not move it.</returns>
	public static CountdownViewModel? GetMoved(DragItemsCompletedEventArgs args) =>
		args.DropResult == DataPackageOperation.Move ? args.Items.FirstOrDefault() as CountdownViewModel : null;

	private static MenuFlyoutItem Item(string key, string glyph, ICommand command, object? parameter)
	{
		MenuFlyoutItem item = new()
		{
			Text = Localizer.Instance.GetString(key),
			Icon = new FontIcon { Glyph = glyph },
			Command = command,
			CommandParameter = parameter,
		};
		AutomationProperties.SetAutomationId(item, $"EventMenu_{key}");
		return item;
	}
}
