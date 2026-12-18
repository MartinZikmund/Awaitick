using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.Data;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Navigation;
using Awaitick.Services.Store;

namespace Awaitick.ViewModels;

/// <summary>
/// Shows the event that was showing, drawn in the Pro layouts, and sells Pro. The event is a copy; nothing is saved.
/// </summary>
public partial class GetProViewModel : PageViewModel, ICanLeave
{
	private static readonly CountdownLayout[] ProLayouts = [CountdownLayout.Cards, CountdownLayout.Rings, CountdownLayout.Sleeps];

	private readonly IStoreService _storeService;
	private readonly IDataService _dataService;
	private readonly IStringLocalizer _localizer;
	private readonly TimeProvider _timeProvider;
	private EventCountdown? _event;
	private string? _price;
	private bool _isChosen;
	private bool _isBuying;

	public GetProViewModel(
		INavigationService navigationService,
		IStoreService storeService,
		IDataService dataService,
		IStringLocalizer localizer,
		TimeProvider timeProvider) : base(navigationService)
	{
		_storeService = storeService;
		_dataService = dataService;
		_localizer = localizer;
		_timeProvider = timeProvider;
		Title = localizer.GetString("FluentAwaitickPro");
	}

	/// <param name="EventId">The event that was showing; null (or one that is gone) means Christmas.</param>
	/// <param name="Draft">A copy of the event as it is being edited, shown instead of the saved one.</param>
	public sealed record NavigationModel(string? EventId, EventCountdown? Draft = null);

	/// <summary>
	/// How long the thank-you stays before going back.
	/// </summary>
	public TimeSpan ThankYouTime { get; set; } = TimeSpan.FromSeconds(3);

	internal Func<TimeSpan, Task> Wait { get; set; } = Task.Delay;

	[ObservableProperty]
	public partial CountdownViewModel? Preview { get; private set; }

	[ObservableProperty]
	public partial CountdownLayout PreviewLayout { get; private set; } = ProLayouts[0];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowsBuyButton), nameof(ThankYouText))]
	public partial bool HasPro { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ThankYouText))]
	public partial bool JustBought { get; private set; }

	public string BuyText => _price is null
		? _localizer.GetString("GetPro")
		: string.Format(_localizer.GetString("GetPro_ForPrice"), _price);

	public bool ShowsBuyButton => !HasPro;

	public string ThankYouText => _localizer.GetString(JustBought ? "GetPro_ThankYou" : "GetPro_AlreadyPro");

	public override void ViewNavigatedTo(object? parameter) => _ = LoadSafelyAsync(parameter as NavigationModel);

	public async Task LoadAsync(NavigationModel? model)
	{
		_event = await FindEventAsync(model?.EventId, model?.Draft);
		_isChosen = false;
		JustBought = false;
		ShowPreview(ProLayouts[0]);

		HasPro = await _storeService.HasProAsync();
		_price = await _storeService.GetPriceAsync();
		OnPropertyChanged(nameof(BuyText));
	}

	/// <summary>
	/// Back is ignored while buying and during the thank-you, which goes back by itself.
	/// </summary>
	public override void GoBack()
	{
		if (!_isBuying)
		{
			base.GoBack();
		}
	}

	// A purchase in progress keeps the page.
	public Task<bool> CanLeaveAsync() => Task.FromResult(!_isBuying);

	/// <summary>
	/// The next Pro layout, until one has been chosen by hand.
	/// </summary>
	public void AdvancePreview()
	{
		if (!_isChosen)
		{
			ShowPreview(ProLayouts[(Array.IndexOf(ProLayouts, PreviewLayout) + 1) % ProLayouts.Length]);
		}
	}

	[RelayCommand]
	private void SelectPreview(CountdownLayout layout)
	{
		_isChosen = true;
		ShowPreview(layout);
	}

	[RelayCommand]
	private async Task GetProAsync()
	{
		_isBuying = true;
		try
		{
			if (!await _storeService.TryPurchaseProAsync())
			{
				return;
			}

			JustBought = true;
			HasPro = true;
			await Wait(ThankYouTime);
			NavigationService.GoBack();
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "The purchase of Pro failed.");
		}
		finally
		{
			_isBuying = false;
		}
	}

	private async Task LoadSafelyAsync(NavigationModel? model)
	{
		try
		{
			await LoadAsync(model);
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to load the Get Pro page.");
		}
	}

	private async Task<EventCountdown> FindEventAsync(string? id, EventCountdown? draft)
	{
		var now = _timeProvider.GetLocalNow();
		var shown = draft ?? (id is not null ? await _dataService.GetCountdownAsync(id) : null);
		if (shown is not null && (shown.IsRecurring || shown.TargetDateTime > now))
		{
			return shown;
		}

		return Christmas(now) is { } christmas && christmas.TargetDateTime > now ? christmas : Christmas(now.AddDays(1));
	}

	private EventCountdown Christmas(DateTimeOffset now) =>
		EventPresets.GetByKey("Christmas")!.CreateCore(
			_localizer.GetString("EventPreset_Christmas_Name"),
			_localizer.GetString("EventCountdown_Christmas_CelebrationMessage"),
			repeating: true,
			now: now);

	private void ShowPreview(CountdownLayout layout)
	{
		if (_event is null)
		{
			return;
		}

		var model = _event.Copy();
		model.Layout = layout;
		PreviewLayout = layout;
		if (Preview is null)
		{
			Preview = new CountdownViewModel(model, null);
		}
		else
		{
			Preview.UpdateModel(model);
		}
	}
}
