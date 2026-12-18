using Awaitick.Core.Models.Display;
using Awaitick.Core.ViewModels;

namespace Awaitick.Controls.Editor;

/// <summary>
/// What the event says when it arrives, its effect, how long a repeating one celebrates, and Try it.
/// </summary>
public sealed partial class PartyPanel : EditorPanelBase
{
	private readonly ChipGroup<CelebrationEffect> _effect;

	public PartyPanel()
	{
		InitializeComponent();
		_effect = new(() => ViewModel?.Effect ?? default, value =>
		{
			if (ViewModel is { } viewModel)
			{
				viewModel.Effect = value;
			}
		}, Confetti, Fireworks, Snow, NoEffect);
	}

	protected override void OnViewModelChanged(string? propertyName)
	{
		if (propertyName is null or nameof(CountdownEditorViewModel.Effect))
		{
			_effect.Update();
		}
	}
}
