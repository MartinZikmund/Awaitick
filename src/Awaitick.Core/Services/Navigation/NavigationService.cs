using System.Reflection;
using Awaitick.Core.Messages;
using CommunityToolkit.Mvvm.Messaging;
using Windows.UI.Core;

namespace Awaitick.Services.Navigation;

public class NavigationService : INavigationService
{
	private readonly Dictionary<string, Type> _views = new();
	private readonly IFrameProvider _frameProvider;
	private readonly IMessenger _messenger;

	public NavigationService(IFrameProvider frameProvider, IMessenger messenger)
	{
		_frameProvider = frameProvider ?? throw new ArgumentNullException(nameof(frameProvider));
		_messenger = messenger;
		_frameProvider.GetForCurrentView().Navigated += OnNavigated;
	}

	private void OnNavigated(object sender, NavigationEventArgs e) => _messenger.Send(new NavigationChangedMessage());

	private Frame Frame => _frameProvider.GetForCurrentView();

	public bool CanGoBack => Frame.CanGoBack;

	public bool GoBack()
	{
		if (Frame.CanGoBack)
		{
			Frame.GoBack();
			return true;
		}
		return false;
	}

	public async Task<bool> ReturnToAsync<TViewModel>()
	{
		if (!TryFindViewForViewModel(typeof(TViewModel), out var viewType))
		{
			throw new InvalidOperationException($"ViewModel type {typeof(TViewModel).Name} is not registered for navigation.");
		}

		if (Frame.Content is FrameworkElement { DataContext: ICanLeave page } && !await page.CanLeaveAsync())
		{
			return false;
		}

		var index = Frame.BackStack.ToList().FindLastIndex(entry => entry.SourcePageType == viewType);
		if (index < 0)
		{
			Frame.Navigate(viewType);
			return true;
		}

		while (Frame.BackStack.Count > index + 1)
		{
			Frame.BackStack.RemoveAt(Frame.BackStack.Count - 1);
		}

		Frame.GoBack();
		return true;
	}

	public void Navigate<TViewModel>() => Navigate<TViewModel>(null);

	public async void Navigate<TViewModel>(object? parameter)
	{
		if (!TryFindViewForViewModel(typeof(TViewModel), out var viewType))
		{
			throw new InvalidOperationException($"ViewModel type {typeof(TViewModel).Name} is not registered for navigation.");
		}

		Frame.Navigate(viewType, parameter);
	}

	private bool TryFindViewForViewModel(Type viewModelType, out Type? viewType)
	{
		if (!viewModelType.Name.EndsWith("ViewModel", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("ViewModel name must end with 'ViewModel' by convention.");
		}

		var viewModelName = viewModelType.Name;
		return _views.TryGetValue(viewModelName.Substring(0, viewModelName.Length - "Model".Length), out viewType);
	}

	public void RegisterViewsFromAssembly(Assembly sourceAssembly)
	{
		// TODO: Avoid reflection
		var pageType = typeof(Page);
		var pages = sourceAssembly.GetTypes().Where(t => pageType.IsAssignableFrom(t) && t.Name.EndsWith("View", StringComparison.OrdinalIgnoreCase)).ToArray();
		foreach (var viewType in pages)
		{
			_views.Add(viewType.Name, viewType);
		}
	}

	/// <summary>
	/// Listens to the system back button. Windows desktop apps have none, so there it does nothing.
	/// </summary>
	public void Initialize()
	{
#if HAS_UNO
		SystemNavigationManager.GetForCurrentView().BackRequested += NavigationManagerBackRequested;
#endif
	}

	// The page goes first (it may leave full screen or show its previews), then the app goes back.
	// Left unhandled, the platform does what it does, such as closing the app.
	private void NavigationManagerBackRequested(object? sender, BackRequestedEventArgs e)
	{
		if (RequestBack())
		{
			e.Handled = true;
		}
	}

	public bool RequestBack() => (Frame.Content is IHandlesBack page && page.TryHandleBack()) || GoBack();

	public void ClearBackStack()
	{
		Frame.BackStack.Clear();
		_messenger.Send(new NavigationChangedMessage());
	}

	public void RemoveLastFromBackStack()
	{
		if (Frame.BackStack.Count == 0)
		{
			return;
		}

		Frame.BackStack.RemoveAt(Frame.BackStack.Count - 1);
		_messenger.Send(new NavigationChangedMessage());
	}
}
