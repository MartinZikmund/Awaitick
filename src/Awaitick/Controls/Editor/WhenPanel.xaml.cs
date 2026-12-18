using Awaitick.Services.Localization;

namespace Awaitick.Controls.Editor;

/// <summary>
/// The day and time, quick picks, and how the event repeats.
/// </summary>
public sealed partial class WhenPanel : EditorPanelBase
{
	public WhenPanel()
	{
		InitializeComponent();
	}

	public static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

	public static string RepeatName(bool hasPro) => Localizer.Instance.GetString(hasPro ? "Repeat" : "Repeat_NameWithPro");

	public static Visibility Hide(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

	// The summary only says more than the chosen repeat for custom and moving dates.
	public static Visibility ShowUnlessSame(string? text, string? other) => Hide(string.Equals(text, other, StringComparison.Ordinal));

	// The view model may refuse a choice (repeating needs Pro) while the ComboBox is still committing it.
	// The ComboBox then keeps showing the refused item although its SelectedItem was put back, so once
	// the commit is over, compare what is shown with what is chosen and re-select if they differ.
	private void OnRepeatSelectionChanged(object sender, SelectionChangedEventArgs e) =>
		DispatcherQueue.TryEnqueue(() =>
		{
			if (ViewModel?.Recurrence.SelectedRepeatChoice is { } choice &&
				(!ReferenceEquals(RepeatComboBox.SelectedItem, choice) || !ReferenceEquals(RepeatComboBox.SelectionBoxItem, choice)))
			{
				RepeatComboBox.SelectedIndex = -1;
				RepeatComboBox.SelectedItem = choice;
			}
		});
}
