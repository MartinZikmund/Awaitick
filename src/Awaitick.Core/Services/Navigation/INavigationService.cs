using System.Reflection;

namespace Awaitick.Services.Navigation;

public interface INavigationService
{
	void ClearBackStack();

	void RemoveLastFromBackStack();

	void Navigate<TViewModel>();

	void Navigate<TViewModel>(object? parameter);

	bool GoBack();

	/// <summary>
	/// A back button or key: the page may handle it first (<see cref="IHandlesBack"/>), otherwise the app goes back.
	/// </summary>
	bool RequestBack();

	bool CanGoBack { get; }

	void Initialize();

	void RegisterViewsFromAssembly(Assembly sourceAssembly);
}
