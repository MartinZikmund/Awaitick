namespace Awaitick.Services.Navigation;

/// <summary>
/// A page that uses Escape and the system back button itself before the app goes back.
/// </summary>
public interface IHandlesBack
{
	/// <returns>True when the page did something.</returns>
	bool TryHandleBack();
}
