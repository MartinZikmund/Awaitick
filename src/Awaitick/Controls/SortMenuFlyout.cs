using System.Windows.Input;
using Awaitick.Core.Services.Home;
using Awaitick.Services.Localization;
using Microsoft.UI.Xaml.Automation;

namespace Awaitick.Controls;

/// <summary>
/// Date, Name or My order, then the direction where it has one. Built when it opens, so it always shows the current choice.
/// </summary>
public sealed partial class SortMenuFlyout : MenuFlyout
{
	public SortMenuFlyout()
	{
		Opening += (_, _) => Build();
	}

	public EventSort? Sort
	{
		get => (EventSort?)GetValue(SortProperty);
		set => SetValue(SortProperty, value);
	}

	public static DependencyProperty SortProperty { get; } =
		DependencyProperty.Register(nameof(Sort), typeof(EventSort), typeof(SortMenuFlyout), new PropertyMetadata(null));

	/// <summary>
	/// Called with the chosen <see cref="EventSort"/>.
	/// </summary>
	public ICommand? SetSortCommand
	{
		get => (ICommand?)GetValue(SetSortCommandProperty);
		set => SetValue(SetSortCommandProperty, value);
	}

	public static DependencyProperty SetSortCommandProperty { get; } =
		DependencyProperty.Register(nameof(SetSortCommand), typeof(ICommand), typeof(SortMenuFlyout), new PropertyMetadata(null));

	private void Build()
	{
		var sort = Sort ?? new EventSort(EventSortKey.Date, false);
		Items.Clear();
		Items.Add(Choice("Sort_Date", "SortKey", sort.Key == EventSortKey.Date, new EventSort(EventSortKey.Date, sort.Key == EventSortKey.Date && sort.Descending)));
		Items.Add(Choice("Sort_Name", "SortKey", sort.Key == EventSortKey.Name, new EventSort(EventSortKey.Name, sort.Key == EventSortKey.Name && sort.Descending)));
		Items.Add(Choice("Sort_MyOrder", "SortKey", sort.Key == EventSortKey.MyOrder, new EventSort(EventSortKey.MyOrder, false)));
		if (sort.Key == EventSortKey.MyOrder)
		{
			return;
		}

		var byName = sort.Key == EventSortKey.Name;
		Items.Add(new MenuFlyoutSeparator());
		Items.Add(Choice(byName ? "Sort_AToZ" : "Sort_SoonestFirst", "SortDirection", !sort.Descending, sort with { Descending = false }));
		Items.Add(Choice(byName ? "Sort_ZToA" : "Sort_LatestFirst", "SortDirection", sort.Descending, sort with { Descending = true }));
	}

	private RadioMenuFlyoutItem Choice(string key, string group, bool isChecked, EventSort choice)
	{
		RadioMenuFlyoutItem item = new()
		{
			Text = Localizer.Instance.GetString(key),
			GroupName = group,
			IsChecked = isChecked,
		};
		AutomationProperties.SetAutomationId(item, key);
		item.Click += (_, _) => SetSortCommand?.Execute(choice);
		return item;
	}
}
