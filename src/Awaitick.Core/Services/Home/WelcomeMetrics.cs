namespace Awaitick.Core.Services.Home;

/// <summary>
/// Text sizes of the welcome page. Follows the approved mockup.
/// </summary>
public sealed record WelcomeMetrics(double TitleSize, double SubtitleSize)
{
	public static WelcomeMetrics Get(double width, double height)
	{
		var size = StageSize.Get(width, height);
		var title = size is StageSizeClass.Narrow or StageSizeClass.Short
			? 38
			: Math.Clamp(Math.Min(0.054 * width, 0.1 * height), 34, 92);
		var subtitle = Math.Clamp(Math.Min(0.015 * width, 0.026 * height), 15, 24);
		return new WelcomeMetrics(Math.Round(title), Math.Round(subtitle));
	}
}
