using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Recurrence;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class CountdownViewModelDisplayTests
{
	private static EventCountdown Event(TimeSpan fromNow) => new()
	{
		Id = "a",
		Name = "Party",
		CelebrationMessage = "Yay",
		TargetDateTime = DateTimeOffset.Now + fromNow,
	};

	private static List<string?> Watch(CountdownViewModel viewModel)
	{
		List<string?> changed = new();
		viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
		return changed;
	}

	[TestMethod]
	public void ExposesTheLookOfTheEvent()
	{
		var model = Event(TimeSpan.FromDays(3));
		model.Layout = CountdownLayout.Rings;
		model.Font = CountdownFont.Elegant;
		model.Movement = PhotoMovement.SlowZoom;
		model.Effect = CelebrationEffect.Snow;

		CountdownViewModel viewModel = new(model, null);

		Assert.AreEqual(CountdownLayout.Rings, viewModel.Layout);
		Assert.AreEqual(CountdownFont.Elegant, viewModel.Font);
		Assert.AreEqual(PhotoMovement.SlowZoom, viewModel.Movement);
		Assert.AreEqual(CelebrationEffect.Snow, viewModel.Effect);
	}

	[TestMethod]
	public void AnEventThatIsOverNeverCountsNegativeTime()
	{
		CountdownViewModel viewModel = new(Event(-TimeSpan.FromDays(170) - TimeSpan.FromHours(3) - TimeSpan.FromMinutes(7)), null);

		Assert.AreEqual(0, viewModel.DaysLeft);
		Assert.AreEqual(0, viewModel.HoursLeft);
		Assert.AreEqual(0, viewModel.MinutesLeft);
		Assert.AreEqual(0, viewModel.SecondsLeft);
	}

	[TestMethod]
	public void RefreshAnnouncesTheLookAndTheTexts()
	{
		CountdownViewModel viewModel = new(Event(TimeSpan.FromDays(3)), null);
		var changed = Watch(viewModel);

		viewModel.RefreshFromModel();

		foreach (var name in new[] { "Layout", "Font", "Movement", "Effect", "SleepsText", "CelebrationCaption", "IsCelebrating", "SpokenSummary" })
		{
			CollectionAssert.Contains(changed, name);
		}
	}

	[TestMethod]
	public void TickingDoesNotAnnounceTheTextsAgain()
	{
		CountdownViewModel viewModel = new(Event(TimeSpan.FromDays(3.5)), null);
		var changed = Watch(viewModel);

		viewModel.UpdateBindings();
		viewModel.UpdateBindings();

		CollectionAssert.DoesNotContain(changed, "SleepsText");
		CollectionAssert.DoesNotContain(changed, "SpokenSummary");
		CollectionAssert.DoesNotContain(changed, "CelebrationCaption");
		CollectionAssert.DoesNotContain(changed, "IsCelebrating");
	}

	[TestMethod]
	public void AnnouncesWhenTheEventArrives()
	{
		var model = Event(TimeSpan.FromHours(1));
		CountdownViewModel viewModel = new(model, null);
		Assert.IsFalse(viewModel.IsCelebrating);
		var changed = Watch(viewModel);

		model.TargetDateTime = DateTimeOffset.Now.AddMinutes(-5);
		viewModel.UpdateBindings();

		Assert.IsTrue(viewModel.IsCelebrating);
		CollectionAssert.Contains(changed, "IsCelebrating");
		CollectionAssert.Contains(changed, "CelebrationCaption");
		CollectionAssert.Contains(changed, "SpokenSummary");
	}

	[TestMethod]
	public void WorksOutTheCelebrationEndOnlyWhenTheModelChanges()
	{
		var model = Event(TimeSpan.FromHours(-1));
		model.Recurrence = RecurrenceRuleSerializer.TryParse("FREQ=DAILY", out var rule) ? rule : null;
		model.SeriesStart = model.TargetDateTime;
		model.CelebrationMinutes = 120;
		CountdownViewModel viewModel = new(model, null);
		Assert.IsTrue(viewModel.IsCelebrating);

		model.CelebrationMinutes = 10;
		viewModel.UpdateBindings();
		Assert.IsTrue(viewModel.IsCelebrating);

		viewModel.RefreshFromModel();
		Assert.IsFalse(viewModel.IsCelebrating);
	}
}
