namespace Awaitick.Core.Services.Recurrence;

/// <summary>
/// Picks the resource key suffix for a number. Three forms cover the languages we ship:
/// 1, 2-4 and the rest (Czech needs all three; English uses the same text for the last two).
/// </summary>
public static class PluralForm
{
	public static string Get(double number) => number switch
	{
		1 => "One",
		>= 2 and <= 4 => "Few",
		_ => "Many",
	};
}
