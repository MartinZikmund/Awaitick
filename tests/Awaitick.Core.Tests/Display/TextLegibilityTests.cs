using Awaitick.Core.Models;
using Awaitick.Core.Services.Display;
using Windows.UI;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class TextLegibilityTests
{
	private static readonly Color White = Color.FromArgb(255, 255, 255, 255);
	private static readonly Color Dark = Color.FromArgb(255, 0x20, 0x20, 0x20);

	[TestMethod]
	public void WhitePhotoWithForcedLightTextIsReadable()
	{
		PhotoTone tone = new(0.9, 0.97, 1);

		var look = TextLegibility.Choose(tone, 1, Dark, TextTheme.Light);

		Assert.IsTrue(look.IsLight);
		Assert.IsGreaterThanOrEqualTo(4.5, TextLegibility.WorstContrast(tone, 1, Dark, look));
	}

	[TestMethod]
	public void ShadeIsMixedOnTheScreenValueNotInLinearLight()
	{
		var look = TextLegibility.Choose(new PhotoTone(1, 1, 1), 1, Dark, TextTheme.Light);

		Assert.IsGreaterThanOrEqualTo(0.54, look.Shade);
		Assert.IsLessThan(0.7, look.Shade);
	}

	[TestMethod]
	public void DarkPhotoNeedsOnlyASoftShade()
	{
		var look = TextLegibility.Choose(new PhotoTone(0, 0.02, 0.08), 1, White, TextTheme.Default);

		Assert.IsTrue(look.IsLight);
		Assert.IsGreaterThanOrEqualTo(0.2, look.Shade);
		Assert.IsLessThanOrEqualTo(0.35, look.Shade);
	}

	[TestMethod]
	public void UnknownPhotoGetsLightTextOnAStrongShade()
	{
		var look = TextLegibility.Choose(null, 0.8, White, TextTheme.Default);

		Assert.IsTrue(look.IsLight);
		Assert.AreEqual(0.6, look.Shade, 1e-9);
	}

	[TestMethod]
	public void NoPhotoLetsTheBackdropDecide()
	{
		Assert.IsTrue(TextLegibility.Choose(null, 0, Dark, TextTheme.Default).IsLight);
		Assert.IsFalse(TextLegibility.Choose(null, 0, White, TextTheme.Default).IsLight);
	}

	[TestMethod]
	public void StrengthMixesInTheBackdrop()
	{
		PhotoTone dark = new(0, 0.02, 0.08);

		Assert.IsFalse(TextLegibility.Choose(dark, 0.1, White, TextTheme.Default).IsLight);
		Assert.IsTrue(TextLegibility.Choose(dark, 1, White, TextTheme.Default).IsLight);
	}

	[TestMethod]
	public void ForcedDarkTextOnABrightPhotoStaysDark()
	{
		var look = TextLegibility.Choose(new PhotoTone(0.8, 0.9, 1), 1, Dark, TextTheme.Dark);

		Assert.IsFalse(look.IsLight);
	}

	[TestMethod]
	public void ShadeNeverExceedsOne()
	{
		var look = TextLegibility.Choose(new PhotoTone(0.5, 0.5, 0.5), 1, White, TextTheme.Light);

		Assert.IsLessThanOrEqualTo(1.0, look.Shade);
	}

	[TestMethod]
	public void AutomaticPicksTheSideThatNeedsLessShade()
	{
		Assert.IsFalse(TextLegibility.Choose(new PhotoTone(0.8, 0.9, 1), 1, Dark, TextTheme.Default).IsLight);
		Assert.IsTrue(TextLegibility.Choose(new PhotoTone(0, 0.05, 0.1), 1, White, TextTheme.Default).IsLight);
	}

	[TestMethod]
	public void PixelsGiveThePercentiles()
	{
		var pixels = new byte[100 * 4];
		for (var i = 0; i < 100; i++)
		{
			var value = (byte)(i < 50 ? 0 : 255);
			pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = value;
			pixels[i * 4 + 3] = 255;
		}

		var tone = PhotoTone.FromPixels(pixels);

		Assert.AreEqual(0, tone.Dark, 1e-9);
		Assert.AreEqual(0.5, tone.Average, 1e-9);
		Assert.AreEqual(1, tone.Bright, 1e-9);
	}

	[TestMethod]
	public void PixelsWithoutAnythingToMeasureThrow() =>
		Assert.Throws<ArgumentException>(() => PhotoTone.FromPixels(new byte[8]));

	[TestMethod]
	[DataRow(0.01, 0.17, 0.85)]
	[DataRow(0.05, 0.30, 0.81)]
	[DataRow(0.14, 0.35, 0.57)]
	public void AutomaticKeepsLightTextOnPhotosThatAreMostlyDark(double dark, double average, double bright)
	{
		var look = TextLegibility.Choose(new PhotoTone(dark, average, bright), 1, Dark, TextTheme.Default);

		Assert.IsTrue(look.IsLight);
	}

	[TestMethod]
	[DataRow(255, 255, 255)]
	[DataRow(255, 250, 205)]
	public void AutomaticUsesDarkTextOnPaleColours(int r, int g, int b)
	{
		var look = TextLegibility.Choose(null, 0, Color.FromArgb(255, (byte)r, (byte)g, (byte)b), TextTheme.Default);

		Assert.IsFalse(look.IsLight);
	}
}
