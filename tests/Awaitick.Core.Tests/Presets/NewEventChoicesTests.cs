using Awaitick.Core.Models.Presets;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;

namespace Awaitick.Core.Tests.Presets;

[TestClass]
public class NewEventChoicesTests
{
	private readonly RecordingNavigationService _navigation = new();

	private static DateTimeOffset Local(int year, int month, int day, int hour = 12)
	{
		var time = new DateTime(year, month, day, hour, 0, 0);
		return new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time));
	}

	private NewCountdownViewModel Opened() => Opened(Local(2026, 12, 17));

	private NewCountdownViewModel Opened(DateTimeOffset now)
	{
		NewCountdownViewModel viewModel = new(
			_navigation,
			new ReswStringLocalizer("en-US"),
			new FixedTimeProvider(now, TimeZoneInfo.Local));
		viewModel.ViewNavigatedTo(null);
		return viewModel;
	}

	[TestMethod]
	public void ComingUpIsSoonestFirstWithDaysLeft()
	{
		var viewModel = Opened();

		var first = viewModel.ComingUp.Take(3).Select(c => (c.Preset.Key, c.DaysLeft)).ToArray();

		CollectionAssert.AreEqual(new[] { ("Christmas", (int?)8), ("NewYearsEve", 14), ("NewYear", 15) }, first);
		CollectionAssert.AreEqual(
			viewModel.ComingUp.Select(c => c.DaysLeft).OrderBy(d => d).ToArray(),
			viewModel.ComingUp.Select(c => c.DaysLeft).ToArray());
	}

	[TestMethod]
	[DataRow(24, 23, 59, 1)]
	[DataRow(24, 0, 1, 1)]
	[DataRow(25, 10, 0, 0)]
	[DataRow(25, 0, 1, 0)]
	public void DaysLeftAreCalendarDaysAroundMidnight(int day, int hour, int minute, int expected)
	{
		var time = new DateTime(2026, 12, day, hour, minute, 0);
		var now = new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time));

		var christmas = Opened(now).ComingUp.Single(c => c.Preset.Key == "Christmas");

		Assert.AreEqual(expected, christmas.DaysLeft);
	}

	[TestMethod]
	public void TheWelcomeIdeasCountTheSameDays()
	{
		var time = new DateTime(2026, 12, 25, 10, 0, 0);
		var now = new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time));

		var idea = WelcomeIdeas.Get(now).Single(i => i.Preset.Key == "Christmas");

		Assert.AreEqual(now.Date, idea.Date!.Value.Date);
	}

	[TestMethod]
	public void AllShowsEveryPreset() =>
		Assert.HasCount(EventPresets.Presets.Length, Opened().ComingUp);

	[TestMethod]
	public void HolidaysLeavesOutNationalDays()
	{
		var viewModel = Opened();

		viewModel.Filter = PresetFilter.Holidays;

		Assert.IsNotEmpty(viewModel.ComingUp);
		Assert.IsFalse(viewModel.ComingUp.Any(c => c.Preset.Category == EventCategory.NationalHoliday));
		Assert.AreEqual("Christmas", viewModel.ComingUp[0].Preset.Key);
	}

	[TestMethod]
	public void NationalDaysShowsOnlyThose()
	{
		var viewModel = Opened();

		viewModel.Filter = PresetFilter.NationalDays;

		Assert.IsNotEmpty(viewModel.ComingUp);
		Assert.IsTrue(viewModel.ComingUp.All(c => c.Preset.Category == EventCategory.NationalHoliday));
	}

	[TestMethod]
	public void BackToAllBringsEverythingBack()
	{
		var viewModel = Opened();
		viewModel.Filter = PresetFilter.NationalDays;

		viewModel.Filter = PresetFilter.All;

		Assert.HasCount(EventPresets.Presets.Length, viewModel.ComingUp);
	}

	[TestMethod]
	public void PersonalChoicesAreBirthdayAndTrip()
	{
		var personal = Opened().Personal;

		CollectionAssert.AreEqual(new[] { "Birthday", "Trip" }, personal.Select(c => c.Preset.Key).ToArray());
		Assert.IsTrue(personal.All(c => c.DaysLeft is null));
	}

	[TestMethod]
	public void APersonalChoiceOpensTheEditorOnWhen()
	{
		var viewModel = Opened();

		viewModel.ChooseCommand.Execute(viewModel.Personal[0]);

		var model = (CountdownEditorViewModel.NavigationModel)_navigation.Parameters.Single()!;
		Assert.AreEqual("Birthday", model.PresetKey);
		Assert.AreEqual(EditorPanel.When, model.OpenPanel);
	}

	[TestMethod]
	public void AHolidayOpensTheEditorWithAllPanelsClosed()
	{
		var viewModel = Opened();

		viewModel.ChooseCommand.Execute(viewModel.ComingUp[0]);

		var model = (CountdownEditorViewModel.NavigationModel)_navigation.Parameters.Single()!;
		Assert.AreEqual("Christmas", model.PresetKey);
		Assert.IsNull(model.OpenPanel);
	}

	[TestMethod]
	public void YourOwnEventOpensAnEmptyEditor()
	{
		Opened().CreateOwnCommand.Execute(null);

		var model = (CountdownEditorViewModel.NavigationModel)_navigation.Parameters.Single()!;
		Assert.IsNull(model.PresetKey);
	}
}
