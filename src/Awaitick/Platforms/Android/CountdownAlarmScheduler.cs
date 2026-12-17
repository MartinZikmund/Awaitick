#if __ANDROID__
using Android.App;
using Android.Content;
using Android.OS;
using Awaitick.Core.Models;
using Awaitick.Core.Services.ScheduledNotification;

namespace Awaitick.Droid;

/// <summary>
/// Sets and cancels the alarms behind countdown notifications. Shared by the app and the boot receiver.
/// </summary>
internal static class CountdownAlarmScheduler
{
	/// <summary>
	/// Schedules an alarm for every upcoming time the planner gives for the event.
	/// </summary>
	public static void Schedule(Context context, AlarmManager alarmManager, EventCountdown countdown)
	{
		var times = NotificationOccurrencePlanner.GetTimes(countdown);
		for (var slot = 0; slot < times.Count; slot++)
		{
			var intent = new Intent(context, typeof(NotificationAlarmReceiver));
			intent.PutExtra(NotificationAlarmReceiver.ExtraCountdownId, countdown.Id);
			intent.PutExtra(NotificationAlarmReceiver.ExtraCountdownName, countdown.Name);
			intent.PutExtra(NotificationAlarmReceiver.ExtraCountdownMessage, countdown.CelebrationMessage ?? string.Empty);

			var pendingIntent = CreatePendingIntent(context, intent, countdown.Id, slot);
			var triggerTime = times[slot].ToUnixTimeMilliseconds();

			if (Build.VERSION.SdkInt >= BuildVersionCodes.S && !alarmManager.CanScheduleExactAlarms())
			{
				// Exact alarms not permitted on Android 12+; fall back to inexact
				alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerTime, pendingIntent);
			}
			else if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
			{
				alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerTime, pendingIntent);
			}
			else
			{
				alarmManager.SetExact(AlarmType.RtcWakeup, triggerTime, pendingIntent);
			}
		}
	}

	/// <summary>
	/// Cancels every alarm the event may have, whatever it looks like now.
	/// </summary>
	public static void Cancel(Context context, AlarmManager alarmManager, EventCountdown countdown)
	{
		for (var slot = 0; slot < NotificationConstants.RecurringLookAheadCount; slot++)
		{
			var intent = new Intent(context, typeof(NotificationAlarmReceiver));
			alarmManager.Cancel(CreatePendingIntent(context, intent, countdown.Id, slot));
		}
	}

	private static PendingIntent CreatePendingIntent(Context context, Intent intent, string countdownId, int slot) =>
		PendingIntent.GetBroadcast(
			context,
			NotificationConstants.GetStableId(countdownId, slot),
			intent,
			PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
}
#endif
