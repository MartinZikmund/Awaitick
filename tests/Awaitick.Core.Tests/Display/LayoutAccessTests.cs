using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class LayoutAccessTests
{
	[TestMethod]
	[DataRow(CountdownLayout.Classic, false)]
	[DataRow(CountdownLayout.BigNumber, false)]
	[DataRow(CountdownLayout.PhotoFirst, false)]
	[DataRow(CountdownLayout.Cards, true)]
	[DataRow(CountdownLayout.Rings, true)]
	[DataRow(CountdownLayout.Sleeps, true)]
	public void OnlyTheExtraLayoutsNeedPro(CountdownLayout layout, bool expected) =>
		Assert.AreEqual(expected, LayoutAccess.IsPro(layout));

	[TestMethod]
	[DataRow("Rings", "Classic", false, "Classic")]
	[DataRow("Rings", "Rings", false, "Rings")]
	[DataRow("Rings", null, true, "Rings")]
	[DataRow("PhotoFirst", "Rings", false, "PhotoFirst")]
	[DataRow("Rings", null, false, null)]
	[DataRow(null, "Rings", false, null)]
	public void KeepsThePreviousLayoutWithoutPro(string? chosen, string? previous, bool hasPro, string? expected) =>
		Assert.AreEqual(expected, LayoutAccess.KeyToSave(chosen, previous, hasPro));
}
