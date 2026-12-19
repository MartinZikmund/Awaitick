using System.Xml.Linq;

namespace Awaitick.Core.Tests.Resources;

[TestClass]
public class PillStyleStatesTests
{
	private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

	private static readonly XDocument Styles = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Sources", "Styles.xaml"));

	// The two control templates: the shared pill button one and the one inside the chip style.
	public static IEnumerable<string> Templates => new[] { "PillButtonTemplate", "ChipRadioButtonStyle" };

	private static XElement Template(string key)
	{
		var root = Styles.Root!.Elements().Single(e => (string?)e.Attribute(Xaml + "Key") == key);
		return root.DescendantsAndSelf().First(e => e.Name.LocalName == "ControlTemplate");
	}

	private static XElement Group(string template, string group) =>
		Template(template).Descendants().Single(e => e.Name.LocalName == "VisualStateGroup" && (string?)e.Attribute(Xaml + "Name") == group);

	private static Dictionary<string, string> Setters(string template, string group, string state) =>
		Group(template, group).Elements()
			.Single(e => (string?)e.Attribute(Xaml + "Name") == state)
			.Descendants().Where(e => e.Name.LocalName == "Setter")
			.ToDictionary(e => (string)e.Attribute("Target")!, e => (string)e.Attribute("Value")!);

	[TestMethod]
	public void DisabledButtonSetsAWholePair()
	{
		var disabled = Setters("PillButtonTemplate", "CommonStates", "Disabled");

		// WinUI keeps these three readable in Light, Dark and high contrast.
		Assert.AreEqual("{ThemeResource ButtonBackgroundDisabled}", disabled["ContentPresenter.Background"]);
		Assert.AreEqual("{ThemeResource ButtonBorderBrushDisabled}", disabled["ContentPresenter.BorderBrush"]);
		Assert.AreEqual("{ThemeResource ButtonForegroundDisabled}", disabled["ContentPresenter.Foreground"]);
	}

	// Checked is started after Disabled, so the chip shows a layer on top instead of competing setters.
	[TestMethod]
	public void DisabledChipShowsALayerWithAWholePair()
	{
		var layer = Template("ChipRadioButtonStyle").Descendants().Single(e => (string?)e.Attribute(Xaml + "Name") == "DisabledLayer");
		var text = layer.Descendants().Single(e => e.Name.LocalName == "ContentPresenter");

		Assert.AreEqual("Collapsed", (string?)layer.Attribute("Visibility"));
		var fill = layer.Elements().Single();
		Assert.AreEqual("{ThemeResource SolidBackgroundFillColorBaseBrush}", (string?)layer.Attribute("Background"));
		Assert.AreEqual("{ThemeResource ButtonBackgroundDisabled}", (string?)fill.Attribute("Background"));
		Assert.AreEqual("{ThemeResource ButtonBorderBrushDisabled}", (string?)fill.Attribute("BorderBrush"));
		Assert.AreEqual("{ThemeResource ButtonForegroundDisabled}", (string?)text.Attribute("Foreground"));
		Assert.AreEqual("Visible", Setters("ChipRadioButtonStyle", "CommonStates", "Disabled")["DisabledLayer.Visibility"]);
	}

	[TestMethod]
	[DynamicData(nameof(Templates))]
	public void PressedChangesTheFillAndTheTextTogether(string template)
	{
		var pressed = Setters(template, "CommonStates", "Pressed");

		Assert.AreEqual("{ThemeResource ButtonBackgroundPressed}", pressed["ContentPresenter.Background"]);
		Assert.AreEqual("{ThemeResource ButtonForegroundPressed}", pressed["ContentPresenter.Foreground"]);
	}
}
