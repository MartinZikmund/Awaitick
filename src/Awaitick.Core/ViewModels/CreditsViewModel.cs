using Awaitick.Core.Models.Credits;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;

namespace Awaitick.Core.ViewModels;

public partial class CreditsViewModel : PageViewModel
{
	public CreditsViewModel(INavigationService navigationService, IStringLocalizer stringLocalizer) :
		base(navigationService)
	{
		Title = stringLocalizer.GetString("Credits_Title");
	}

	/// <summary>
	/// Photos with a known source first.
	/// </summary>
	public IReadOnlyList<PhotoCredit> Photos { get; } = Models.Credits.Credits.Photos.OrderByDescending(p => p.HasSource).ToList();

	/// <summary>
	/// One entry per family: its weights share an author and a licence.
	/// </summary>
	public IReadOnlyList<FontCredit> Fonts { get; } = Models.Credits.Credits.Fonts.DistinctBy(f => f.Family).ToList();
}
