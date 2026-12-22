using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Awaitick.Core.Tests.Resources;

[TestClass]
public partial class ThemeColorsTests
{
	private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

	private static readonly string[] Themes = { "Light", "Dark", "HighContrast" };

	private static readonly string[] NewBrushes =
	{
		"PillBackgroundBrush", "PillForegroundBrush", "PillBorderBrush",
		"PillPrimaryBackgroundBrush", "PillPrimaryForegroundBrush",
		"PanelBackgroundBrush", "PanelBorderBrush", "ChipBackgroundBrush", "ProBrush", "ProForegroundBrush",
	};

	private static XElement Theme(string name) =>
		XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Sources", "Colors.xaml")).Root!
			.Descendants()
			.Single(e => e.Name.LocalName == "ResourceDictionary" && (string?)e.Attribute(Xaml + "Key") == name);

	private static IEnumerable<XElement> Resources(string theme) =>
		Theme(theme).Elements().Where(e => e.Attribute(Xaml + "Key") is not null);

	private static HashSet<string> Keys(string theme) =>
		Resources(theme).Select(e => (string)e.Attribute(Xaml + "Key")!).ToHashSet();

	[TestMethod]
	public void EveryColourExistsInAllThreeThemes()
	{
		var all = Themes.SelectMany(Keys).ToHashSet();

		foreach (var theme in Themes)
		{
			CollectionAssert.AreEquivalent(Array.Empty<string>(), all.Except(Keys(theme)).ToArray(), $"missing in {theme}");
		}
	}

	[TestMethod]
	[DataRow("Light")]
	[DataRow("Dark")]
	[DataRow("HighContrast")]
	public void EveryNewBrushIsDefinedInTheme(string theme)
	{
		var keys = Keys(theme);

		CollectionAssert.AreEquivalent(Array.Empty<string>(), NewBrushes.Where(b => !keys.Contains(b)).ToArray());
	}

	[TestMethod]
	public void HighContrastUsesOnlySystemColours()
	{
		var offenders = Resources("HighContrast")
			.Where(e => !SystemColourPattern().IsMatch(e.ToString()) || e.ToString().Contains('#') || e.ToString().Contains("Opacity", StringComparison.Ordinal))
			.Select(e => (string)e.Attribute(Xaml + "Key")!)
			.ToList();

		Assert.IsEmpty(offenders, $"not plain system colours: {string.Join(", ", offenders)}");
	}

	[TestMethod]
	[DataRow("Light")]
	[DataRow("Dark")]
	public void ProTextIsReadableOnProBrush(string theme) =>
		Assert.IsGreaterThanOrEqualTo(4.5, Contrast(Literal(theme, "ProForegroundBrush"), Literal(theme, "ProBrush")));

	[TestMethod]
	public void PrimaryPillTextIsReadableInDark() =>
		Assert.IsGreaterThanOrEqualTo(4.5, Contrast(Literal("Dark", "PillPrimaryForegroundBrush"), Literal("Dark", "PillPrimaryBackgroundBrush")));

	// The accent and the text meant for it, so the pill follows the user's accent colour.
	[TestMethod]
	public void PrimaryPillFollowsTheAccentInLight()
	{
		var background = Resources("Light").Single(e => (string)e.Attribute(Xaml + "Key")! == "PillPrimaryBackgroundBrush");
		var foreground = Resources("Light").Single(e => (string)e.Attribute(Xaml + "Key")! == "PillPrimaryForegroundBrush");

		Assert.AreEqual("AccentFillColorDefaultBrush", (string?)background.Attribute("ResourceKey"));
		Assert.AreEqual("TextOnAccentFillColorPrimaryBrush", (string?)foreground.Attribute("ResourceKey"));
	}

	// Windows keeps these pairs readable in every high contrast theme.
	[TestMethod]
	[DataRow("ProBrush", "ProForegroundBrush")]
	[DataRow("PillPrimaryBackgroundBrush", "PillPrimaryForegroundBrush")]
	[DataRow("PillBackgroundBrush", "PillForegroundBrush")]
	public void HighContrastPairsAreSystemPairs(string background, string foreground)
	{
		var pair = (SystemName(background), SystemName(foreground));

		CollectionAssert.Contains(new[] { ("Window", "WindowText"), ("Highlight", "HighlightText"), ("ButtonFace", "ButtonText") }, pair);
	}

	[TestMethod]
	public void NoFixedGoldIsLeftInTheViews()
	{
		var views = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Awaitick"));
		var offenders = Directory.EnumerateFiles(views, "*.xaml", SearchOption.AllDirectories)
			.Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
			.Where(f => Regex.IsMatch(File.ReadAllText(f), "\"Gold\""))
			.ToList();

		Assert.IsEmpty(offenders, string.Join(", ", offenders));
	}

	private static string SystemName(string key) =>
		SystemColourPattern().Match(Resources("HighContrast").Single(e => (string)e.Attribute(Xaml + "Key")! == key).ToString())
			.Groups["name"].Value;

	private static (double R, double G, double B) Literal(string theme, string key)
	{
		var color = (string?)Resources(theme).Single(e => (string)e.Attribute(Xaml + "Key")! == key).Attribute("Color");
		Assert.IsTrue(color is not null && color.StartsWith('#'), $"{key} in {theme} must be a plain colour to be checked");
		var hex = color![1..];
		return (Channel(hex, 0), Channel(hex, 2), Channel(hex, 4));
	}

	private static double Channel(string hex, int index) =>
		int.Parse(hex.AsSpan(hex.Length == 8 ? index + 2 : index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;

	private static double Luminance((double R, double G, double B) c) =>
		0.2126 * Services.Display.TextLegibility.ToLinear(c.R) + 0.7152 * Services.Display.TextLegibility.ToLinear(c.G) + 0.0722 * Services.Display.TextLegibility.ToLinear(c.B);

	private static double Contrast((double R, double G, double B) a, (double R, double G, double B) b)
	{
		var (high, low) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
		return (high + 0.05) / (low + 0.05);
	}

	[GeneratedRegex(@"SystemColor(?<name>\w+?)(Color|Brush)\b")]
	private static partial Regex SystemColourPattern();
}
