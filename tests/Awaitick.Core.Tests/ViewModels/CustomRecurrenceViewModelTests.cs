using System.Globalization;
using Awaitick.Core.Models.Recurrence;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Tests.Helpers;
using Awaitick.Core.ViewModels;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.ViewModels;

[TestClass]
public class CustomRecurrenceViewModelTests
{
	private static CustomRecurrenceViewModel Create()
	{
		ReswStringLocalizer localizer = new("en-US");
		return new CustomRecurrenceViewModel(new RecurrenceSummaryFormatter(localizer, CultureInfo.GetCultureInfo("en-US")), localizer);
	}

	private static string Text(CustomRecurrenceViewModel viewModel) => RecurrenceRuleSerializer.Serialize(viewModel.ToRule());

	private static void SelectFrequency(CustomRecurrenceViewModel viewModel, RecurrenceFrequency frequency) =>
		viewModel.SelectedFrequency = viewModel.Frequencies.Single(f => f.Frequency == frequency);

	[TestMethod]
	public void StartsAsWeeklyOnTheStartDay()
	{
		var viewModel = Create();

		viewModel.Load(null, P(2027, 1, 15, 12, 0));

		Assert.AreEqual("FREQ=WEEKLY;BYDAY=FR", Text(viewModel));
		Assert.IsTrue(viewModel.IsWeekly);
		Assert.IsTrue(viewModel.Friday);
		Assert.IsTrue(viewModel.IsValid);
		Assert.AreEqual("Every week on Friday", viewModel.Summary);
	}

	[TestMethod]
	public void MonthlyLabelsComeFromTheStartDate()
	{
		var viewModel = Create();

		viewModel.Load(null, P(2027, 1, 15, 12, 0));

		Assert.AreEqual("On day 15", viewModel.DayOfMonthLabel);
		Assert.AreEqual("On the third Friday", viewModel.NthWeekdayLabel);
	}

	[TestMethod]
	public void FifthWeekdayMeansLast()
	{
		var viewModel = Create();
		viewModel.Load(null, P(2027, 1, 29, 12, 0));
		SelectFrequency(viewModel, RecurrenceFrequency.Monthly);

		viewModel.MonthlyModeIndex = 1;

		Assert.AreEqual("On the last Friday", viewModel.NthWeekdayLabel);
		Assert.AreEqual("FREQ=MONTHLY;BYDAY=-1FR", Text(viewModel));
	}

	[TestMethod]
	public void MonthlyOnTheDay()
	{
		var viewModel = Create();
		viewModel.Load(null, P(2027, 1, 15, 12, 0));

		SelectFrequency(viewModel, RecurrenceFrequency.Monthly);
		viewModel.Interval = 3;

		Assert.IsTrue(viewModel.IsMonthly);
		Assert.AreEqual("FREQ=MONTHLY;INTERVAL=3", Text(viewModel));
	}

	[TestMethod]
	public void WeeklyNeedsADay()
	{
		var viewModel = Create();
		viewModel.Load(null, P(2027, 1, 15, 12, 0));

		viewModel.Friday = false;

		Assert.IsFalse(viewModel.IsValid);

		viewModel.Monday = true;
		viewModel.Sunday = true;

		Assert.IsTrue(viewModel.IsValid);
		Assert.AreEqual("FREQ=WEEKLY;BYDAY=MO,SU", Text(viewModel));
	}

	[TestMethod]
	public void Ends()
	{
		var viewModel = Create();
		viewModel.Load(null, P(2027, 1, 15, 12, 0));
		SelectFrequency(viewModel, RecurrenceFrequency.Daily);

		viewModel.EndKindIndex = 2;
		viewModel.Count = 7;
		Assert.AreEqual("FREQ=DAILY;COUNT=7", Text(viewModel));

		viewModel.EndKindIndex = 1;
		viewModel.UntilDate = P(2027, 6, 30, 0, 0);
		Assert.AreEqual("FREQ=DAILY;UNTIL=20270630", Text(viewModel));
		Assert.AreEqual("Every day, until June 30, 2027", viewModel.Summary);
		Assert.IsTrue(viewModel.IsUntil);
	}

	[TestMethod]
	[DataRow("FREQ=DAILY;INTERVAL=3")]
	[DataRow("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10")]
	[DataRow("FREQ=MONTHLY;BYDAY=3FR")]
	[DataRow("FREQ=MONTHLY;INTERVAL=2;UNTIL=20281231")]
	[DataRow("FREQ=YEARLY;INTERVAL=4")]
	public void LoadedRuleComesBackTheSame(string rule)
	{
		var viewModel = Create();

		viewModel.Load(Rule(rule), P(2027, 1, 15, 12, 0));

		Assert.AreEqual(rule, Text(viewModel));
	}

	[TestMethod]
	public void NanFromAnEmptyNumberBoxFallsBackToOne()
	{
		var viewModel = Create();
		viewModel.Load(null, P(2027, 1, 15, 12, 0));

		viewModel.Interval = double.NaN;
		viewModel.EndKindIndex = 2;
		viewModel.Count = double.NaN;

		Assert.AreEqual("FREQ=WEEKLY;BYDAY=FR;COUNT=1", Text(viewModel));
	}

	[TestMethod]
	[DataRow("en-US", 1, "week")]
	[DataRow("en-US", 2, "weeks")]
	[DataRow("cs-CZ", 1, "týdnu")]
	[DataRow("cs-CZ", 2, "týdnech")]
	[DataRow("cs-CZ", 5, "týdnech")]
	public void UnitAgreesWithTheNumber(string culture, int interval, string expected)
	{
		ReswStringLocalizer localizer = new(culture);
		CustomRecurrenceViewModel viewModel = new(new RecurrenceSummaryFormatter(localizer, CultureInfo.GetCultureInfo(culture)), localizer);
		viewModel.Load(null, P(2027, 1, 15, 12, 0));

		viewModel.Interval = interval;

		Assert.AreEqual(expected, viewModel.SelectedFrequency.Label);
	}
}
