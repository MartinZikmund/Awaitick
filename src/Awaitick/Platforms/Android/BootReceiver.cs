#if __ANDROID__
using Android.App;
using Android.Content;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.Settings;

namespace Awaitick.Droid;

/// <summary>
/// Reschedules all countdown notification alarms after device reboot.
/// AlarmManager alarms are cleared on reboot, so this receiver restores them.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted })]
public class BootReceiver : BroadcastReceiver
{
	public override void OnReceive(Context? context, Intent? intent)
	{
		if (context == null || intent?.Action != Intent.ActionBootCompleted)
		{
			return;
		}

		try
		{
			RescheduleNotifications(context);
		}
		catch
		{
			// Silently fail - notifications will be rescheduled when app is next opened
		}
	}

	private static void RescheduleNotifications(Context context)
	{
		// The app is not running here, so read its database directly. Uno's LocalFolder on Android is FilesDir.
		if (!AndroidBootSettings.GetNotificationsEnabled(context))
		{
			return;
		}

		var filesDir = context.FilesDir?.AbsolutePath;
		if (filesDir is null || context.GetSystemService(Context.AlarmService) is not AlarmManager alarmManager)
		{
			return;
		}

		var countdowns = SqliteDataService.ReadAll(Path.Combine(filesDir, SqliteDataService.DatabaseFileName));
		foreach (var countdown in countdowns)
		{
			CountdownAlarmScheduler.Schedule(context, alarmManager, countdown);
		}
	}
}
#endif
