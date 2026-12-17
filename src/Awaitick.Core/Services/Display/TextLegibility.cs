using Awaitick.Core.Models;
using Windows.UI;

namespace Awaitick.Core.Services.Display;

public record TextLook(bool IsLight, double Shade);

public static class TextLegibility
{
	private const double TargetContrast = 4.5;
	private const double FirstShade = 0.25;
	private const double ShadeStep = 0.05;
	private const double UnknownPhotoShade = 0.6;

	/// <summary>
	/// Picks the text colour and the strength of the shade under it. A null <paramref name="photo"/> with a
	/// <paramref name="photoStrength"/> above zero means the photo could not be measured; with no photo
	/// (strength zero) the backdrop alone decides.
	/// </summary>
	public static TextLook Choose(PhotoTone? photo, double photoStrength, Color backdrop, TextTheme chosen)
	{
		if (photo is null && photoStrength > 0)
		{
			return new TextLook(chosen != TextTheme.Dark, UnknownPhotoShade);
		}

		photo ??= new PhotoTone(0, 0, 0);
		var isLight = chosen switch
		{
			TextTheme.Light => true,
			TextTheme.Dark => false,
			_ => AverageBehindText(photo, photoStrength, backdrop) <= 0.5,
		};

		return new TextLook(isLight, ShadeNeeded(photo, photoStrength, backdrop, isLight));
	}

	internal static double WorstContrast(PhotoTone photo, double photoStrength, Color backdrop, TextLook look)
	{
		var luminance = ShadedLuminance(Worst(photo, look.IsLight), photoStrength, backdrop, look.IsLight, look.Shade);
		return Contrast(look.IsLight ? 1 : 0, luminance);
	}

	internal static double ToLinear(double encoded) =>
		encoded <= 0.04045 ? encoded / 12.92 : Math.Pow((encoded + 0.055) / 1.055, 2.4);

	private static double ToEncoded(double linear) =>
		linear <= 0.0031308 ? linear * 12.92 : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;

	private static double Worst(PhotoTone photo, bool isLight) => isLight ? photo.Bright : photo.Dark;

	// Light text unless what is behind it is, on average, light.
	private static double AverageBehindText(PhotoTone photo, double photoStrength, Color backdrop) =>
		ShadedLuminance(photo.Average, photoStrength, backdrop, isLight: true, shade: 0);

	private static double ShadeNeeded(PhotoTone photo, double photoStrength, Color backdrop, bool isLight)
	{
		var worst = Worst(photo, isLight);
		var shade = FirstShade;
		while (shade < 1 && Contrast(isLight ? 1 : 0, ShadedLuminance(worst, photoStrength, backdrop, isLight, shade)) < TargetContrast)
		{
			shade = Math.Min(1, Math.Round(shade + ShadeStep, 2));
		}

		return shade;
	}

	// Screens blend the gamma-encoded values, so mix there and convert back for the contrast formula.
	private static double ShadedLuminance(double photoLuminance, double photoStrength, Color backdrop, bool isLight, double shade)
	{
		var photoEncoded = ToEncoded(photoLuminance);
		var shadeValue = isLight ? 0.0 : 1.0;

		double Channel(byte backdropChannel)
		{
			var mixed = photoStrength * photoEncoded + (1 - photoStrength) * backdropChannel / 255.0;
			return ToLinear((1 - shade) * mixed + shade * shadeValue);
		}

		return 0.2126 * Channel(backdrop.R) + 0.7152 * Channel(backdrop.G) + 0.0722 * Channel(backdrop.B);
	}

	private static double Contrast(double first, double second) =>
		(Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
}
