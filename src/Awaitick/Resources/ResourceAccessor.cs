namespace Awaitick.Core.Resources;

public class ResourceAccessor
{
	public static T GetResource<T>(string key) => (T)Application.Current.Resources[key];

	/// <summary>
	/// A resource from the Light or Dark dictionary of the app's merged dictionaries, whatever the app theme is.
	/// </summary>
	public static T GetThemeResource<T>(string key, ElementTheme theme)
	{
		var themeKey = theme == ElementTheme.Light ? "Light" : "Dark";
		foreach (var dictionary in Application.Current.Resources.MergedDictionaries)
		{
			if (dictionary.ThemeDictionaries.TryGetValue(themeKey, out var themed)
				&& themed is ResourceDictionary resources
				&& resources.TryGetValue(key, out var value)
				&& value is T typed)
			{
				return typed;
			}
		}

		return GetResource<T>(key);
	}
}
