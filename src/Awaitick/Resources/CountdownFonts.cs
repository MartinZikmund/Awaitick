using Awaitick.Core.Models.Display;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Awaitick.Core.Resources;

public static class CountdownFonts
{
	// The files deploy at the app root, so the paths have no project folder.
	private static readonly Dictionary<CountdownFont, FontFamily> Families = new()
	{
		[CountdownFont.Thin] = new("ms-appx:///Assets/Fonts/Inter-Light.ttf#Inter"),
		[CountdownFont.Modern] = new("ms-appx:///Assets/Fonts/Inter-Bold.ttf#Inter"),
		[CountdownFont.Round] = new("ms-appx:///Assets/Fonts/Nunito-Black.ttf#Nunito"),
		[CountdownFont.Elegant] = new("ms-appx:///Assets/Fonts/AwaitickElegant-SemiBold.ttf#Awaitick Elegant"),
		[CountdownFont.Handwritten] = new("ms-appx:///Assets/Fonts/Caveat-Bold.ttf#Caveat"),
		[CountdownFont.Digital] = new("ms-appx:///Assets/Fonts/ChakraPetch-SemiBold.ttf#Chakra Petch"),
	};

	// The weight each file was cut at, so nothing is synthesised.
	private static readonly Dictionary<CountdownFont, FontWeight> Weights = new()
	{
		[CountdownFont.Thin] = FontWeights.Light,
		[CountdownFont.Modern] = FontWeights.Bold,
		[CountdownFont.Round] = FontWeights.Black,
		[CountdownFont.Elegant] = FontWeights.SemiBold,
		[CountdownFont.Handwritten] = FontWeights.Bold,
		[CountdownFont.Digital] = FontWeights.SemiBold,
	};

	public static FontFamily Get(CountdownFont font) => Families[font];

	public static FontWeight GetWeight(CountdownFont font) => Weights[font];
}
