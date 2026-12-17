using Awaitick.Core.Models;
using Awaitick.Core.Services.Countdowns;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class CountdownViewModelRolloverTests
{
	private sealed class FakeManager : ICountdownsManager
	{
		public DateTimeOffset? RolloverTime { get; set; }

		public int RollOverCalls { get; private set; }

		public DateTimeOffset? GetRolloverTime(EventCountdown countdown) => RolloverTime;

		public Task RollOverAsync(CountdownViewModel countdown)
		{
			RollOverCalls++;
			return Task.CompletedTask;
		}

		public Task ShareAsync(CountdownViewModel countdown) => Task.CompletedTask;

		public void GoToEdit(CountdownViewModel countdown)
		{
		}

		public Task DuplicateAsync(CountdownViewModel countdown) => Task.CompletedTask;

		public Task<bool> DeleteAsync(CountdownViewModel countdown) => Task.FromResult(false);

		public void GoToDetail(CountdownViewModel countdown)
		{
		}
	}

	private static EventCountdown Passed() => new()
	{
		Id = "a",
		Name = "Daily",
		CelebrationMessage = "Yay",
		TargetDateTime = DateTimeOffset.Now.AddHours(-2),
	};

	[TestMethod]
	public void AsksForRolloverOnceWhenTheCelebrationIsOver()
	{
		FakeManager manager = new() { RolloverTime = DateTimeOffset.Now.AddHours(-1) };
		CountdownViewModel viewModel = new(Passed(), manager);

		viewModel.UpdateBindings();
		viewModel.UpdateBindings();

		Assert.AreEqual(1, manager.RollOverCalls);
	}

	[TestMethod]
	public void WaitsWhileTheCelebrationLasts()
	{
		FakeManager manager = new() { RolloverTime = DateTimeOffset.Now.AddHours(1) };
		CountdownViewModel viewModel = new(Passed(), manager);

		viewModel.UpdateBindings();

		Assert.AreEqual(0, manager.RollOverCalls);
	}

	[TestMethod]
	public void OneOffNeverRollsOver()
	{
		FakeManager manager = new() { RolloverTime = null };
		CountdownViewModel viewModel = new(Passed(), manager);

		viewModel.UpdateBindings();

		Assert.AreEqual(0, manager.RollOverCalls);
	}

	[TestMethod]
	public void NewModelArmsTheNextRollover()
	{
		FakeManager manager = new() { RolloverTime = DateTimeOffset.Now.AddHours(-1) };
		CountdownViewModel viewModel = new(Passed(), manager);
		viewModel.UpdateBindings();

		viewModel.UpdateModel(Passed());

		Assert.AreEqual(2, manager.RollOverCalls);
	}
}
