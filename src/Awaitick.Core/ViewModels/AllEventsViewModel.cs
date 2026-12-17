using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Home;
using Awaitick.Services.Navigation;
using CommunityToolkit.Mvvm.Messaging;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// A grid of all events in the home page's order. It shares the home page's list, sort and moving, so both always agree.
/// </summary>
public partial class AllEventsViewModel : PageViewModel
{
	private readonly MainViewModel _home;
	private readonly IMessenger _messenger;

	public AllEventsViewModel(INavigationService navigationService, MainViewModel home, IMessenger messenger) :
		base(navigationService)
	{
		_home = home;
		_messenger = messenger;
	}

	public ObservableCollection<CountdownViewModel> Events => _home.Events;

	public CountdownViewModel? Current => _home.Current;

	public EventSort Sort => _home.Sort;

	public ICommand SetSortCommand => _home.SetSortCommand;

	public ICommand MoveEarlierCommand => _home.MoveEarlierCommand;

	public ICommand MoveLaterCommand => _home.MoveLaterCommand;

	public override void ViewNavigatedTo(object? parameter)
	{
		_home.PropertyChanged -= OnHomePropertyChanged;
		_home.PropertyChanged += OnHomePropertyChanged;
	}

	public override void ViewNavigatedFrom() => _home.PropertyChanged -= OnHomePropertyChanged;

	public Task MoveEventAsync(string id, int newIndex) => _home.MoveEventAsync(id, newIndex);

	/// <summary>
	/// Called every second while the page is shown.
	/// </summary>
	public void Tick() => _home.Tick(previewsAreSeen: true);

	private void OnHomePropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(MainViewModel.Sort))
		{
			OnPropertyChanged(nameof(Sort));
		}
		else if (e.PropertyName == nameof(MainViewModel.Current))
		{
			OnPropertyChanged(nameof(Current));
		}
	}

	[RelayCommand]
	private void Select(CountdownViewModel? countdown)
	{
		if (countdown is null)
		{
			return;
		}

		_messenger.Send(new ShowCountdownMessage(countdown.Id));
		NavigationService.GoBack();
	}
}
