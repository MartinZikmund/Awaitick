using Awaitick.Core.Services.Display;

namespace Awaitick.Services.Display;

public partial class PhotoToneReader : IPhotoToneReader
{
	private readonly PhotoToneCache _cache;

	public PhotoToneReader(ILogger<PhotoToneReader> logger)
	{
		_cache = new PhotoToneCache(photo => Task.Run(() => MeasureAsync(photo)), logger);
	}

	public Task<PhotoTone?> ReadAsync(Uri photo) => _cache.ReadAsync(photo);

	private partial Task<PhotoTone?> MeasureAsync(Uri photo);
}
