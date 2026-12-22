
using Windows.UI;

namespace Awaitick.Core.Models.Presets;

public class FixedDateEventPreset : EventPreset
{
	private DateTimeOffset _targetDate;

	public FixedDateEventPreset(EventCategory category, int groupNumber, string eventPresetKey, DateTimeOffset targetDate, TextTheme textTheme, double backgroundImageOpacity = 0.8, Color? backgroundColor = null)
		: base(category, groupNumber, eventPresetKey, textTheme, backgroundImageOpacity, backgroundColor)
	{
		_targetDate = targetDate;
	}

	protected override DateTimeOffset GetTargetDate(DateTimeOffset now)
	{
		var date = new DateTimeOffset(now.Year, _targetDate.Month, _targetDate.Day, 0, 0, 0, now.Offset);
		return date < now ? date.AddYears(1) : date;
	}
}
