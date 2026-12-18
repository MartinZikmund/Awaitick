using Awaitick.Controls.Layouts;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Resources;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;

namespace Awaitick.Controls.Editor;

/// <summary>
/// Layout, font and text colour. Layouts are drawn small on the event's own photo.
/// </summary>
public sealed partial class StylePanel : EditorPanelBase
{
	private static readonly CountdownFont[] FontOrder =
		[CountdownFont.Modern, CountdownFont.Thin, CountdownFont.Round, CountdownFont.Elegant, CountdownFont.Handwritten, CountdownFont.Digital];

	private readonly ChipGroup<CountdownLayout> _layouts;
	private readonly ChipGroup<CountdownFont> _fonts;
	private readonly ChipGroup<TextTheme> _textColors;
	private readonly List<Image> _photos = new();
	private readonly List<Border> _backdrops = new();
	private readonly List<TextBlock> _digits = new();
	private CountdownViewModel? _preview;
	private Uri? _shownPhoto;

	public StylePanel()
	{
		InitializeComponent();
		foreach (var thumb in new[] { BigNumberThumb, ClassicThumb, CardsThumb, RingsThumb, SleepsThumb, PhotoFirstThumb })
		{
			Border backdrop = new();
			Image photo = new() { Stretch = Stretch.UniformToFill };
			_backdrops.Add(backdrop);
			_photos.Add(photo);
			thumb.Children.Insert(0, new Rectangle { Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(0x44, 0, 0, 0)) });
			thumb.Children.Insert(0, photo);
			thumb.Children.Insert(0, backdrop);
		}

		_layouts = new(() => ViewModel?.Layout ?? default, value => SetOnViewModel(vm => vm.Layout = value), Layouts.Children.OfType<RadioButton>().ToArray());
		_fonts = new(() => ViewModel?.Font ?? default, value => SetOnViewModel(vm => vm.Font = value), FontOrder.Select(CreateFontChip).ToArray());
		_textColors = new(() => ViewModel?.TextTheme ?? default, value => SetOnViewModel(vm => vm.TextTheme = value), AutomaticText, LightText, DarkText);
		Unloaded += (_, _) => ListenToPreview();
	}

	public static string ShortDays(int days) => Math.Min(99, days).ToString(System.Globalization.CultureInfo.CurrentCulture);

	public static string DaysWithLabel(int days) => $"{ShortDays(days)} {StageText.DaysLabel(days)}";

	protected override void OnViewModelChanged(string? propertyName)
	{
		switch (propertyName)
		{
			case null:
			case nameof(CountdownEditorViewModel.Preview):
				ListenToPreview();
				_layouts.Update();
				_fonts.Update();
				_textColors.Update();
				UpdatePhoto();
				break;
			case nameof(CountdownEditorViewModel.Layout):
				_layouts.Update();
				break;
			case nameof(CountdownEditorViewModel.Font):
				_fonts.Update();
				break;
			case nameof(CountdownEditorViewModel.TextTheme):
				_textColors.Update();
				break;
			case nameof(CountdownEditorViewModel.BackgroundImageUri):
			case nameof(CountdownEditorViewModel.BackgroundColor):
			case nameof(CountdownEditorViewModel.BackgroundImageVerticalPosition):
			case nameof(CountdownEditorViewModel.BackgroundImageOpacityPercent):
				UpdatePhoto();
				break;
		}
	}

	private void SetOnViewModel(Action<CountdownEditorViewModel> set)
	{
		if (ViewModel is { } viewModel)
		{
			set(viewModel);
		}
	}

	private RadioButton CreateFontChip(CountdownFont font)
	{
		var name = Localizer.Instance.GetString($"CountdownFont_{font}");
		TextBlock digit = new()
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			FontFamily = CountdownFonts.Get(font),
			FontWeight = CountdownFonts.GetWeight(font),
			FontSize = 20,
			LineHeight = 25,
			LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
		};
		_digits.Add(digit);
		RadioButton chip = new()
		{
			Tag = font.ToString(),
			GroupName = "Font",
			Style = (Style)Application.Current.Resources["ChipRadioButtonStyle"],
			CornerRadius = new CornerRadius(8),
			Padding = new Thickness(12, 4, 12, 6),
			Content = new StackPanel
			{
				Children =
				{
					digit,
					new TextBlock { Text = name, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center },
				},
			},
		};
		AutomationProperties.SetName(chip, name);
		AutomationProperties.SetAutomationId(chip, $"Font_{font}");
		Fonts.Children.Add(chip);
		return chip;
	}

	// The thumbnails show the event's own photo, or its colour when it has none.
	private void UpdatePhoto()
	{
		var viewModel = ViewModel;
		var color = viewModel?.IsBackgroundColorSet == true ? viewModel.BackgroundColor : Windows.UI.Color.FromArgb(0xFF, 0x1A, 0x1D, 0x24);
		foreach (var backdrop in _backdrops)
		{
			backdrop.Background = new SolidColorBrush(color);
		}

		var photo = viewModel?.BackgroundImageUri;
		var alignment = (viewModel?.BackgroundImageVerticalPosition ?? 0.5) switch
		{
			< 0.34 => VerticalAlignment.Top,
			> 0.66 => VerticalAlignment.Bottom,
			_ => VerticalAlignment.Center,
		};
		BitmapImage? source = photo == _shownPhoto ? null : photo is null ? null : new BitmapImage(photo) { DecodePixelWidth = 240 };
		foreach (var image in _photos)
		{
			image.VerticalAlignment = alignment;
			image.Opacity = (viewModel?.BackgroundImageOpacityPercent ?? 100) / 100;
			if (photo != _shownPhoto)
			{
				image.Source = source;
			}
		}

		_shownPhoto = photo;
	}

	// The font chips show the event's days, which change with the date.
	private void ListenToPreview()
	{
		if (_preview is not null)
		{
			_preview.PropertyChanged -= OnPreviewPropertyChanged;
		}

		_preview = IsLoaded ? ViewModel?.Preview : null;
		if (_preview is not null)
		{
			_preview.PropertyChanged += OnPreviewPropertyChanged;
		}

		UpdateDigits();
	}

	private void OnPreviewPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(CountdownViewModel.DaysLeft))
		{
			UpdateDigits();
		}
	}

	private void UpdateDigits()
	{
		var text = ShortDays(_preview?.DaysLeft ?? 0);
		foreach (var digit in _digits)
		{
			digit.Text = text;
		}
	}
}
