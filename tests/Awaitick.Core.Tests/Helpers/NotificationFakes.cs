using Awaitick.Core.Models;
using Awaitick.Core.Services.Home;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.Settings;
using Microsoft.UI.Xaml;

namespace Awaitick.Core.Tests.Helpers;

internal sealed class RecordingNotificationService : IScheduledNotificationService
{
	public List<string> Calls { get; } = [];

	public bool HasPermission { get; set; } = true;

	public void ScheduleCountdownNotification(EventCountdown eventCountdown) => Calls.Add($"schedule {eventCountdown.Id}");

	public void UnscheduleCountdownNotification(EventCountdown eventCountdown) => Calls.Add($"unschedule {eventCountdown.Id}");

	public EventCountdown? LastSuppressed { get; private set; }

	public void SuppressCountdownNotification(EventCountdown eventCountdown)
	{
		Calls.Add($"suppress {eventCountdown.Id}");
		LastSuppressed = eventCountdown;
	}

	public void UnSuppressAllCountdownNotifications() => Calls.Add("unsuppress");

	public Task<bool> RequestPermissionAsync() => Task.FromResult(HasPermission);

	public Task RescheduleAllNotificationsAsync(IEnumerable<EventCountdown> countdowns) => Task.CompletedTask;

	public Task OpenNotificationSettingsAsync() => Task.CompletedTask;
}

internal sealed class FakeAppPreferences : IAppPreferences
{
	public int DataVersion { get; set; }

	public bool FirstStart { get; set; }

	public int LaunchCount { get; set; }

	public bool OfferUserRating { get; set; }

	public ElementTheme Theme { get; set; }

	public bool KeepScreenOn { get; set; }

	public bool NotificationsEnabled { get; set; } = true;

	public EventSortKey SortKey { get; set; }

	public bool SortDescending { get; set; }

	public bool MovingBackgrounds { get; set; }

	public event EventHandler? MovingBackgroundsChanged { add { } remove { } }
}

/// <summary>
/// Time only moves when a test says so; timers fire during <see cref="Advance"/>.
/// </summary>
internal sealed class ManualTimeProvider(DateTimeOffset? now = null, TimeZoneInfo? timeZone = null) : TimeProvider
{
	private readonly List<ManualTimer> _timers = [];
	private DateTimeOffset _now = (now ?? new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero)).ToUniversalTime();

	public override DateTimeOffset GetUtcNow() => _now;

	public override TimeZoneInfo LocalTimeZone => timeZone ?? base.LocalTimeZone;

	public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
	{
		ManualTimer timer = new(this, callback, state);
		timer.Change(dueTime, period);
		_timers.Add(timer);
		return timer;
	}

	public void Advance(TimeSpan by)
	{
		var target = _now + by;
		while (true)
		{
			var next = _timers.Where(t => t.Due is not null && t.Due <= target).OrderBy(t => t.Due).FirstOrDefault();
			if (next is null)
			{
				break;
			}

			_now = next.Due!.Value;
			next.Fire();
		}

		_now = target;
	}

	private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
	{
		public DateTimeOffset? Due { get; private set; }

		public bool Change(TimeSpan dueTime, TimeSpan period)
		{
			Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._now + dueTime;
			return true;
		}

		public void Fire()
		{
			Due = null;
			callback(state);
		}

		public void Dispose()
		{
			Due = null;
			owner._timers.Remove(this);
		}

		public ValueTask DisposeAsync()
		{
			Dispose();
			return ValueTask.CompletedTask;
		}
	}
}
