using Awaitick.Core.Models;
using Awaitick.Core.Services.Settings;

namespace Awaitick.Core.Services.ScheduledNotification;

/// <summary>
/// Silences the notification of the event on screen. Passes calls straight on for now.
/// </summary>
public class ShownEventNotifications(
	IScheduledNotificationService notificationService,
	IAppPreferences appPreferences,
	TimeProvider timeProvider)
{
	public void Show(EventCountdown? eventCountdown)
	{
		if (eventCountdown is null)
		{
			notificationService.UnSuppressAllCountdownNotifications();
		}
		else
		{
			notificationService.SuppressCountdownNotification(eventCountdown);
		}
	}

	public void SetWindowActive(bool isActive)
	{
	}
}
