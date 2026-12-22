using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class EventSortTests
{
	[TestMethod]
	[DataRow(EventSortKey.Date, false, "Sort_SoonestFirst")]
	[DataRow(EventSortKey.Date, true, "Sort_LatestFirst")]
	[DataRow(EventSortKey.Name, false, "Sort_AToZ")]
	[DataRow(EventSortKey.Name, true, "Sort_ZToA")]
	[DataRow(EventSortKey.MyOrder, false, "Sort_MyOrder")]
	public void NamesItselfWithItsDirection(EventSortKey key, bool descending, string expected) =>
		Assert.AreEqual(expected, new EventSort(key, descending).LabelKey);
}
