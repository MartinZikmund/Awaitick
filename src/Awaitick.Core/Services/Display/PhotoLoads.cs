namespace Awaitick.Core.Services.Display;

public enum PhotoLoad
{
	None,

	/// <summary>
	/// Another photo: load it and cross-fade.
	/// </summary>
	New,

	/// <summary>
	/// The same photo, decoded sharper: swap it in place.
	/// </summary>
	Sharper,
}

/// <param name="Wanted">The photo the event shows.</param>
/// <param name="Shown">The photo on screen.</param>
/// <param name="Failed">The last photo that could not be loaded.</param>
public readonly record struct PhotoLoadState(
	Uri? Wanted,
	Uri? Shown,
	Uri? Failed,
	bool IsLoading,
	bool IsFading,
	int DecodedHeight,
	int NeededHeight);

/// <summary>
/// Whether a moving photo should load something now.
/// </summary>
public static class PhotoLoads
{
	public static PhotoLoad Decide(PhotoLoadState state)
	{
		if (state.Wanted is null || state.Wanted == state.Failed || state.IsLoading)
		{
			return PhotoLoad.None;
		}

		if (state.Wanted != state.Shown)
		{
			return PhotoLoad.New;
		}

		// A sharper copy would cut the fade short, so it waits.
		return !state.IsFading && PhotoFrame.NeedsSharper(state.DecodedHeight, state.NeededHeight)
			? PhotoLoad.Sharper
			: PhotoLoad.None;
	}
}
