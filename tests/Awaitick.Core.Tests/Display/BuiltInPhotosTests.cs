using Awaitick.Core.Models;
using Awaitick.Core.Services.Display;
using SkiaSharp;
using Windows.UI;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class BuiltInPhotosTests
{
	private static readonly string PhotosFolder = Path.Combine(AppContext.BaseDirectory, "Assets", "EventBackgrounds");

	public static IEnumerable<string> Photos => Directory.GetFiles(PhotosFolder, "*.jpg").Select(Path.GetFileName)!;

	[TestMethod]
	public void ThePhotosAreThere() => Assert.IsNotEmpty(Photos.ToArray());

	[TestMethod]
	public void EveryBuiltInPhotoIsReadable()
	{
		Color[] backdrops = [Color.FromArgb(255, 0x20, 0x20, 0x20), Color.FromArgb(255, 0xF3, 0xF3, 0xF3)];
		TextTheme[] themes = [TextTheme.Default, TextTheme.Light, TextTheme.Dark];

		foreach (var name in Photos)
		{
			var tone = Measure(Path.Combine(PhotosFolder, name));
			foreach (var strength in new[] { 0.8, 1.0 })
			{
				foreach (var backdrop in backdrops)
				{
					foreach (var theme in themes)
					{
						var look = TextLegibility.Choose(tone, strength, backdrop, theme);
						var contrast = TextLegibility.WorstContrast(tone, strength, backdrop, look);
						Assert.IsGreaterThanOrEqualTo(4.5, contrast, $"{name} strength {strength} backdrop {backdrop} {theme}: shade {look.Shade}");
					}
				}
			}
		}
	}

	private static PhotoTone Measure(string path)
	{
		using var source = SKBitmap.Decode(path);
		var (width, height) = PhotoTone.ScaledSize(source.Width, source.Height);
		using var small = source.Resize(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKFilterMode.Linear));
		return PhotoTone.FromPixels(small.GetPixelSpan());
	}
}
