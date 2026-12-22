namespace Awaitick.Core.Services.Display;

public interface IPhotoToneReader
{
	/// <summary>
	/// Measures a photo once and remembers it. Returns null when it cannot be read; never throws.
	/// </summary>
	Task<PhotoTone?> ReadAsync(Uri photo);
}
