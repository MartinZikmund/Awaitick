using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class EditorMetricsTests
{
	private const double TopBar = 56;

	[TestMethod]
	[DataRow(390, 844, EditorPanelPlacement.Below)]
	[DataRow(360, 640, EditorPanelPlacement.Below)]
	[DataRow(844, 390, EditorPanelPlacement.Right)]
	[DataRow(640, 500, EditorPanelPlacement.Right)]
	[DataRow(820, 1180, EditorPanelPlacement.Bottom)]
	[DataRow(1180, 820, EditorPanelPlacement.Floating)]
	[DataRow(1366, 768, EditorPanelPlacement.Floating)]
	[DataRow(3440, 1440, EditorPanelPlacement.Floating)]
	public void ThePanelGoesWhereTheSpecSays(double width, double height, EditorPanelPlacement placement) =>
		Assert.AreEqual(placement, EditorMetrics.Get(width, height, TopBar).Placement);

	[TestMethod]
	public void OnAPhoneThePanelLeavesRoomForTheEventAbove()
	{
		var metrics = EditorMetrics.Get(360, 640, TopBar);

		var panelTop = 640 - metrics.PanelMargin.Bottom - metrics.PanelMaxHeight;
		Assert.IsTrue(panelTop - TopBar >= 150, $"The event has {panelTop - TopBar} high.");
		Assert.IsTrue(metrics.StacksButtonLabels);
	}

	[TestMethod]
	public void TheEventKeepsClearOfTheOpenPanel()
	{
		var metrics = EditorMetrics.Get(1366, 768, TopBar);

		var inset = metrics.ContentInset(TopBar, 480, 300);

		Assert.AreEqual(TopBar, inset.Top);
		Assert.AreEqual(68 + 480 + 24, inset.Right);
	}

	[TestMethod]
	public void BelowThePanelTheEventSitsAboveIt()
	{
		var metrics = EditorMetrics.Get(390, 844, TopBar);

		var inset = metrics.ContentInset(TopBar, 370, 300);

		Assert.AreEqual(metrics.PanelMargin.Bottom + 300 + 8, inset.Bottom);
		Assert.AreEqual(0, inset.Right);
	}

	[TestMethod]
	public void AClosedPanelOnlyKeepsTheButtonsClear()
	{
		var metrics = EditorMetrics.Get(1366, 768, TopBar);

		var inset = metrics.ContentInset(TopBar, 0, 0);

		Assert.AreEqual(0, inset.Right);
		Assert.AreEqual(20 + 54 + 8, inset.Bottom);
	}

	[TestMethod]
	public void VeryWideScreensGetBiggerButtonsAndPanels()
	{
		Assert.AreEqual(1.25, EditorMetrics.Get(3440, 1440, TopBar).Scale);
		Assert.AreEqual(1, EditorMetrics.Get(1920, 1080, TopBar).Scale);
	}
}
