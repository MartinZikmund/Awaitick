using System.ComponentModel;
using Awaitick.Controls;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Resources;
using Awaitick.Core.Services.Home;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;
using Awaitick.Views.Home;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace Awaitick.Views;

/// <summary>
/// The first start: three steps on full-size photos. A welcome, up to three events to start with, and whether to tell you when they arrive.
/// </summary>
public sealed partial class OnboardingView : OnboardingViewBase, IHandlesBack
{
	private const double SwipeDistance = 80;
	private const double BottomInset = 56;

	private readonly PresetTiles _tiles = new();
	private readonly Dictionary<Uri, CountdownViewModel> _photos = new();
	private readonly IMessenger _messenger = IoC.GetRequiredService<IMessenger>();
	private CaptionButtonsArea? _caption;
	private OnboardingViewModel? _listeningTo;

	public OnboardingView()
	{
		InitializeComponent();
		TitleText.FontFamily = CountdownFonts.Get(CountdownFont.Modern);
		TitleText.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
		PickTitle.FontFamily = TitleText.FontFamily;
		PickTitle.FontWeight = TitleText.FontWeight;
		Stage.RegisterPropertyChangedCallback(EventStage.TextElementThemeProperty, (_, _) => ApplyTextTheme());
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		SizeChanged += (_, _) => ApplyLayout();
		SkipButton.SizeChanged += (_, _) => ReserveTitleBar();
	}

	public override bool BlendsInTitleBar => true;

	public bool TryHandleBack() => ViewModel?.TryGoBackOneStep() == true;

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled || ViewModel is not { } viewModel)
		{
			return;
		}

		switch (e.Key)
		{
			case VirtualKey.Escape:
				e.Handled = viewModel.TryGoBackOneStep();
				break;
			// The tiles keep the arrows to move between themselves.
			case VirtualKey.Right when viewModel.Step != 1:
				viewModel.NextCommand.Execute(null);
				e.Handled = true;
				break;
			case VirtualKey.Left when viewModel.Step != 1:
				e.Handled = viewModel.TryGoBackOneStep();
				break;
		}
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		if (_listeningTo != viewModel)
		{
			if (_listeningTo is not null)
			{
				_listeningTo.PropertyChanged -= OnViewModelPropertyChanged;
			}

			_listeningTo = viewModel;
			viewModel.PropertyChanged += OnViewModelPropertyChanged;
		}

		_caption?.Stop();
		_caption = new CaptionButtonsArea((Application.Current as CountdownsApp)?.MainWindow, Shell?.HasCustomTitleBar == true, SkipButton);
		_caption.Changed += (_, _) => ApplyLayout();
		_caption.Start();
		_caption.SetPassthrough(true);
		ApplyStep();
		ApplyLayout();
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged -= OnViewModelPropertyChanged;
			_listeningTo = null;
		}

		_caption?.Stop();
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(OnboardingViewModel.Step):
				ApplyStep();
				break;
			case nameof(OnboardingViewModel.Photo):
				ShowPhoto();
				break;
			case nameof(OnboardingViewModel.Picked):
				ShowPicks();
				break;
		}
	}

	private void OnManipulationCompleted(object sender, ManipulationCompletedRoutedEventArgs e)
	{
		var dx = e.Cumulative.Translation.X;
		if (ViewModel is not { } viewModel || Math.Abs(dx) < SwipeDistance)
		{
			return;
		}

		if (dx < 0)
		{
			viewModel.NextCommand.Execute(null);
		}
		else
		{
			viewModel.TryGoBackOneStep();
		}
	}

	private void ApplyStep()
	{
		if (ViewModel is not { } viewModel)
		{
			return;
		}

		var step = viewModel.Step;
		var isPicking = step == 1;
		Intro.Visibility = isPicking ? Visibility.Collapsed : Visibility.Visible;
		PickPage.Visibility = isPicking ? Visibility.Visible : Visibility.Collapsed;
		Veil.Visibility = PickPage.Visibility;
		SkipButton.Visibility = step < 2 ? Visibility.Visible : Visibility.Collapsed;
		GetStartedButton.Visibility = step == 0 ? Visibility.Visible : Visibility.Collapsed;
		AllowButton.Visibility = NotNowButton.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
		if (!isPicking)
		{
			TitleText.Text = Localize(step == 0 ? "Onboarding_WelcomeTitle" : "Onboarding_NotifyTitle");
			SubtitleText.Text = Localize(step == 0 ? "Onboarding_WelcomeSubtitle" : "Onboarding_NotifySubtitle");
		}

		Dots.CurrentIndex = step;
		AutomationProperties.SetName(Dots, string.Format(Localize("Onboarding_StepOf"), step + 1, 3));
		ShowPhoto();
		ApplyTextTheme();
		ReserveTitleBar();
		DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => TakeFocus(step));
	}

	private void TakeFocus(int step)
	{
		Control? target = step switch
		{
			0 => GetStartedButton,
			1 => ContinueButton,
			_ => AllowButton,
		};
		target.Focus(FocusState.Programmatic);
	}

	// The stage draws whatever event it is given: here only its photo.
	private void ShowPhoto()
	{
		if (ViewModel?.Photo is not { } photo)
		{
			return;
		}

		if (!_photos.TryGetValue(photo, out var backdrop))
		{
			backdrop = new CountdownViewModel(new EventCountdown
			{
				Id = $"onboarding-{photo.Segments[^1]}",
				Name = "",
				TargetDateTime = DateTimeOffset.Now.AddYears(1),
				BackgroundImageUri = photo,
				BackgroundImageOpacity = 1,
			}, null);
			_photos[photo] = backdrop;
		}

		Stage.UsesCustomContent = true;
		Stage.Countdown = backdrop;
	}

	// The title bar buttons, the dots and the app name are on the photo, so they follow its text; on the veil the text is light.
	private void ApplyTextTheme()
	{
		var theme = ViewModel?.Step == 1 ? ElementTheme.Dark : Stage.TextElementTheme;
		Dots.RequestedTheme = theme;
		AppNameText.RequestedTheme = theme;
		_messenger.Send(new TitleBarThemeOverrideMessage(theme switch
		{
			ElementTheme.Dark => ApplicationTheme.Dark,
			ElementTheme.Light => ApplicationTheme.Light,
			_ => null,
		}));
	}

	private void ApplyLayout()
	{
		if (ActualWidth <= 0 || _caption is null)
		{
			return;
		}

		var titleBarHeight = (double)Application.Current.Resources["TitleBarHeight"];
		var inTitleBar = _caption.HasCaptionButtons;
		var top = inTitleBar ? (titleBarHeight - 40) / 2 : 14;
		var right = inTitleBar ? _caption.RightInset + 4 : 18;
		var topBarBottom = inTitleBar ? titleBarHeight + 8 : top + 44;
		SkipButton.Margin = new Thickness(0, top, right, 0);
		AppNameText.Visibility = inTitleBar ? Visibility.Collapsed : Visibility.Visible;
		AppNameText.Margin = new Thickness(18, top + 10, 0, 0);

		var welcome = WelcomeMetrics.Get(ActualWidth, ActualHeight);
		TitleText.FontSize = welcome.TitleSize;
		TitleText.LineHeight = Math.Round(1.05 * welcome.TitleSize);
		TitleText.MaxWidth = 11 * welcome.TitleSize;
		SubtitleText.FontSize = welcome.SubtitleSize;
		Stage.ContentInset = new Thickness(0, topBarBottom, 0, BottomInset);

		var metrics = AllEventsMetrics.Get(ActualWidth);
		var half = metrics.Gap / 2;
		var pickTitle = Math.Clamp(Math.Min(0.036 * ActualWidth, 0.07 * ActualHeight), 28, 60);
		PickTitle.FontSize = Math.Round(pickTitle);
		PickSubtitle.FontSize = welcome.SubtitleSize;
		PickPage.Margin = new Thickness(metrics.Margin, topBarBottom, metrics.Margin, BottomInset);
		Tiles.Margin = new Thickness(-half, 0, -half, 0);

		var tileHeight = ActualHeight < 520 ? 88 : ActualWidth < 560 ? 112 : 132;
		if (Tiles.ItemsPanelRoot is ItemsWrapGrid panel)
		{
			panel.ItemWidth = metrics.TileWidth + metrics.Gap;
			panel.ItemHeight = tileHeight + metrics.Gap;
		}

		foreach (var container in Tiles.ItemsPanelRoot?.Children.OfType<GridViewItem>() ?? Enumerable.Empty<GridViewItem>())
		{
			container.Margin = new Thickness(half);
		}

		ReserveTitleBar();
	}

	private void ReserveTitleBar()
	{
		if (_caption?.HasCaptionButtons == true)
		{
			Shell?.ReserveTitleBarRight(SkipButton.Visibility == Visibility.Visible ? SkipButton.Margin.Right + SkipButton.ActualWidth + 8 : 0);
		}
	}

	private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
	{
		var container = (GridViewItem)args.ItemContainer;
		if (args.InRecycleQueue || args.Item is not NewEventChoice choice)
		{
			return;
		}

		var tile = _tiles.Of(choice);
		if (container.ContentTemplateRoot is Grid { Children: [EventTile eventTile, ..] })
		{
			eventTile.Countdown = tile;
		}

		container.Margin = new Thickness(AllEventsMetrics.Get(ActualWidth).Gap / 2);
		ShowPick(container, choice);
	}

	private void ShowPicks()
	{
		foreach (var container in Tiles.ItemsPanelRoot?.Children.OfType<GridViewItem>() ?? Enumerable.Empty<GridViewItem>())
		{
			if (container.Content is NewEventChoice choice)
			{
				ShowPick(container, choice);
			}
		}
	}

	private void ShowPick(GridViewItem container, NewEventChoice choice)
	{
		var isPicked = ViewModel?.Picked.Contains(choice) == true;
		if (container.ContentTemplateRoot is Grid { Children: [EventTile, Border ring, Border check] })
		{
			ring.Visibility = check.Visibility = isPicked ? Visibility.Visible : Visibility.Collapsed;
		}

		var name = _tiles.Of(choice).SpokenSummary;
		AutomationProperties.SetName(container, isPicked ? $"{name}, {Localize("Onboarding_Picked")}" : name);
		AutomationProperties.SetAutomationId(container, $"OnboardingTile_{choice.Preset.Key}");
	}

	private void OnItemClick(object sender, ItemClickEventArgs e) => ViewModel?.TogglePickCommand.Execute(e.ClickedItem);

	private static string Localize(string key) => Localizer.Instance.GetString(key);
}

public abstract partial class OnboardingViewBase : PageBase<OnboardingViewModel>
{
}
