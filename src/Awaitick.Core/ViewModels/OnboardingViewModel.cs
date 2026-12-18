using System.Collections.ObjectModel;
using Awaitick.Core.Configuration;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.EventCountdownManager;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.Settings;
using Awaitick.Services.Navigation;
using Awaitick.Services.Store;

namespace Awaitick.Core.ViewModels;

public partial class OnboardingViewModel : PageViewModel
{
	private const int LastStep = 2;

	private readonly IAppPreferences _appPreferences;
	private readonly ICountdownsDataService _dataService;
	private readonly IDataService _existingEvents;
	private readonly IStoreService _storeService;
	private readonly INotificationPermissionService _permissionService;
	private readonly IStringLocalizer _localizer;
	private readonly TimeProvider _timeProvider;
	private readonly List<NewEventChoice> _picked = new();
	private int _room = FreeTierLimits.MaxCountdowns;
	private int _saved;
	private bool _isFinished;
	private bool _isAnswering;

	public OnboardingViewModel(
		INavigationService navigationService,
		IAppPreferences appPreferences,
		ICountdownsDataService dataService,
		IDataService existingEvents,
		IStoreService storeService,
		INotificationPermissionService permissionService,
		IStringLocalizer localizer,
		TimeProvider timeProvider) : base(navigationService)
	{
		_appPreferences = appPreferences;
		_dataService = dataService;
		_existingEvents = existingEvents;
		_storeService = storeService;
		_permissionService = permissionService;
		_localizer = localizer;
		_timeProvider = timeProvider;
	}

	/// <summary>
	/// The presets to pick from, soonest first.
	/// </summary>
	public ObservableCollection<NewEventChoice> Choices { get; } = new();

	public IReadOnlyList<NewEventChoice> Picked => _picked;

	public bool CanPickMore => _picked.Count < _room;

	public string ContinueText => _picked.Count == 0
		? _localizer.GetString("Onboarding_Continue")
		: string.Format(_localizer.GetString("Onboarding_ContinueWith"), _picked.Count);

	public string PickHint => _localizer.GetString(CanPickMore ? "Onboarding_PickHint" : "Onboarding_PickLimit");

	/// <summary>
	/// The photo behind the step; on the second it follows the last pick.
	/// </summary>
	public Uri Photo => Step switch
	{
		0 => PhotoOf("NewYearsEve"),
		1 => _picked.Count > 0 ? _picked[^1].Preset.BackgroundImageUri : PhotoOf("Beach"),
		_ => PhotoOf("Concert"),
	};

	[ObservableProperty]
	public partial int Step { get; set; }

	partial void OnStepChanged(int value) => OnPropertyChanged(nameof(Photo));

	public override void ViewNavigatedTo(object? parameter) => _ = LoadAsync();

	/// <summary>
	/// Reads how many events there already are: without Pro, they use up the free limit.
	/// </summary>
	public async Task LoadAsync()
	{
		Choices.Clear();
		foreach (var choice in NewEventChoice.SoonestFirst(EventPresets.Presets, _timeProvider))
		{
			Choices.Add(choice);
		}

		_room = await _storeService.HasProAsync()
			? int.MaxValue
			: Math.Max(0, FreeTierLimits.MaxCountdowns - (await _existingEvents.GetCountdownsAsync()).Count);
		OnPropertyChanged(nameof(CanPickMore));
		OnPropertyChanged(nameof(PickHint));
	}

	/// <returns>False on the first step, where going back is up to the platform.</returns>
	public bool TryGoBackOneStep()
	{
		if (Step == 0)
		{
			return false;
		}

		Step--;
		return true;
	}

	[RelayCommand]
	private void Next()
	{
		if (Step < LastStep)
		{
			Step++;
		}
	}

	[RelayCommand]
	private void TogglePick(NewEventChoice? choice)
	{
		if (choice is null)
		{
			return;
		}

		if (!_picked.Remove(choice))
		{
			if (!CanPickMore)
			{
				return;
			}

			_picked.Add(choice);
		}

		OnPropertyChanged(nameof(Picked));
		OnPropertyChanged(nameof(CanPickMore));
		OnPropertyChanged(nameof(ContinueText));
		OnPropertyChanged(nameof(PickHint));
		OnPropertyChanged(nameof(Photo));
	}

	private bool CanAnswer() => !_isAnswering;

	[RelayCommand(CanExecute = nameof(CanAnswer))]
	private async Task AllowNotificationsAsync()
	{
		SetAnswering(true);
		try
		{
			_appPreferences.NotificationsEnabled = await _permissionService.RequestPermissionAsync();
		}
		finally
		{
			SetAnswering(false);
		}

		await FinishAsync();
	}

	[RelayCommand(CanExecute = nameof(CanAnswer))]
	private async Task NotNowAsync()
	{
		_appPreferences.NotificationsEnabled = false;
		await FinishAsync();
	}

	[RelayCommand(CanExecute = nameof(CanAnswer))]
	private Task SkipAsync() => FinishAsync();

	private void SetAnswering(bool isAnswering)
	{
		_isAnswering = isAnswering;
		AllowNotificationsCommand.NotifyCanExecuteChanged();
		NotNowCommand.NotifyCanExecuteChanged();
		SkipCommand.NotifyCanExecuteChanged();
	}

	private async Task FinishAsync()
	{
		if (_isFinished)
		{
			return;
		}

		_isFinished = true;
		try
		{
			_appPreferences.FirstStart = false;
			foreach (var choice in _picked.Take(_room).Skip(_saved))
			{
				var key = choice.Preset.Key;
				var countdown = choice.Preset.CreateCore(
					_localizer.GetString($"EventPreset_{key}_Name"),
					_localizer.GetString($"EventCountdown_{key}_CelebrationMessage"),
					now: _timeProvider.GetLocalNow());
				await _dataService.AddCountdownAsync(countdown);
				_saved++;
			}
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to save the events picked on the first start.");
			_isFinished = false;
			return;
		}

		NavigationService.Navigate<MainViewModel>();
		NavigationService.ClearBackStack();
	}

	private static Uri PhotoOf(string name) => new($"ms-appx:///Assets/EventBackgrounds/{name}.jpg");
}
