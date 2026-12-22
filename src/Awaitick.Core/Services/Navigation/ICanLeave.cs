namespace Awaitick.Services.Navigation;

/// <summary>
/// A page that may refuse to be left for another one, such as an editor with unsaved changes or a purchase in progress.
/// </summary>
public interface ICanLeave
{
	/// <returns>False when the person stays.</returns>
	Task<bool> CanLeaveAsync();
}
