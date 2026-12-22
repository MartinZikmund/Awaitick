namespace Awaitick.Core.Models.Display;

public static class DisplayKeys
{
	/// <summary>
	/// Reads a stored key by member name. Empty, unknown and numeric keys give the first member.
	/// </summary>
	public static T Parse<T>(string? key) where T : struct, Enum =>
		Enum.TryParse(key, out T value) && Enum.IsDefined(value) && !char.IsDigit(key![0]) && key[0] != '-'
			? value
			: default;
}
