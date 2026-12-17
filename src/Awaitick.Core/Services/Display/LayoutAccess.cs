using Awaitick.Core.Models.Display;

namespace Awaitick.Core.Services.Display;

public static class LayoutAccess
{
	public static bool IsPro(CountdownLayout layout) => layout is CountdownLayout.Cards or CountdownLayout.Rings or CountdownLayout.Sleeps;

	/// <summary>
	/// The layout key to save: a Pro layout chosen without Pro is dropped, unless the event already had it.
	/// </summary>
	public static string? KeyToSave(string? chosen, string? previous, bool hasPro) =>
		hasPro || !IsPro(DisplayKeys.Parse<CountdownLayout>(chosen)) || chosen == previous ? chosen : previous;
}
