namespace Awaitick.Core.Services.Display;

public readonly record struct ShadeStop(double Offset, double Strength);

/// <summary>
/// How strong the shade is along one side of the stage (0 to 1): none, an eased fade in,
/// full strength under the text, an eased fade out.
/// </summary>
public static class ShadeRamp
{
	private static readonly double[] Steps = [0, 0.25, 0.5, 0.75, 1];

	public static double At(double offset, double fadeStart, double fullStart, double fullEnd, double fadeEnd)
	{
		if (offset >= fullStart && offset <= fullEnd)
		{
			return 1;
		}

		if (offset <= fadeStart || offset >= fadeEnd)
		{
			return 0;
		}

		return offset < fullStart
			? SmoothStep((offset - fadeStart) / (fullStart - fadeStart))
			: SmoothStep((fadeEnd - offset) / (fadeEnd - fullEnd));
	}

	public static IReadOnlyList<ShadeStop> Get(double fadeStart, double fullStart, double fullEnd, double fadeEnd)
	{
		var offsets = Steps.Select(step => fadeStart + step * (fullStart - fadeStart))
			.Concat(Steps.Select(step => fullEnd + step * (fadeEnd - fullEnd)))
			.Where(offset => offset > 0 && offset < 1)
			.Append(0)
			.Append(1)
			.Order();

		return offsets.Select(offset => new ShadeStop(offset, At(offset, fadeStart, fullStart, fullEnd, fadeEnd))).ToList();
	}

	private static double SmoothStep(double t) => t * t * (3 - 2 * t);
}
