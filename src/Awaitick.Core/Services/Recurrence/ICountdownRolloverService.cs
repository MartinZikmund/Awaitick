using Awaitick.Core.Models;

namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Moves repeating events on to their next occurrence once the celebration is over.
/// </summary>
public interface ICountdownRolloverService
{
	/// <returns>How many events moved.</returns>
	Task<int> RollOverAllAsync();

	/// <returns>False when the event is gone, does not repeat, or is already on the right occurrence.</returns>
	Task<bool> RollOverAsync(string countdownId);

	/// <summary>
	/// When the event's current celebration ends. Null for one-offs and finished series, which never roll over.
	/// </summary>
	DateTimeOffset? GetRolloverTime(EventCountdown countdown);
}
