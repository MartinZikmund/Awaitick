using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class GetProMetricsTests
{
	private const double TopBar = 56;

	[TestMethod]
	[DataRow(390, 844, ProPanelPlacement.Sheet)]
	[DataRow(360, 640, ProPanelPlacement.Sheet)]
	[DataRow(820, 1180, ProPanelPlacement.Sheet)]
	[DataRow(844, 390, ProPanelPlacement.Column)]
	[DataRow(640, 500, ProPanelPlacement.Column)]
	[DataRow(1180, 820, ProPanelPlacement.Column)]
	[DataRow(1366, 768, ProPanelPlacement.Column)]
	[DataRow(3440, 1440, ProPanelPlacement.Column)]
	public void ThePanelGoesWhereTheSpecSays(double width, double height, ProPanelPlacement placement) =>
		Assert.AreEqual(placement, GetProMetrics.Get(width, height).Placement);

	[TestMethod]
	public void OnAPhoneTheEventKeepsTheTopOfThePage()
	{
		var metrics = GetProMetrics.Get(360, 640);

		Assert.IsTrue(640 - metrics.SheetHeight - TopBar >= 150, $"The event has {640 - metrics.SheetHeight - TopBar} high.");
	}

	[TestMethod]
	public void TheColumnIsNarrowerInAShortWindowAndWiderOnAHugeScreen()
	{
		Assert.AreEqual(340, GetProMetrics.Get(844, 390).PanelWidth);
		Assert.AreEqual(320, GetProMetrics.Get(640, 500).PanelWidth);
		Assert.AreEqual(400, GetProMetrics.Get(1366, 768).PanelWidth);
		Assert.AreEqual(500, GetProMetrics.Get(3440, 1440).PanelWidth);
	}

	[TestMethod]
	public void TheEventKeepsClearOfThePanel()
	{
		Assert.AreEqual(new Microsoft.UI.Xaml.Thickness(0, TopBar, 400, 0), GetProMetrics.Get(1366, 768).ContentInset(TopBar));
		Assert.AreEqual(new Microsoft.UI.Xaml.Thickness(0, TopBar, 0, 403), GetProMetrics.Get(360, 640).ContentInset(TopBar));
	}
}
