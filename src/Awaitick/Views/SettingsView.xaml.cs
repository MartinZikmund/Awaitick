using System.ComponentModel;
using Awaitick.Controls.Editor;
using Awaitick.Core.ViewModels;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace Awaitick.Views;

public sealed partial class SettingsView : SettingsViewBase
{
	private ChipGroup<ElementTheme>? _theme;

	public SettingsView()
	{
		InitializeComponent();
		Loaded += OnLoaded;
		Unloaded += (_, _) =>
		{
			if (ViewModel is { } viewModel)
			{
				viewModel.PropertyChanged -= OnViewModelPropertyChanged;
			}
		};
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		_theme = new ChipGroup<ElementTheme>(() => viewModel.Theme, theme => viewModel.Theme = theme, ThemeSystem, ThemeLight, ThemeDark);
		_theme.Update();
		viewModel.PropertyChanged += OnViewModelPropertyChanged;
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(SettingsViewModel.Theme))
		{
			_theme?.Update();
		}
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (!e.Handled && e.Key == VirtualKey.Escape)
		{
			ViewModel?.GoBack();
			e.Handled = true;
		}
	}
}

public abstract partial class SettingsViewBase : PageBase<SettingsViewModel>
{
}
