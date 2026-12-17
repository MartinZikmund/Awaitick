using System.Collections.Concurrent;
using Awaitick.Core.Services.Display;

namespace Awaitick.Services.Display;

public partial class PhotoToneReader : IPhotoToneReader
{
	private const int MaxSide = 64;

	private readonly ConcurrentDictionary<string, Task<PhotoTone?>> _cache = new();
	private readonly ILogger<PhotoToneReader> _logger;

	public PhotoToneReader(ILogger<PhotoToneReader> logger)
	{
		_logger = logger;
	}

	public Task<PhotoTone?> ReadAsync(Uri photo) => _cache.GetOrAdd(photo.AbsoluteUri, _ => SafeMeasureAsync(photo));

	private async Task<PhotoTone?> SafeMeasureAsync(Uri photo)
	{
		try
		{
			await Task.Yield();
			return await MeasureAsync(photo).ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Could not measure the photo {Photo}.", photo);
			return null;
		}
	}

	private static (int Width, int Height) FitInside(int width, int height)
	{
		var scale = Math.Min(1.0, (double)MaxSide / Math.Max(width, height));
		return (Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
	}

	private partial Task<PhotoTone?> MeasureAsync(Uri photo);
}
