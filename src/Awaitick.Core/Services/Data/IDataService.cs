using Awaitick.Core.Models;

namespace Awaitick.Core.Services.Data;

public interface IDataService
{
	Task InitializeAsync();

	Task<List<EventCountdown>> GetCountdownsAsync();

	Task UpdateCountdownAsync(EventCountdown eventCountdown);

	Task UpdateCountdownsAsync(params EventCountdown[] eventCountdowns);

	/// <summary>
	/// Saves My order and nothing else: each event's position is its index in <paramref name="idsInOrder"/>.
	/// </summary>
	Task UpdateMyOrderAsync(IReadOnlyList<string> idsInOrder);

	Task DeleteCountdownAsync(string id);

	Task AddCountdownAsync(EventCountdown eventCountdown);

	Task<EventCountdown?> GetCountdownAsync(string id);

	Task AddCountdownsAsync(params EventCountdown[] sampleEvents);

	Task DeleteAllCountdownsAsync();
}
