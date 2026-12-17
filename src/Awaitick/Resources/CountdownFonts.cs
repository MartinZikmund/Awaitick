using Awaitick.Core.Models.Display;
using Microsoft.UI.Xaml.Media;

namespace Awaitick.Core.Resources;

public static class CountdownFonts
{
	// The files deploy at the app root, so the paths have no project folder.
	private static readonly Dictionary<CountdownFont, FontFamily> Families = new()
	{
		[CountdownFont.Thin] = new("ms-appx:///Assets/Fonts/Inter-Light.ttf#Inter"),
		[CountdownFont.Modern] = new("ms-appx:///Assets/Fonts/Inter-Bold.ttf#Inter"),
		[CountdownFont.Round] = new("ms-appx:///Assets/Fonts/Nunito-Black.ttf#Nunito"),
		[CountdownFont.Elegant] = new("ms-appx:///Assets/Fonts/PlayfairDisplay-SemiBold.ttf#Playfair Display"),
		[CountdownFont.Handwritten] = new("ms-appx:///Assets/Fonts/Caveat-Bold.ttf#Caveat"),
		[CountdownFont.Digital] = new("ms-appx:///Assets/Fonts/ChakraPetch-SemiBold.ttf#Chakra Petch"),
	};

	public static FontFamily Get(CountdownFont font) => Families[font];
}
