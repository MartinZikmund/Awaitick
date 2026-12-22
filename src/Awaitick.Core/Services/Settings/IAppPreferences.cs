using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Services.Settings;

public interface IAppPreferences
{
	int DataVersion { get; set; }

	bool FirstStart { get; set; }

	int LaunchCount { get; set; }

	bool OfferUserRating { get; set; }

	ElementTheme Theme { get; set; }

	bool KeepScreenOn { get; set; }

	bool NotificationsEnabled { get; set; }

	EventSortKey SortKey { get; set; }

	bool SortDescending { get; set; }

	bool MovingBackgrounds { get; set; }

	event EventHandler? MovingBackgroundsChanged;
}
