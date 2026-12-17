using System.Globalization;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class RecurrenceEditorViewModelTests
{
	private static readonly DateTimeOffset _now = P(2026, 12, 15, 10, 0);

	private static RecurrenceEditorViewModel Create(DateTimeOffset? now = null)
	{
		ReswStringLocalizer localizer = new("en-US");
		return new RecurrenceEditorViewModel(
			new RecurrenceCalculator(Prague),
			new RecurrenceSummaryFormatter(localizer, CultureInfo.GetCultureInfo("en-US")),
			localizer,
			new FixedTimeProvider(now ?? _now, Prague));
	}

	private static EventCountdown NewEvent(DateTimeOffset target) => new()
	{
		Id = "a",
		Name = "Event",
		CelebrationMessage = "Yay",
		TargetDateTime = target,
	};

	private static EventCountdown Recurring(string rule, DateTimeOffset seriesStart, DateTimeOffset target, int? celebration = 1440)
	{
		var countdown = NewEvent(target);
		countdown.Recurrence = Rule(rule);
		countdown.SeriesStart = seriesStart;
		countdown.CelebrationMinutes = celebration;
		return countdown;
	}

	// A new event on Friday 24 December 2027, 18:00, with Pro.
	private static RecurrenceEditorViewModel CreateLoaded(bool hasPro = true)
	{
		var viewModel = Create();
		viewModel.Load(NewEvent(P(2027, 12, 24, 18, 0)), hasPro);
		return viewModel;
	}

	private static void Select(RecurrenceEditorViewModel viewModel, RepeatOption option) =>
		viewModel.SelectedRepeatChoice = viewModel.RepeatChoices.Single(c => c.Option == option);

	private static string RuleText(EventCountdown countdown) => RecurrenceRuleSerializer.Serialize(countdown.Recurrence!);

	[TestMethod]
	public void ChoicesAreWordedFromTheStartDate()
	{
		var viewModel = CreateLoaded();

		CollectionAssert.AreEqual(
			new[]
			{
				"Doesn't repeat",
				"Every day",
				"Every week on Friday",
				"Every weekday (Mon-Fri)",
				"Every month on day 24",
				"Every year on December 24",
				"A moving date (Easter…)",
				"Custom…",
			},
			viewModel.RepeatChoices.Select(c => c.Label).ToArray());
		Assert.AreEqual(RepeatOption.None, viewModel.SelectedRepeatChoice.Option);
		Assert.IsFalse(viewModel.IsRepeating);
		Assert.AreEqual("", viewModel.Summary);
	}

	[TestMethod]
	public void ChangingTheStartRewordsTheSameChoices()
	{
		var viewModel = CreateLoaded();
		var weekly = viewModel.RepeatChoices.Single(c => c.Option == RepeatOption.Weekly);

		viewModel.SetStart(P(2027, 3, 3, 0, 0), TimeSpan.FromHours(9));

		Assert.AreSame(weekly, viewModel.RepeatChoices.Single(c => c.Option == RepeatOption.Weekly));
		Assert.AreEqual("Every week on Wednesday", weekly.Label);
	}

	[TestMethod]
	public void OneOffClearsRecurrence()
	{
		var viewModel = Create();
		var countdown = Recurring("FREQ=YEARLY", P(2027, 12, 24, 18, 0), P(2027, 12, 24, 18, 0));
		viewModel.Load(countdown, hasProLicense: true);
		Select(viewModel, RepeatOption.None);

		viewModel.ApplyTo(countdown);

		Assert.IsNull(countdown.Recurrence);
		Assert.IsNull(countdown.SeriesStart);
		Assert.IsNull(countdown.CelebrationMinutes);
		Assert.AreEqual(P(2027, 12, 24, 18, 0), countdown.TargetDateTime);
	}

	[TestMethod]
	[DataRow(RepeatOption.Daily, "FREQ=DAILY")]
	[DataRow(RepeatOption.Weekly, "FREQ=WEEKLY;BYDAY=FR")]
	[DataRow(RepeatOption.Weekdays, "FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR")]
	[DataRow(RepeatOption.Monthly, "FREQ=MONTHLY")]
	[DataRow(RepeatOption.Yearly, "FREQ=YEARLY")]
	public void SimpleChoiceBecomesARule(RepeatOption option, string expectedRule)
	{
		var viewModel = CreateLoaded();
		var countdown = NewEvent(P(2027, 12, 24, 18, 0));
		Select(viewModel, option);

		viewModel.ApplyTo(countdown);

		Assert.AreEqual(expectedRule, RuleText(countdown));
		Assert.AreEqual(new DateTime(2027, 12, 24, 18, 0, 0), countdown.SeriesStart!.Value.DateTime);
		Assert.AreEqual(P(2027, 12, 24, 18, 0), countdown.TargetDateTime);
		Assert.AreEqual(viewModel.SelectedCelebration.Minutes, countdown.CelebrationMinutes);
		Assert.IsTrue(viewModel.IsRepeating);
	}

	[TestMethod]
	public void NewRepeatingEventCelebratesForADay()
	{
		var viewModel = CreateLoaded();

		Select(viewModel, RepeatOption.Yearly);

		Assert.AreEqual(1440, viewModel.SelectedCelebration.Minutes);
	}

	[TestMethod]
	public void SummaryAndUpcomingFollowTheChoice()
	{
		var viewModel = CreateLoaded();

		Select(viewModel, RepeatOption.Yearly);

		Assert.AreEqual("Every year on December 24", viewModel.Summary);
		CollectionAssert.AreEqual(
			new[] { "Fri, Dec 24, 2027", "Sun, Dec 24, 2028", "Mon, Dec 24, 2029", "Tue, Dec 24, 2030" },
			viewModel.UpcomingOccurrences.ToArray());
	}

	[TestMethod]
	public void PastStartCountsDownToTheNextOccurrence()
	{
		var viewModel = Create();
		var countdown = NewEvent(P(1990, 3, 3, 0, 0));
		viewModel.Load(countdown, hasProLicense: true);
		Select(viewModel, RepeatOption.Yearly);

		viewModel.ApplyTo(countdown);

		Assert.AreEqual(new DateTime(1990, 3, 3), countdown.SeriesStart!.Value.DateTime);
		Assert.AreEqual(P(2027, 3, 3, 0, 0), countdown.TargetDateTime);
		Assert.AreEqual("Wed, Mar 3, 2027", viewModel.UpcomingOccurrences[0]);
	}

	[TestMethod]
	public void LoadShowsAnExistingSimpleRule()
	{
		var viewModel = Create();

		viewModel.Load(Recurring("FREQ=WEEKLY;BYDAY=FR", P(2026, 1, 2, 17, 0), P(2026, 12, 18, 17, 0), celebration: 60), hasProLicense: true);

		Assert.AreEqual(RepeatOption.Weekly, viewModel.SelectedRepeatChoice.Option);
		Assert.AreEqual(60, viewModel.SelectedCelebration.Minutes);
		Assert.AreEqual("Every week on Friday", viewModel.Summary);
	}

	[TestMethod]
	public void LoadShowsAnythingElseAsCustom()
	{
		var viewModel = Create();

		viewModel.Load(Recurring("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10", P(2026, 12, 1, 8, 0), P(2026, 12, 15, 8, 0)), hasProLicense: true);

		Assert.AreEqual(RepeatOption.Custom, viewModel.SelectedRepeatChoice.Option);
		Assert.AreEqual("Every 2 weeks on Tuesday and Thursday, 10 times", viewModel.SelectedRepeatChoice.Label);
		Assert.IsTrue(viewModel.IsCustomRepeat);
	}

	[TestMethod]
	public void RenamingKeepsTheSeries()
	{
		// Third of five daily occurrences is showing; saving without touching date, time or rule must not restart the count.
		var viewModel = Create();
		var countdown = Recurring("FREQ=DAILY;COUNT=5", P(2026, 12, 13, 9, 0), P(2026, 12, 15, 9, 0), celebration: 60);
		viewModel.Load(countdown, hasProLicense: true);

		viewModel.ApplyTo(countdown);

		Assert.AreEqual(new DateTime(2026, 12, 13, 9, 0, 0), countdown.SeriesStart!.Value.DateTime);
		Assert.AreEqual("FREQ=DAILY;COUNT=5", RuleText(countdown));
	}

	[TestMethod]
	public void ChangingOnlyTheTimeKeepsTheFirstDay()
	{
		var viewModel = Create();
		var countdown = Recurring("FREQ=DAILY;COUNT=5", P(2026, 12, 13, 9, 0), P(2026, 12, 16, 9, 0), celebration: 60);
		viewModel.Load(countdown, hasProLicense: true);

		viewModel.SetStart(P(2026, 12, 16, 0, 0), TimeSpan.FromHours(11));
		viewModel.ApplyTo(countdown);

		// Only the time moved: the series keeps its first day, so "after 5 times" keeps counting.
		Assert.AreEqual(new DateTime(2026, 12, 13, 11, 0, 0), countdown.SeriesStart!.Value.DateTime);
		// It is 10:00 on the 15th, so today at 11:00 is now the next one.
		Assert.AreEqual(P(2026, 12, 15, 11, 0), countdown.TargetDateTime);
	}

	[TestMethod]
	public void ChangingTheRuleRestartsTheSeries()
	{
		var viewModel = Create();
		var countdown = Recurring("FREQ=DAILY", P(2026, 12, 1, 9, 0), P(2026, 12, 16, 9, 0));
		viewModel.Load(countdown, hasProLicense: true);

		Select(viewModel, RepeatOption.Yearly);
		viewModel.ApplyTo(countdown);

		Assert.AreEqual(new DateTime(2026, 12, 16, 9, 0, 0), countdown.SeriesStart!.Value.DateTime);
	}

	[TestMethod]
	public void MovingDateIgnoresThePickedDate()
	{
		var viewModel = CreateLoaded();
		var countdown = NewEvent(P(2027, 12, 24, 18, 0));
		Select(viewModel, RepeatOption.MovingDate);
		viewModel.SelectedCalculatedDate = viewModel.CalculatedDateChoices.Single(c => c.Date == CalculatedDate.EasterSunday);

		viewModel.ApplyTo(countdown);

		Assert.IsTrue(viewModel.IsMovingDate);
		Assert.AreEqual("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY", RuleText(countdown));
		Assert.AreEqual(new DateTime(2026, 12, 15, 18, 0, 0), countdown.SeriesStart!.Value.DateTime);
		Assert.AreEqual(P(2027, 3, 28, 18, 0), countdown.TargetDateTime);
		Assert.AreEqual("Every year on Easter Sunday", viewModel.Summary);
	}

	[TestMethod]
	public void MovingDateDefaultsToTheFirstOne()
	{
		var viewModel = CreateLoaded();

		Select(viewModel, RepeatOption.MovingDate);

		Assert.AreEqual(CalculatedDate.EasterSunday, viewModel.SelectedCalculatedDate!.Date);
		Assert.AreEqual(Enum.GetValues<CalculatedDate>().Length, viewModel.CalculatedDateChoices.Count);
	}

	[TestMethod]
	public void LoadShowsAMovingDate()
	{
		var viewModel = Create();

		viewModel.Load(Recurring("FREQ=YEARLY;X-AWAITICK-DATE=PENTECOST", P(2026, 1, 1, 8, 0), P(2027, 5, 16, 8, 0)), hasProLicense: true);

		Assert.AreEqual(RepeatOption.MovingDate, viewModel.SelectedRepeatChoice.Option);
		Assert.AreEqual(CalculatedDate.Pentecost, viewModel.SelectedCalculatedDate!.Date);
	}

	[TestMethod]
	public void CustomAsksTheHostAndAppliesItsRule()
	{
		var viewModel = CreateLoaded();
		var countdown = NewEvent(P(2027, 12, 24, 18, 0));
		var requests = 0;
		viewModel.CustomRequested += (_, _) => requests++;

		Select(viewModel, RepeatOption.Custom);
		viewModel.ApplyCustomRule(Rule("FREQ=MONTHLY;BYDAY=-1FR"));
		viewModel.ApplyTo(countdown);

		Assert.AreEqual(1, requests);
		Assert.AreEqual("FREQ=MONTHLY;BYDAY=-1FR", RuleText(countdown));
		Assert.AreEqual("Every month on the last Friday", viewModel.SelectedRepeatChoice.Label);
		Assert.AreEqual(P(2027, 12, 31, 18, 0), countdown.TargetDateTime);
	}

	[TestMethod]
	public void CancellingCustomGoesBackToThePreviousChoice()
	{
		var viewModel = CreateLoaded();
		Select(viewModel, RepeatOption.Yearly);

		Select(viewModel, RepeatOption.Custom);
		viewModel.CancelCustom();

		Assert.AreEqual(RepeatOption.Yearly, viewModel.SelectedRepeatChoice.Option);
		Assert.AreEqual("Custom…", viewModel.RepeatChoices.Single(c => c.Option == RepeatOption.Custom).Label);
	}

	[TestMethod]
	public void CancellingAnEditOfACustomRuleKeepsIt()
	{
		var viewModel = CreateLoaded();
		Select(viewModel, RepeatOption.Custom);
		viewModel.ApplyCustomRule(Rule("FREQ=DAILY;INTERVAL=3"));

		viewModel.EditCustomCommand.Execute(null);
		viewModel.CancelCustom();

		Assert.AreEqual(RepeatOption.Custom, viewModel.SelectedRepeatChoice.Option);
		Assert.AreEqual("FREQ=DAILY;INTERVAL=3", RecurrenceRuleSerializer.Serialize(viewModel.CurrentRule!));
	}

	[TestMethod]
	public void ShortGapsHideLongCelebrations()
	{
		var viewModel = CreateLoaded();

		Select(viewModel, RepeatOption.Daily);

		CollectionAssert.AreEqual(
			new[] { "1 hour", "The rest of the day", "Custom" },
			viewModel.CelebrationChoices.Select(c => c.Label).ToArray());
		Assert.AreEqual(RecurrenceCalculator.RestOfDay, viewModel.SelectedCelebration.Minutes);
	}

	[TestMethod]
	public void LongGapsOfferEveryCelebration()
	{
		var viewModel = CreateLoaded();
		Select(viewModel, RepeatOption.Daily);

		Select(viewModel, RepeatOption.Yearly);

		CollectionAssert.AreEqual(
			new[] { "1 hour", "The rest of the day", "1 day", "3 days", "1 week", "Custom" },
			viewModel.CelebrationChoices.Select(c => c.Label).ToArray());
	}

	[TestMethod]
	public void WeeklyOffersUpToThreeDays()
	{
		var viewModel = CreateLoaded();

		Select(viewModel, RepeatOption.Weekly);

		CollectionAssert.AreEqual(
			new int?[] { 60, RecurrenceCalculator.RestOfDay, 1440, 4320 },
			viewModel.CelebrationChoices.Where(c => !c.IsCustom).Select(c => c.Minutes).ToArray());
	}

	[TestMethod]
	public void CustomCelebrationInHoursAndDays()
	{
		var viewModel = CreateLoaded();
		var countdown = NewEvent(P(2027, 12, 24, 18, 0));
		Select(viewModel, RepeatOption.Yearly);
		viewModel.SelectedCelebration = viewModel.CelebrationChoices.Single(c => c.IsCustom);

		viewModel.CustomCelebrationValue = 6;
		viewModel.SelectedCelebrationUnit = viewModel.CelebrationUnits[0];
		viewModel.ApplyTo(countdown);
		Assert.AreEqual(360, countdown.CelebrationMinutes);

		viewModel.CustomCelebrationValue = 2;
		viewModel.SelectedCelebrationUnit = viewModel.CelebrationUnits[1];
		viewModel.ApplyTo(countdown);
		Assert.AreEqual(2880, countdown.CelebrationMinutes);
		Assert.IsTrue(viewModel.IsCustomCelebration);
	}

	[TestMethod]
	public void LoadShowsAnOddCelebrationAsCustom()
	{
		var viewModel = Create();

		viewModel.Load(Recurring("FREQ=YEARLY", P(2026, 12, 24, 18, 0), P(2026, 12, 24, 18, 0), celebration: 2880), hasProLicense: true);

		Assert.IsTrue(viewModel.SelectedCelebration.IsCustom);
		Assert.AreEqual(2, viewModel.CustomCelebrationValue);
		Assert.AreEqual(viewModel.CelebrationUnits[1], viewModel.SelectedCelebrationUnit);
	}

	[TestMethod]
	public void WithoutProARepeatingChoiceAsksForProAndIsNotKept()
	{
		var viewModel = CreateLoaded(hasPro: false);
		var countdown = NewEvent(P(2027, 12, 24, 18, 0));
		var asked = 0;
		viewModel.ProRequired += (_, _) => asked++;

		Select(viewModel, RepeatOption.Yearly);
		viewModel.ApplyTo(countdown);

		Assert.AreEqual(1, asked);
		Assert.AreEqual(RepeatOption.None, viewModel.SelectedRepeatChoice.Option);
		Assert.IsNull(countdown.Recurrence);
	}

	[TestMethod]
	public void WithoutProAnExistingRuleIsShownAndKept()
	{
		var viewModel = Create();
		var countdown = Recurring("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH", P(2026, 12, 1, 8, 0), P(2026, 12, 15, 8, 0));
		var asked = 0;
		viewModel.ProRequired += (_, _) => asked++;

		viewModel.Load(countdown, hasProLicense: false);
		viewModel.ApplyTo(countdown);

		Assert.AreEqual(0, asked);
		Assert.AreEqual(RepeatOption.Custom, viewModel.SelectedRepeatChoice.Option);
		Assert.AreEqual("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH", RuleText(countdown));
		Assert.AreEqual(new DateTime(2026, 12, 1, 8, 0, 0), countdown.SeriesStart!.Value.DateTime);
	}

	[TestMethod]
	public void WithoutProSwitchingToAnotherRuleAsksForPro()
	{
		var viewModel = Create();
		var asked = 0;
		viewModel.ProRequired += (_, _) => asked++;
		viewModel.Load(Recurring("FREQ=YEARLY", P(2026, 12, 24, 18, 0), P(2026, 12, 24, 18, 0)), hasProLicense: false);

		Select(viewModel, RepeatOption.Daily);

		Assert.AreEqual(1, asked);
		Assert.AreEqual(RepeatOption.Yearly, viewModel.SelectedRepeatChoice.Option);
	}

	[TestMethod]
	public void SeriesAlreadyOverCanStillBeSaved()
	{
		var viewModel = Create();
		var countdown = NewEvent(P(2026, 11, 1, 9, 0));
		viewModel.Load(countdown, hasProLicense: true);
		Select(viewModel, RepeatOption.Custom);
		viewModel.ApplyCustomRule(Rule("FREQ=DAILY;COUNT=3"));

		viewModel.ApplyTo(countdown);

		Assert.AreEqual(P(2026, 11, 3, 9, 0), countdown.TargetDateTime);
		Assert.AreEqual(0, viewModel.UpcomingOccurrences.Count);
	}

	[TestMethod]
	public void ANullSelectionFromTheViewIsIgnored()
	{
		var viewModel = CreateLoaded();
		Select(viewModel, RepeatOption.Yearly);

		viewModel.SelectedRepeatChoice = null!;
		viewModel.SelectedCelebration = null!;

		Assert.AreEqual(RepeatOption.Yearly, viewModel.SelectedRepeatChoice.Option);
		Assert.IsNotNull(viewModel.SelectedCelebration);
	}

	[TestMethod]
	public void ChangingTheDateRestartsTheSeries()
	{
		var viewModel = Create();
		var countdown = Recurring("FREQ=DAILY;COUNT=5", P(2026, 12, 13, 9, 0), P(2026, 12, 16, 9, 0), celebration: 60);
		viewModel.Load(countdown, hasProLicense: true);

		viewModel.SetStart(P(2026, 12, 20, 0, 0), TimeSpan.FromHours(9));
		viewModel.ApplyTo(countdown);

		Assert.AreEqual(new DateTime(2026, 12, 20, 9, 0, 0), countdown.SeriesStart!.Value.DateTime);
		Assert.AreEqual(P(2026, 12, 20, 9, 0), countdown.TargetDateTime);
	}

	[TestMethod]
	public void Day31SurvivesATimeChangeInAShortMonth()
	{
		// Monthly on day 31, currently showing 30 April. Moving it to 10:00 must not turn it into "day 30".
		var viewModel = Create(P(2027, 4, 10, 10, 0));
		var countdown = Recurring("FREQ=MONTHLY", P(2027, 1, 31, 9, 0), P(2027, 4, 30, 9, 0));
		viewModel.Load(countdown, hasProLicense: true);

		Assert.AreEqual("Every month on day 31", viewModel.SelectedRepeatChoice.Label);
		Assert.AreEqual("Every month on day 31", viewModel.Summary);

		viewModel.SetStart(P(2027, 4, 30, 0, 0), TimeSpan.FromHours(10));
		viewModel.ApplyTo(countdown);

		Assert.AreEqual("Every month on day 31", viewModel.Summary);
		Assert.AreEqual(P(2027, 4, 30, 10, 0), countdown.TargetDateTime);
		Assert.AreEqual(31, countdown.SeriesStart!.Value.Day);
		Assert.AreEqual("Mon, May 31, 2027", viewModel.UpcomingOccurrences[1]);
	}

	[TestMethod]
	[DataRow("FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR", 1440, 2026, 12, 15)]
	[DataRow("FREQ=WEEKLY;BYDAY=WE,FR", 4320, 2026, 12, 14)]
	[DataRow("FREQ=DAILY", -1, 2027, 3, 27)]
	[DataRow("FREQ=DAILY", 10080, 2026, 12, 15)]
	public void OpeningAnEventNeverChangesItsCelebration(string rule, int celebration, int year, int month, int day)
	{
		var now = P(year, month, day, 12, 0);
		var viewModel = Create(now);
		var countdown = Recurring(rule, P(2026, 1, 5, 8, 0), now.AddHours(20), celebration);

		viewModel.Load(countdown, hasProLicense: false);
		viewModel.ApplyTo(countdown);

		Assert.AreEqual(celebration, countdown.CelebrationMinutes);
		Assert.IsTrue(viewModel.CelebrationChoices.Contains(viewModel.SelectedCelebration));
	}

	[TestMethod]
	public void UnevenGapsUseTheShortestOne()
	{
		// Wednesday and Friday: two days apart, then five. "3 days" would swallow the Friday countdown.
		var viewModel = Create(P(2026, 12, 14, 12, 0));
		viewModel.Load(NewEvent(P(2026, 12, 16, 18, 0)), hasProLicense: true);
		Select(viewModel, RepeatOption.Custom);

		viewModel.ApplyCustomRule(Rule("FREQ=WEEKLY;BYDAY=WE,FR"));

		CollectionAssert.AreEqual(
			new int?[] { 60, RecurrenceCalculator.RestOfDay, 1440 },
			viewModel.CelebrationChoices.Where(c => !c.IsCustom).Select(c => c.Minutes).ToArray());
	}

	[TestMethod]
	public void DailyKeepsRestOfDayAcrossAClockChange()
	{
		var viewModel = Create(P(2027, 3, 27, 12, 0));
		viewModel.Load(NewEvent(P(2027, 3, 28, 9, 0)), hasProLicense: true);

		Select(viewModel, RepeatOption.Daily);

		Assert.IsTrue(viewModel.CelebrationChoices.Any(c => c.Minutes == RecurrenceCalculator.RestOfDay));
	}

	[TestMethod]
	public void WithoutProACustomRuleCannotBeEdited()
	{
		var viewModel = Create();
		var asked = 0;
		var dialogs = 0;
		viewModel.ProRequired += (_, _) => asked++;
		viewModel.CustomRequested += (_, _) => dialogs++;
		viewModel.Load(Recurring("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH", P(2026, 12, 1, 8, 0), P(2026, 12, 15, 8, 0)), hasProLicense: false);

		viewModel.EditCustomCommand.Execute(null);

		Assert.AreEqual(1, asked);
		Assert.AreEqual(0, dialogs);
	}

	[TestMethod]
	public void WithoutProAMovingDateCannotBeSwapped()
	{
		var viewModel = Create();
		var asked = 0;
		viewModel.ProRequired += (_, _) => asked++;
		viewModel.Load(Recurring("FREQ=YEARLY;X-AWAITICK-DATE=PENTECOST", P(2026, 1, 1, 8, 0), P(2027, 5, 16, 8, 0)), hasProLicense: false);

		viewModel.SelectedCalculatedDate = viewModel.CalculatedDateChoices.Single(c => c.Date == CalculatedDate.EasterSunday);

		Assert.AreEqual(1, asked);
		Assert.AreEqual(CalculatedDate.Pentecost, viewModel.SelectedCalculatedDate!.Date);
	}

	[TestMethod]
	[DataRow(1, "hour", "day")]
	[DataRow(2, "hours", "days")]
	public void CelebrationUnitAgreesWithTheNumber(int value, string hours, string days)
	{
		var viewModel = CreateLoaded();

		viewModel.CustomCelebrationValue = value;

		Assert.AreEqual(hours, viewModel.CelebrationUnits[0].Label);
		Assert.AreEqual(days, viewModel.CelebrationUnits[1].Label);
	}
}
