using System.Collections.ObjectModel;
using Awaitick.Core.Models.Presets;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;

namespace Awaitick.Core.ViewModels;

public partial class NewCountdownViewModel : PageViewModel
{
	private readonly INavigationService _navigationService;
	private readonly IStringLocalizer _localizationService;
	private readonly TimeProvider _timeProvider;

	public NewCountdownViewModel(
		INavigationService navigationService,
		IStringLocalizer localizationService,
		TimeProvider timeProvider) :
		base(navigationService)
	{
		_navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
		_localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
		_timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
		Personal = EventPresets.Personal.Select(p => new NewEventChoice(p, null)).ToList();
	}

	public IReadOnlyList<NewEventChoice> Personal { get; }

	/// <summary>
	/// The presets that match <see cref="Filter"/>, soonest first.
	/// </summary>
	public ObservableCollection<NewEventChoice> ComingUp { get; } = new();

	[ObservableProperty]
	public partial PresetFilter Filter { get; set; }

	partial void OnFilterChanged(PresetFilter value) => Refresh();

	public override void ViewNavigatedTo(object? parameter)
	{
		Title = _localizationService.GetString("NewCountdown_Title");
		Refresh();
	}

	private void Refresh()
	{
		var now = _timeProvider.GetLocalNow();
		var choices = EventPresets.Presets
			.Where(Matches)
			.Select(p => new NewEventChoice(p, DaysLeft(p.NextDate(now), now)))
			.OrderBy(c => c.DaysLeft)
			.ToList();

		ComingUp.Clear();
		foreach (var choice in choices)
		{
			ComingUp.Add(choice);
		}
	}

	private bool Matches(EventPreset preset) => Filter switch
	{
		PresetFilter.Holidays => preset.Category != EventCategory.NationalHoliday,
		PresetFilter.NationalDays => preset.Category == EventCategory.NationalHoliday,
		_ => true,
	};

	private static int DaysLeft(DateTimeOffset date, DateTimeOffset now) => Math.Max(0, (int)Math.Floor((date - now).TotalDays));

	[RelayCommand]
	private void Choose(NewEventChoice? choice)
	{
		if (choice is null)
		{
			return;
		}

		// Ideas without a date open on When, where the date is picked.
		_navigationService.Navigate<CountdownEditorViewModel>(
			CountdownEditorViewModel.NavigationModel.CreateAddFromPreset(choice.Preset.Key, choice.DaysLeft is null ? EditorPanel.When : null));
		_navigationService.RemoveLastFromBackStack();
	}

	[RelayCommand]
	private void CreateOwn()
	{
		_navigationService.Navigate<CountdownEditorViewModel>(
			CountdownEditorViewModel.NavigationModel.CreateAdd());
		_navigationService.RemoveLastFromBackStack();
	}
}
