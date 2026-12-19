#if !HAS_UNO
using Microsoft.UI.Input;
using Windows.Graphics;
#endif

namespace Awaitick.Views.Home;

/// <summary>
/// Page buttons in the title bar row: kept left of the window's caption buttons and clickable there.
/// Only Windows has caption buttons over the page; elsewhere this does nothing.
/// </summary>
internal sealed class CaptionButtonsArea
{
	private readonly FrameworkElement[] _buttons;
	private readonly Window? _window;
	private bool _isPassingThrough;

	public CaptionButtonsArea(Window? window, bool hasCaptionButtons, params FrameworkElement[] buttons)
	{
		_buttons = buttons;
		_window = hasCaptionButtons ? window : null;
	}

	public event EventHandler? Changed;

	public bool HasCaptionButtons => _window is not null;

	/// <summary>
	/// The width the caption buttons take on the right, in view pixels.
	/// </summary>
	public double RightInset
	{
		get
		{
#if !HAS_UNO
			if (_window is not null && _buttons[0].XamlRoot is { } root && root.RasterizationScale > 0)
			{
				return _window.AppWindow.TitleBar.RightInset / root.RasterizationScale;
			}
#endif
			return 0;
		}
	}

	public void Start()
	{
		if (_window is null)
		{
			return;
		}

		_window.SizeChanged -= OnWindowSizeChanged;
		_window.SizeChanged += OnWindowSizeChanged;
		foreach (var buttons in _buttons)
		{
			buttons.LayoutUpdated -= OnButtonsLayoutUpdated;
			buttons.LayoutUpdated += OnButtonsLayoutUpdated;
		}
	}

	public void Stop()
	{
		if (_window is null)
		{
			return;
		}

		_window.SizeChanged -= OnWindowSizeChanged;
		foreach (var buttons in _buttons)
		{
			buttons.LayoutUpdated -= OnButtonsLayoutUpdated;
		}

		SetPassthrough(false);
	}

	/// <summary>
	/// While the buttons show, clicks on them reach the page instead of moving the window.
	/// </summary>
	public void SetPassthrough(bool isOn)
	{
		_isPassingThrough = isOn;
		Update();
	}

	private void OnWindowSizeChanged(object sender, WindowSizeChangedEventArgs args) => Changed?.Invoke(this, EventArgs.Empty);

	private void OnButtonsLayoutUpdated(object? sender, object e) => Update();

	private void Update()
	{
#if !HAS_UNO
		if (_window is null)
		{
			return;
		}

		var areas = _isPassingThrough
			? _buttons.Select(Area).Where(area => !area.IsEmpty).Select(area => new RectInt32((int)area.X, (int)area.Y, (int)area.Width, (int)area.Height)).ToArray()
			: [];

		// WinUI drops these whenever it lays the title bar out again, so compare with what is really set.
		var source = InputNonClientPointerSource.GetForWindowId(_window.AppWindow.Id);
		if (areas.SequenceEqual(source.GetRegionRects(NonClientRegionKind.Passthrough)))
		{
			return;
		}

		if (areas.Length == 0)
		{
			source.ClearRegionRects(NonClientRegionKind.Passthrough);
		}
		else
		{
			source.SetRegionRects(NonClientRegionKind.Passthrough, areas);
		}
#endif
	}

	private static Windows.Foundation.Rect Area(FrameworkElement buttons)
	{
		if (buttons.XamlRoot is not { } root || buttons.ActualWidth <= 0 || buttons.Visibility != Visibility.Visible)
		{
			return Windows.Foundation.Rect.Empty;
		}

		var bounds = buttons.TransformToVisual(null).TransformBounds(new(0, 0, buttons.ActualWidth, buttons.ActualHeight));
		var scale = root.RasterizationScale;
		return new(Math.Round(bounds.X * scale), Math.Round(bounds.Y * scale), Math.Round(bounds.Width * scale), Math.Round(bounds.Height * scale));
	}
}
