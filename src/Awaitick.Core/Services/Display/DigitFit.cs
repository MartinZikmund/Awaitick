namespace Awaitick.Core.Services.Display;

/// <summary>
/// The size of equal-width digits that fit in the room there is.
/// </summary>
public static class DigitFit
{
	/// <param name="ratio">The widest digit's width per point of font size; zero when the font could not be measured.</param>
	public static double Size(double fontSize, double maxWidth, int digits, double ratio)
	{
		if (!(ratio > 0) || digits <= 0)
		{
			return Math.Max(1, fontSize);
		}

		var size = Math.Min(fontSize, maxWidth / (digits * ratio));
		return double.IsNaN(size) ? Math.Max(1, fontSize) : Math.Max(1, size);
	}
}
