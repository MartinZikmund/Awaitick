using Awaitick.Core.Models;
using Awaitick.Core.Services.Settings;
using MZikmund.Toolkit.WinUI.Infrastructure;

namespace Awaitick.Core.Services.ScheduledNotification;

/// <summary>
/// Silences the notification of the event on screen, and only that one.
/// An event has to stay on screen for a second first, so swiping past it silences nothing.
/// Call it from the UI thread: the delayed work is posted back to it, as the platform services are not thread-safe.
/// </summary>
public class ShownEventNotifications
{
	private static readonly TimeSpan _wait = TimeSpan.FromSeconds(1);

	private readonly IScheduledNotificationService _notificationService;
	private readonly IAppPreferences _appPreferences;
	private readonly TimeProvider _timeProvider;

	private EventCountdown? _shown;
	private EventCountdown? _silenced;
	private SynchronizationContext? _context;
	private bool _windowActive = true;
	private ITimer? _timer;
	private int _generation;
	private bool _clearedLeftovers;

	public ShownEventNotifications(
		IScheduledNotificationService notificationService,
		IAppPreferences appPreferences,
		TimeProvider timeProvider)
	{
		_notificationService = notificationService;
		_appPreferences = appPreferences;
		_timeProvider = timeProvider;
	}

	public void Show(EventCountdown? eventCountdown)
	{
		_context = SynchronizationContext.Current ?? _context;
		ClearLeftovers();
		if (_shown?.Id == eventCountdown?.Id)
		{
			// The same event after an edit or a rollover: keep its fresh dates, and silence the new date too.
			var dateChanged = _silenced is not null && eventCountdown is not null && _silenced.TargetDateTime != eventCountdown.TargetDateTime;
			_shown = eventCountdown;
			if (dateChanged)
			{
				_silenced = null;
				Update();
			}

			return;
		}

		_shown = eventCountdown;
		Update();
	}

	public void SetWindowActive(bool isActive)
	{
		_context = SynchronizationContext.Current ?? _context;
		if (_windowActive == isActive)
		{
			return;
		}

		_windowActive = isActive;
		Update();
	}

	private EventCountdown? Target => _windowActive ? _shown : null;

	private void Update()
	{
		_timer?.Dispose();
		_timer = null;
		var generation = ++_generation;

		if (_silenced is not null && _silenced.Id != Target?.Id)
		{
			Release();
		}

		if (Target is not null && _silenced is null)
		{
			_timer = _timeProvider.CreateTimer(_ => Post(generation), null, _wait, Timeout.InfiniteTimeSpan);
		}
	}

	private void Post(int generation)
	{
		if (_context is null)
		{
			Apply(generation);
		}
		else
		{
			_context.Post(_ => Apply(generation), null);
		}
	}

	private void Apply(int generation)
	{
		var target = Target;
		if (generation != _generation || target is null || _silenced is not null)
		{
			return;
		}

		try
		{
			if (_appPreferences.NotificationsEnabled && _notificationService.HasPermission)
			{
				_notificationService.SuppressCountdownNotification(target);
				_silenced = target;
			}
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to silence the notification of {CountdownId}.", target.Id);
		}
	}

	// A run that ended while an event was silenced (a crash, a kill) left its toasts silenced.
	private void ClearLeftovers()
	{
		if (_clearedLeftovers || !_appPreferences.NotificationsEnabled || !_notificationService.HasPermission)
		{
			return;
		}

		_clearedLeftovers = true;
		Release();
	}

	private void Release()
	{
		_silenced = null;

		try
		{
			_notificationService.UnSuppressAllCountdownNotifications();
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to release silenced notifications.");
		}
	}
}
