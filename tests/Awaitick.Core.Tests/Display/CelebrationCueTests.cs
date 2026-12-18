using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class CelebrationCueTests
{
	private static readonly DateTimeOffset Today = new(2026, 12, 18, 12, 0, 0, TimeSpan.FromHours(1));

	[TestMethod]
	public void ACelebratingEventIsDue()
	{
		CelebrationCue cue = new();

		Assert.IsTrue(cue.IsDue("party", Today, isCelebrating: true));
	}

	[TestMethod]
	public void AnEventThatDoesNotCelebrateIsNeverDue()
	{
		CelebrationCue cue = new();

		Assert.IsFalse(cue.IsDue("coming", Today.AddDays(3), isCelebrating: false));
		Assert.IsFalse(cue.IsDue("three days ago", Today.AddDays(-3), isCelebrating: false));
		Assert.IsFalse(cue.IsDue(null, Today, isCelebrating: true));
	}

	[TestMethod]
	public void ItPlaysByItselfOncePerCelebration()
	{
		CelebrationCue cue = new();
		cue.Played("party", Today);

		// Swiping away and back, another page, a refreshed view model: all ask again.
		Assert.IsFalse(cue.IsDue("party", Today, isCelebrating: true));
		Assert.IsFalse(cue.IsDue("party", Today, isCelebrating: true));
	}

	[TestMethod]
	public void ReachingZeroWhileShownIsDue()
	{
		CelebrationCue cue = new();

		Assert.IsFalse(cue.IsDue("soon", Today, isCelebrating: false));
		Assert.IsTrue(cue.IsDue("soon", Today, isCelebrating: true));
	}

	[TestMethod]
	public void TheNextCelebrationOfARepeatingEventIsDueAgain()
	{
		CelebrationCue cue = new();
		cue.Played("weekly", Today);

		Assert.IsTrue(cue.IsDue("weekly", Today.AddDays(7), isCelebrating: true));
	}

	[TestMethod]
	public void UntilItHasPlayedItStaysDue()
	{
		CelebrationCue cue = new();

		Assert.IsTrue(cue.IsDue("party", Today, isCelebrating: true));
		Assert.IsTrue(cue.IsDue("party", Today, isCelebrating: true));
	}

	[TestMethod]
	public void OtherEventsAreNotAffected()
	{
		CelebrationCue cue = new();
		cue.Played("party", Today);

		Assert.IsTrue(cue.IsDue("other", Today, isCelebrating: true));
	}
}
