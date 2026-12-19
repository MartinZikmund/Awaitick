using Awaitick.Core.Services.Home;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Awaitick.Views.Home;

/// <summary>
/// Fades the home page's buttons when nothing happens and brings them back on any real input.
/// Previews turn into dots unless the pointer is on the strip or the events are being moved through.
/// Resting a mouse or pen on the dots for half a second brings back the previews.
/// </summary>
internal sealed class HomeIdle
{
	private static readonly TimeSpan HoverDelay = TimeSpan.FromSeconds(0.5);
	private static readonly TimeSpan TapAfterWaking = TimeSpan.FromSeconds(0.5);
	private const double Jitter = 2;

	private readonly HomeModeController _home;
	private readonly UIElement _root;
	private readonly FrameworkElement _dots;
	private readonly FrameworkElement _strip;
	private readonly Func<bool> _isSomethingOpen;
	private readonly DispatcherQueueTimer _idle;
	private readonly DispatcherQueueTimer _hover;
	private readonly PointerEventHandler _onPointerMoved;
	private readonly PointerEventHandler _onPointerPressed;
	private readonly PointerEventHandler _onPointerExited;
	private readonly PointerEventHandler _onPointerWheel;
	private readonly KeyEventHandler _onKeyDown;
	private Point? _lastPoint;
	private DateTimeOffset _wokeAt;
	private bool _pressWasFaded;
	private bool _isOverStrip;

	/// <param name="isSomethingOpen">A dialog or menu is open, so nothing fades yet.</param>
	public HomeIdle(HomeModeController home, UIElement root, FrameworkElement dots, FrameworkElement strip, Func<bool> isSomethingOpen)
	{
		_home = home;
		_root = root;
		_dots = dots;
		_strip = strip;
		_isSomethingOpen = isSomethingOpen;
		var queue = DispatcherQueue.GetForCurrentThread();
		_idle = queue.CreateTimer();
		_idle.IsRepeating = false;
		_idle.Tick += (_, _) => OnIdle();
		_hover = queue.CreateTimer();
		_hover.IsRepeating = false;
		_hover.Interval = HoverDelay;
		_hover.Tick += (_, _) => _home.TapDots();
		_onPointerMoved = OnPointerMoved;
		_onPointerPressed = OnPointerPressed;
		_onPointerExited = (_, _) => _isOverStrip = false;
		_onPointerWheel = (_, _) => Wake();
		_onKeyDown = (_, _) => Wake();
	}

	/// <summary>
	/// The tap that brought the buttons back does nothing else.
	/// </summary>
	public bool IsTapSwallowed => _pressWasFaded || DateTimeOffset.Now - _wokeAt < TapAfterWaking;

	public void Start()
	{
		Stop();
		_root.AddHandler(UIElement.PointerMovedEvent, _onPointerMoved, true);
		_root.AddHandler(UIElement.PointerPressedEvent, _onPointerPressed, true);
		_root.AddHandler(UIElement.PointerExitedEvent, _onPointerExited, true);
		_root.AddHandler(UIElement.PointerWheelChangedEvent, _onPointerWheel, true);
		_root.AddHandler(UIElement.KeyDownEvent, _onKeyDown, true);
		_home.Changed += OnHomeChanged;
		_lastPoint = null;
		_isOverStrip = false;
		Restart();
	}

	public void Stop()
	{
		_root.RemoveHandler(UIElement.PointerMovedEvent, _onPointerMoved);
		_root.RemoveHandler(UIElement.PointerPressedEvent, _onPointerPressed);
		_root.RemoveHandler(UIElement.PointerExitedEvent, _onPointerExited);
		_root.RemoveHandler(UIElement.PointerWheelChangedEvent, _onPointerWheel);
		_root.RemoveHandler(UIElement.KeyDownEvent, _onKeyDown);
		_home.Changed -= OnHomeChanged;
		_idle.Stop();
		_hover.Stop();
	}

	/// <summary>
	/// Input the page handles itself, such as a swipe that ended.
	/// </summary>
	public void Wake()
	{
		if (_home.WakeUp())
		{
			_wokeAt = DateTimeOffset.Now;
		}

		Restart();
	}

	private void OnHomeChanged(object? sender, EventArgs e) => Restart();

	private void Restart()
	{
		_idle.Stop();
		if (_home.IdleDelay is { } delay)
		{
			_idle.Interval = delay;
			_idle.Start();
		}
	}

	private void OnIdle()
	{
		if (_isSomethingOpen() || (_isOverStrip && _home.Mode == HomeMode.Previews))
		{
			Restart();
			return;
		}

		_home.IdleElapsed();
	}

	private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
	{
		_pressWasFaded = !_home.IsChromeVisible;
		_hover.Stop();
		Wake();
	}

	private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
	{
		var point = e.GetCurrentPoint(_root);
		if (_lastPoint is { } last && Math.Abs(point.Position.X - last.X) < Jitter && Math.Abs(point.Position.Y - last.Y) < Jitter)
		{
			return;
		}

		_lastPoint = point.Position;
		var isHover = e.Pointer.PointerDeviceType != PointerDeviceType.Touch && !point.IsInContact;
		_isOverStrip = isHover && IsOver(_strip, e);

		// Moving the mouse elsewhere doesn't keep the previews open.
		if (_home.Mode != HomeMode.Previews || _isOverStrip || !_home.IsChromeVisible || !isHover)
		{
			Wake();
		}

		// Only a pointer that really moved onto the dots and rests there counts; touch has no hover.
		var isHovering = isHover && IsOverDots(e);
		if (!isHovering)
		{
			_hover.Stop();
		}
		else if (!_hover.IsRunning)
		{
			_hover.Start();
		}
	}

	private bool IsOverDots(PointerRoutedEventArgs e)
	{
		if (_dots.Visibility != Visibility.Visible || !_dots.IsHitTestVisible || _home.Mode != HomeMode.Dots)
		{
			return false;
		}

		return IsOver(_dots, e);
	}

	private static bool IsOver(FrameworkElement element, PointerRoutedEventArgs e)
	{
		if (element.Visibility != Visibility.Visible || !element.IsHitTestVisible)
		{
			return false;
		}

		var position = e.GetCurrentPoint(element).Position;
		return position.X >= 0 && position.Y >= 0 && position.X <= element.ActualWidth && position.Y <= element.ActualHeight;
	}
}
