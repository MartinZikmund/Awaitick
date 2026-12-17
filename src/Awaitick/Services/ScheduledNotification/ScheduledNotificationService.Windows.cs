#if WINDOWS
using Awaitick.Core.Models;
using Awaitick.Core.Services.ScheduledNotification;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace Awaitick.Services.ScheduledNotification;

/// <summary>
/// Windows implementation of scheduled notifications using toast notifications.
/// Uses native Windows.UI.Notifications APIs for WinUI 3 compatibility.
/// </summary>
public class ScheduledNotificationService : IScheduledNotificationService
{
	private readonly ILogger<ScheduledNotificationService> _logger;
	private readonly HashSet<string> _suppressedNotifications = [];

	public ScheduledNotificationService(ILogger<ScheduledNotificationService> logger)
	{
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));
	}

	public bool HasPermission => true; // Windows always has permission for toast notifications

	public void ScheduleCountdownNotification(EventCountdown eventCountdown)
	{
		try
		{
			// Remove any existing notification first
			UnscheduleCountdownNotification(eventCountdown);

			var times = NotificationOccurrencePlanner.GetTimes(eventCountdown);
			if (times.Count == 0)
			{
				return;
			}

			var isSuppressed = _suppressedNotifications.Contains(eventCountdown.Id);
			var notifier = ToastNotificationManager.CreateToastNotifier();

			for (var slot = 0; slot < times.Count; slot++)
			{
				// Build toast XML manually for WinUI 3
				var toastXml = BuildToastXml(eventCountdown);

				var notification = new ScheduledToastNotification(toastXml, times[slot])
				{
					Id = GenerateNotificationId(eventCountdown.Id, slot),
					Tag = "Countdown",
					Group = eventCountdown.Id,
					// Suppression is for the occurrence on screen; while that one is being celebrated, none of these is it.
					SuppressPopup = isSuppressed && times[slot] == eventCountdown.TargetDateTime
				};

				notifier.AddToSchedule(notification);
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Failed to schedule countdown notification");
		}
	}

	public void UnscheduleCountdownNotification(EventCountdown eventCountdown)
	{
		try
		{
			var notifier = ToastNotificationManager.CreateToastNotifier();
			var scheduledNotifications = notifier.GetScheduledToastNotifications();

			foreach (var notification in scheduledNotifications)
			{
				if (notification.Group == eventCountdown.Id)
				{
					notifier.RemoveFromSchedule(notification);
				}
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Failed to unschedule countdown notification");
		}
	}

	public void SuppressCountdownNotification(EventCountdown eventCountdown)
	{
		_suppressedNotifications.Add(eventCountdown.Id);

		// Reschedule with suppression
		ScheduleCountdownNotification(eventCountdown);
	}

	public void UnSuppressAllCountdownNotifications()
	{
		_suppressedNotifications.Clear();

		// Reschedule any toasts that were created with SuppressPopup = true
		try
		{
			var notifier = ToastNotificationManager.CreateToastNotifier();
			var scheduledNotifications = notifier.GetScheduledToastNotifications();

			foreach (var notification in scheduledNotifications)
			{
				if (notification.Tag == "Countdown" && notification.SuppressPopup)
				{
					notifier.RemoveFromSchedule(notification);

					var rescheduled = new ScheduledToastNotification(notification.Content, notification.DeliveryTime)
					{
						Id = notification.Id,
						Tag = notification.Tag,
						Group = notification.Group,
						SuppressPopup = false
					};

					notifier.AddToSchedule(rescheduled);
				}
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Failed to unsuppress countdown notifications");
		}
	}

	public Task<bool> RequestPermissionAsync()
	{
		// Windows doesn't require runtime permission for toast notifications
		return Task.FromResult(true);
	}

	public Task OpenNotificationSettingsAsync() => Task.CompletedTask;

	public Task RescheduleAllNotificationsAsync(IEnumerable<EventCountdown> countdowns)
	{
		// Clear all existing scheduled notifications
		try
		{
			var notifier = ToastNotificationManager.CreateToastNotifier();
			var scheduledNotifications = notifier.GetScheduledToastNotifications();

			foreach (var notification in scheduledNotifications)
			{
				if (notification.Tag == "Countdown")
				{
					notifier.RemoveFromSchedule(notification);
				}
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Failed to clear existing scheduled notifications");
		}

		// Schedule all future countdowns
		foreach (var countdown in countdowns)
		{
			ScheduleCountdownNotification(countdown);
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// Builds the toast notification XML manually.
	/// </summary>
	private static XmlDocument BuildToastXml(EventCountdown eventCountdown)
	{
		// Escape XML special characters
		var name = System.Security.SecurityElement.Escape(eventCountdown.Name ?? string.Empty);
		var message = System.Security.SecurityElement.Escape(eventCountdown.CelebrationMessage ?? string.Empty);
		var countdownId = System.Security.SecurityElement.Escape(eventCountdown.Id);

		var toastXmlString = $@"
<toast launch=""action=viewCountdown&amp;{NotificationConstants.CountdownIdKey}={countdownId}"" scenario=""reminder"">
    <visual>
        <binding template=""ToastGeneric"">
            <text>{name}</text>
            <text>{message}</text>
        </binding>
    </visual>
    <audio src=""ms-winsoundevent:Notification.Reminder""/>
    <actions>
        <input id=""snoozeTime"" type=""selection"" defaultInput=""10"">
            <selection id=""5"" content=""5 minutes""/>
            <selection id=""10"" content=""10 minutes""/>
            <selection id=""15"" content=""15 minutes""/>
            <selection id=""30"" content=""30 minutes""/>
            <selection id=""60"" content=""1 hour""/>
        </input>
        <action activationType=""system"" arguments=""snooze"" hint-inputId=""snoozeTime"" content=""Snooze""/>
        <action activationType=""system"" arguments=""dismiss"" content=""Dismiss""/>
    </actions>
</toast>";

		var toastXml = new XmlDocument();
		toastXml.LoadXml(toastXmlString);
		return toastXml;
	}

	/// <summary>
	/// Generates a notification ID from a countdown GUID.
	/// Windows has a 15-character limit for notification IDs.
	/// </summary>
	private static string GenerateNotificationId(string countdownId, int slot)
	{
		var id = GenerateNotificationId(countdownId);

		// Slot 0 keeps the id the app has always used. Later ones end in ".N": the dot never occurs in the
		// base id, so two slots cannot end up with the same id.
		return slot == 0 ? id : $"{id[..Math.Min(id.Length, NotificationConstants.MaxNotificationIdLength - 2)]}.{slot}";
	}

	private static string GenerateNotificationId(string countdownId)
	{
		try
		{
			var bytes = new Guid(countdownId).ToByteArray();
			var base64 = Convert.ToBase64String(bytes)
				.Replace("/", "-")
				.Replace("+", "_")
				.Replace("=", "");

			return base64.Length > NotificationConstants.MaxNotificationIdLength
				? base64[..NotificationConstants.MaxNotificationIdLength]
				: base64;
		}
		catch
		{
			// Fallback for non-GUID IDs
			return countdownId.Length > NotificationConstants.MaxNotificationIdLength
				? countdownId[..NotificationConstants.MaxNotificationIdLength]
				: countdownId;
		}
	}
}
#endif
