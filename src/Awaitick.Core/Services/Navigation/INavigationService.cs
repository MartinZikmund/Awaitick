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
	/// Returns to the page already in the back stack (navigates to it when there is none), after the page being left agreed (<see cref="ICanLeave"/>).
	/// </summary>
	/// <returns>False when the person stays where they are.</returns>
	Task<bool> ReturnToAsync<TViewModel>();

	/// <summary>
	/// A back button or key: the page may handle it first (<see cref="IHandlesBack"/>), otherwise the app goes back.
	/// </summary>
	bool RequestBack();

	bool CanGoBack { get; }

	void Initialize();

	void RegisterViewsFromAssembly(Assembly sourceAssembly);
}
