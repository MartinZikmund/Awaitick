namespace Awaitick.Services.Store;

public static class StoreServiceExtensions
{
	/// <summary>
	/// Pro when the Store says so; a Store that cannot be asked means no Pro, never an error.
	/// </summary>
	public static async Task<bool> HasProOrNotAsync(this IStoreService store)
	{
		try
		{
			return await store.HasProAsync();
		}
		catch (Exception ex)
		{
			store.Log().LogError(ex, "Failed to ask the Store for Pro.");
			return false;
		}
	}
}
