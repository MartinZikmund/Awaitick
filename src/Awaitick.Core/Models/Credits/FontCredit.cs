namespace Awaitick.Core.Models.Credits;

/// <param name="FileName">The font file in Assets/Fonts.</param>
/// <param name="LicenceFile">The licence text next to it in Assets/Fonts/Licenses.</param>
public sealed record FontCredit(string FileName, string Family, string Authors, string Source, string LicenceFile)
{
	public Uri LicenceUri => new($"ms-appx:///Assets/Fonts/Licenses/{LicenceFile}");
}
