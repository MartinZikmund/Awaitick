using Awaitick.Core.Models.Display;

namespace Awaitick.Core.Services.Display;

public readonly record struct PhotoPlacement(double Width, double Height, double Left, double Top);

/// <summary>
/// How a moving photo scales: from 1 to <see cref="Scale"/> around (<see cref="CenterX"/>, middle), there and back.
/// </summary>
public readonly record struct PhotoMotion(double Scale, double CenterX, TimeSpan Duration);

/// <summary>
/// Places a photo so it fills the stage, decides how sharp to decode it and how it moves.
/// </summary>
public static class PhotoFrame
{
	private const double DriftScale = 1.08;
	private const double DriftShift = 0.01;
	private const double SharperThreshold = 1.1;

	/// <summary>
	/// Fills the stage, centred left to right. Position 0 shows the top of the photo, 1 the bottom.
	/// </summary>
	public static PhotoPlacement Place(double photoAspect, double width, double height, double position)
	{
		var photoWidth = Math.Max(width, height * photoAspect);
		var photoHeight = photoWidth / photoAspect;
		return new PhotoPlacement(
			photoWidth,
			photoHeight,
			(width - photoWidth) / 2,
			(height - photoHeight) * Math.Clamp(position, 0, 1));
	}

	/// <summary>
	/// Physical pixel height to decode at, so the photo stays sharp at its largest on screen.
	/// </summary>
	public static int DecodeHeight(double photoAspect, double width, double height, double scale, double zoom) =>
		(int)Math.Ceiling(Math.Round(Place(photoAspect, width, height, 0).Height * scale * zoom, 6));

	public static bool NeedsSharper(int decodedHeight, int neededHeight) => neededHeight > decodedHeight * SharperThreshold;

	public static PhotoMotion GetMotion(PhotoMovement movement) => movement switch
	{
		// Scaling around a point right of the middle shifts the photo left as it grows.
		PhotoMovement.Drift => new(DriftScale, (0.5 - (0.5 + DriftShift) * DriftScale) / (1 - DriftScale), TimeSpan.FromSeconds(30)),
		PhotoMovement.SlowZoom => new(1.22, 0.5, TimeSpan.FromSeconds(24)),
		_ => new(1, 0.5, TimeSpan.Zero),
	};
}
