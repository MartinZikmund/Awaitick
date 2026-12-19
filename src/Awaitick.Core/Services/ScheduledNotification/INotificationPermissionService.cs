namespace Awaitick.Core.Services.ScheduledNotification;

public interface INotificationPermissionService
{
	/// <summary>
	/// Requests notification permission with pre-permission dialog and denied guidance.
	/// Returns true if permission was granted, false otherwise.
	/// </summary>
	Task<bool> RequestPermissionWithDialogsAsync();

	/// <summary>
	/// Asks the system for permission, for a page that has already explained why. Still shows the guidance when it is denied.
	/// Returns true if permission was granted.
	/// </summary>
	Task<bool> RequestPermissionAsync();
}
