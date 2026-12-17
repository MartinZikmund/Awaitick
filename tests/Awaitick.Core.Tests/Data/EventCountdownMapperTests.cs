using Awaitick.Core.Models;
using Awaitick.Core.Models.Database;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.Recurrence;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Data;

[TestClass]
public class EventCountdownMapperTests
{
	[TestMethod]
	public void RoundTripsRecurrence()
	{
		EventCountdown model = new()
		{
			Id = "a",
			Name = "Friday",
			CelebrationMessage = "Weekend!",
			TargetDateTime = P(2027, 1, 8, 17, 0),
			Recurrence = Rule("FREQ=WEEKLY;BYDAY=FR"),
			SeriesStart = P(2027, 1, 1, 17, 0),
			CelebrationMinutes = 60,
		};

		var entity = EventCountdownMapper.ToEntity(model);
		var back = EventCountdownMapper.ToModel(entity);

		Assert.AreEqual("FREQ=WEEKLY;BYDAY=FR", entity.RecurrenceRule);
		Assert.AreEqual("FREQ=WEEKLY;BYDAY=FR", RecurrenceRuleSerializer.Serialize(back.Recurrence!));
		Assert.AreEqual(new DateTime(2027, 1, 1, 17, 0, 0), back.SeriesStart!.Value.DateTime);
		Assert.AreEqual(new DateTime(2027, 1, 1, 17, 0, 0), entity.SeriesStart);
		Assert.AreEqual(60, back.CelebrationMinutes);
		Assert.IsTrue(back.IsRecurring);
	}

	[TestMethod]
	public void SeriesStartKeepsItsWallClockWhateverOffsetItHad()
	{
		EventCountdown model = new()
		{
			Id = "a",
			Recurrence = Rule("FREQ=DAILY"),
			SeriesStart = new DateTimeOffset(2027, 1, 1, 17, 0, 0, TimeSpan.FromHours(-8)),
		};

		var back = EventCountdownMapper.ToModel(EventCountdownMapper.ToEntity(model));

		Assert.AreEqual(new DateTime(2027, 1, 1, 17, 0, 0), back.SeriesStart!.Value.DateTime);
	}

	[TestMethod]
	public void OneOffHasNoRecurrenceColumns()
	{
		var entity = EventCountdownMapper.ToEntity(new EventCountdown { Id = "a", Name = "Once", CelebrationMessage = "" });

		Assert.IsNull(entity.RecurrenceRule);
		Assert.IsNull(entity.SeriesStart);
		Assert.IsNull(entity.CelebrationMinutes);
	}

	[TestMethod]
	public void BrokenRuleReadsAsOneOff()
	{
		EventCountdownEntity entity = new()
		{
			Id = "a",
			Name = "Broken",
			TargetDateTime = P(2027, 1, 8, 17, 0),
			RecurrenceRule = "garbage",
			SeriesStart = new DateTime(2027, 1, 1, 17, 0, 0),
			CelebrationMinutes = 60,
		};

		var model = EventCountdownMapper.ToModel(entity);

		Assert.IsNull(model.Recurrence);
		Assert.IsFalse(model.IsRecurring);
		Assert.AreEqual("Broken", model.Name);
		Assert.AreEqual(P(2027, 1, 8, 17, 0), model.TargetDateTime);
	}

	[TestMethod]
	public void RuleWithoutSeriesStartIsNotRecurring()
	{
		EventCountdownEntity entity = new() { Id = "a", RecurrenceRule = "FREQ=DAILY" };

		Assert.IsFalse(EventCountdownMapper.ToModel(entity).IsRecurring);
	}
}
