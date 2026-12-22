using System.Collections.ObjectModel;
using System.Globalization;
using Awaitick.Core.Configuration;
using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.Countdowns;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.DeepLink;
using Awaitick.Core.Services.Home;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.Settings;
using Awaitick.Services.Navigation;
using Awaitick.Services.Store;
using Awaitick.ViewModels;
using CommunityToolkit.Mvvm.Messaging;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// The home page: one event full size, the others in previews or dots, in the chosen order.
/// </summary>
public partial class MainViewModel : PageViewModel
{
	private readonly IDataService _dataService;
	private readonly ICountdownsManager _countdownsManager;
	private readonly ShownEventNotifications _shownEventNotifications;
	private readonly IDeepLinkService _deepLinkService;
	private readonly INavigationService _navigationService;
	private readonly IMessenger _messenger;
	private readonly IAppPreferences _appPreferences;
	private readonly ICountdownRolloverService _rolloverService;
	private readonly IStoreService _storeService;
	private readonly TimeProvider _timeProvider;
	private readonly EventDeck _deck = new();

	private bool _isShown;
	private string? _pendingShowId;

	public MainViewModel(
		IDataService dataService,
		ICountdownsManager countdownsManager,
		ShownEventNotifications shownEventNotifications,
		IDeepLinkService deepLinkService,
		INavigationService navigationService,
		IMessenger messenger,
		IAppPreferences appPreferences,
		ICountdownRolloverService rolloverService,
		IStoreService storeService,
		TimeProvider timeProvider) :
		base(navigationService)
	{
		_dataService = dataService;
		_countdownsManager = countdownsManager;
		_shownEventNotifications = shownEventNotifications;
		_deepLinkService = deepLinkService;
		_navigationService = navigationService;
		_messenger = messenger;
		_appPreferences = appPreferences;
		_rolloverService = rolloverService;
		_storeService = storeService;
		_timeProvider = timeProvider;
		Sort = new EventSort(appPreferences.SortKey, appPreferences.SortKey != EventSortKey.MyOrder && appPreferences.SortDescending);

		_messenger.Register<MainViewModel, CountdownDeletedMessage>(this, static (viewModel, message) => viewModel.OnDeleted(message.Id));
		_messenger.Register<MainViewModel, CountdownUpdatedMessage>(this, static (viewModel, message) => _ = viewModel.OnUpdatedAsync(message.Id));
		_messenger.Register<MainViewModel, CountdownAddedMessage>(this, static (viewModel, message) => _ = viewModel.OnAddedAsync(message.Id));
		_messenger.Register<MainViewModel, DeepLinkReceivedMessage>(this, static (viewModel, _) => viewModel.OnDeepLink());
		_messenger.Register<MainViewModel, ShowCountdownMessage>(this, static (viewModel, message) => viewModel.ShowWhenLoaded(message.Id));
	}

	public ObservableCollection<CountdownViewModel> Events { get; } = new();

	public HomeModeController Home { get; } = new();

	[ObservableProperty]
	public partial CountdownViewModel? Current { get; private set; }

	[ObservableProperty]
	public partial bool IsLoaded { get; private set; }

	[ObservableProperty]
	public partial EventSort Sort { get; private set; }

	[ObservableProperty]
	public partial bool HasProLicense { get; set; } = true;

	[ObservableProperty]
	public partial bool IsFullScreen { get; set; }

	public bool HasEvents => Events.Count > 0;

	public bool HasSeveralEvents => Events.Count > 1;

	public bool IsEmpty => IsLoaded && Events.Count == 0;

	public override void ViewNavigatedTo(object? parameter)
	{
		_isShown = true;
		_ = LoadAsync();
	}

	public override void ViewNavigatedFrom()
	{
		_isShown = false;
		IsFullScreen = false;
		_shownEventNotifications.Show(null);
	}

	/// <summary>
	/// Escape and the system back button: leave full screen, then go back to the previews.
	/// </summary>
	public bool TryHandleBack()
	{
		if (IsFullScreen)
		{
			IsFullScreen = false;
			return true;
		}

		return Home.GoBack();
	}

	/// <summary>
	/// Called every second: the shown event, and the previews only while they are seen.
	/// </summary>
	public void Tick(bool previewsAreSeen)
	{
		if (!previewsAreSeen)
		{
			Current?.UpdateBindings();
			return;
		}

		foreach (var countdown in Events)
		{
			countdown.UpdateBindings();
		}
	}

	public async Task MoveEventAsync(string id, int newIndex)
	{
		var countdown = Events.FirstOrDefault(e => e.Id == id);
		if (countdown is null)
		{
			return;
		}

		var target = Math.Clamp(newIndex, 0, Events.Count - 1);
		var index = Events.IndexOf(countdown);
		if (index != target)
		{
			Events.Move(index, target);
		}

		var ids = Events.Select(e => e.Id).ToList();
		for (var position = 0; position < Events.Count; position++)
		{
			Events[position].Model.MyOrder = position;
		}

		SaveSort(new EventSort(EventSortKey.MyOrder, false));
		_deck.Load(Events.Select(e => e.Id));
		RefreshMoveCommands();

		try
		{
			// Only the order is written: an edit or a rollover saved meanwhile stays, and notifications stay as they are.
			await _dataService.UpdateMyOrderAsync(ids);
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to save the order of the events.");
		}
	}

	private async Task LoadAsync()
	{
		try
		{
			try
			{
				await _rolloverService.RollOverAllAsync();
			}
			catch (Exception ex)
			{
				this.Log().LogError(ex, "Failed to roll over repeating countdowns.");
			}

			var models = await _dataService.GetCountdownsAsync();
			var wasLoaded = IsLoaded;
			var known = Events.Select(e => e.Id).ToHashSet();
			Arrange(models);

			_ = RefreshProAsync();

			var pending = _deepLinkService.ConsumePendingNavigation();
			var added = wasLoaded ? Events.FirstOrDefault(e => !known.Contains(e.Id)) : null;
			if (pending is not null && _deck.Select(pending))
			{
				Home.ShowEventOnly();
			}
			else if (_pendingShowId is not null)
			{
				_deck.Select(_pendingShowId);
			}
			else if (added is not null)
			{
				_deck.Select(added.Id);
			}

			_pendingShowId = null;
			IsLoaded = true;
			OnPropertyChanged(nameof(IsEmpty));
			ShowCurrent();
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to load the events.");
		}
	}

	private async Task RefreshProAsync() => HasProLicense = await _storeService.HasProOrNotAsync();

	// Puts the events in the chosen order, reusing view models so the previews keep their pictures.
	private void Arrange(IEnumerable<EventCountdown> models)
	{
		var existing = Events.ToDictionary(e => e.Id);
		var ordered = EventSorter.Sort(models, Sort, _timeProvider.GetLocalNow(), _timeProvider.LocalTimeZone, CultureInfo.CurrentCulture)
			.Select(model => existing.TryGetValue(model.Id, out var known) ? Refreshed(known, model) : new CountdownViewModel(model, _countdownsManager))
			.ToList();

		for (var index = 0; index < ordered.Count; index++)
		{
			var current = Events.IndexOf(ordered[index]);
			if (current < 0)
			{
				Events.Insert(index, ordered[index]);
			}
			else if (current != index)
			{
				Events.Move(current, index);
			}
		}

		while (Events.Count > ordered.Count)
		{
			Events.RemoveAt(Events.Count - 1);
		}

		_deck.Load(Events.Select(e => e.Id));
		Home.EventCount = Events.Count;
		OnPropertyChanged(nameof(HasEvents));
		OnPropertyChanged(nameof(HasSeveralEvents));
		OnPropertyChanged(nameof(IsEmpty));
		RefreshMoveCommands();
		ShowCurrent();
	}

	private static CountdownViewModel Refreshed(CountdownViewModel countdown, EventCountdown model)
	{
		if (!ReferenceEquals(countdown.Model, model))
		{
			countdown.UpdateModel(model);
		}

		return countdown;
	}

	private void ShowCurrent()
	{
		var current = Events.FirstOrDefault(e => e.Id == _deck.CurrentId);
		Current = current;
		if (_isShown && IsLoaded)
		{
			_shownEventNotifications.Show(current?.Model);
		}
	}

	private void OnDeleted(string id)
	{
		if (Events.FirstOrDefault(e => e.Id == id) is { } countdown)
		{
			Arrange(Events.Where(e => e != countdown).Select(e => e.Model).ToList());
		}
	}

	private async Task OnUpdatedAsync(string id)
	{
		try
		{
			var countdown = Events.FirstOrDefault(e => e.Id == id);
			if (countdown is null || await _dataService.GetCountdownAsync(id) is not { } fresh)
			{
				return;
			}

			countdown.UpdateModel(fresh);
			Arrange(Events.Select(e => e.Model).ToList());
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to refresh countdown {CountdownId} after an update.", id);
		}
	}

	private async Task OnAddedAsync(string id)
	{
		try
		{
			if (!IsLoaded || Events.Any(e => e.Id == id) || await _dataService.GetCountdownAsync(id) is not { } model)
			{
				return;
			}

			// The list may have changed while the event was read.
			if (Events.Any(e => e.Id == id))
			{
				return;
			}

			Arrange(Events.Select(e => e.Model).Append(model).ToList());
			Show(id);
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to add countdown {CountdownId} to the list.", id);
		}
	}

	private void OnDeepLink()
	{
		if (!_isShown)
		{
			_ = ReturnHomeAsync();
			return;
		}

		if (IsLoaded && _deepLinkService.ConsumePendingNavigation() is { } id && Show(id))
		{
			Home.ShowEventOnly();
		}
	}

	// Back on the home page, loading picks the event up. If the page being left stays, the id stays pending.
	private async Task ReturnHomeAsync()
	{
		try
		{
			await _navigationService.ReturnToAsync<MainViewModel>();
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to go back to the home page for a notification.");
		}
	}

	private void ShowWhenLoaded(string id)
	{
		if (IsLoaded)
		{
			Show(id);
		}
		else
		{
			_pendingShowId = id;
		}
	}

	private bool Show(string id)
	{
		if (!_deck.Select(id))
		{
			return false;
		}

		ShowCurrent();
		return true;
	}

	private void SaveSort(EventSort sort)
	{
		Sort = sort;
		_appPreferences.SortKey = sort.Key;
		_appPreferences.SortDescending = sort.Descending;
	}

	private void RefreshMoveCommands()
	{
		MoveEarlierCommand.NotifyCanExecuteChanged();
		MoveLaterCommand.NotifyCanExecuteChanged();
	}

	partial void OnIsFullScreenChanged(bool value) => _messenger.Send(new FullScreenChangedMessage(value));

	[RelayCommand]
	private void Next()
	{
		_deck.Next();
		ShowCurrent();
	}

	[RelayCommand]
	private void Previous()
	{
		_deck.Previous();
		ShowCurrent();
	}

	[RelayCommand]
	private void Select(CountdownViewModel? countdown)
	{
		if (countdown is not null)
		{
			Show(countdown.Id);
		}
	}

	[RelayCommand]
	private void SetSort(EventSort sort)
	{
		if (sort == Sort)
		{
			return;
		}

		SaveSort(sort);
		Arrange(Events.Select(e => e.Model).ToList());
	}

	[RelayCommand(CanExecute = nameof(CanMoveEarlier))]
	private Task MoveEarlierAsync(CountdownViewModel? countdown) =>
		countdown is null ? Task.CompletedTask : MoveEventAsync(countdown.Id, Events.IndexOf(countdown) - 1);

	private bool CanMoveEarlier(CountdownViewModel? countdown) => countdown is not null && Events.IndexOf(countdown) > 0;

	[RelayCommand(CanExecute = nameof(CanMoveLater))]
	private Task MoveLaterAsync(CountdownViewModel? countdown) =>
		countdown is null ? Task.CompletedTask : MoveEventAsync(countdown.Id, Events.IndexOf(countdown) + 1);

	private bool CanMoveLater(CountdownViewModel? countdown) => countdown is not null && Events.IndexOf(countdown) is >= 0 and var index && index < Events.Count - 1;

	[RelayCommand]
	private void ToggleFullScreen() => IsFullScreen = !IsFullScreen;

	[RelayCommand]
	private async Task AddAsync()
	{
		if (await CanStartNewEventAsync())
		{
			_navigationService.Navigate<NewCountdownViewModel>();
		}
	}

	[RelayCommand]
	private async Task PickIdeaAsync(WelcomeIdea? idea)
	{
		if (idea is not null && await CanStartNewEventAsync())
		{
			// Ideas without a date open on When, where the date is picked.
			_navigationService.Navigate<CountdownEditorViewModel>(
				CountdownEditorViewModel.NavigationModel.CreateAddFromPreset(idea.Preset.Key, idea.Date is null ? EditorPanel.When : null));
		}
	}

	// Without Pro the free limit sends people to the Pro page instead. The Store is asked, not the last answer.
	private async Task<bool> CanStartNewEventAsync()
	{
		HasProLicense = await _storeService.HasProOrNotAsync();
		if (!HasProLicense && Events.Count >= FreeTierLimits.MaxCountdowns)
		{
			_navigationService.Navigate<GetProViewModel>(new GetProViewModel.NavigationModel(Current?.Id));
			return false;
		}

		return true;
	}

	[RelayCommand]
	private void GoToAllEvents() => _navigationService.Navigate<AllEventsViewModel>();

	[RelayCommand]
	private void GoToGetPro() => _navigationService.Navigate<GetProViewModel>(new GetProViewModel.NavigationModel(Current?.Id));

	[RelayCommand]
	private void GoToSettings() => _navigationService.Navigate<SettingsViewModel>();
}
