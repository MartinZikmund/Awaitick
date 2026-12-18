namespace Awaitick.Services.Dialogs;

/// <summary>
/// The small still at the top of the Pro hint. The app draws it with its own controls, which this project does not know.
/// </summary>
public interface IProHintPreview
{
	UIElement Create();
}
