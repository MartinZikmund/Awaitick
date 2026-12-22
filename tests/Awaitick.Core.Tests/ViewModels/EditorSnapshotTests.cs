using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using Microsoft.UI;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class EditorSnapshotTests
{
	private static readonly Uri _beach = new("ms-appx:///Assets/EventBackgrounds/Beach.jpg");
	private static readonly Uri _snow = new("ms-appx:///Assets/EventBackgrounds/Snow.jpg");

	private static EventCountdown Trip() => new()
	{
		Id = "trip",
		Name = "Trip",
		CelebrationMessage = "Off we go!",
		TargetDateTime = P(2027, 3, 12, 9, 30),
		BackgroundImageUri = _beach,
		BackgroundImageOpacity = 0.8,
		BackgroundImageVerticalPosition = 0.5,
		Layout = CountdownLayout.Classic,
		Font = CountdownFont.Thin,
	};

	private static EventCountdown Birthday() => new()
	{
		Id = "birthday",
		Name = "Birthday",
		CelebrationMessage = "Happy birthday!",
		TargetDateTime = P(2027, 3, 12, 0, 0),
		Recurrence = new RecurrenceRule { Frequency = RecurrenceFrequency.Yearly },
		SeriesStart = P(2027, 3, 12, 0, 0),
		CelebrationMinutes = 1440,
	};

	private static async Task<EditorHarness> EditingAsync(EventCountdown countdown, bool hasPro = true)
	{
		EditorHarness harness = new(hasPro, countdown);
		await harness.EditAsync(countdown.Id);
		return harness;
	}

	[TestMethod]
	public async Task UntouchedEventHasNoChanges()
	{
		var harness = await EditingAsync(Trip());

		Assert.IsFalse(harness.ViewModel.HasChanges);
		Assert.IsTrue(await harness.ViewModel.CanLeaveAsync());
		Assert.AreEqual(0, harness.View.Asked);
	}

	[TestMethod]
	public async Task UntouchedNewEventHasNoChanges()
	{
		EditorHarness harness = new();
		await harness.AddAsync();

		Assert.IsFalse(harness.ViewModel.HasChanges);
		Assert.IsTrue(await harness.ViewModel.CanLeaveAsync());
	}

	[TestMethod]
	[DataRow("Name")]
	[DataRow("Date")]
	[DataRow("Time")]
	[DataRow("Repeat")]
	[DataRow("CelebrationLength")]
	[DataRow("CelebrationMessage")]
	[DataRow("Photo")]
	[DataRow("PhotoStrength")]
	[DataRow("PhotoPosition")]
	[DataRow("BackgroundColor")]
	[DataRow("TextColor")]
	[DataRow("Layout")]
	[DataRow("Font")]
	[DataRow("Movement")]
	[DataRow("Effect")]
	public async Task ChangingAFieldIsAChange(string field)
	{
		var harness = await EditingAsync(Birthday());
		var viewModel = harness.ViewModel;

		Change(viewModel, field);

		Assert.IsTrue(viewModel.HasChanges);
		Assert.IsFalse(await viewModel.CanLeaveAsync());
		Assert.AreEqual(1, harness.View.Asked);
	}

	private static void Change(CountdownEditorViewModel viewModel, string field)
	{
		switch (field)
		{
			case "Name":
				viewModel.Name = "Party";
				break;
			case "Date":
				viewModel.Date = viewModel.Date.AddDays(3);
				break;
			case "Time":
				viewModel.Time = new TimeSpan(18, 0, 0);
				break;
			case "Repeat":
				viewModel.Recurrence.SelectedRepeatChoice = viewModel.Recurrence.RepeatChoices.Single(c => c.Option == RepeatOption.None);
				break;
			case "CelebrationLength":
				viewModel.Recurrence.SelectedCelebration = viewModel.Recurrence.CelebrationChoices.First();
				break;
			case "CelebrationMessage":
				viewModel.CelebrationMessage = "Cake!";
				break;
			case "Photo":
				viewModel.BackgroundImageUri = _snow;
				break;
			case "PhotoStrength":
				viewModel.BackgroundImageOpacityPercent = 40;
				break;
			case "PhotoPosition":
				viewModel.BackgroundImageVerticalPosition = 0.2;
				break;
			case "BackgroundColor":
				viewModel.BackgroundColor = Colors.Teal;
				break;
			case "TextColor":
				viewModel.TextTheme = TextTheme.Dark;
				break;
			case "Layout":
				viewModel.Layout = CountdownLayout.Rings;
				break;
			case "Font":
				viewModel.Font = CountdownFont.Digital;
				break;
			case "Movement":
				viewModel.Movement = PhotoMovement.SlowZoom;
				break;
			case "Effect":
				viewModel.Effect = CelebrationEffect.Snow;
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(field), field, null);
		}
	}

	[TestMethod]
	public async Task ChangingBackIsNoChange()
	{
		var harness = await EditingAsync(Trip());
		var viewModel = harness.ViewModel;

		viewModel.Name = "Holiday";
		viewModel.Layout = CountdownLayout.Rings;
		viewModel.Date = viewModel.Date.AddDays(1);
		viewModel.Name = "Trip";
		viewModel.Layout = CountdownLayout.Classic;
		viewModel.Date = viewModel.Date.AddDays(-1);

		Assert.IsFalse(viewModel.HasChanges);
	}

	[TestMethod]
	public async Task DiscardingLetsThePersonLeave()
	{
		var harness = await EditingAsync(Trip());
		harness.View.Discards = true;
		harness.ViewModel.Name = "Holiday";

		await harness.ViewModel.CancelCommand.ExecuteAsync(null);

		Assert.AreEqual(1, harness.View.Asked);
		Assert.AreEqual(1, harness.Navigation.GoBacks);
		Assert.AreEqual(0, harness.Saving.Saved.Count);
	}

	[TestMethod]
	public async Task KeepingTheChangesStaysInTheEditor()
	{
		var harness = await EditingAsync(Trip());
		harness.ViewModel.Name = "Holiday";

		await harness.ViewModel.CancelCommand.ExecuteAsync(null);

		Assert.AreEqual(0, harness.Navigation.GoBacks);
		Assert.AreEqual("Holiday", harness.ViewModel.Name);
	}

	[TestMethod]
	public async Task AProLayoutIsNotSavedWithoutPro()
	{
		var harness = await EditingAsync(Trip(), hasPro: false);
		var viewModel = harness.ViewModel;

		viewModel.Layout = CountdownLayout.Cards;
		viewModel.Name = "Holiday";
		Assert.IsTrue(viewModel.IsPreviewingProLayout);
		await viewModel.SaveCommand.ExecuteAsync(null);

		var saved = harness.Saving.Saved.Single();
		Assert.AreEqual("Classic", saved.LayoutKey);
		Assert.AreEqual("Holiday", saved.Name);
		Assert.AreEqual(1, harness.Navigation.GoBacks);
	}

	[TestMethod]
	public async Task AProLayoutIsSavedWithPro()
	{
		var harness = await EditingAsync(Trip(), hasPro: true);

		harness.ViewModel.Layout = CountdownLayout.Cards;
		Assert.IsFalse(harness.ViewModel.IsPreviewingProLayout);
		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual("Cards", harness.Saving.Saved.Single().LayoutKey);
	}

	[TestMethod]
	public async Task AProLayoutTheEventAlreadyHasIsNoPreview()
	{
		var trip = Trip();
		trip.Layout = CountdownLayout.Rings;
		var harness = await EditingAsync(trip, hasPro: false);

		Assert.IsFalse(harness.ViewModel.IsPreviewingProLayout);
		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual("Rings", harness.Saving.Saved.Single().LayoutKey);
	}

	[TestMethod]
	public async Task UnknownKeysStayUnlessChanged()
	{
		var trip = Trip();
		trip.LayoutKey = "Spiral";
		trip.EffectKey = "Balloons";
		var harness = await EditingAsync(trip);

		harness.ViewModel.Font = CountdownFont.Round;
		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		var saved = harness.Saving.Saved.Single();
		Assert.AreEqual("Spiral", saved.LayoutKey);
		Assert.AreEqual("Balloons", saved.EffectKey);
		Assert.AreEqual("Round", saved.FontKey);
	}

	[TestMethod]
	public async Task ABlankNewEventGetsTheNewLook()
	{
		EditorHarness harness = new();
		await harness.AddAsync();

		Assert.AreEqual(CountdownLayout.BigNumber, harness.ViewModel.Layout);
		Assert.AreEqual(CountdownFont.Modern, harness.ViewModel.Font);
		Assert.AreEqual(100, harness.ViewModel.BackgroundImageOpacityPercent);
	}

	[TestMethod]
	public async Task ANewEventStartsTomorrowAtThisMinuteAlsoBeforeTheClocksChange()
	{
		// The clocks go forward in the night to Sunday 28 March 2027.
		EditorHarness harness = new(P(2027, 3, 27, 14, 37));
		await harness.AddAsync();
		harness.ViewModel.Name = "Lunch";

		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual(P(2027, 3, 28, 14, 37), harness.Saving.Saved.Single().TargetDateTime);
	}

	[TestMethod]
	public async Task ANewEventStartsTomorrowAtThisMinute()
	{
		EditorHarness harness = new();
		await harness.AddAsync();
		harness.ViewModel.Name = "Lunch";

		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual(P(2026, 12, 16, 14, 37), harness.Saving.Saved.Single().TargetDateTime);
	}

	[TestMethod]
	[DataRow("America/New_York", -5)]
	[DataRow("Asia/Tokyo", 9)]
	public async Task ANewEventIsSavedInTheEditorsTimeZone(string zone, int hours)
	{
		var offset = TimeSpan.FromHours(hours);
		EditorHarness harness = new(new DateTimeOffset(2026, 12, 15, 14, 37, 0, offset), TimeZoneInfo.FindSystemTimeZoneById(zone));
		await harness.AddAsync();
		harness.ViewModel.Name = "Lunch";

		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 14, 37, 0, offset), harness.Saving.Saved.Single().TargetDateTime);
	}

	[TestMethod]
	[DataRow("Tomorrow", 2026, 12, 16)]
	[DataRow("InAWeek", 2026, 12, 22)]
	[DataRow("InAMonth", 2027, 1, 15)]
	public async Task QuickPicksChangeTheDayAndKeepTheTime(string pick, int year, int month, int day)
	{
		var harness = await EditingAsync(Trip());
		var viewModel = harness.ViewModel;

		var command = pick switch
		{
			"Tomorrow" => viewModel.PickTomorrowCommand,
			"InAWeek" => viewModel.PickInAWeekCommand,
			_ => viewModel.PickInAMonthCommand,
		};
		command.Execute(null);
		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual(P(year, month, day, 9, 30), harness.Saving.Saved.Single().TargetDateTime);
	}

	[TestMethod]
	public async Task AnIdeaOpensItsPanel()
	{
		EditorHarness harness = new();

		await harness.ViewModel.LoadAsync(new CountdownEditorViewModel.NavigationModel { OpenPanel = EditorPanel.When });

		Assert.AreEqual(EditorPanel.When, harness.ViewModel.OpenPanel);
	}

	[TestMethod]
	public async Task OnePanelIsOpenAtATime()
	{
		var harness = await EditingAsync(Trip());
		var viewModel = harness.ViewModel;
		Assert.IsNull(viewModel.OpenPanel);

		viewModel.TogglePanelCommand.Execute(EditorPanel.Style);
		Assert.AreEqual(EditorPanel.Style, viewModel.OpenPanel);
		viewModel.TogglePanelCommand.Execute(EditorPanel.Photo);
		Assert.AreEqual(EditorPanel.Photo, viewModel.OpenPanel);
		viewModel.TogglePanelCommand.Execute(EditorPanel.Photo);
		Assert.IsNull(viewModel.OpenPanel);
	}

	[TestMethod]
	public async Task ComingBackFromGetProKeepsTheEdit()
	{
		EditorHarness harness = new(false, Trip());
		var navigation = CountdownEditorViewModel.NavigationModel.CreateEdit("trip");
		await harness.ViewModel.LoadAsync(navigation);
		harness.ViewModel.Layout = CountdownLayout.Sleeps;
		harness.ViewModel.Name = "Holiday";

		harness.Store.HasPro = true;
		await harness.ViewModel.LoadAsync(navigation);

		Assert.AreEqual("Holiday", harness.ViewModel.Name);
		Assert.AreEqual(CountdownLayout.Sleeps, harness.ViewModel.Layout);
		Assert.IsTrue(harness.ViewModel.HasProLicense);
		Assert.IsFalse(harness.ViewModel.IsPreviewingProLayout);
	}

	[TestMethod]
	public async Task ThePreviewFollowsTheEdit()
	{
		var harness = await EditingAsync(Trip());
		var preview = harness.ViewModel.Preview!;

		harness.ViewModel.Name = "Holiday";
		harness.ViewModel.Layout = CountdownLayout.Rings;

		Assert.AreSame(preview, harness.ViewModel.Preview);
		Assert.AreEqual("Holiday", preview.Name);
		Assert.AreEqual(CountdownLayout.Rings, preview.Layout);
	}

	[TestMethod]
	[DataRow("#00000000", false)]
	[DataRow("#00FFFFFF", false)]
	[DataRow("#FF008080", true)]
	public async Task OnlyAVisibleColorIsAColor(string color, bool isSet)
	{
		var trip = Trip();
		trip.BackgroundColor = color;
		var harness = await EditingAsync(trip);

		Assert.AreEqual(isSet, harness.ViewModel.IsBackgroundColorSet);
	}

	[TestMethod]
	public async Task SavingKeepsWhatTheEditorDoesNotShow()
	{
		var trip = Trip();
		trip.MyOrder = 3;
		var harness = await EditingAsync(trip);

		harness.ViewModel.Name = "Holiday";
		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.AreEqual(3, harness.Saving.Saved.Single().MyOrder);
	}

	[TestMethod]
	public async Task ARepeatingEventIsSavedWithItsNextOccurrence()
	{
		var birthday = Birthday();
		birthday.SeriesStart = P(2020, 3, 12, 0, 0);
		birthday.TargetDateTime = P(2020, 3, 12, 0, 0);
		var harness = await EditingAsync(birthday);

		harness.ViewModel.Name = "Mum's birthday";
		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		var saved = harness.Saving.Saved.Single();
		Assert.AreEqual(P(2027, 3, 12, 0, 0), saved.TargetDateTime);
		Assert.AreEqual(P(2020, 3, 12, 0, 0), saved.SeriesStart);
	}

	[TestMethod]
	public async Task LeavingIsIgnoredWhileSaving()
	{
		var harness = await EditingAsync(Trip());
		harness.ViewModel.Name = "Holiday";
		harness.Saving.Gate = new();

		var saving = harness.ViewModel.SaveCommand.ExecuteAsync(null);
		await harness.ViewModel.CancelCommand.ExecuteAsync(null);

		Assert.AreEqual(0, harness.View.Asked);
		Assert.AreEqual(0, harness.Navigation.GoBacks);
		harness.Saving.Gate.SetResult();
		await saving;
		Assert.AreEqual(1, harness.Navigation.GoBacks);
	}

	[TestMethod]
	public async Task OpeningAnotherEventShowsNothingOfTheLastOneMeanwhile()
	{
		var harness = await EditingAsync(Trip());
		harness.Store.Gate = new();

		var loading = harness.ViewModel.LoadAsync(CountdownEditorViewModel.NavigationModel.CreateAdd());

		Assert.AreEqual("", harness.ViewModel.Name);
		Assert.IsNull(harness.ViewModel.Preview);
		Assert.IsNull(harness.ViewModel.BackgroundImageUri);
		harness.Store.Gate.SetResult();
		await loading;
	}

	[TestMethod]
	public async Task TryingTheCelebrationShowsItWithItsEffectAsOftenAsAsked()
	{
		var harness = await EditingAsync(Trip());
		var played = 0;
		harness.ViewModel.CelebrationTried += (_, _) => played++;

		harness.ViewModel.TryCelebrationCommand.Execute(null);
		harness.ViewModel.TryCelebrationCommand.Execute(null);

		Assert.AreEqual(2, played);
		Assert.IsTrue(harness.ViewModel.Preview!.HasFinished);
		Assert.IsFalse(harness.ViewModel.HasChanges);
	}

	[TestMethod]
	public async Task TheCountdownComesBackWhenTheEffectIsOver()
	{
		var harness = await EditingAsync(Trip());
		harness.ViewModel.TryCelebrationCommand.Execute(null);
		harness.ViewModel.TryCelebrationCommand.Execute(null);

		harness.Time.Advance(CelebrationPlanner.Length - TimeSpan.FromSeconds(1));
		Assert.IsTrue(harness.ViewModel.Preview!.HasFinished);

		harness.Time.Advance(TimeSpan.FromSeconds(1));
		for (var wait = 0; wait < 50 && harness.ViewModel.Preview!.HasFinished; wait++)
		{
			await Task.Delay(10);
		}

		Assert.IsFalse(harness.ViewModel.Preview!.HasFinished);
	}

	[TestMethod]
	public void SnapshotsOfTheSameEventAreEqual() =>
		Assert.AreEqual(EditorSnapshot.Of(Trip()), EditorSnapshot.Of(Trip()));

	[TestMethod]
	public async Task AFreeUserAtTheLimitCannotSaveANewEvent()
	{
		EventCountdown[] three = [Trip(), Birthday(), Trip()];
		three[2].Id = "other";
		EditorHarness harness = new(false, three);
		await harness.AddAsync();
		harness.ViewModel.Name = "Fourth";

		await harness.ViewModel.SaveCommand.ExecuteAsync(null);

		Assert.IsEmpty(harness.Saving.Saved);
		Assert.AreEqual(0, harness.Navigation.GoBacks);
		CollectionAssert.AreEqual(new[] { nameof(Awaitick.ViewModels.GetProViewModel) }, harness.Navigation.Navigations);
	}

	[TestMethod]
	public async Task AStoreThatThrowsStillOpensTheEditorWithoutPro()
	{
		EditorHarness harness = new(true);
		harness.Store.Throws = true;

		await harness.AddAsync();

		Assert.IsFalse(harness.ViewModel.HasProLicense);
		Assert.IsNotNull(harness.ViewModel.Preview);
	}

	[TestMethod]
	public async Task GetProShowsTheEditInProgress()
	{
		var harness = await EditingAsync(Trip());
		harness.ViewModel.Name = "Trip, renamed";

		harness.ViewModel.GetProCommand.Execute(null);

		var model = (Awaitick.ViewModels.GetProViewModel.NavigationModel)harness.Navigation.Parameters.Single()!;
		Assert.AreEqual("Trip, renamed", model.Draft?.Name);
	}

	[TestMethod]
	public async Task GetProFromANewEventShowsThatEventNotChristmas()
	{
		EditorHarness harness = new(false);
		await harness.AddAsync();
		harness.ViewModel.Name = "Fresh";

		harness.ViewModel.GetProCommand.Execute(null);

		var model = (Awaitick.ViewModels.GetProViewModel.NavigationModel)harness.Navigation.Parameters.Single()!;
		Assert.AreEqual("Fresh", model.Draft?.Name);
	}

	[TestMethod]
	public async Task BackClosesAnOpenPanelFirst()
	{
		var harness = await EditingAsync(Trip());
		harness.ViewModel.OpenPanel = EditorPanel.Style;

		Assert.IsTrue(harness.ViewModel.TryHandleBack());
		Assert.IsNull(harness.ViewModel.OpenPanel);
		Assert.IsFalse(harness.ViewModel.TryHandleBack());
	}

	[TestMethod]
	public async Task BuiltInPhotosAreNamedByTheirPlaceForScreenReaders()
	{
		EditorHarness harness = new(new ThreeDefaultBackgrounds());

		await harness.AddAsync();

		CollectionAssert.AreEqual(
			new[] { "Photo 1 of 3", "Photo 2 of 3", "Photo 3 of 3" },
			harness.ViewModel.DefaultBackgrounds.Select(b => b.Name).ToArray());
	}
}
