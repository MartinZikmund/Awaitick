using System.ComponentModel;
using Awaitick.Core.ViewModels;
using Microsoft.UI.Xaml.Input;

namespace Awaitick.Controls.Editor;

/// <summary>
/// One panel of the editor. The view model does the thinking; a panel shows it and passes choices back.
/// </summary>
public abstract partial class EditorPanelBase : UserControl
{
	private CountdownEditorViewModel? _listeningTo;

	protected EditorPanelBase()
	{
		Loaded += (_, _) => Listen(ViewModel);
		Unloaded += (_, _) => Listen(null);
	}

	public CountdownEditorViewModel? ViewModel
	{
		get => (CountdownEditorViewModel?)GetValue(ViewModelProperty);
		set => SetValue(ViewModelProperty, value);
	}

	public static DependencyProperty ViewModelProperty { get; } =
		DependencyProperty.Register(nameof(ViewModel), typeof(CountdownEditorViewModel), typeof(EditorPanelBase), new PropertyMetadata(null, (d, e) =>
		{
			var panel = (EditorPanelBase)d;
			if (panel.IsLoaded)
			{
				panel.Listen((CountdownEditorViewModel?)e.NewValue);
			}
		}));

	public bool FocusFirst() =>
		FocusManager.FindFirstFocusableElement(this) is Control control && control.Focus(FocusState.Programmatic);

	protected virtual void OnViewModelChanged(string? propertyName)
	{
	}

	private void Listen(CountdownEditorViewModel? viewModel)
	{
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged -= OnPropertyChanged;
		}

		_listeningTo = viewModel;
		if (viewModel is not null)
		{
			viewModel.PropertyChanged += OnPropertyChanged;
			OnViewModelChanged(null);
		}
	}

	private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => OnViewModelChanged(e.PropertyName);
}
