using Awaitick.Core.Models.Recurrence;

namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Works out dates that move from year to year.
/// </summary>
public static class CalculatedDates
{
	public static DateOnly Get(CalculatedDate date, int year) => date switch
	{
		CalculatedDate.EasterSunday => EasterSunday(year),
		CalculatedDate.GoodFriday => EasterSunday(year).AddDays(-2),
		CalculatedDate.EasterMonday => EasterSunday(year).AddDays(1),
		CalculatedDate.Pentecost => EasterSunday(year).AddDays(49),
		CalculatedDate.OrthodoxEaster => OrthodoxEaster(year),
		CalculatedDate.MothersDay => NthWeekday(year, 5, DayOfWeek.Sunday, 2),
		CalculatedDate.FathersDay => NthWeekday(year, 6, DayOfWeek.Sunday, 3),
		CalculatedDate.Thanksgiving => NthWeekday(year, 11, DayOfWeek.Thursday, 4),
		CalculatedDate.BlackFriday => NthWeekday(year, 11, DayOfWeek.Thursday, 4).AddDays(1),
		CalculatedDate.FirstAdventSunday => FirstAdventSunday(year),
		_ => throw new ArgumentOutOfRangeException(nameof(date), date, null),
	};

	/// <summary>
	/// The nth given weekday of a month; <see cref="RecurrenceRule.LastWeekdayOrdinal"/> for the last one.
	/// </summary>
	public static DateOnly NthWeekday(int year, int month, DayOfWeek dayOfWeek, int ordinal)
	{
		if (ordinal == RecurrenceRule.LastWeekdayOrdinal)
		{
			DateOnly last = new(year, month, DateTime.DaysInMonth(year, month));
			return last.AddDays(-(((int)last.DayOfWeek - (int)dayOfWeek + 7) % 7));
		}

		DateOnly first = new(year, month, 1);
		var offset = ((int)dayOfWeek - (int)first.DayOfWeek + 7) % 7;
		return first.AddDays(offset + 7 * (ordinal - 1));
	}

	// Western (Gregorian) Easter.
	private static DateOnly EasterSunday(int year)
	{
		var g = year % 19;
		var c = year / 100;
		var h = (c - c / 4 - (8 * c + 13) / 25 + 19 * g + 15) % 30;
		var i = h - h / 28 * (1 - h / 28 * (29 / (h + 1)) * ((21 - g) / 11));
		var day = i - (year + year / 4 + i + 2 - c + c / 4) % 7 + 28;

		return day > 31 ? new DateOnly(year, 4, day - 31) : new DateOnly(year, 3, day);
	}

	// Meeus' Julian algorithm, moved to the Gregorian calendar (13 days apart from 1900 to 2099).
	private static DateOnly OrthodoxEaster(int year)
	{
		var a = year % 4;
		var b = year % 7;
		var c = year % 19;
		var d = (19 * c + 15) % 30;
		var e = (2 * a + 4 * b - d + 34) % 7;
		var month = (d + e + 114) / 31;
		var day = (d + e + 114) % 31 + 1;

		return new DateOnly(year, month, day).AddDays(13);
	}

	// The fourth Sunday before Christmas Day.
	private static DateOnly FirstAdventSunday(int year)
	{
		DateOnly dayBeforeChristmas = new(year, 12, 24);
		var lastSundayBeforeChristmas = dayBeforeChristmas.AddDays(-(int)dayBeforeChristmas.DayOfWeek);
		return lastSundayBeforeChristmas.AddDays(-21);
	}
}
