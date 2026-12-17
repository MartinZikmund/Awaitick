using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Tests.Recurrence;

[TestClass]
public class CalculatedDatesTests
{
	[TestMethod]
	[DataRow(CalculatedDate.EasterSunday, 2027, 3, 28)]
	[DataRow(CalculatedDate.EasterSunday, 2028, 4, 16)]
	[DataRow(CalculatedDate.EasterSunday, 2029, 4, 1)]
	[DataRow(CalculatedDate.GoodFriday, 2027, 3, 26)]
	[DataRow(CalculatedDate.GoodFriday, 2028, 4, 14)]
	[DataRow(CalculatedDate.GoodFriday, 2029, 3, 30)]
	[DataRow(CalculatedDate.EasterMonday, 2027, 3, 29)]
	[DataRow(CalculatedDate.EasterMonday, 2028, 4, 17)]
	[DataRow(CalculatedDate.EasterMonday, 2029, 4, 2)]
	[DataRow(CalculatedDate.Pentecost, 2027, 5, 16)]
	[DataRow(CalculatedDate.Pentecost, 2028, 6, 4)]
	[DataRow(CalculatedDate.Pentecost, 2029, 5, 20)]
	[DataRow(CalculatedDate.OrthodoxEaster, 2027, 5, 2)]
	[DataRow(CalculatedDate.OrthodoxEaster, 2028, 4, 16)]
	[DataRow(CalculatedDate.OrthodoxEaster, 2029, 4, 8)]
	[DataRow(CalculatedDate.MothersDay, 2027, 5, 9)]
	[DataRow(CalculatedDate.MothersDay, 2028, 5, 14)]
	[DataRow(CalculatedDate.MothersDay, 2029, 5, 13)]
	[DataRow(CalculatedDate.FathersDay, 2027, 6, 20)]
	[DataRow(CalculatedDate.FathersDay, 2028, 6, 18)]
	[DataRow(CalculatedDate.FathersDay, 2029, 6, 17)]
	[DataRow(CalculatedDate.Thanksgiving, 2027, 11, 25)]
	[DataRow(CalculatedDate.Thanksgiving, 2028, 11, 23)]
	[DataRow(CalculatedDate.Thanksgiving, 2029, 11, 22)]
	[DataRow(CalculatedDate.BlackFriday, 2027, 11, 26)]
	[DataRow(CalculatedDate.BlackFriday, 2028, 11, 24)]
	[DataRow(CalculatedDate.BlackFriday, 2029, 11, 23)]
	[DataRow(CalculatedDate.FirstAdventSunday, 2027, 11, 28)]
	[DataRow(CalculatedDate.FirstAdventSunday, 2028, 12, 3)]
	[DataRow(CalculatedDate.FirstAdventSunday, 2029, 12, 2)]
	public void ReturnsKnownDate(CalculatedDate date, int year, int month, int day) =>
		Assert.AreEqual(new DateOnly(year, month, day), CalculatedDates.Get(date, year));

	[TestMethod]
	public void EveryDateIsSupported()
	{
		foreach (var date in Enum.GetValues<CalculatedDate>())
		{
			Assert.AreEqual(2030, CalculatedDates.Get(date, 2030).Year);
		}
	}
}
