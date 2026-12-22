using System.Globalization;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Home;
using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class EventSorterTests
{
	private static readonly DateTimeOffset Now = TestTime.P(2027, 6, 1, 12, 0);

	private static EventCountdown Event(string name, DateTimeOffset target, int? myOrder = null, string? rule = null) => new()
	{
		Id = name,
		Name = name,
		TargetDateTime = target,
		MyOrder = myOrder,
		Recurrence = rule is null ? null : TestTime.Rule(rule),
		SeriesStart = rule is null ? null : target,
	};

	private static string[] Names(IEnumerable<EventCountdown> events) => events.Select(e => e.Name).ToArray();

	private static IReadOnlyList<EventCountdown> ByDate(bool descending, params EventCountdown[] events) =>
		EventSorter.Sort(events, new EventSort(EventSortKey.Date, descending), Now, TestTime.Prague, CultureInfo.InvariantCulture);

	[TestMethod]
	public void DateSoonestFirst()
	{
		var sorted = ByDate(false, Event("Later", Now.AddDays(9)), Event("Soon", Now.AddDays(1)), Event("Middle", Now.AddDays(4)));

		CollectionAssert.AreEqual(new[] { "Soon", "Middle", "Later" }, Names(sorted));
	}

	[TestMethod]
	public void DateLatestFirst()
	{
		var sorted = ByDate(true, Event("Later", Now.AddDays(9)), Event("Soon", Now.AddDays(1)), Event("Middle", Now.AddDays(4)));

		CollectionAssert.AreEqual(new[] { "Later", "Middle", "Soon" }, Names(sorted));
	}

	[TestMethod]
	[DataRow(false)]
	[DataRow(true)]
	public void FinishedOneOffsGoLastInBothDirections(bool descending)
	{
		var sorted = ByDate(descending, Event("Over", Now.AddHours(-25)), Event("Soon", Now.AddDays(1)), Event("Later", Now.AddDays(9)));

		Assert.AreEqual("Over", sorted[^1].Name);
	}

	[TestMethod]
	public void AJustPassedOneOffIsNotFinishedYet()
	{
		var sorted = ByDate(false, Event("Soon", Now.AddDays(1)), Event("Just", Now.AddHours(-23)));

		Assert.AreEqual("Just", sorted[0].Name);
	}

	[TestMethod]
	public void RepeatingEventsAreNeverFinished()
	{
		var sorted = ByDate(false, Event("Yearly", Now.AddHours(-25), rule: "FREQ=YEARLY"), Event("Soon", Now.AddDays(1)));

		Assert.AreEqual("Yearly", sorted[0].Name);
	}

	[TestMethod]
	public void AnEndedSeriesFollowsTheOneOffRule()
	{
		var sorted = ByDate(false, Event("Ended", Now.AddHours(-25), rule: "FREQ=YEARLY;COUNT=1"), Event("Soon", Now.AddDays(1)));

		Assert.AreEqual("Ended", sorted[^1].Name);
	}

	[TestMethod]
	public void NameUsesCzechOrder()
	{
		var events = new[] { "Cesta", "Čáry", "Dovolená", "Hory", "Chata" }.Select(n => Event(n, Now.AddDays(1))).ToArray();

		var sorted = EventSorter.Sort(events.Reverse(), new EventSort(EventSortKey.Name, false), Now, TestTime.Prague, new CultureInfo("cs-CZ"));

		CollectionAssert.AreEqual(new[] { "Cesta", "Čáry", "Dovolená", "Hory", "Chata" }, Names(sorted));
	}

	[TestMethod]
	public void NameZToA()
	{
		var events = new[] { "B", "A", "C" }.Select(n => Event(n, Now.AddDays(1))).ToArray();

		var sorted = EventSorter.Sort(events, new EventSort(EventSortKey.Name, true), Now, TestTime.Prague, CultureInfo.InvariantCulture);

		CollectionAssert.AreEqual(new[] { "C", "B", "A" }, Names(sorted));
	}

	[TestMethod]
	public void MyOrderPutsNewEventsLastByDate()
	{
		var events = new[]
		{
			Event("NewLate", Now.AddDays(8)),
			Event("Second", Now.AddDays(1), myOrder: 1),
			Event("NewSoon", Now.AddDays(2)),
			Event("First", Now.AddDays(5), myOrder: 0),
		};

		var sorted = EventSorter.Sort(events, new EventSort(EventSortKey.MyOrder, false), Now, TestTime.Prague, CultureInfo.InvariantCulture);

		CollectionAssert.AreEqual(new[] { "First", "Second", "NewSoon", "NewLate" }, Names(sorted));
	}
}
