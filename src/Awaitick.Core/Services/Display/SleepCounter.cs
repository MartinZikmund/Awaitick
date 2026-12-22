namespace Awaitick.Core.Services.Display;

public static class SleepCounter
{
	/// <summary>
	/// Midnights between now and the target in the given zone; 0 on the day itself or later.
	/// </summary>
	public static int Count(DateTimeOffset now, DateTimeOffset target, TimeZoneInfo zone)
	{
		var days = TimeZoneInfo.ConvertTime(target, zone).Date - TimeZoneInfo.ConvertTime(now, zone).Date;
		return Math.Max(0, (int)days.TotalDays);
	}
}
