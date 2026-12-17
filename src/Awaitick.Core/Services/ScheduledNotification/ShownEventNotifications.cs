using Awaitick.Core.Models;
using Awaitick.Core.Services.Settings;

namespace Awaitick.Core.Services.ScheduledNotification;

/// <summary>
/// Silences the notification of the event on screen, and only that one.
/// An event has to stay on screen for a second first, so swiping past it silences nothing.
/// </summary>
public class ShownEventNotifications
{
	private static readonly TimeSpan _wait = TimeSpan.FromSeconds(1);

	private readonly IScheduledNotificationService _notificationService;
	private readonly IAppPreferences _appPreferences;
	private readonly TimeProvider _timeProvider;
	private readonly object _gate = new();

	private EventCountdown? _shown;
	private EventCountdown? _silenced;
	private bool _windowActive = true;
	private ITimer? _timer;
	private int _generation;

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
		lock (_gate)
		{
			if (_shown?.Id == eventCountdown?.Id)
			{
				return;
			}

			_shown = eventCountdown;
			Update();
		}
	}

	public void SetWindowActive(bool isActive)
	{
		lock (_gate)
		{
			if (_windowActive == isActive)
			{
				return;
			}

			_windowActive = isActive;
			Update();
		}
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
			_timer = _timeProvider.CreateTimer(_ => Apply(generation), null, _wait, Timeout.InfiniteTimeSpan);
		}
	}

	private void Apply(int generation)
	{
		lock (_gate)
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
			catch
			{
				// A failed silencing is not worth crashing a timer thread for.
			}
		}
	}

	private void Release()
	{
		_silenced = null;

		try
		{
			_notificationService.UnSuppressAllCountdownNotifications();
		}
		catch
		{
			// Nothing more to do; the toast stays silenced until the next release.
		}
	}
}
