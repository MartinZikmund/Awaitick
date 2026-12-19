using Awaitick.Core.Services.Display;
using Microsoft.Extensions.Logging.Abstractions;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class PhotoToneCacheTests
{
	private static readonly Uri Photo = new("ms-appx:///Assets/EventBackgrounds/Beach.jpg");
	private static readonly PhotoTone Tone = new(0.1, 0.2, 0.3);

	[TestMethod]
	public async Task AMeasuredPhotoIsReadOnce()
	{
		var calls = 0;
		PhotoToneCache cache = new(_ => { calls++; return Task.FromResult<PhotoTone?>(Tone); }, NullLogger.Instance);

		await cache.ReadAsync(Photo);
		var second = await cache.ReadAsync(Photo);

		Assert.AreEqual(Tone, second);
		Assert.AreEqual(1, calls);
	}

	[TestMethod]
	public async Task RequestsAtTheSameTimeShareOneRead()
	{
		var calls = 0;
		TaskCompletionSource<PhotoTone?> gate = new();
		PhotoToneCache cache = new(_ => { Interlocked.Increment(ref calls); return gate.Task; }, NullLogger.Instance);

		var first = cache.ReadAsync(Photo);
		var second = cache.ReadAsync(Photo);
		gate.SetResult(Tone);
		await Task.WhenAll(first, second);

		Assert.AreEqual(1, calls);
	}

	[TestMethod]
	public async Task AFailedReadIsTriedAgain()
	{
		var calls = 0;
		PhotoToneCache cache = new(_ =>
		{
			calls++;
			return calls == 1 ? throw new IOException() : Task.FromResult<PhotoTone?>(Tone);
		}, NullLogger.Instance);

		Assert.IsNull(await cache.ReadAsync(Photo));
		Assert.AreEqual(Tone, await cache.ReadAsync(Photo));
	}

	[TestMethod]
	public async Task AnUnmeasurablePhotoIsTriedAgain()
	{
		var calls = 0;
		PhotoToneCache cache = new(_ => Task.FromResult<PhotoTone?>(++calls == 1 ? null : Tone), NullLogger.Instance);

		Assert.IsNull(await cache.ReadAsync(Photo));
		Assert.AreEqual(Tone, await cache.ReadAsync(Photo));
	}

	[TestMethod]
	public async Task NoPhotoOrARelativeAddressGivesNull()
	{
		PhotoToneCache cache = new(_ => throw new InvalidOperationException("not reached"), NullLogger.Instance);

		Assert.IsNull(await cache.ReadAsync(null));
		Assert.IsNull(await cache.ReadAsync(new Uri("Assets/Beach.jpg", UriKind.Relative)));
	}
}
