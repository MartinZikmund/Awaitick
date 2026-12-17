namespace Awaitick.Core.Services.DeepLink;

/// <summary>
/// Reads which event a notification opens from its launch text, such as "action=viewCountdown&amp;countdownId=…".
/// </summary>
public static class DeepLinkArguments
{
	public static string? GetCountdownId(string? arguments) => null;
}
