#if HAS_UNO
using Awaitick.Core.Services.Display;
using SkiaSharp;
using Windows.Storage;

namespace Awaitick.Services.Display;

public partial class PhotoToneReader
{
	private async partial Task<PhotoTone?> MeasureAsync(Uri photo)
	{
		var file = await StorageFile.GetFileFromApplicationUriAsync(photo);
		using var stream = await file.OpenStreamForReadAsync();

		using var source = SKBitmap.Decode(stream) ?? throw new InvalidDataException("The photo could not be decoded.");
		var (width, height) = PhotoTone.ScaledSize(source.Width, source.Height);
		using var small = source.Resize(
			new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul),
			new SKSamplingOptions(SKFilterMode.Linear));

		return PhotoTone.FromPixels(small.GetPixelSpan());
	}
}
#endif
