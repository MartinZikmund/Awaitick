using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Windows.UI;

namespace Awaitick.Core.Models.Presets;

public class EasterEventPreset : EventPreset
{
	public EasterEventPreset() : base(EventCategory.ChristianHoliday, 2, "Easter", TextTheme.Light, backgroundColor: Color.FromArgb(255, 91, 140, 42))
	{
	}

	protected override DateTimeOffset GetTargetDate(DateTimeOffset now)
	{
		var easter = EasterSunday(now.Year, now.Offset);
		return easter < now ? EasterSunday(now.Year + 1, now.Offset) : easter;
	}

	protected override RecurrenceRule GetRecurrence() => new()
	{
		Frequency = RecurrenceFrequency.Yearly,
		CalculatedDate = CalculatedDate.EasterSunday,
	};

	private static DateTimeOffset EasterSunday(int year, TimeSpan offset) =>
		new(CalculatedDates.Get(CalculatedDate.EasterSunday, year).ToDateTime(TimeOnly.MinValue), offset);
}
