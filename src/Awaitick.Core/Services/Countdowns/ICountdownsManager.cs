using Awaitick.Core.Models;

namespace Awaitick.Core.Services.Countdowns;

public interface ICountdownsManager
{
	Task ShareAsync(CountdownViewModel countdown);

	void GoToEdit(CountdownViewModel countdown);

	Task DuplicateAsync(CountdownViewModel countdown);

	Task<bool> DeleteAsync(CountdownViewModel countdown);

	void GoToDetail(CountdownViewModel countdown);

	/// <summary>
	/// When a repeating event should move on to its next occurrence; null if it never will.
	/// </summary>
	DateTimeOffset? GetRolloverTime(EventCountdown countdown);

	Task RollOverAsync(CountdownViewModel countdown);
}
