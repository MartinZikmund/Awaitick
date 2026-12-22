using System.Reflection;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Countdowns;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Services.Navigation;
using Awaitick.Services.Store;

namespace Awaitick.Core.Tests.Helpers;

internal sealed class RecordingNavigationService : INavigationService
{
	public List<string> Navigations { get; } = new();

	public List<object?> Parameters { get; } = new();

	public int GoBacks { get; private set; }

	public bool CanGoBack => false;

	public int BackStackClears { get; private set; }

	public void ClearBackStack() => BackStackClears++;

	public void RemoveLastFromBackStack()
	{
	}

	public void Navigate<TViewModel>() => Navigate<TViewModel>(null);

	public void Navigate<TViewModel>(object? parameter)
	{
		Navigations.Add(typeof(TViewModel).Name);
		Parameters.Add(parameter);
	}

	public bool GoBack()
	{
		GoBacks++;
		return true;
	}

	public bool RequestBack() => GoBack();

	public List<string> Returns { get; } = new();

	/// <summary>
	/// What the page being left answers.
	/// </summary>
	public bool ReturnResult { get; set; } = true;

	public Task<bool> ReturnToAsync<TViewModel>()
	{
		Returns.Add(typeof(TViewModel).Name);
		return Task.FromResult(ReturnResult);
	}

	public void Initialize()
	{
	}

	public void RegisterViewsFromAssembly(Assembly sourceAssembly)
	{
	}
}

internal sealed class QuietCountdownsManager : ICountdownsManager
{
	public Task ShareAsync(CountdownViewModel countdown) => Task.CompletedTask;

	public void GoToEdit(CountdownViewModel countdown)
	{
	}

	public Task DuplicateAsync(CountdownViewModel countdown) => Task.CompletedTask;

	public Task<bool> DeleteAsync(CountdownViewModel countdown) => Task.FromResult(false);

	public DateTimeOffset? GetRolloverTime(EventCountdown countdown) => null;

	public Task RollOverAsync(CountdownViewModel countdown) => Task.CompletedTask;
}

internal sealed class StillRolloverService : ICountdownRolloverService
{
	public Task<int> RollOverAllAsync() => Task.FromResult(0);

	public Task<bool> RollOverAsync(string countdownId) => Task.FromResult(false);

	public DateTimeOffset? GetRolloverTime(EventCountdown countdown) => null;
}

internal sealed class FixedStoreService : IStoreService
{
	public Task<string?> GetPriceAsync() => Task.FromResult<string?>(null);

	public Task<bool> HasProAsync() => Task.FromResult(true);

	public Task<bool> TryPurchaseProAsync() => Task.FromResult(true);
}
