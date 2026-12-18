using System.ComponentModel;
using Awaitick.Controls;
using Awaitick.Controls.Editor;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Messages;
using Awaitick.Core.Services.Home;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;
using Awaitick.Views.Home;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;
#if HAS_UNO
using WindowActivationState = Windows.UI.Core.CoreWindowActivationState;
#endif

namespace Awaitick.Views;

/// <summary>
/// Edits the event on its own full-size photo: the name in place, one small panel at a time.
/// </summary>
public sealed partial class CountdownEditorView : CountdownEditorViewBase, IHandlesBack, ICountdownEditorViewService
{
	private readonly DispatcherQueueTimer _clock;
	private readonly IMessenger _messenger = IoC.GetRequiredService<IMessenger>();
	private readonly Dictionary<EditorPanel, (EditorPanelBase Panel, ToggleButton Button)> _panels;
	private readonly ScaleTransform _panelScale = new();
	private readonly ScaleTransform _trayScale = new();
	private CaptionButtonsArea? _caption;
	private CountdownEditorViewModel? _listeningTo;
	private EditorMetrics? _metrics;
	private EditorPanel? _shownPanel;
	private double _topBarBottom;
	private Window? _window;
	private bool _isShown;
	private bool _isInsetQueued;

	public CountdownEditorView()
	{
		InitializeComponent();

		// Kept while Get Pro is open, so coming back finds the edit as it was.
		NavigationCacheMode = NavigationCacheMode.Enabled;
		_panels = new()
		{
			[EditorPanel.When] = (WhenPanel, WhenButton),
			[EditorPanel.Style] = (StylePanel, StyleButton),
			[EditorPanel.Photo] = (PhotoPanel, PhotoButton),
			[EditorPanel.Party] = (PartyPanel, PartyButton),
		};
		PanelHost.RenderTransform = _panelScale;
		PanelHost.RenderTransformOrigin = new Windows.Foundation.Point(1, 1);
		Tray.RenderTransform = _trayScale;

		_clock = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_clock.Interval = TimeSpan.FromSeconds(1);
		_clock.Tick += (_, _) => ViewModel?.Preview?.UpdateBindings();
		Stage.RegisterPropertyChangedCallback(EventStage.TextElementThemeProperty, (_, _) => OnTextThemeChanged());
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		SizeChanged += (_, _) => ApplyLayout();
		PanelHost.SizeChanged += (_, _) => UpdateInset();
		DoneButton.SizeChanged += (_, _) => ReserveTitleBar();
	}

	public override bool BlendsInTitleBar => true;

	public static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

	// System back and the title bar's back: with changes, ask first.
	public bool TryHandleBack()
	{
		if (ViewModel is not { HasChanges: true } viewModel)
		{
			return false;
		}

		if (!viewModel.CancelCommand.IsRunning)
		{
			viewModel.CancelCommand.Execute(null);
		}

		return true;
	}

	public async Task<bool> ConfirmDiscardAsync()
	{
		ContentDialog dialog = new()
		{
			Title = Localizer.Instance.GetString("DiscardChanges_Title"),
			Content = Localizer.Instance.GetString("DiscardChanges_Content"),
			PrimaryButtonText = Localizer.Instance.GetString("DiscardChanges_Discard"),
			CloseButtonText = Localizer.Instance.GetString("DiscardChanges_Keep"),
			DefaultButton = ContentDialogButton.Close,
			XamlRoot = XamlRoot,
			RequestedTheme = ActualTheme,
		};
		return await dialog.ShowAsync() == ContentDialogResult.Primary;
	}

	protected override void OnNavigatedTo(NavigationEventArgs e)
	{
		base.OnNavigatedTo(e);
		_isShown = true;
		if (ViewModel is { } viewModel)
		{
			viewModel.View = this;
			Listen(viewModel);
		}

		_clock.Start();
		ShowPanel();
		OnTextThemeChanged();
	}

	protected override void OnNavigatedFrom(NavigationEventArgs e)
	{
		base.OnNavigatedFrom(e);
		_isShown = false;
		_clock.Stop();
		_caption?.SetPassthrough(false);
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled || e.Key != VirtualKey.Escape || ViewModel is not { } viewModel)
		{
			return;
		}

		e.Handled = true;
		if (viewModel.OpenPanel is not null)
		{
			viewModel.OpenPanel = null;
		}
		else if (!viewModel.CancelCommand.IsRunning)
		{
			viewModel.CancelCommand.Execute(null);
		}
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		_caption?.Stop();
		_caption = new CaptionButtonsArea((Application.Current as CountdownsApp)?.MainWindow, Shell?.HasCustomTitleBar == true, CancelButton, DoneButton);
		_caption.Changed += OnCaptionChanged;
		_caption.Start();
		_caption.SetPassthrough(_isShown);

		// Leaving a picker's light-dismiss popup open across a window deactivation can freeze or crash the app on Windows (#479).
		_window = (Application.Current as CountdownsApp)?.MainWindow;
		if (_window is not null)
		{
			_window.Activated -= OnWindowActivated;
			_window.Activated += OnWindowActivated;
		}

		ApplyLayout();
		if (ViewModel?.Preview is not null)
		{
			TakeFocus();
		}
	}

	// A new event starts with its name; otherwise the page has the focus, so Tab starts at Cancel.
	private void TakeFocus() => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
	{
		if (ViewModel?.OpenPanel is not null)
		{
			return;
		}

		if (ViewModel?.Name.Length != 0 || FindNameBox(Stage) is not { } nameBox || !nameBox.Focus(FocusState.Programmatic))
		{
			Focus(FocusState.Programmatic);
		}
	});

	private static TextBox? FindNameBox(DependencyObject parent)
	{
		for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
		{
			var child = VisualTreeHelper.GetChild(parent, i);
			if (child is TextBox box)
			{
				return box;
			}

			if (FindNameBox(child) is { } found)
			{
				return found;
			}
		}

		return null;
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		Listen(null);
		if (_caption is not null)
		{
			_caption.Changed -= OnCaptionChanged;
			_caption.Stop();
			_caption = null;
		}

		if (_window is not null)
		{
			_window.Activated -= OnWindowActivated;
			_window = null;
		}
	}

	private void OnCaptionChanged(object? sender, EventArgs e) => ApplyLayout();

	private void Listen(CountdownEditorViewModel? viewModel)
	{
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged -= OnViewModelPropertyChanged;
			_listeningTo.CelebrationTried -= OnCelebrationTried;
		}

		_listeningTo = viewModel;
		if (viewModel is not null)
		{
			viewModel.PropertyChanged += OnViewModelPropertyChanged;
			viewModel.CelebrationTried += OnCelebrationTried;
		}
	}

	private void OnCelebrationTried(object? sender, EventArgs e) => Stage.Celebrate();

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(CountdownEditorViewModel.OpenPanel):
				ShowPanel();
				break;
			case nameof(CountdownEditorViewModel.Preview) when ViewModel?.Preview is not null && IsLoaded:
				TakeFocus();
				break;
		}
	}

	private void OnTrayButtonClick(object sender, RoutedEventArgs e)
	{
		if (sender is ToggleButton { Tag: string tag })
		{
			ViewModel?.TogglePanelCommand.Execute(Enum.Parse<EditorPanel>(tag));
		}

		ShowPanel();
	}

	private void OnDateRequested(object? sender, EventArgs e)
	{
		if (ViewModel is { } viewModel)
		{
			viewModel.OpenPanel = EditorPanel.When;
		}
	}

	// Focus goes into a panel when it opens, and back to its button when it closes.
	private void ShowPanel()
	{
		var open = ViewModel?.OpenPanel;
		var focused = XamlRoot is { } root ? FocusManager.GetFocusedElement(root) as DependencyObject : null;
		var hadFocus = focused is not null && IsWithin(focused, PanelHost);
		var closed = _shownPanel;
		foreach (var (key, (panel, button)) in _panels)
		{
			panel.Visibility = Show(key == open);
			button.IsChecked = key == open;
		}

		PanelHost.Visibility = Show(open is not null);
		if (open != _shownPanel)
		{
			PanelScroller.ChangeView(null, 0, null, disableAnimation: true);
		}

		_shownPanel = open;
		ApplyLayout();

		if (open is { } opened && opened != closed)
		{
			DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => _panels[opened].Panel.FocusFirst());
		}
		else if (open is null && closed is { } wasOpen && hadFocus)
		{
			_panels[wasOpen].Button.Focus(FocusState.Programmatic);
		}
	}

	private void ApplyLayout()
	{
		if (_caption is null || ActualWidth <= 0 || ActualHeight <= 0)
		{
			return;
		}

		var titleBarHeight = (double)Application.Current.Resources["TitleBarHeight"];
		var inTitleBar = _caption.HasCaptionButtons;
		var top = inTitleBar ? (titleBarHeight - 40) / 2 : 14;
		CancelButton.Margin = new Thickness(inTitleBar ? 8 : 14, top, 0, 0);
		DoneButton.Margin = new Thickness(0, top, inTitleBar ? _caption.RightInset + 4 : 14, 0);
		_topBarBottom = inTitleBar ? titleBarHeight + 8 : top + 50;

		var metrics = _metrics = EditorMetrics.Get(ActualWidth, ActualHeight, _topBarBottom);
		PanelHost.Width = metrics.PanelWidth;
		PanelHost.MaxHeight = metrics.PanelMaxHeight;
		PanelHost.Margin = metrics.PanelMargin;
		PanelHost.HorizontalAlignment = metrics.Placement switch
		{
			EditorPanelPlacement.Below => HorizontalAlignment.Stretch,
			EditorPanelPlacement.Bottom => HorizontalAlignment.Center,
			_ => HorizontalAlignment.Right,
		};
		PanelHost.VerticalAlignment = metrics.Placement == EditorPanelPlacement.Right ? VerticalAlignment.Stretch : VerticalAlignment.Bottom;
		PanelHost.RenderTransformOrigin = new Windows.Foundation.Point(metrics.Placement == EditorPanelPlacement.Bottom ? 0.5 : 1, 1);
		_panelScale.ScaleX = _panelScale.ScaleY = metrics.Scale;

		Tray.HorizontalAlignment = metrics.CentresButtons ? HorizontalAlignment.Center : HorizontalAlignment.Left;
		Tray.Margin = metrics.ButtonsMargin;
		Tray.RenderTransformOrigin = new Windows.Foundation.Point(metrics.CentresButtons ? 0.5 : 0, 1);
		_trayScale.ScaleX = _trayScale.ScaleY = metrics.Scale;
		foreach (var (_, button) in _panels.Values)
		{
			button.Height = metrics.StacksButtonLabels ? EditorMetrics.StackedButtonHeight : EditorMetrics.ButtonHeight;
			button.Padding = metrics.StacksButtonLabels ? new Thickness(10, 0, 10, 0) : new Thickness(14, 0, 14, 0);
			if (button.Content is StackPanel content)
			{
				content.Orientation = metrics.StacksButtonLabels ? Orientation.Vertical : Orientation.Horizontal;
				content.Spacing = metrics.StacksButtonLabels ? 3 : 8;
				if (content.Children.OfType<TextBlock>().FirstOrDefault() is { } label)
				{
					label.FontSize = metrics.StacksButtonLabels ? 12 : 14;
					label.HorizontalAlignment = HorizontalAlignment.Center;
				}
			}
		}

		UpdateInset();
		ReserveTitleBar();
	}

	// The event's text moves out of the way of the open panel and the buttons; the photo stays.
	// After layout, not during it: moving the text lays the stage out again.
	private void UpdateInset()
	{
		if (_isInsetQueued)
		{
			return;
		}

		_isInsetQueued = true;
		DispatcherQueue.TryEnqueue(() =>
		{
			_isInsetQueued = false;
			if (_metrics is not { } metrics)
			{
				return;
			}

			var isOpen = PanelHost.Visibility == Visibility.Visible;
			Stage.ContentInset = metrics.ContentInset(_topBarBottom, isOpen ? PanelHost.ActualWidth : 0, isOpen ? PanelHost.ActualHeight : 0);
		});
	}

	private void ReserveTitleBar()
	{
		if (_caption?.HasCaptionButtons == true)
		{
			Shell?.ReserveTitleBarRight(DoneButton.Margin.Right + DoneButton.ActualWidth + 8);
		}
	}

	// Title bar buttons sit on the photo, so they follow the event's text.
	private void OnTextThemeChanged()
	{
		if (!_isShown)
		{
			return;
		}

		_messenger.Send(new TitleBarThemeOverrideMessage(Stage.TextElementTheme switch
		{
			ElementTheme.Dark => ApplicationTheme.Dark,
			ElementTheme.Light => ApplicationTheme.Light,
			_ => null,
		}));
	}

	// Name and date are edited by tapping them; anywhere else on the event a tap closes the panel.
	private void OnStageTapped(object sender, TappedRoutedEventArgs e)
	{
		if (!IsOnStageControl(e.OriginalSource as DependencyObject) && ViewModel is { OpenPanel: not null } viewModel)
		{
			viewModel.OpenPanel = null;
		}
	}

	private void OnStageManipulationStarting(object sender, ManipulationStartingRoutedEventArgs e)
	{
		if (ViewModel?.IsBackgroundImageSet != true || IsOnStageControl(e.OriginalSource as DependencyObject))
		{
			e.Mode = ManipulationModes.None;
		}
	}

	private void OnStageManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
	{
		if (ViewModel is { } viewModel && ActualHeight > 0)
		{
			viewModel.BackgroundImageVerticalPosition = Math.Clamp(viewModel.BackgroundImageVerticalPosition - e.Delta.Translation.Y / ActualHeight, 0, 1);
		}
	}

	private bool IsOnStageControl(DependencyObject? element)
	{
		for (var current = element; current is not null && current != StageHost; current = VisualTreeHelper.GetParent(current))
		{
			if (current is ButtonBase or TextBox)
			{
				return true;
			}
		}

		return false;
	}

	private static bool IsWithin(DependencyObject element, DependencyObject container)
	{
		for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
		{
			if (current == container)
			{
				return true;
			}
		}

		return false;
	}

	private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
	{
		if (args.WindowActivationState != WindowActivationState.Deactivated || XamlRoot is null)
		{
			return;
		}

		try
		{
			// Only light-dismiss popups (pickers, combo boxes); never a dialog.
			foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(XamlRoot))
			{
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
