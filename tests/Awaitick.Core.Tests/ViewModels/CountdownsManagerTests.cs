using Awaitick.Core.Models;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services;
using Awaitick.Core.Services.Countdowns;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using CommunityToolkit.Mvvm.Messaging;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class CountdownsManagerTests
{
	private readonly SwitchableStoreService _store = new() { HasPro = true };
	private readonly InMemoryDataService _data = new();
	private SavingCountdownsDataService _saving = null!;

	private static EventCountdown Source(string id = "src") => new()
	{
		Id = id,
		Name = "Trip",
		CelebrationMessage = "Off we go!",
		TargetDateTime = DateTimeOffset.Now.AddDays(30),
		BackgroundColor = "#FF112233",
		LayoutKey = "Cards",
		FontKey = "Bold",
		MovementKey = "Drift",
		EffectKey = "Confetti",
		MyOrder = 4,
		Recurrence = new RecurrenceRule { Frequency = RecurrenceFrequency.Yearly },
		SeriesStart = DateTimeOffset.Now.AddDays(30),
	};

	private async Task<EventCountdown> DuplicateAsync(EventCountdown source)
	{
		await _data.AddCountdownAsync(source);
		_saving = new SavingCountdownsDataService(_data);
		CountdownsManager manager = new(
			new UnusedDialogService(),
			new RecordingNavigationService(),
			new NoSharing(),
			new ReswStringLocalizer("en-US"),
			_saving,
			_data,
			_store,
			new WeakReferenceMessenger(),
			new NoXamlRoot(),
			new StillRolloverService());

		await manager.DuplicateAsync(new CountdownViewModel(source, manager));
		return _saving.Saved.Single();
	}

	[TestMethod]
	public async Task ACopyKeepsTheLookAndLeavesTheOrderOut()
	{
		var copy = await DuplicateAsync(Source());

		Assert.AreEqual("Trip (copy)", copy.Name);
		Assert.AreEqual("#FF112233", copy.BackgroundColor);
		Assert.AreEqual("Cards", copy.LayoutKey);
		Assert.AreEqual("Bold", copy.FontKey);
		Assert.AreEqual("Drift", copy.MovementKey);
		Assert.AreEqual("Confetti", copy.EffectKey);
		Assert.IsNull(copy.MyOrder);
		Assert.IsNotNull(copy.Recurrence);
	}

	[TestMethod]
	public async Task ACopyWithoutProGetsNoProLayoutAndNoRepeat()
	{
		_store.HasPro = false;

		var copy = await DuplicateAsync(Source());

		Assert.AreNotEqual("Cards", copy.LayoutKey);
		Assert.IsNull(copy.Recurrence);
		Assert.IsNull(copy.SeriesStart);
	}

	private sealed class NoSharing : ISystemSharingService
	{
		public Task ShareTextAsync(string data) => Task.CompletedTask;
	}
}
