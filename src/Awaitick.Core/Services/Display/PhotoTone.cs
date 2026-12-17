namespace Awaitick.Core.Services.Display;

/// <summary>
/// How light a photo is: 5th percentile, mean and 95th percentile of relative luminance, 0 to 1.
/// </summary>
public record PhotoTone(double Dark, double Average, double Bright)
{
	private const int MaxSide = 64;

	/// <summary>
	/// The size to decode a photo at: its shape, at most 64 pixels on the long side.
	/// </summary>
	public static (int Width, int Height) ScaledSize(int width, int height)
	{
		var scale = Math.Min(1.0, (double)MaxSide / Math.Max(width, height));
		return (Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
	}

	public static PhotoTone FromPixels(ReadOnlySpan<byte> rgba)
	{
		List<double> values = new(rgba.Length / 4);
		for (var i = 0; i + 3 < rgba.Length; i += 4)
		{
			if (rgba[i + 3] == 0)
			{
				continue;
			}

			values.Add(0.2126 * ToLinear(rgba[i]) + 0.7152 * ToLinear(rgba[i + 1]) + 0.0722 * ToLinear(rgba[i + 2]));
		}

		if (values.Count == 0)
		{
			throw new ArgumentException("There are no visible pixels to measure.", nameof(rgba));
		}

		values.Sort();
		return new PhotoTone(Percentile(values, 0.05), values.Average(), Percentile(values, 0.95));
	}

	private static double Percentile(List<double> sorted, double fraction) => sorted[(int)Math.Floor(fraction * (sorted.Count - 1))];

	private static double ToLinear(byte value) => TextLegibility.ToLinear(value / 255.0);
}
