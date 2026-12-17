using Awaitick.Core.ViewModels;
#if HAS_UNO
using WindowActivationState = Windows.UI.Core.CoreWindowActivationState;
#endif

namespace Awaitick.Views;

public sealed partial class CountdownEditorView : CountdownEditorViewBase
{
	private Window? _window;

	public CountdownEditorView()
	{
		this.InitializeComponent();
		Loaded += OnViewLoaded;
		Unloaded += OnViewUnloaded;
	}

	private void OnViewLoaded(object sender, RoutedEventArgs e)
	{
		// Dismiss any open picker flyout when the window is deactivated (e.g. Alt+Tab).
		// Leaving a TimePicker/CalendarDatePicker light-dismiss popup open across a
		// window deactivate/reactivate can freeze or crash the app on Windows (#479).
		_window ??= (Application.Current as CountdownsApp)?.MainWindow;
		if (_window is not null)
		{
			_window.Activated -= OnWindowActivated;
			_window.Activated += OnWindowActivated;
		}
	}

	private void OnViewUnloaded(object sender, RoutedEventArgs e)
	{
		if (_window is not null)
		{
			_window.Activated -= OnWindowActivated;
			_window = null;
		}
	}

	private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
	{
		if (args.WindowActivationState != WindowActivationState.Deactivated)
		{
			return;
		}

		DismissOpenPickerFlyouts();
	}

	// The view model may refuse a choice (repeating needs Pro) while the ComboBox is still committing it.
	// The ComboBox then keeps showing the refused item although its SelectedItem was put back, so once
	// the commit is over, compare what is shown with what is chosen and re-select if they differ.
	private void RepeatComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
		DispatcherQueue.TryEnqueue(() =>
		{
			if (ViewModel?.Recurrence.SelectedRepeatChoice is { } choice &&
				(!ReferenceEquals(RepeatComboBox.SelectedItem, choice) || !ReferenceEquals(RepeatComboBox.SelectionBoxItem, choice)))
			{
				RepeatComboBox.SelectedIndex = -1;
				RepeatComboBox.SelectedItem = choice;
			}
		});

	private void DismissOpenPickerFlyouts()
	{
		if (XamlRoot is null)
		{
			return;
		}

		try
		{
			var openPopups = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(XamlRoot);
			foreach (var popup in openPopups)
			{
				// Only dismiss transient light-dismiss popups (picker/combo flyouts);
				// never modal popups such as ContentDialog.
				if (popup.IsLightDismissEnabled)
				{
					popup.IsOpen = false;
				}
			}
		}
		catch
		{
			// Never let defensive cleanup throw during deactivation.
		}
	}
}

public abstract partial class CountdownEditorViewBase : PageBase<CountdownEditorViewModel>
{
}
