#if __IOS__
using Awaitick.Core.Models;
using Awaitick.Core.Services.ScheduledNotification;
using Foundation;
using UserNotifications;

namespace Awaitick.Services.ScheduledNotification;

/// <summary>
/// iOS implementation of scheduled notifications using UNUserNotificationCenter.
/// </summary>
public class ScheduledNotificationService : IScheduledNotificationService
{
	private readonly ILogger<ScheduledNotificationService> _logger;
	private readonly HashSet<string> _suppressedNotifications = [];
	private bool _hasPermission;

	public ScheduledNotificationService(ILogger<ScheduledNotificationService> logger)
	{
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));
		RegisterNotificationCategories();
		CheckPermission();
	}

	public bool HasPermission => _hasPermission;

	private void RegisterNotificationCategories()
	{
		var snoozeAction = UNNotificationAction.FromIdentifier(
			NotificationConstants.SnoozeActionIdentifier,
			"Snooze",
			UNNotificationActionOptions.None);

		var dismissAction = UNNotificationAction.FromIdentifier(
			NotificationConstants.DismissActionIdentifier,
			"Dismiss",
			UNNotificationActionOptions.Destructive);

		var category = UNNotificationCategory.FromIdentifier(
			NotificationConstants.iOSCategoryIdentifier,
			new[] { snoozeAction, dismissAction },
			Array.Empty<string>(),
			UNNotificationCategoryOptions.CustomDismissAction);

		UNUserNotificationCenter.Current.SetNotificationCategories(
			new NSSet<UNNotificationCategory>(category));
	}

	private void CheckPermission()
	{
		UNUserNotificationCenter.Current.GetNotificationSettings(settings =>
		{
			_hasPermission =
				settings.AuthorizationStatus == UNAuthorizationStatus.Authorized ||
				settings.AuthorizationStatus == UNAuthorizationStatus.Provisional ||
				settings.AuthorizationStatus == UNAuthorizationStatus.Ephemeral;
		});
	}

	public void ScheduleCountdownNotification(EventCountdown eventCountdown)
	{
		// Remove any existing notification first
		UnscheduleCountdownNotification(eventCountdown);

		var times = NotificationOccurrencePlanner.GetTimes(eventCountdown);
		for (var slot = 0; slot < times.Count; slot++)
		{
			// Suppression is for the occurrence on screen; while that one is being celebrated, none of these is it.
			if (times[slot] == eventCountdown.TargetDateTime && _suppressedNotifications.Contains(eventCountdown.Id))
			{
				continue;
			}

			ScheduleOccurrence(eventCountdown, times[slot], slot);
		}
	}

	private void ScheduleOccurrence(EventCountdown eventCountdown, DateTimeOffset targetDate, int slot)
	{
		var content = new UNMutableNotificationContent
		{
			Title = eventCountdown.Name ?? "Countdown Complete",
			Body = eventCountdown.CelebrationMessage ?? string.Empty,
			Sound = UNNotificationSound.Default,
			CategoryIdentifier = NotificationConstants.iOSCategoryIdentifier,
			UserInfo = new NSDictionary(
				new NSString(NotificationConstants.CountdownIdKey),
				new NSString(eventCountdown.Id))
		};

		// Convert to local time since UNCalendarNotificationTrigger interprets
		// date components in the device's local calendar/timezone
		var localDate = targetDate.LocalDateTime;
		var dateComponents = new NSDateComponents
		{
			Year = localDate.Year,
			Month = localDate.Month,
			Day = localDate.Day,
			Hour = localDate.Hour,
			Minute = localDate.Minute,
			Second = localDate.Second
		};

		var trigger = UNCalendarNotificationTrigger.CreateTrigger(dateComponents, false);
		var request = UNNotificationRequest.FromIdentifier(NotificationConstants.GetSlotIdentifier(eventCountdown.Id, slot), content, trigger);

		UNUserNotificationCenter.Current.AddNotificationRequest(request, error =>
		{
			if (error != null)
			{
				_logger.LogError("Failed to schedule notification: {Error}", error.LocalizedDescription);
			}
		});
	}

	public void UnscheduleCountdownNotification(EventCountdown eventCountdown)
	{
		var identifiers = Enumerable.Range(0, NotificationConstants.RecurringLookAheadCount)
			.Select(slot => NotificationConstants.GetSlotIdentifier(eventCountdown.Id, slot))
			.ToArray();

		UNUserNotificationCenter.Current.RemovePendingNotificationRequests(identifiers);

		// Also remove any delivered notifications
		UNUserNotificationCenter.Current.RemoveDeliveredNotifications(identifiers);
	}

	public void SuppressCountdownNotification(EventCountdown eventCountdown)
	{
		_suppressedNotifications.Add(eventCountdown.Id);

		// Only the occurrence on screen must not fire. Later occurrences of a repeating event stay scheduled.
		var times = NotificationOccurrencePlanner.GetTimes(eventCountdown);
		var pending = Enumerable.Range(0, times.Count)
			.Where(slot => times[slot] == eventCountdown.TargetDateTime)
			.Select(slot => NotificationConstants.GetSlotIdentifier(eventCountdown.Id, slot))
			.ToArray();
		if (pending.Length > 0)
		{
			UNUserNotificationCenter.Current.RemovePendingNotificationRequests(pending);
		}

		UNUserNotificationCenter.Current.RemoveDeliveredNotifications(
			Enumerable.Range(0, NotificationConstants.RecurringLookAheadCount)
				.Select(slot => NotificationConstants.GetSlotIdentifier(eventCountdown.Id, slot))
				.ToArray());
	}

	public void UnSuppressAllCountdownNotifications()
	{
		_suppressedNotifications.Clear();
	}

	public async Task<bool> RequestPermissionAsync()
	{
		try
		{
			var (granted, error) = await UNUserNotificationCenter.Current.RequestAuthorizationAsync(
				UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound | UNAuthorizationOptions.Badge);

			_hasPermission = granted;
			return granted;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Failed to request notification permission");
			_hasPermission = false;
			return false;
		}
	}

	public Task OpenNotificationSettingsAsync()
	{
		var url = new NSUrl(UIKit.UIApplication.OpenSettingsUrlString);
		UIKit.UIApplication.SharedApplication.OpenUrl(url, new UIKit.UIApplicationOpenUrlOptions(), null);
		return Task.CompletedTask;
	}

	public async Task RescheduleAllNotificationsAsync(IEnumerable<EventCountdown> countdowns)
	{
		// Remove all pending countdown notifications
		var pendingRequests = await UNUserNotificationCenter.Current.GetPendingNotificationRequestsAsync();

		var countdownIds = pendingRequests
			.Where(r => r.Content.CategoryIdentifier == NotificationConstants.iOSCategoryIdentifier)
			.Select(r => r.Identifier)
			.ToArray();

		if (countdownIds.Length > 0)
		{
			UNUserNotificationCenter.Current.RemovePendingNotificationRequests(countdownIds);
		}

		// Schedule all future countdowns
		foreach (var countdown in countdowns)
		{
			ScheduleCountdownNotification(countdown);
		}
	}
}
#endif
