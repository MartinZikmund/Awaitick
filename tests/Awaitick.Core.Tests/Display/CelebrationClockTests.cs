using Awaitick.Core.Models;
using Awaitick.Core.Services.Display;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class CelebrationClockTests
{
	private static readonly DateTimeOffset _target = P(2026, 12, 25, 8, 0);

	private static EventCountdown OneOff() => new() { Id = "a", Name = "Christmas", TargetDateTime = _target };

	private static EventCountdown Repeating(string rule, int? celebrationMinutes, DateTimeOffset target) => new()
	{
		Id = "b",
		Name = "Daily",
		TargetDateTime = target,
		Recurrence = Rule(rule),
		SeriesStart = P(2026, 12, 25, 8, 0),
		CelebrationMinutes = celebrationMinutes,
	};

	[TestMethod]
	public void NotArrivedBeforeTheTarget()
	{
		var info = CelebrationClock.Get(OneOff(), _target.AddMinutes(-1), Prague);

		Assert.IsFalse(info.HasArrived);
		Assert.IsFalse(info.IsCelebrating);
		Assert.AreEqual(TimeSpan.Zero, info.Since);
	}

	[TestMethod]
	public void OneOffCelebratesForADay()
	{
		var info = CelebrationClock.Get(OneOff(), _target.AddHours(23), Prague);

		Assert.IsTrue(info.HasArrived);
		Assert.IsTrue(info.IsCelebrating);
		Assert.AreEqual(_target.AddHours(24), info.Until);
		Assert.AreEqual(TimeSpan.FromHours(23), info.Since);
	}

	[TestMethod]
	public void OneOffStaysArrivedAfterwards()
	{
		var info = CelebrationClock.Get(OneOff(), _target.AddHours(25), Prague);

		Assert.IsTrue(info.HasArrived);
		Assert.IsFalse(info.IsCelebrating);
	}

	[TestMethod]
	public void RepeatingUsesItsCelebrationMinutes()
	{
		var countdown = Repeating("FREQ=DAILY", 120, _target);

		var during = CelebrationClock.Get(countdown, _target.AddMinutes(90), Prague);
		var after = CelebrationClock.Get(countdown, _target.AddMinutes(130), Prague);

		Assert.IsTrue(during.IsCelebrating);
		Assert.AreEqual(_target.AddMinutes(120), during.Until);
		Assert.IsFalse(after.IsCelebrating);
	}

	[TestMethod]
	public void RepeatingEndsAtTheNextOccurrenceAtTheLatest()
	{
		var countdown = Repeating("FREQ=DAILY", null, _target);

		Assert.AreEqual(_target.AddDays(1), CelebrationClock.Get(countdown, _target.AddHours(1), Prague).Until);
	}

	[TestMethod]
	public void TheLastDateOfASeriesActsAsAOneOff()
	{
		var last = P(2026, 12, 26, 8, 0);
		var countdown = Repeating("FREQ=DAILY;COUNT=2", 60, last);

		var during = CelebrationClock.Get(countdown, last.AddHours(23), Prague);
		var after = CelebrationClock.Get(countdown, last.AddHours(25), Prague);

		Assert.IsTrue(during.IsCelebrating);
		Assert.AreEqual(last.AddHours(24), during.Until);
		Assert.IsFalse(after.IsCelebrating);
	}
}
