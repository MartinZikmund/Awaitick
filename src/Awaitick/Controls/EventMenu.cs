using System.Windows.Input;
using Awaitick.Core.Models;
using Awaitick.Services.Localization;
using Microsoft.UI.Xaml.Automation;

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
