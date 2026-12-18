using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class CelebrationCueTests
{
	[TestMethod]
	public void ShowingACelebratingEventPlays()
	{
		CelebrationCue cue = new();

		Assert.IsTrue(cue.Show("party", isCelebrating: true));
	}

	[TestMethod]
	public void ShowingAnEventThatDoesNotCelebratePlaysNothing()
	{
		CelebrationCue cue = new();

		Assert.IsFalse(cue.Show("coming", isCelebrating: false));
		Assert.IsFalse(cue.Show("three days ago", isCelebrating: false));
		Assert.IsFalse(cue.Show(null, isCelebrating: false));
	}

	[TestMethod]
	public void ItPlaysOncePerShowing()
	{
		CelebrationCue cue = new();
		cue.Show("party", isCelebrating: true);

		Assert.IsFalse(cue.Show("party", isCelebrating: true));
		Assert.IsFalse(cue.Update(isCelebrating: true));
		Assert.IsFalse(cue.Update(isCelebrating: true));
	}

	[TestMethod]
	public void ReachingZeroWhileShownPlays()
	{
		CelebrationCue cue = new();
		cue.Show("soon", isCelebrating: false);

		Assert.IsFalse(cue.Update(isCelebrating: false));
		Assert.IsTrue(cue.Update(isCelebrating: true));
		Assert.IsFalse(cue.Update(isCelebrating: true));
	}

	[TestMethod]
	public void ARepeatingEventThatCelebratesAgainPlaysAgain()
	{
		CelebrationCue cue = new();
		cue.Show("weekly", isCelebrating: true);
		cue.Update(isCelebrating: false);

		Assert.IsTrue(cue.Update(isCelebrating: true));
	}

	[TestMethod]
	public void AnotherEventAndBackPlaysAgain()
	{
		CelebrationCue cue = new();
		cue.Show("party", isCelebrating: true);
		cue.Show("coming", isCelebrating: false);

		Assert.IsTrue(cue.Show("party", isCelebrating: true));
	}

	[TestMethod]
	public void ComingBackToThePagePlaysAgain()
	{
		CelebrationCue cue = new();
		cue.Show("party", isCelebrating: true);
		cue.Forget();

		Assert.IsFalse(cue.Update(isCelebrating: true));
		Assert.IsTrue(cue.Show("party", isCelebrating: true));
	}
}
