using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Awaitick.Core.Models.Recurrence;

namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Reads and writes a <see cref="RecurrenceRule"/> as iCalendar RRULE text, limited to the parts the app supports.
/// Calculated dates use the X-AWAITICK-DATE extension.
/// </summary>
public static class RecurrenceRuleSerializer
{
	private const string CalculatedDateKey = "X-AWAITICK-DATE";
	private const string UntilFormat = "yyyyMMdd";

	// Monday first, the order days are written in.
	private static readonly (DayOfWeek Day, string Code)[] _dayCodes =
	[
		(DayOfWeek.Monday, "MO"),
		(DayOfWeek.Tuesday, "TU"),
		(DayOfWeek.Wednesday, "WE"),
		(DayOfWeek.Thursday, "TH"),
		(DayOfWeek.Friday, "FR"),
		(DayOfWeek.Saturday, "SA"),
		(DayOfWeek.Sunday, "SU"),
	];

	private static readonly (CalculatedDate Date, string Code)[] _calculatedDateCodes =
	[
		(CalculatedDate.EasterSunday, "EASTER_SUNDAY"),
		(CalculatedDate.GoodFriday, "GOOD_FRIDAY"),
		(CalculatedDate.EasterMonday, "EASTER_MONDAY"),
		(CalculatedDate.Pentecost, "PENTECOST"),
		(CalculatedDate.OrthodoxEaster, "ORTHODOX_EASTER"),
		(CalculatedDate.MothersDay, "MOTHERS_DAY"),
		(CalculatedDate.FathersDay, "FATHERS_DAY"),
		(CalculatedDate.Thanksgiving, "THANKSGIVING"),
		(CalculatedDate.BlackFriday, "BLACK_FRIDAY"),
		(CalculatedDate.FirstAdventSunday, "FIRST_ADVENT_SUNDAY"),
	];

	public static string Serialize(RecurrenceRule rule)
	{
		ArgumentNullException.ThrowIfNull(rule);

		StringBuilder builder = new();
		builder.Append("FREQ=").Append(rule.Frequency.ToString().ToUpperInvariant());

		if (rule.Interval != RecurrenceRule.MinInterval)
		{
			builder.Append(";INTERVAL=").Append(rule.Interval.ToString(CultureInfo.InvariantCulture));
		}

		if (rule.Frequency == RecurrenceFrequency.Monthly && rule.MonthlyMode == MonthlyRecurrenceMode.NthWeekday)
		{
			builder.Append(";BYDAY=")
				.Append(rule.WeekdayOrdinal.ToString(CultureInfo.InvariantCulture))
				.Append(GetDayCode(rule.DaysOfWeek[0]));
		}
		else if (rule.Frequency == RecurrenceFrequency.Weekly && rule.DaysOfWeek.Count > 0)
		{
			var codes = _dayCodes.Where(d => rule.DaysOfWeek.Contains(d.Day)).Select(d => d.Code);
			builder.Append(";BYDAY=").Append(string.Join(',', codes));
		}

		if (rule.CalculatedDate is { } calculatedDate)
		{
			builder.Append(';').Append(CalculatedDateKey).Append('=')
				.Append(_calculatedDateCodes.First(c => c.Date == calculatedDate).Code);
		}

		if (rule.EndKind == RecurrenceEndKind.Count && rule.Count is { } count)
		{
			builder.Append(";COUNT=").Append(count.ToString(CultureInfo.InvariantCulture));
		}
		else if (rule.EndKind == RecurrenceEndKind.Until && rule.Until is { } until)
		{
			builder.Append(";UNTIL=").Append(until.ToString(UntilFormat, CultureInfo.InvariantCulture));
		}

		return builder.ToString();
	}

	public static bool TryParse(string? text, [NotNullWhen(true)] out RecurrenceRule? rule)
	{
		rule = null;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}

		Dictionary<string, string> parts = new(StringComparer.OrdinalIgnoreCase);
		foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			var separator = part.IndexOf('=');
			if (separator <= 0)
			{
				return false;
			}

			parts[part[..separator]] = part[(separator + 1)..];
		}

		if (!parts.TryGetValue("FREQ", out var frequencyText) ||
			!Enum.TryParse<RecurrenceFrequency>(frequencyText, ignoreCase: true, out var frequency) ||
			!Enum.IsDefined(frequency) ||
			int.TryParse(frequencyText, out _))
		{
			return false;
		}

		var interval = RecurrenceRule.MinInterval;
		if (parts.TryGetValue("INTERVAL", out var intervalText) &&
			(!TryParseInt(intervalText, out interval) || interval < RecurrenceRule.MinInterval || interval > RecurrenceRule.MaxInterval))
		{
			return false;
		}

		List<DayOfWeek> days = new();
		var monthlyMode = MonthlyRecurrenceMode.DayOfMonth;
		var ordinal = 0;
		if (parts.TryGetValue("BYDAY", out var byDay))
		{
			if (frequency == RecurrenceFrequency.Monthly)
			{
				if (!TryParseNthWeekday(byDay, out ordinal, out var day))
				{
					return false;
				}

				monthlyMode = MonthlyRecurrenceMode.NthWeekday;
				days.Add(day);
			}
			else if (frequency == RecurrenceFrequency.Weekly)
			{
				foreach (var code in byDay.Split(','))
				{
					if (!TryGetDay(code.Trim(), out var day))
					{
						return false;
					}

					if (!days.Contains(day))
					{
						days.Add(day);
					}
				}
			}
		}

		CalculatedDate? calculatedDate = null;
		if (parts.TryGetValue(CalculatedDateKey, out var calculatedDateText))
		{
			var match = _calculatedDateCodes.Where(c => c.Code.Equals(calculatedDateText, StringComparison.OrdinalIgnoreCase)).ToArray();
			if (match.Length == 0 || frequency != RecurrenceFrequency.Yearly)
			{
				return false;
			}

			calculatedDate = match[0].Date;
		}

		var hasCount = parts.TryGetValue("COUNT", out var countText);
		var hasUntil = parts.TryGetValue("UNTIL", out var untilText);
		if (hasCount && hasUntil)
		{
			return false;
		}

		var endKind = RecurrenceEndKind.Never;
		int? count = null;
		DateOnly? until = null;
		if (hasCount)
		{
			if (!TryParseInt(countText!, out var parsedCount) || parsedCount < 1)
			{
				return false;
			}

			endKind = RecurrenceEndKind.Count;
			count = parsedCount;
		}
		else if (hasUntil)
		{
			// Imported rules may carry a time ("20271231T000000Z"); only the date matters here.
			var datePart = untilText!.Length >= UntilFormat.Length ? untilText[..UntilFormat.Length] : untilText;
			if (!DateOnly.TryParseExact(datePart, UntilFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedUntil))
			{
				return false;
			}

			endKind = RecurrenceEndKind.Until;
			until = parsedUntil;
		}

		rule = new RecurrenceRule
		{
			Frequency = frequency,
			Interval = interval,
			DaysOfWeek = days,
			MonthlyMode = monthlyMode,
			WeekdayOrdinal = ordinal,
			CalculatedDate = calculatedDate,
			EndKind = endKind,
			Until = until,
			Count = count,
		};
		return true;
	}

	private static bool TryParseNthWeekday(string text, out int ordinal, out DayOfWeek day)
	{
		ordinal = 0;
		day = default;
		text = text.Trim();
		if (text.Length < 3 ||
			!TryGetDay(text[^2..], out day) ||
			!TryParseInt(text[..^2], out ordinal))
		{
			return false;
		}

		return ordinal is >= 1 and <= 4 or RecurrenceRule.LastWeekdayOrdinal;
	}

	private static bool TryGetDay(string code, out DayOfWeek day)
	{
		foreach (var (candidate, candidateCode) in _dayCodes)
		{
			if (candidateCode.Equals(code, StringComparison.OrdinalIgnoreCase))
			{
				day = candidate;
				return true;
			}
		}

		day = default;
		return false;
	}

	private static string GetDayCode(DayOfWeek day) => _dayCodes.First(d => d.Day == day).Code;

	private static bool TryParseInt(string text, out int value) =>
		int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}
