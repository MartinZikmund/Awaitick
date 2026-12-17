using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class ShadeRampTests
{
	[TestMethod]
	[DataRow(0.5)]
	[DataRow(0.6)]
	[DataRow(0.7)]
	public void TheTextSitsInFullStrength(double offset) =>
		Assert.AreEqual(1, ShadeRamp.At(offset, 0.3, 0.5, 0.7, 0.9), 1e-9);

	[TestMethod]
	[DataRow(0.0)]
	[DataRow(0.3)]
	[DataRow(0.9)]
	[DataRow(1.0)]
	public void FarFromTheTextThereIsNoShade(double offset) =>
		Assert.AreEqual(0, ShadeRamp.At(offset, 0.3, 0.5, 0.7, 0.9), 1e-9);

	[TestMethod]
	public void FadesSmoothlyWithoutAHardEdge()
	{
		Assert.AreEqual(0.5, ShadeRamp.At(0.4, 0.3, 0.5, 0.7, 0.9), 1e-9);
		Assert.IsTrue(ShadeRamp.At(0.32, 0.3, 0.5, 0.7, 0.9) < 0.05);
	}

	[TestMethod]
	public void StopsCoverTheWholeStageInOrder()
	{
		var stops = ShadeRamp.Get(-0.2, 0.1, 0.8, 1.4);

		Assert.AreEqual(0, stops[0].Offset);
		Assert.AreEqual(1, stops[^1].Offset);
		for (var i = 1; i < stops.Count; i++)
		{
			Assert.IsTrue(stops[i].Offset >= stops[i - 1].Offset);
		}

		foreach (var stop in stops)
		{
			Assert.AreEqual(ShadeRamp.At(stop.Offset, -0.2, 0.1, 0.8, 1.4), stop.Strength, 1e-9);
		}
	}

	[TestMethod]
	public void TextAtTheEdgeKeepsFullStrengthToTheEdge()
	{
		var stops = ShadeRamp.Get(0.4, 0.6, 1, 1.3);

		Assert.AreEqual(1, stops[^1].Strength, 1e-9);
	}
}
