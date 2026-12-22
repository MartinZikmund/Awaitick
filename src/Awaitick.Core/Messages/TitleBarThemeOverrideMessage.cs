namespace Awaitick.Core.Messages;

public record TitleBarThemeOverrideMessage(ApplicationTheme? ThemeOverride)
{
	/// <summary>
	/// For a page whose title bar buttons follow its event's text.
	/// </summary>
	public static TitleBarThemeOverrideMessage Following(ElementTheme theme) => new(theme switch
	{
		ElementTheme.Dark => ApplicationTheme.Dark,
		ElementTheme.Light => ApplicationTheme.Light,
		_ => null,
	});
}
