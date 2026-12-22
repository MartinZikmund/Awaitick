namespace Awaitick.Core.Models.Credits;

/// <summary>
/// Who made the photos and fonts that come with the app. Photos follow Assets/EventBackgrounds/Attributions.txt,
/// fonts Assets/Fonts/Licenses; tests keep both in step with the files.
/// </summary>
public static class Credits
{
	private const string PublicDomain = "https://www.publicdomainpictures.net/en/view-image.php?image=";

	public static PhotoCredit[] Photos { get; } =
	[
		new("Beach.jpg", $"{PublicDomain}22091&picture=white-beach-and-blue-sky"),
		new("Christmas.jpg", $"{PublicDomain}233836&picture=wintry"),
		new("Concert.jpg", $"{PublicDomain}212690&picture=rock-concert"),
		new("Easter.jpg", $"{PublicDomain}5759&picture=eggs-on-grass"),
		new("Halloween.jpg", $"{PublicDomain}4565&picture=halloween-theme"),
		new("Love.jpg", $"{PublicDomain}151937&picture=heart-and-sunset"),
		new("Movies.jpg", $"{PublicDomain}100056&picture=movie-theater"),
		new("NewYear.jpg", $"{PublicDomain}1448&picture=fireworks"),
		new("Plane.jpg", $"{PublicDomain}254412&picture=airplane-sunset-travel"),

		// Not in Attributions.txt: no source is known, so none is given.
		new("AllSaintsDay.jpg", null),
		new("AprilFoolsDay.jpg", null),
		new("AustraliaDay.jpg", null),
		new("BastilleDay.jpg", null),
		new("BrazilIndependenceDay.jpg", null),
		new("CanadaDay.jpg", null),
		new("EarthDay.jpg", null),
		new("Easter2.jpg", null),
		new("Halloween2.jpg", null),
		new("IndependenceDayUSA.jpg", null),
		new("IndianIndependenceDay.jpg", null),
		new("InternationalWomensDay.jpg", null),
		new("NewYear2.jpg", null),
		new("NewYearsEve.jpg", null),
		new("SouthAfricaFreedomDay.jpg", null),
		new("ValentinesDay.jpg", null),
	];

	public static FontCredit[] Fonts { get; } =
	[
		new("Inter-Light.ttf", "Inter", "The Inter Project Authors", "https://github.com/rsms/inter", "Inter-OFL.txt"),
		new("Inter-Bold.ttf", "Inter", "The Inter Project Authors", "https://github.com/rsms/inter", "Inter-OFL.txt"),
		new("Nunito-Black.ttf", "Nunito", "The Nunito Project Authors", "https://github.com/googlefonts/nunito", "Nunito-OFL.txt"),
		new("AwaitickElegant-SemiBold.ttf", "Awaitick Elegant", "Claus Eggers Sørensen and The Playfair Display Project Authors (modified)", "https://github.com/clauseggers/Playfair-Display", "AwaitickElegant-OFL.txt"),
		new("Caveat-Bold.ttf", "Caveat", "The Caveat Project Authors", "https://github.com/googlefonts/caveat", "Caveat-OFL.txt"),
		new("ChakraPetch-SemiBold.ttf", "Chakra Petch", "The Chakra Petch Project Authors", "https://github.com/m4rc1e/Chakra-Petch", "ChakraPetch-OFL.txt"),
	];
}
