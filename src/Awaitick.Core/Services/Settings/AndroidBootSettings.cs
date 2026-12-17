#if __ANDROID__
using Android.Content;

namespace Awaitick.Core.Services.Settings;

/// <summary>
/// A copy of the notifications switch that the boot receiver can read without starting the app.
/// </summary>
public static class AndroidBootSettings
{
	private const string PreferencesName = "awaitick_boot";
	private const string NotificationsEnabledKey = "notifications_enabled";

	public static void SetNotificationsEnabled(bool enabled) =>
		Android.App.Application.Context.GetSharedPreferences(PreferencesName, FileCreationMode.Private)?
			.Edit()?
			.PutBoolean(NotificationsEnabledKey, enabled)?
			.Apply();

	// Off until the app has run once with this version: the receiver did nothing before, so it stays quiet until told otherwise.
	public static bool GetNotificationsEnabled(Context context) =>
		context.GetSharedPreferences(PreferencesName, FileCreationMode.Private)?
			.GetBoolean(NotificationsEnabledKey, false) ?? false;
}
#endif
