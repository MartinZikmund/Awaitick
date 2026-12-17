using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class PhotoFrameTests
{
	[TestMethod]
	public void AWidePhotoOnATallWindowFillsTheHeight()
	{
		var placement = PhotoFrame.Place(1.5, 390, 844, 0.5);

		Assert.AreEqual(1266, placement.Width, 0.01);
		Assert.AreEqual(844, placement.Height, 0.01);
		Assert.AreEqual(-438, placement.Left, 0.01);
		Assert.AreEqual(0, placement.Top, 0.01);
	}

	[TestMethod]
	[DataRow(0, 0)]
	[DataRow(0.25, -60)]
	[DataRow(0.5, -120)]
	[DataRow(1, -240)]
	public void PositionMovesATallerPhotoSmoothlyFromTopToBottom(double position, double expectedTop)
	{
		var placement = PhotoFrame.Place(1.5, 1920, 1040, position);

		Assert.AreEqual(1920, placement.Width, 0.01);
		Assert.AreEqual(1280, placement.Height, 0.01);
		Assert.AreEqual(0, placement.Left, 0.01);
		Assert.AreEqual(expectedTop, placement.Top, 0.01);
	}

	[TestMethod]
	[DataRow(-1, 0)]
	[DataRow(2, -240)]
	public void PositionOutsideTheRangeStopsAtTheEdge(double position, double expectedTop) =>
		Assert.AreEqual(expectedTop, PhotoFrame.Place(1.5, 1920, 1040, position).Top, 0.01);

	[TestMethod]
	public void DecodesAtTheSizeOnScreenTimesScaleAndZoom()
	{
		// 1280 high on screen, 150 % display, 22 % zoom.
		Assert.AreEqual(2343, PhotoFrame.DecodeHeight(1.5, 1920, 1040, 1.5, 1.22));
	}

	[TestMethod]
	public void SmallTilesDecodeSmall() =>
		Assert.AreEqual(104, PhotoFrame.DecodeHeight(1.5, 100, 104, 1, 1));

	[TestMethod]
	[DataRow(1000, 1050, false)]
	[DataRow(1000, 1200, true)]
	[DataRow(1000, 600, false)]
	[DataRow(0, 600, true)]
	public void OnlyDecodesAgainWhenTheOldOneWouldLookSoft(int decoded, int needed, bool expected) =>
		Assert.AreEqual(expected, PhotoFrame.NeedsSharper(decoded, needed));

	[TestMethod]
	public void DriftIsEightPercentLargerAndMovesOnePercentLeft()
	{
		var plan = PhotoFrame.GetMotion(PhotoMovement.Drift);

		Assert.AreEqual(1.08, plan.Scale, 1e-9);
		Assert.AreEqual(TimeSpan.FromSeconds(30), plan.Duration);

		// The middle of the photo ends up 1 % of the width (of the scaled photo) to the left.
		var middle = plan.CenterX + plan.Scale * (0.5 - plan.CenterX);
		Assert.AreEqual(0.5 - 0.01 * plan.Scale, middle, 1e-9);
	}

	[TestMethod]
	public void DriftStillCoversTheWholeWindow()
	{
		var plan = PhotoFrame.GetMotion(PhotoMovement.Drift);

		Assert.IsTrue(plan.CenterX + plan.Scale * (0 - plan.CenterX) <= 0);
		Assert.IsTrue(plan.CenterX + plan.Scale * (1 - plan.CenterX) >= 1);
	}

	[TestMethod]
	public void SlowZoomGrowsByAFifthFromTheMiddle()
	{
		var plan = PhotoFrame.GetMotion(PhotoMovement.SlowZoom);

		Assert.AreEqual(1.22, plan.Scale, 1e-9);
		Assert.AreEqual(0.5, plan.CenterX, 1e-9);
		Assert.AreEqual(TimeSpan.FromSeconds(24), plan.Duration);
	}

	[TestMethod]
	public void StillDoesNotMove() =>
		Assert.AreEqual(1, PhotoFrame.GetMotion(PhotoMovement.Still).Scale);
}
