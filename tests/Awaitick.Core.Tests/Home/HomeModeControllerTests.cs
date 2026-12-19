using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class HomeModeControllerTests
{
	private static HomeModeController Controller(int events = 3) => new() { EventCount = events };

	private static HomeModeController InDots()
	{
		var controller = Controller();
		controller.TapStage();
		return controller;
	}

	private static HomeModeController Faded()
	{
		var controller = InDots();
		controller.IdleElapsed();
		return controller;
	}

	[TestMethod]
	public void OpensInPreviewsWithEverythingVisible()
	{
		var controller = Controller();

		Assert.AreEqual(HomeMode.Previews, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void TappingTheCountdownInPreviewsGoesToDots()
	{
		var controller = Controller();

		controller.TapStage();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void TappingTheDotsGoesToPreviews()
	{
		var controller = InDots();

		controller.TapDots();

		Assert.AreEqual(HomeMode.Previews, controller.Mode);
	}

	[TestMethod]
	public void TappingTheDotsWhileFadedBringsBackThePreviews()
	{
		var controller = Faded();

		controller.TapDots();

		Assert.AreEqual(HomeMode.Previews, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void FiveIdleSecondsInPreviewsGoToDotsWithButtons()
	{
		var controller = Controller();

		Assert.AreEqual(TimeSpan.FromSeconds(5), controller.IdleDelay);
		controller.IdleElapsed();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void DotsReachedByIdlingFadeThreeSecondsLater()
	{
		var controller = Controller();
		controller.IdleElapsed();

		Assert.AreEqual(TimeSpan.FromSeconds(3), controller.IdleDelay);
		controller.IdleElapsed();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.IsFalse(controller.IsChromeVisible);
	}

	[TestMethod]
	public void ThreeSecondsInDotsFades()
	{
		var controller = InDots();

		Assert.AreEqual(TimeSpan.FromSeconds(3), controller.IdleDelay);
		controller.IdleElapsed();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.IsFalse(controller.IsChromeVisible);
	}

	[TestMethod]
	public void TappingTheCountdownInDotsFades()
	{
		var controller = InDots();

		controller.TapStage();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.IsFalse(controller.IsChromeVisible);
	}

	[TestMethod]
	public void WakingUpBringsBackTheButtons()
	{
		var controller = Faded();

		Assert.IsTrue(controller.WakeUp());

		Assert.IsTrue(controller.IsChromeVisible);
		Assert.AreEqual(HomeMode.Dots, controller.Mode);
	}

	[TestMethod]
	public void TheTapThatWakesDoesNothingElse()
	{
		var controller = Faded();

		Assert.IsTrue(controller.WakeUp());
		Assert.IsFalse(controller.WakeUp());
	}

	[TestMethod]
	public void NothingFadesOnceFaded()
	{
		Assert.IsNull(Faded().IdleDelay);
	}

	[TestMethod]
	public void GoBackFromDotsShowsPreviews()
	{
		var controller = InDots();

		Assert.IsTrue(controller.GoBack());

		Assert.AreEqual(HomeMode.Previews, controller.Mode);
	}

	[TestMethod]
	public void GoBackFromPreviewsIsNotHandled()
	{
		var controller = Controller();

		Assert.IsFalse(controller.GoBack());
		Assert.AreEqual(HomeMode.Previews, controller.Mode);
	}

	[TestMethod]
	public void ShowEventOnlyIsDotsWithButtons()
	{
		var controller = Controller();

		controller.ShowEventOnly();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void OneEventIsAlwaysDotsMode()
	{
		var controller = Controller(1);

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
		Assert.AreEqual(TimeSpan.FromSeconds(3), controller.IdleDelay);
	}

	[TestMethod]
	public void OneEventTapFadesAndWakesUp()
	{
		var controller = Controller(1);

		controller.TapStage();
		Assert.IsFalse(controller.IsChromeVisible);
		Assert.IsTrue(controller.WakeUp());
	}

	[TestMethod]
	public void OneEventHasNothingToGoBackTo()
	{
		var controller = Controller(1);

		Assert.IsFalse(controller.GoBack());
		controller.TapDots();
		Assert.AreEqual(HomeMode.Dots, controller.Mode);
	}

	[TestMethod]
	public void ASecondEventBringsThePreviewsBack()
	{
		var controller = Controller(1);
		controller.IdleElapsed();

		controller.EventCount = 2;

		Assert.AreEqual(HomeMode.Previews, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void NoEventsNeverFade()
	{
		var controller = Controller(0);

		Assert.IsNull(controller.IdleDelay);
		controller.TapStage();
		controller.IdleElapsed();

		Assert.IsTrue(controller.IsChromeVisible);
		Assert.AreEqual(HomeMode.Previews, controller.Mode);
	}

	[TestMethod]
	public void HeldNeverFades()
	{
		var controller = Controller();
		controller.IsHeld = true;

		Assert.IsNull(controller.IdleDelay);
		controller.IdleElapsed();

		Assert.IsTrue(controller.IsChromeVisible);
		Assert.AreEqual(HomeMode.Previews, controller.Mode);
	}

	[TestMethod]
	public void ReleasingTheHoldStartsTheClockAgain()
	{
		var controller = Controller();
		controller.IsHeld = true;

		controller.IsHeld = false;

		Assert.AreEqual(TimeSpan.FromSeconds(5), controller.IdleDelay);
	}

	[TestMethod]
	public void TappingTheCountdownWhileHeldDoesNotFade()
	{
		var controller = InDots();
		controller.IsHeld = true;

		controller.TapStage();

		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void TappingTheCountdownWhileHeldStillShowsTheDots()
	{
		var controller = Controller();
		controller.IsHeld = true;

		controller.TapStage();

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
	}

	[TestMethod]
	public void GoingDownToOneEventRemovesThePreviews()
	{
		var controller = Controller(2);

		controller.EventCount = 1;

		Assert.AreEqual(HomeMode.Dots, controller.Mode);
	}

	[TestMethod]
	public void GoingDownToOneEventBringsBackTheButtons()
	{
		var controller = Faded();

		controller.EventCount = 1;

		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void ANewFirstEventAppearsWithItsButtons()
	{
		var controller = Controller(1);
		controller.TapStage();
		controller.EventCount = 0;

		controller.EventCount = 1;

		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void GoBackFromFadedDotsShowsPreviewsWithButtons()
	{
		var controller = Faded();

		Assert.IsTrue(controller.GoBack());

		Assert.AreEqual(HomeMode.Previews, controller.Mode);
		Assert.IsTrue(controller.IsChromeVisible);
	}

	[TestMethod]
	public void ChangesAreAnnounced()
	{
		var controller = Controller();
		var changes = 0;
		controller.Changed += (_, _) => changes++;

		controller.TapStage();
		controller.WakeUp();

		Assert.AreEqual(1, changes);
	}
}
