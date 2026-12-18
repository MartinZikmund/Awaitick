using Awaitick.Core.Models.Display;
using Awaitick.Core.ViewModels;
using Windows.UI;

namespace Awaitick.Controls.Editor;

/// <summary>
/// Built-in photos, an own photo, a colour, movement, and under More the photo's strength and position.
/// </summary>
public sealed partial class PhotoPanel : EditorPanelBase
{
	private const int PhotosPerRow = 4;

	private readonly ChipGroup<PhotoMovement> _movement;

	public PhotoPanel()
	{
		InitializeComponent();
		_movement = new(() => ViewModel?.Movement ?? default, value =>
		{
			if (ViewModel is { } viewModel)
			{
				viewModel.Movement = value;
			}
		}, StillMovement, DriftMovement, ZoomMovement);
	}

	public static Brush Brush(Color color) => new SolidColorBrush(color);

	// "ms-appx:///Assets/EventBackgrounds/Beach.jpg" reads as "Beach".
	public static string PhotoName(Uri uri) => System.IO.Path.GetFileNameWithoutExtension(uri.LocalPath);

	protected override void OnViewModelChanged(string? propertyName)
	{
		if (propertyName is null or nameof(CountdownEditorViewModel.Movement))
		{
			_movement.Update();
		}
	}

	private void OnPhotosSizeChanged(object sender, SizeChangedEventArgs e)
	{
		if (Photos.ItemsPanelRoot is ItemsWrapGrid grid && e.NewSize.Width > 0)
		{
			var width = Math.Floor(e.NewSize.Width / PhotosPerRow) - 4;
			grid.ItemWidth = width + 4;
			grid.ItemHeight = Math.Round(width / 1.5) + 4;
		}
	}
}
