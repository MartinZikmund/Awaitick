namespace Awaitick.Core.Services.Home;

public enum EventSortKey
{
	Date,
	Name,
	MyOrder,
}

public partial record EventSort(EventSortKey Key, bool Descending);
