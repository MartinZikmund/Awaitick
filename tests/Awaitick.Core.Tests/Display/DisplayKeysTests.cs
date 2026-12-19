using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class DisplayKeysTests
{
	[TestMethod]
	[DataRow(null, CountdownLayout.Classic)]
	[DataRow("", CountdownLayout.Classic)]
	[DataRow("Rings", CountdownLayout.Rings)]
	[DataRow("Hologram", CountdownLayout.Classic)]
	[DataRow("3", CountdownLayout.Classic)]
	public void ParsesOrFallsBack(string? key, CountdownLayout expected) =>
		Assert.AreEqual(expected, DisplayKeys.Parse<CountdownLayout>(key));

	[TestMethod]
	public void EmptyKeysMeanTheFirstMember()
	{
		EventCountdown countdown = new();

		Assert.AreEqual(CountdownLayout.Classic, countdown.Layout);
		Assert.AreEqual(CountdownFont.Thin, countdown.Font);
		Assert.AreEqual(PhotoMovement.Drift, countdown.Movement);
		Assert.AreEqual(CelebrationEffect.Confetti, countdown.Effect);
	}

	[TestMethod]
	public void SettersWriteTheName()
	{
		EventCountdown countdown = new()
		{
			Layout = CountdownLayout.PhotoFirst,
			Font = CountdownFont.Handwritten,
			Movement = PhotoMovement.SlowZoom,
			Effect = CelebrationEffect.None,
		};

		Assert.AreEqual("PhotoFirst", countdown.LayoutKey);
		Assert.AreEqual("Handwritten", countdown.FontKey);
		Assert.AreEqual("SlowZoom", countdown.MovementKey);
		Assert.AreEqual("None", countdown.EffectKey);
	}

	[TestMethod]
	public void NewEventLookIsBigNumberAndModern()
	{
		EventCountdown countdown = new();

		EventCountdown.ApplyNewEventLook(countdown);

		Assert.AreEqual(CountdownLayout.BigNumber, countdown.Layout);
		Assert.AreEqual(CountdownFont.Modern, countdown.Font);
	}

	[TestMethod]
	public void NewEventsShowTheirPhotoAtFullStrength()
	{
		EventCountdown countdown = new() { BackgroundImageOpacity = 0.8 };

		EventCountdown.ApplyNewEventLook(countdown);

		Assert.AreEqual(1, countdown.BackgroundImageOpacity);
	}
}
