using System.ComponentModel;
using Awaitick.Controls;
using Awaitick.Controls.Editor;
using Awaitick.Core.Infrastructure;
using Awaitick.Core.Messages;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Home;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;
using Awaitick.ViewModels;
using Awaitick.Views.Home;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Input;
using Windows.UI.ViewManagement;
using VirtualKey = Windows.System.VirtualKey;

namespace Awaitick.Views;

/// <summary>
/// Awaitick Pro on the person's own event: it turns through the Pro layouts while the reasons and the buy button sit beside it.
/// </summary>
public sealed partial class GetProView : GetProViewBase, IHandlesBack
{
	private static readonly TimeSpan TurnTime = TimeSpan.FromSeconds(3.5);

	private readonly DispatcherQueueTimer _clock;
	private readonly DispatcherQueueTimer _turns;
	private readonly IMessenger _messenger = IoC.GetRequiredService<IMessenger>();
	private readonly ChipGroup<CountdownLayout> _chips;
	private readonly TextBlock _thankYou = new()
	{
		FontSize = 44,
		FontWeight = Microsoft.UI.Text.FontWeights.Bold,
		TextAlignment = TextAlignment.Center,
		TextWrapping = TextWrapping.WrapWholeWords,
		HorizontalAlignment = HorizontalAlignment.Center,
		VerticalAlignment = VerticalAlignment.Center,
	};
	private CaptionButtonsArea? _caption;
	private GetProViewModel? _listeningTo;
	private double _topBarBottom;
	private bool _isShown;

	public GetProView()
	{
		InitializeComponent();
		_chips = new(
			() => ViewModel?.PreviewLayout ?? CountdownLayout.Cards,
			layout => ViewModel?.SelectPreviewCommand.Execute(layout),
			CardsChip,
			RingsChip,
			SleepsChip);

		_clock = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_clock.Interval = TimeSpan.FromSeconds(1);
		_clock.Tick += (_, _) =>
		{
			if (XamlRoot?.IsHostVisible == true)
			{
				ViewModel?.Preview?.UpdateBindings();
			}
		};
		_turns = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_turns.Interval = TurnTime;
		_turns.Tick += OnTurn;
		Stage.RegisterPropertyChangedCallback(EventStage.TextElementThemeProperty, (_, _) => OnTextThemeChanged());
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		SizeChanged += (_, _) => ApplyLayout();
	}

	public override bool BlendsInTitleBar => true;

	public static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

	// While buying and during the thank-you the page stays; it goes back by itself.
	public bool TryHandleBack() => ViewModel?.GetProCommand.IsRunning == true;

	public static string TryText(string? name) => string.Format(Localizer.Instance.GetString("GetPro_TryLayout"), name);

	private static bool AnimationsEnabled => new UISettings().AnimationsEnabled;

	protected override void OnNavigatedTo(NavigationEventArgs e)
	{
		base.OnNavigatedTo(e);
		_isShown = true;
		if (ViewModel is { } viewModel)
		{
			Stage.UsesCustomContent = false;
			Listen(viewModel);
			_chips.Update();
		}

		_clock.Start();
		_turns.Start();
		_caption?.SetPassthrough(true);
		OnTextThemeChanged();
	}

	protected override void OnNavigatedFrom(NavigationEventArgs e)
	{
		base.OnNavigatedFrom(e);
		_isShown = false;
		_clock.Stop();
		_turns.Stop();
		_caption?.SetPassthrough(false);
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (!e.Handled && e.Key == VirtualKey.Escape && ViewModel is { } viewModel)
		{
			e.Handled = true;
			if (!viewModel.GetProCommand.IsRunning)
			{
				viewModel.GoBack();
			}
		}
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		_caption?.Stop();
		_caption = new CaptionButtonsArea((Application.Current as CountdownsApp)?.MainWindow, Shell?.HasCustomTitleBar == true, BackButton);
		_caption.Changed += OnCaptionChanged;
		_caption.Start();
		_caption.SetPassthrough(_isShown);
		ApplyLayout();
		Focus(FocusState.Programmatic);
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		_clock.Stop();
		_turns.Stop();
		Listen(null);
		if (_caption is not null)
		{
			_caption.Changed -= OnCaptionChanged;
			_caption.Stop();
			_caption = null;
		}
	}

	private void OnCaptionChanged(object? sender, EventArgs e) => ApplyLayout();

	private void Listen(GetProViewModel? viewModel)
	{
		if (_listeningTo is not null)
		{
			_listeningTo.PropertyChanged -= OnViewModelPropertyChanged;
		}

		_listeningTo = viewModel;
		if (viewModel is not null)
		{
			viewModel.PropertyChanged += OnViewModelPropertyChanged;
		}
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(GetProViewModel.PreviewLayout):
				_chips.Update();
				break;
			case nameof(GetProViewModel.JustBought) when ViewModel?.JustBought == true:
				ShowThankYou();
				break;
		}
	}

	// The message fills the event's place, like a celebration message; the confetti only plays when animations are on.
	private void ShowThankYou()
	{
		_thankYou.Text = ViewModel!.ThankYouText;
		Stage.CustomContent = _thankYou;
		Stage.UsesCustomContent = true;
		if (AnimationsEnabled)
		{
			Confetti.Play(CelebrationEffect.Confetti);
		}
	}

	// Nothing turns when the system asks for no animations, or while the window is hidden.
	private void OnTurn(object? sender, object e)
	{
		if (_isShown && XamlRoot?.IsHostVisible == true && AnimationsEnabled)
		{
			ViewModel?.AdvancePreview();
		}
	}

	private void ApplyLayout()
	{
		if (_caption is null || ActualWidth <= 0 || ActualHeight <= 0)
		{
			return;
		}

		var titleBarHeight = (double)Application.Current.Resources["TitleBarHeight"];
		var inTitleBar = _caption.HasCaptionButtons;
		var top = inTitleBar ? (titleBarHeight - 40) / 2 : 14;
		BackButton.Margin = new Thickness(inTitleBar ? 8 : 14, top, 0, 0);
		_topBarBottom = inTitleBar ? titleBarHeight + 8 : top + 50;

		var metrics = GetProMetrics.Get(ActualWidth, ActualHeight);
		var isSheet = metrics.Placement == ProPanelPlacement.Sheet;
		PanelHost.Width = metrics.PanelWidth;
		PanelHost.Height = isSheet ? metrics.SheetHeight : double.NaN;
		PanelHost.HorizontalAlignment = isSheet ? HorizontalAlignment.Stretch : HorizontalAlignment.Right;
		PanelHost.VerticalAlignment = isSheet ? VerticalAlignment.Bottom : VerticalAlignment.Stretch;
		PanelHost.CornerRadius = isSheet ? new CornerRadius(20, 20, 0, 0) : new CornerRadius(12, 0, 0, 12);
		Headline.FontSize = metrics.Size == StageSizeClass.Narrow ? 22 : 26;
		PanelHost.Margin = new Thickness(0, isSheet || !inTitleBar ? 0 : titleBarHeight, 0, 0);
		Stage.ContentInset = metrics.ContentInset(_topBarBottom);
	}

	// Title bar buttons sit on the photo, so they follow the event's text.
	private void OnTextThemeChanged()
	{
		if (!_isShown)
		{
			return;
		}

		_messenger.Send(TitleBarThemeOverrideMessage.Following(Stage.TextElementTheme));
	}
}

public abstract partial class GetProViewBase : PageBase<GetProViewModel>
{
}
