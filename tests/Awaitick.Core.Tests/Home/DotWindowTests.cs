using Awaitick.Core.Services.Home;

namespace Awaitick.Core.Tests.Home;

[TestClass]
public class DotWindowTests
{
	[TestMethod]
	public void FewEventsGetADotEach()
	{
		var dots = DotWindow.Get(5, 2);

		CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, dots.Select(d => d.Index).ToArray());
		Assert.AreEqual(2, dots.Single(d => d.IsCurrent).Index);
		Assert.IsFalse(dots.Any(d => d.IsEdge));
	}

	[TestMethod]
	public void ManyEventsShowSevenAroundTheCurrent()
	{
		var dots = DotWindow.Get(20, 10);

		Assert.AreEqual(7, dots.Count);
		Assert.AreEqual(10, dots[3].Index);
		Assert.IsTrue(dots[3].IsCurrent);
		Assert.IsTrue(dots[0].IsEdge);
		Assert.IsTrue(dots[6].IsEdge);
	}

	[TestMethod]
	public void TheStartHasNoEdgeBeforeIt()
	{
		var dots = DotWindow.Get(20, 0);

		Assert.AreEqual(0, dots[0].Index);
		Assert.IsFalse(dots[0].IsEdge);
		Assert.IsTrue(dots[6].IsEdge);
	}

	[TestMethod]
	public void TheEndHasNoEdgeAfterIt()
	{
		var dots = DotWindow.Get(20, 19);

		Assert.AreEqual(19, dots[^1].Index);
		Assert.IsFalse(dots[^1].IsEdge);
		Assert.IsTrue(dots[0].IsEdge);
	}
}
