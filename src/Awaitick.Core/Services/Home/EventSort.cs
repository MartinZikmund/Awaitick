namespace Awaitick.Core.Services.Home;

public enum EventSortKey
{
	Date,
	Name,
	MyOrder,
}

public partial record EventSort(EventSortKey Key, bool Descending)
{
	/// <summary>
	/// The resource key of the sort's name, with its direction where it has one.
	/// </summary>
	public string LabelKey => Key switch
	{
		EventSortKey.Date => Descending ? "Sort_LatestFirst" : "Sort_SoonestFirst",
		EventSortKey.Name => Descending ? "Sort_ZToA" : "Sort_AToZ",
		_ => "Sort_MyOrder",
	};
}
