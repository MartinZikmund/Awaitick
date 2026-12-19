using System.Numerics;
using Awaitick.Core.Messages;
using Awaitick.Core.Services.Home;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Windows.UI.ViewManagement;

namespace Awaitick.Views.Home;

/// <summary>
/// Shows the previews, the dots and the event's buttons for the current mode, and fades all buttons together.
/// Switching modes is one motion: the strip slides away and fades while the dots fade in.
/// </summary>
internal sealed class HomeChrome
{
	private static readonly TimeSpan ModeDuration = TimeSpan.FromMilliseconds(320);
	private static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(400);
	private const float StripShift = 32;

	private readonly HomeModeController _home;
	private readonly UIElement _chrome;
	private readonly UIElement _strip;
	private readonly UIElement _dots;
	private readonly UIElement _eventButtons;
	private readonly IMessenger _messenger;
	private readonly UISettings _uiSettings = new();
	private readonly HashSet<string> _holds = new();
	private readonly Dictionary<UIElement, DispatcherQueueTimer> _collapsing = new();
	private bool? _shownChrome;

	public HomeChrome(HomeModeController home, UIElement chrome, UIElement strip, UIElement dots, UIElement eventButtons, IMessenger messenger)
	{
		_home = home;
		_chrome = chrome;
		_strip = strip;
		_dots = dots;
		_eventButtons = eventButtons;
		_messenger = messenger;
	}

	public bool IsStripOnSide { get; set; }

	private bool HasSeveralEvents => _home.EventCount > 1;

	public bool IsStripShown => HasSeveralEvents && _home.Mode == HomeMode.Previews;

	/// <param name="animate">False when the page appears, so it starts in place.</param>
	public void Apply(bool animate)
	{
		animate &= _uiSettings.AnimationsEnabled;
		var strip = IsStripShown;
		var dots = HasSeveralEvents && _home.Mode == HomeMode.Dots;
		var eventButtons = _home.EventCount > 0 && _home.Mode == HomeMode.Dots;
		Reveal(_strip, strip, IsStripOnSide ? new Vector3(StripShift, 0, 0) : new Vector3(0, StripShift, 0), animate);
		Reveal(_dots, dots, Vector3.Zero, animate);
		Reveal(_eventButtons, eventButtons, Vector3.Zero, animate);

		var isShown = _home.IsChromeVisible;
		_chrome.OpacityTransition = animate ? new ScalarTransition { Duration = FadeDuration } : null;
		_chrome.Opacity = isShown ? 1 : 0;
		_chrome.IsHitTestVisible = isShown;
		if (_shownChrome != isShown)
		{
			_shownChrome = isShown;
			_messenger.Send(new OverlayVisibilityChangedMessage(isShown));
		}
	}

	/// <summary>
	/// Leaving the page: the title bar comes back for the next one.
	/// </summary>
	public void Reset()
	{
		_shownChrome = null;
		_messenger.Send(new OverlayVisibilityChangedMessage(true));
	}

	/// <summary>
	/// Nothing fades while something is held: a menu, a drag, or keyboard or screen reader focus on a button.
	/// </summary>
	public void SetHeld(string reason, bool isHeld)
	{
		if (isHeld)
		{
			_holds.Add(reason);
		}
		else
		{
			_holds.Remove(reason);
		}

		_home.IsHeld = _holds.Count > 0;
	}

	public void UpdateFocusHold(XamlRoot? xamlRoot)
	{
		var focused = xamlRoot is null ? null : FocusManager.GetFocusedElement(xamlRoot) as Control;
		var isHeld = focused is not null
			&& IsInside(focused, _chrome)
			&& (focused.FocusState == FocusState.Keyboard
				|| (focused.FocusState == FocusState.Programmatic && AutomationPeer.ListenerExists(AutomationEvents.AutomationFocusChanged)));
		SetHeld("focus", isHeld);
	}

	private static bool IsInside(DependencyObject element, UIElement container)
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

	// Uno: OpacityTransition and TranslationTransition are not implemented, so the parts switch without motion there.
	private void Reveal(UIElement element, bool show, Vector3 shift, bool animate)
	{
		element.OpacityTransition = animate ? new ScalarTransition { Duration = ModeDuration } : null;
		element.TranslationTransition = animate ? new Vector3Transition { Duration = ModeDuration } : null;
		element.IsHitTestVisible = show;
		if (_collapsing.Remove(element, out var pending))
		{
			pending.Stop();
		}

		if (show)
		{
			element.Visibility = Visibility.Visible;
			element.Opacity = 1;
			element.Translation = Vector3.Zero;
			return;
		}

		element.Opacity = 0;
		element.Translation = shift;
		if (!animate)
		{
			element.Visibility = Visibility.Collapsed;
			return;
		}

		// Out of the way for focus and screen readers once the motion is over.
		var timer = DispatcherQueue.GetForCurrentThread().CreateTimer();
		timer.IsRepeating = false;
		timer.Interval = ModeDuration;
		timer.Tick += (_, _) =>
		{
			_collapsing.Remove(element);
			element.Visibility = Visibility.Collapsed;
		};
		_collapsing[element] = timer;
		timer.Start();
	}
}
