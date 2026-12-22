using Awaitick.Core.Services.Home;
using MZikmund.Toolkit.WinUI.Services;

namespace Awaitick.Core.Services.Settings;

public class AppPreferences : IAppPreferences
{
	private readonly IPreferences _preferences;

	public AppPreferences(IPreferences settingsService)
	{
		_preferences = settingsService;
	}

	private const string DataVersionKey = "AppDataVersion";

	public int DataVersion
	{
		get => _preferences.Get(DataVersionKey, 0);
		set => _preferences.Set(DataVersionKey, value);
	}

	private const string FirstStartKey = "AppFirstStart";

	public bool FirstStart
	{
		get => _preferences.Get(FirstStartKey, true);
		set => _preferences.Set(FirstStartKey, value);
	}

	private const string LaunchCountKey = "AppLaunchCount";

	public int LaunchCount
	{
		get => _preferences.Get(LaunchCountKey, 0);
		set => _preferences.Set(LaunchCountKey, value);
	}

	private const string OfferUserRatingKey = "OfferUserRating";

	public bool OfferUserRating
	{
		get => _preferences.Get(OfferUserRatingKey, true);
		set => _preferences.Set(OfferUserRatingKey, value);
	}

	private const string ThemeKey = "Theme";

	public ElementTheme Theme
	{
		get => _preferences.GetComplex<ElementTheme>(ThemeKey, ElementTheme.Default);
		set => _preferences.SetComplex(ThemeKey, value);
	}

	private const string KeepScreenOnKey = "KeepScreenOn";

	public bool KeepScreenOn
	{
		get => _preferences.Get(KeepScreenOnKey, true);
		set => _preferences.Set(KeepScreenOnKey, value);
	}

	private const string NotificationsEnabledKey = "NotificationsEnabled";

	public bool NotificationsEnabled
	{
		get => _preferences.Get(NotificationsEnabledKey, true);
		set
		{
			_preferences.Set(NotificationsEnabledKey, value);
#if __ANDROID__
			AndroidBootSettings.SetNotificationsEnabled(value);
#endif
		}
	}

	private const string SortKeyKey = "SortKey";

	public EventSortKey SortKey
	{
		get => _preferences.GetComplex<EventSortKey>(SortKeyKey, EventSortKey.Date);
		set => _preferences.SetComplex(SortKeyKey, value);
	}

	private const string SortDescendingKey = "SortDescending";

	public bool SortDescending
	{
		get => _preferences.Get(SortDescendingKey, false);
		set => _preferences.Set(SortDescendingKey, value);
	}

	private const string MovingBackgroundsKey = "MovingBackgrounds";

	public bool MovingBackgrounds
	{
		get => _preferences.Get(MovingBackgroundsKey, true);
		set
		{
			if (value == MovingBackgrounds)
			{
				return;
			}

			_preferences.Set(MovingBackgroundsKey, value);
			MovingBackgroundsChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public event EventHandler? MovingBackgroundsChanged;
}
