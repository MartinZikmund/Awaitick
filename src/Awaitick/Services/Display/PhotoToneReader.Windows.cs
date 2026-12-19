#if !HAS_UNO
using Awaitick.Core.Services.Display;
using Windows.Graphics.Imaging;
using Windows.Storage;

namespace Awaitick.Services.Display;

public partial class PhotoToneReader
{
	private async partial Task<PhotoTone?> MeasureAsync(Uri photo)
	{
		var file = await StorageFile.GetFileFromApplicationUriAsync(photo);
		using var stream = await file.OpenReadAsync();
		var decoder = await BitmapDecoder.CreateAsync(stream);
		var (width, height) = PhotoTone.ScaledSize((int)decoder.PixelWidth, (int)decoder.PixelHeight);

		var data = await decoder.GetPixelDataAsync(
			BitmapPixelFormat.Rgba8,
			BitmapAlphaMode.Straight,
			new BitmapTransform { ScaledWidth = (uint)width, ScaledHeight = (uint)height },
			ExifOrientationMode.RespectExifOrientation,
			ColorManagementMode.DoNotColorManage);

		return PhotoTone.FromPixels(data.DetachPixelData());
	}
}
#endif
