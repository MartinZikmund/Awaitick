using System.Globalization;
using Awaitick.Core.ViewModels;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Awaitick.Dialogs;

public sealed partial class CustomRecurrenceDialog : ContentDialog
{
	public CustomRecurrenceDialog(CustomRecurrenceViewModel viewModel)
	{
		ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
		this.InitializeComponent();

		SetDay(MondayToggle, DayOfWeek.Monday);
		SetDay(TuesdayToggle, DayOfWeek.Tuesday);
		SetDay(WednesdayToggle, DayOfWeek.Wednesday);
		SetDay(ThursdayToggle, DayOfWeek.Thursday);
		SetDay(FridayToggle, DayOfWeek.Friday);
		SetDay(SaturdayToggle, DayOfWeek.Saturday);
		SetDay(SundayToggle, DayOfWeek.Sunday);
	}

	public CustomRecurrenceViewModel ViewModel { get; }

	// Two letters on the button, the full day name for screen readers and tooltips.
	private static void SetDay(ToggleButton toggle, DayOfWeek day)
	{
		var format = CultureInfo.CurrentUICulture.DateTimeFormat;
		toggle.Content = format.GetShortestDayName(day);
		AutomationProperties.SetName(toggle, format.GetDayName(day));
		ToolTipService.SetToolTip(toggle, format.GetDayName(day));
	}
}
