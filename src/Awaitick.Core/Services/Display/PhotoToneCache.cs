using System.Collections.Concurrent;

namespace Awaitick.Core.Services.Display;

/// <summary>
/// Remembers measured photos by address. Photos that could not be measured are not remembered, so the next request tries again.
/// </summary>
public class PhotoToneCache
{
	private readonly ConcurrentDictionary<string, Lazy<Task<PhotoTone?>>> _tones = new();
	private readonly Func<Uri, Task<PhotoTone?>> _measure;
	private readonly ILogger _logger;

	public PhotoToneCache(Func<Uri, Task<PhotoTone?>> measure, ILogger logger)
	{
		_measure = measure;
		_logger = logger;
	}

	public Task<PhotoTone?> ReadAsync(Uri? photo)
	{
		if (photo is null || !photo.IsAbsoluteUri)
		{
			return Task.FromResult<PhotoTone?>(null);
		}

		var key = photo.AbsoluteUri;
		return _tones.GetOrAdd(key, _ => new Lazy<Task<PhotoTone?>>(() => MeasureAsync(key, photo))).Value;
	}

	private async Task<PhotoTone?> MeasureAsync(string key, Uri photo)
	{
		PhotoTone? tone = null;
		try
		{
			tone = await _measure(photo).ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Could not measure the photo {Photo}.", photo);
		}

		if (tone is null)
		{
			_tones.TryRemove(key, out _);
		}

		return tone;
	}
}
