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

		// Decoded near the sample size (JPEG decodes in 1/2, 1/4, 1/8 steps), never at full size first.
		using var codec = SKCodec.Create(stream) ?? throw new InvalidDataException("The photo could not be decoded.");
		var (width, height) = PhotoTone.ScaledSize(codec.Info.Width, codec.Info.Height);
		var scale = Math.Max((float)width / codec.Info.Width, (float)height / codec.Info.Height);
		var reduced = codec.GetScaledDimensions(Math.Min(1f, scale));
		using var source = SKBitmap.Decode(codec, new SKImageInfo(reduced.Width, reduced.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul))
			?? throw new InvalidDataException("The photo could not be decoded.");
		using var small = source.Resize(
			new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul),
			new SKSamplingOptions(SKFilterMode.Linear));

		return PhotoTone.FromPixels(small.GetPixelSpan());
	}
}
#endif
