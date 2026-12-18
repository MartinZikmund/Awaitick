using Awaitick.Services.Localization;
using Awaitick.Core.Models.Display;
using Awaitick.Core.ViewModels;
using Windows.UI;

namespace Awaitick.Controls.Editor;

/// <summary>
/// Built-in photos, an own photo, a colour, movement, and under More the photo's strength and position.
/// </summary>
public sealed partial class PhotoPanel : EditorPanelBase
{
	// A little of the next column shows, so it is clear the photos scroll sideways. Two rows need a little more than their height.
	private const double PhotosAcross = 4.4;
	private const double ScrollBarRoom = 16;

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

	// The badge says Pro to the eye, so the name says it too.
	public static string OwnPhotoName(bool hasPro) => Localizer.Instance.GetString(hasPro ? "Editor_OwnPhoto" : "Editor_OwnPhotoPro");

	protected override void OnViewModelChanged(string? propertyName)
	{
		if (propertyName is null or nameof(CountdownEditorViewModel.Movement))
		{
			_movement.Update();
		}

		if (propertyName is null or nameof(CountdownEditorViewModel.SelectedDefaultBackground) && ViewModel?.SelectedDefaultBackground is { } selected)
		{
			Photos.ScrollIntoView(selected);
		}
	}

	private void OnPhotosSizeChanged(object sender, SizeChangedEventArgs e)
	{
		if (Photos.ItemsPanelRoot is ItemsWrapGrid grid && e.NewSize.Width > 0)
		{
			var width = Math.Floor(e.NewSize.Width / PhotosAcross) - 4;
			grid.ItemWidth = width + 4;
			grid.ItemHeight = Math.Round(width / 1.5) + 4;
			Photos.Height = 2 * grid.ItemHeight + ScrollBarRoom;
		}
	}
}
