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
	public void UpdatingAnnouncesTheLookAndTheTextsThatChange()
	{
		CountdownViewModel viewModel = new(Event(TimeSpan.FromDays(3)), null);
		var changed = Watch(viewModel);
		var edited = Event(-TimeSpan.FromHours(1));
		edited.Layout = CountdownLayout.Rings;
		edited.Font = CountdownFont.Elegant;
		edited.Movement = PhotoMovement.SlowZoom;
		edited.Effect = CelebrationEffect.Snow;

		viewModel.UpdateModel(edited);

		foreach (var name in new[] { "Layout", "Font", "Movement", "Effect", "SleepsText", "IsCelebrating", "SpokenSummary" })
		{
			CollectionAssert.Contains(changed, name);
		}
	}

	private static EventCountdown CopyOf(EventCountdown model) => new()
	{
		Id = model.Id,
		Name = model.Name,
		CelebrationMessage = model.CelebrationMessage,
		TargetDateTime = model.TargetDateTime,
		BackgroundImageUri = model.BackgroundImageUri,
		BackgroundImageOpacity = model.BackgroundImageOpacity,
		BackgroundImageVerticalPosition = model.BackgroundImageVerticalPosition,
		BackgroundColor = model.BackgroundColor,
		TextTheme = model.TextTheme,
		LayoutKey = model.LayoutKey,
		FontKey = model.FontKey,
		MovementKey = model.MovementKey,
		EffectKey = model.EffectKey,
	};

	private static readonly string[] LookProperties =
	[
		"Name", "BackgroundImageUri", "BackgroundImageOpacity", "BackgroundImageVerticalPosition", "BackgroundImageVerticalAlignment",
		"Theme", "BackgroundColor", "TargetDateTime", "TargetDateString", "DateText", "CelebrationMessage", "IsRecurring",
		"RecurrenceSummary", "Layout", "Font", "Movement", "Effect", "SleepsText", "CelebrationCaption", "IsCelebrating", "SpokenSummary",
	];

	[TestMethod]
	public void UpdatingWithTheSameEventAnnouncesNothingSoPreviewsDoNotReload()
	{
		var model = Event(TimeSpan.FromDays(3));
		model.BackgroundImageUri = new Uri("ms-appx:///Assets/EventBackgrounds/Beach.jpg");
		CountdownViewModel viewModel = new(model, null);
		var changed = Watch(viewModel);

		viewModel.UpdateModel(CopyOf(model));

		CollectionAssert.AreEqual(Array.Empty<string>(), changed.Intersect(LookProperties).ToArray());
	}

	[TestMethod]
	public void UpdatingAnnouncesOnlyWhatChanged()
	{
		var model = Event(TimeSpan.FromDays(3));
		model.BackgroundImageUri = new Uri("ms-appx:///Assets/EventBackgrounds/Beach.jpg");
		CountdownViewModel viewModel = new(model, null);
		var changed = Watch(viewModel);
		var edited = CopyOf(model);
		edited.Name = "Bigger party";
		edited.Font = CountdownFont.Round;

		viewModel.UpdateModel(edited);

		CollectionAssert.AreEquivalent(new[] { "Name", "Font", "SleepsText", "SpokenSummary" }, changed.Intersect(LookProperties).ToArray());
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

		viewModel.UpdateModel(model);
		Assert.IsFalse(viewModel.IsCelebrating);
	}
}
