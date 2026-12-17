using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Tests.Helpers;

internal static class TestTime
{
	public static TimeZoneInfo Prague { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");

	/// <summary>
	/// A Prague local time as a <see cref="DateTimeOffset"/>.
	/// </summary>
	public static DateTimeOffset P(int year, int month, int day, int hour, int minute)
	{
		DateTime local = new(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
		return new DateTimeOffset(local, Prague.GetUtcOffset(local));
	}

	public static RecurrenceRule Rule(string text) =>
		RecurrenceRuleSerializer.TryParse(text, out var rule) ? rule : throw new ArgumentException($"Bad rule: {text}", nameof(text));
}
