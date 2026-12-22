using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Awaitick.Core.DefaultData;
using Awaitick.Core.Configuration;
using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Presets;
using Awaitick.Core.Services;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.Display;
using Awaitick.Core.Services.EventCountdownManager;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Services.Settings;
using Awaitick.Dialogs;
using Awaitick.Services.Dialogs;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;
using Awaitick.Services.Store;
using Awaitick.ViewModels;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.WinUI.Helpers;
using Microsoft.UI;
using MZikmund.Services.Dialogs;
using MZikmund.Toolkit.WinUI.Infrastructure;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// Edits one event on its own photo, one panel at a time.
/// </summary>
public partial class CountdownEditorViewModel : PageViewModel, ICanLeave
{
	// Changing any of these redraws the preview.
	private static readonly HashSet<string> EditableProperties =
	[
		nameof(Name), nameof(Date), nameof(Time), nameof(CelebrationMessage), nameof(BackgroundImageUri), nameof(BackgroundColor),
		nameof(TextTheme), nameof(BackgroundImageOpacityPercent), nameof(BackgroundImageVerticalPosition),
		nameof(Layout), nameof(Font), nameof(Movement), nameof(Effect),
	];

	private readonly ICountdownsDataService _eventCountdownManager;
	private readonly IImagePickerService _imagePickerService;
	private readonly IDataService _dataService;
	private readonly IDialogService _dialogService;
	private readonly IStoreService _storeService;
	private readonly IStringLocalizer _localizationService;
	private readonly INavigationService _navigationService;
	private readonly IDefaultBackgrounds _defaultBackgrounds;
	private readonly IXamlRootProvider _xamlRootProvider;
	private readonly INotificationPermissionService _notificationPermissionService;
	private readonly IAppPreferences _appPreferences;
	private readonly IScheduledNotificationService _scheduledNotificationService;
	private readonly IMessenger _messenger;
	private readonly RecurrenceSummaryFormatter _recurrenceSummaryFormatter;
	private readonly TimeProvider _timeProvider;
	private EventCountdown? _editedEventCountdown;
	private NavigationModel? _loadedFrom;
	private EditorSnapshot? _original;
	private bool _isLoading;
	private CancellationTokenSource? _tryingCelebration;

	public CountdownEditorViewModel(
		ICountdownsDataService eventCountdownManager,
		IImagePickerService imagePickerService,
		IDataService dataService,
		IDialogService dialogService,
		IStoreService storeService,
		IStringLocalizer localizationService,
		INavigationService navigationService,
		IDefaultBackgrounds defaultBackgrounds,
		IXamlRootProvider xamlRootProvider,
		INotificationPermissionService notificationPermissionService,
		IAppPreferences appPreferences,
		IScheduledNotificationService scheduledNotificationService,
		IMessenger messenger,
		RecurrenceEditorViewModel recurrence,
		RecurrenceSummaryFormatter recurrenceSummaryFormatter,
		TimeProvider timeProvider) :
		base(navigationService)
	{
		_eventCountdownManager = eventCountdownManager ?? throw new ArgumentNullException(nameof(eventCountdownManager));
		_imagePickerService = imagePickerService ?? throw new ArgumentNullException(nameof(imagePickerService));
		_dataService = dataService ?? throw new ArgumentNullException(nameof(dataService));
		_dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
		_storeService = storeService ?? throw new ArgumentNullException(nameof(storeService));
		_localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
		_navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
		_defaultBackgrounds = defaultBackgrounds ?? throw new ArgumentNullException(nameof(defaultBackgrounds));
		_xamlRootProvider = xamlRootProvider ?? throw new ArgumentNullException(nameof(xamlRootProvider));
		_notificationPermissionService = notificationPermissionService ?? throw new ArgumentNullException(nameof(notificationPermissionService));
		_appPreferences = appPreferences ?? throw new ArgumentNullException(nameof(appPreferences));
		_scheduledNotificationService = scheduledNotificationService ?? throw new ArgumentNullException(nameof(scheduledNotificationService));
		_messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
		_recurrenceSummaryFormatter = recurrenceSummaryFormatter ?? throw new ArgumentNullException(nameof(recurrenceSummaryFormatter));
		_timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
		Recurrence = recurrence ?? throw new ArgumentNullException(nameof(recurrence));
		Recurrence.ProRequired += OnRecurrenceProRequired;
		Recurrence.CustomRequested += OnCustomRecurrenceRequested;
		Recurrence.PropertyChanged += OnRecurrencePropertyChanged;
	}

	public ICountdownEditorViewService? View { get; set; }

	/// <summary>
	/// Try it was pressed: the preview shows the celebration, and its effect should play.
	/// </summary>
	public event EventHandler? CelebrationTried;

	/// <summary>
	/// The Repeat and "Show celebration for" settings.
	/// </summary>
	public RecurrenceEditorViewModel Recurrence { get; }

	public string RepeatDescription => Recurrence.IsRepeating && Recurrence.Summary.Length > 0
		? Recurrence.Summary
		: _localizationService.GetString("RepeatDescription");

	/// <summary>
	/// The event as it would be saved, drawn by the stage. The same instance for the whole edit.
	/// </summary>
	[ObservableProperty]
	public partial CountdownViewModel? Preview { get; private set; }

	[ObservableProperty]
	public partial EditorPanel? OpenPanel { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsPreviewingProLayout))]
	public partial bool HasProLicense { get; set; }

	[ObservableProperty]
	public partial DefaultBackground? SelectedDefaultBackground { get; set; }

	[ObservableProperty]
	public partial EditorMode Mode { get; private set; } = EditorMode.Add;

	[ObservableProperty]
	public partial TextTheme TextTheme { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsBackgroundImageSet))]
	public partial Uri? BackgroundImageUri { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsBackgroundColorSet))]
	public partial Color BackgroundColor { get; set; }

	[ObservableProperty]
	public partial double BackgroundImageOpacityPercent { get; set; }

	[ObservableProperty]
	public partial double BackgroundImageVerticalPosition { get; set; } = 0.5;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(DefaultCelebrationMessage))]
	public partial string Name { get; set; } = "";

	[ObservableProperty]
	public partial DateTimeOffset Date { get; set; }

	[ObservableProperty]
	public partial TimeSpan Time { get; set; }

	[ObservableProperty]
	public partial string CelebrationMessage { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsPreviewingProLayout))]
	public partial CountdownLayout Layout { get; set; }

	[ObservableProperty]
	public partial CountdownFont Font { get; set; }

	[ObservableProperty]
	public partial PhotoMovement Movement { get; set; }

	[ObservableProperty]
	public partial CelebrationEffect Effect { get; set; }

	/// <summary>
	/// A free user is trying a Pro layout: Done keeps the previous one.
	/// </summary>
	public bool IsPreviewingProLayout
	{
		get
		{
			var chosen = LayoutKey();
			return LayoutAccess.KeyToSave(chosen, _editedEventCountdown?.LayoutKey, HasProLicense) != chosen;
		}
	}

	/// <summary>
	/// Something differs from what was loaded.
	/// </summary>
	public bool HasChanges => _original is not null && Snapshot() != _original;

	public bool IsBackgroundImageSet => BackgroundImageUri is not null;

	public bool IsBackgroundColorSet => BackgroundColor.A != 0;

	public ObservableCollection<DefaultBackground> DefaultBackgrounds { get; } = new();

	public string DefaultCelebrationMessage => string.Format(CultureInfo.CurrentCulture, _localizationService.GetString("DefaultCelebration"), Name);

	public override async void ViewNavigatedTo(object? parameter)
	{
		if (parameter is not NavigationModel navigationModel)
		{
			throw new ArgumentException("Parameter must be CountdownEditorViewModel.NavigationModel.", nameof(parameter));
		}

		try
		{
			await LoadAsync(navigationModel);
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to load the editor.");
		}
	}

	/// <summary>
	/// Coming back to the same navigation (from Get Pro) keeps the edit and only checks Pro again.
	/// </summary>
	internal async Task LoadAsync(NavigationModel navigationModel)
	{
		if (ReferenceEquals(navigationModel, _loadedFrom) && _original is not null)
		{
			HasProLicense = await _storeService.HasProOrNotAsync();
			Recurrence.HasProLicense = HasProLicense;
			return;
		}

		_loadedFrom = navigationModel;
		_original = null;
		_editedEventCountdown = null;
		Preview = null;
		OpenPanel = null;

		// A page kept from the last edit shows nothing of that event while this one loads.
		Name = "";
		CelebrationMessage = "";
		BackgroundImageUri = null;
		Mode = navigationModel.Mode;
		HasProLicense = await _storeService.HasProOrNotAsync();

		var backgrounds = await _defaultBackgrounds.GetDefaultBackgroundsAsync();
		DefaultBackgrounds.Clear();
		for (var index = 0; index < backgrounds.Length; index++)
		{
			backgrounds[index].Name = string.Format(CultureInfo.CurrentCulture, _localizationService.GetString("Editor_PhotoNumbered"), index + 1, backgrounds.Length);
			DefaultBackgrounds.Add(backgrounds[index]);
		}

		_editedEventCountdown = Mode == EditorMode.Edit ? await _dataService.GetCountdownAsync(navigationModel.Id) : CreateNew(navigationModel);
		if (_editedEventCountdown is null)
		{
			_navigationService.GoBack();
			return;
		}

		Title = _localizationService.GetString(Mode == EditorMode.Edit ? "EditEvent" : "AddEvent");
		_isLoading = true;
		try
		{
			Load(_editedEventCountdown);
			Recurrence.Load(_editedEventCountdown, HasProLicense);
		}
		finally
		{
			_isLoading = false;
		}

		UpdatePreview();
		_original = Snapshot();
		OnPropertyChanged(nameof(IsPreviewingProLayout));
		OpenPanel = navigationModel.OpenPanel;
	}

	private EventCountdown CreateNew(NavigationModel navigationModel)
	{
		if (!string.IsNullOrEmpty(navigationModel.PresetKey) && EventPresets.GetByKey(navigationModel.PresetKey) is { } preset)
		{
			// Repeating is Pro; with it, a holiday from the list comes back every year by default.
			var fromPreset = preset.Create(repeating: HasProLicense);
			fromPreset.Id = Guid.NewGuid().ToString();
			return fromPreset;
		}

		// Tomorrow at this minute, as the editor always started: the wall clock, so a clock change in between does not move it.
		var now = _timeProvider.GetLocalNow();
		var tomorrow = DateTime.SpecifyKind(now.Date.AddDays(1).Add(new TimeSpan(now.Hour, now.Minute, 0)), DateTimeKind.Unspecified);
		EventCountdown countdown = new()
		{
			Id = Guid.NewGuid().ToString(),
			Name = "",
			CelebrationMessage = "",
			TargetDateTime = new DateTimeOffset(tomorrow, _timeProvider.LocalTimeZone.GetUtcOffset(tomorrow)),
		};
		EventCountdown.ApplyNewEventLook(countdown);
		return countdown;
	}

	private void Load(EventCountdown countdown)
	{
		var target = TimeZoneInfo.ConvertTime(countdown.TargetDateTime, _timeProvider.LocalTimeZone);
		Name = countdown.Name ?? "";
		Date = target.Date;
		Time = new TimeSpan(target.Hour, target.Minute, 0);
		CelebrationMessage = countdown.CelebrationMessage ?? "";
		BackgroundImageUri = countdown.BackgroundImageUri;
		BackgroundColor = ColorHelper.ToColor(countdown.BackgroundColor);
		TextTheme = countdown.TextTheme;
		BackgroundImageOpacityPercent = countdown.BackgroundImageOpacity * 100;
		BackgroundImageVerticalPosition = countdown.BackgroundImageVerticalPosition;
		Layout = countdown.Layout;
		Font = countdown.Font;
		Movement = countdown.Movement;
		Effect = countdown.Effect;
		SelectedDefaultBackground = DefaultBackgrounds.FirstOrDefault(x => x.BackgroundUri == BackgroundImageUri);
	}

	protected override void OnPropertyChanged(PropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.PropertyName is { } name && EditableProperties.Contains(name))
		{
			UpdatePreview();
		}
	}

	partial void OnSelectedDefaultBackgroundChanged(DefaultBackground? value)
	{
		if (value is not null)
		{
			BackgroundImageUri = value.BackgroundUri;
		}
	}

	partial void OnDateChanged(DateTimeOffset value) => Recurrence.SetStart(value, Time);

	partial void OnTimeChanged(TimeSpan value) => Recurrence.SetStart(Date, value);

	// Every repeat setting shows on the stage: its date, its summary and how long it celebrates.
	private void OnRecurrencePropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName is nameof(RecurrenceEditorViewModel.Summary) or nameof(RecurrenceEditorViewModel.IsRepeating))
		{
			OnPropertyChanged(nameof(RepeatDescription));
		}

		UpdatePreview();
	}

	[RelayCommand]
	private void TogglePanel(EditorPanel panel) => OpenPanel = OpenPanel == panel ? null : panel;

	[RelayCommand]
	private void PickTomorrow() => PickDay(Today().AddDays(1));

	[RelayCommand]
	private void PickInAWeek() => PickDay(Today().AddDays(7));

	[RelayCommand]
	private void PickInAMonth() => PickDay(Today().AddMonths(1));

	private DateTime Today() => _timeProvider.GetLocalNow().Date;

	private void PickDay(DateTime day) => Date = day;

	/// <summary>
	/// System back and Escape: an open panel closes first.
	/// </summary>
	/// <returns>True when a panel was open.</returns>
	public bool TryHandleBack()
	{
		if (OpenPanel is null)
		{
			return false;
		}

		OpenPanel = null;
		return true;
	}

	/// <summary>
	/// Asks before unsaved changes are lost.
	/// </summary>
	public async Task<bool> CanLeaveAsync() => !HasChanges || View is null || await View.ConfirmDiscardAsync();

	[RelayCommand]
	private async Task CancelAsync()
	{
		// Saving leaves by itself.
		if (SaveCommand.IsRunning)
		{
			return;
		}

		if (await CanLeaveAsync())
		{
			_navigationService.GoBack();
		}
	}

	[RelayCommand]
	private async Task PickBackgroundImageAsync()
	{
		if (!HasProLicense)
		{
			await _dialogService.ShowAsync(new ProOnlyFeatureDialog { DescriptionKey = "ProOnlyFeature_OwnPhoto", EventId = _editedEventCountdown?.Id });
			return;
		}

		IsWorking = true;
		try
		{
			if (await _imagePickerService.PickAsync() is { } imageUri)
			{
				SelectedDefaultBackground = null;
				BackgroundImageUri = imageUri;
			}
		}
		finally
		{
			IsWorking = false;
		}
	}

	[RelayCommand]
	private async Task PickBackgroundColorAsync()
	{
		ColorPickerDialog pickerDialog = new()
		{
			XamlRoot = _xamlRootProvider.XamlRoot,
			SelectedColor = IsBackgroundColorSet ? BackgroundColor : new UISettings().GetColorValue(UIColorType.Accent),
		};

		if (await pickerDialog.ShowAsync() == ContentDialogResult.Primary)
		{
			BackgroundColor = pickerDialog.SelectedColor;
		}
	}

	[RelayCommand]
	private void RemoveBackgroundImage()
	{
		SelectedDefaultBackground = null;
		BackgroundImageUri = null;
	}

	[RelayCommand]
	private void RemoveBackgroundColor() => BackgroundColor = Colors.Transparent;

	[RelayCommand]
	private void GetPro() => _navigationService.Navigate<GetProViewModel>(new GetProViewModel.NavigationModel(_editedEventCountdown?.Id, Preview?.Model.Copy()));

	/// <summary>
	/// Shows the celebration on the photo for as long as its effect plays; trying again starts over.
	/// </summary>
	[RelayCommand]
	private void TryCelebration()
	{
		_tryingCelebration?.Cancel();
		CancellationTokenSource trying = new();
		_tryingCelebration = trying;
		UpdatePreview();
		CelebrationTried?.Invoke(this, EventArgs.Empty);
		_ = EndTryAsync(trying);
	}

	private async Task EndTryAsync(CancellationTokenSource trying)
	{
		try
		{
			await Task.Delay(CelebrationPlanner.Length, _timeProvider, trying.Token);
		}
		catch (OperationCanceledException)
		{
			return;
		}
		finally
		{
			trying.Dispose();
		}

		if (_tryingCelebration == trying)
		{
			_tryingCelebration = null;
			UpdatePreview();
		}
	}

	[RelayCommand]
	private async Task SaveAsync()
	{
		if (_editedEventCountdown is null)
		{
			throw new InvalidOperationException("Edited Countdown should be set.");
		}

		if (Mode == EditorMode.Add && await IsAtFreeLimitAsync())
		{
			_navigationService.Navigate<GetProViewModel>(new GetProViewModel.NavigationModel(_editedEventCountdown.Id, Preview?.Model.Copy()));
			return;
		}

		IsWorking = true;
		try
		{
			SetCountdownProperties(_editedEventCountdown, isSaving: true);

			// Request notification permission if notifications are enabled but not yet granted
			if (_appPreferences.NotificationsEnabled && !_scheduledNotificationService.HasPermission)
			{
				await _notificationPermissionService.RequestPermissionWithDialogsAsync();
			}

			if (Mode == EditorMode.Edit)
			{
				await _eventCountdownManager.UpdateCountdownAsync(_editedEventCountdown);
				_messenger.Send(new CountdownUpdatedMessage(_editedEventCountdown.Id));
			}
			else
			{
				await _eventCountdownManager.AddCountdownAsync(_editedEventCountdown);
			}
		}
		finally
		{
			IsWorking = false;
		}

		_original = null;
		_navigationService.GoBack();
	}

	private async Task<bool> IsAtFreeLimitAsync()
	{
		HasProLicense = await _storeService.HasProOrNotAsync();
		Recurrence.HasProLicense = HasProLicense;
		return !HasProLicense && (await _dataService.GetCountdownsAsync()).Count >= FreeTierLimits.MaxCountdowns;
	}

	private async void OnRecurrenceProRequired(object? sender, EventArgs e)
	{
		try
		{
			// Let the list that raised this close before a dialog opens over it.
			await Task.Yield();
			await _dialogService.ShowAsync(new ProOnlyFeatureDialog { DescriptionKey = "ProOnlyFeature_Recurrence", EventId = _editedEventCountdown?.Id });
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to show the Pro dialog.");
		}
	}

	private async void OnCustomRecurrenceRequested(object? sender, EventArgs e)
	{
		try
		{
			await Task.Yield();

			CustomRecurrenceViewModel viewModel = new(_recurrenceSummaryFormatter, _localizationService);
			viewModel.Load(Recurrence.CustomRule, Recurrence.Start);

			CustomRecurrenceDialog dialog = new(viewModel)
			{
				XamlRoot = _xamlRootProvider.XamlRoot,
			};

			if (await dialog.ShowAsync() == ContentDialogResult.Primary)
			{
				Recurrence.ApplyCustomRule(viewModel.ToRule());
			}
			else
			{
				Recurrence.CancelCustom();
			}
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Failed to show the custom repeat dialog.");
			Recurrence.CancelCustom();
		}
	}

	private void UpdatePreview()
	{
		if (_isLoading || _editedEventCountdown is null)
		{
			return;
		}

		EventCountdown preview = new() { Id = _editedEventCountdown.Id };
		SetCountdownProperties(preview, isSaving: false);
		if (_tryingCelebration is not null)
		{
			preview.TargetDateTime = _timeProvider.GetLocalNow().AddSeconds(-1);
		}

		if (Preview is null)
		{
			Preview = new CountdownViewModel(preview, null);
		}
		else
		{
			Preview.UpdateModel(preview);
		}
	}

	private EditorSnapshot Snapshot()
	{
		EventCountdown edited = new();
		SetCountdownProperties(edited, isSaving: false);
		return EditorSnapshot.Of(edited);
	}

	private void SetCountdownProperties(EventCountdown eventCountdown, bool isSaving)
	{
		var loaded = _editedEventCountdown;
		var target = Date.Date + new TimeSpan(Time.Hours, Time.Minutes, 0);
		eventCountdown.Name = Name;
		eventCountdown.TargetDateTime = new DateTimeOffset(target, _timeProvider.LocalTimeZone.GetUtcOffset(target));
		eventCountdown.BackgroundImageUri = BackgroundImageUri;
		eventCountdown.BackgroundColor = BackgroundColor.ToHex();
		eventCountdown.TextTheme = TextTheme;
		eventCountdown.BackgroundImageOpacity = BackgroundImageOpacityPercent / 100;
		eventCountdown.BackgroundImageVerticalPosition = BackgroundImageVerticalPosition;
		eventCountdown.CelebrationMessage = string.IsNullOrWhiteSpace(CelebrationMessage) ? DefaultCelebrationMessage : CelebrationMessage;
		eventCountdown.LayoutKey = isSaving ? LayoutAccess.KeyToSave(LayoutKey(), loaded?.LayoutKey, HasProLicense) : LayoutKey();
		eventCountdown.FontKey = KeyFor(Font, loaded?.FontKey);
		eventCountdown.MovementKey = KeyFor(Movement, loaded?.MovementKey);
		eventCountdown.EffectKey = KeyFor(Effect, loaded?.EffectKey);

		// For a repeating event this also moves TargetDateTime to the occurrence to count down to.
		Recurrence.ApplyTo(eventCountdown);
	}

	private string? LayoutKey() => KeyFor(Layout, _editedEventCountdown?.LayoutKey);

	// A key nobody changed is kept as it was, also one this version does not know.
	private static string? KeyFor<T>(T value, string? loadedKey) where T : struct, Enum =>
		EqualityComparer<T>.Default.Equals(DisplayKeys.Parse<T>(loadedKey), value) ? loadedKey : value.ToString();
}
