using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class PhotoLoadsTests
{
	private static readonly Uri Beach = new("ms-appx:///Assets/EventBackgrounds/Beach.jpg");
	private static readonly Uri Concert = new("ms-appx:///Assets/EventBackgrounds/Concert.jpg");

	private static PhotoLoad Decide(
		Uri? wanted = null,
		Uri? shown = null,
		Uri? failed = null,
		bool isLoading = false,
		bool isFading = false,
		int decoded = 1000,
		int needed = 1000) =>
		PhotoLoads.Decide(new PhotoLoadState(wanted, shown, failed, isLoading, isFading, decoded, needed));

	[TestMethod]
	public void NothingToShowLoadsNothing() => Assert.AreEqual(PhotoLoad.None, Decide());

	[TestMethod]
	public void AnotherPhotoLoads() => Assert.AreEqual(PhotoLoad.New, Decide(wanted: Concert, shown: Beach));

	[TestMethod]
	public void AnotherPhotoLoadsEvenDuringAFade() =>
		Assert.AreEqual(PhotoLoad.New, Decide(wanted: Concert, shown: Beach, isFading: true));

	[TestMethod]
	public void APhotoThatFailedIsNotRetriedOnEveryResize() =>
		Assert.AreEqual(PhotoLoad.None, Decide(wanted: Concert, shown: Beach, failed: Concert, needed: 3000));

	[TestMethod]
	public void APhotoAlreadyOnItsWayIsNotLoadedTwice() =>
		Assert.AreEqual(PhotoLoad.None, Decide(wanted: Concert, shown: Beach, isLoading: true));

	[TestMethod]
	public void ASharperCopyWaitsUntilTheFadeHasFinished() =>
		Assert.AreEqual(PhotoLoad.None, Decide(wanted: Beach, shown: Beach, isFading: true, needed: 3000));

	[TestMethod]
	public void ASharperCopyLoadsOnceTheFadeIsOver() =>
		Assert.AreEqual(PhotoLoad.Sharper, Decide(wanted: Beach, shown: Beach, needed: 3000));

	[TestMethod]
	public void ASharpEnoughPhotoStays() =>
		Assert.AreEqual(PhotoLoad.None, Decide(wanted: Beach, shown: Beach, decoded: 1000, needed: 1050));
}
