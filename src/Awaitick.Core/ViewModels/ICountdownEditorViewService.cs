namespace Awaitick.Core.ViewModels;

/// <summary>
/// What the editor asks of its page.
/// </summary>
public interface ICountdownEditorViewService
{
	/// <returns>True when the person wants to throw the changes away.</returns>
	Task<bool> ConfirmDiscardAsync();
}
