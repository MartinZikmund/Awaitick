using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Windows.UI;

namespace Awaitick.Core.Models.Presets;

public class EasterEventPreset : EventPreset
{
	public EasterEventPreset() : base(EventCategory.ChristianHoliday, 2, "Easter", TextTheme.Light, backgroundColor: Color.FromArgb(255, 91, 140, 42))
	{
	}

	protected override DateTimeOffset GetTargetDate()
	{
		var now = DateTimeOffset.Now;
		var easter = EasterSunday(now.Year);
		return easter < now ? EasterSunday(now.Year + 1) : easter;
	}

	protected override RecurrenceRule GetRecurrence() => new()
	{
		Frequency = RecurrenceFrequency.Yearly,
		CalculatedDate = CalculatedDate.EasterSunday,
	};

	private static DateTimeOffset EasterSunday(int year) =>
		new(CalculatedDates.Get(CalculatedDate.EasterSunday, year).ToDateTime(TimeOnly.MinValue), DateTimeOffset.Now.Offset);
}
