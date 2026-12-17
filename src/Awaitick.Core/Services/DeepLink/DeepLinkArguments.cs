using Awaitick.Core.Services.ScheduledNotification;

namespace Awaitick.Core.Services.DeepLink;

/// <summary>
/// Reads which event a notification opens from its launch text, such as "action=viewCountdown&amp;countdownId=…".
/// </summary>
public static class DeepLinkArguments
{
	public static string? GetCountdownId(string? arguments)
	{
		foreach (var pair in (arguments ?? "").Trim().Split('&'))
		{
			var parts = pair.Split('=', 2);
			if (parts.Length == 2 && parts[0] == NotificationConstants.CountdownIdKey && parts[1].Length > 0)
			{
				return parts[1];
			}
		}

		return null;
	}
}
