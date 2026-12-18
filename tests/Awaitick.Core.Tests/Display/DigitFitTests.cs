using Awaitick.Core.Services.Display;

namespace Awaitick.Core.Tests.Display;

[TestClass]
public class DigitFitTests
{
	[TestMethod]
	public void RoomEnoughKeepsTheFontSize() =>
		Assert.AreEqual(120, DigitFit.Size(120, double.PositiveInfinity, 2, 0.6));

	[TestMethod]
	public void TooLittleRoomShrinksTheDigits() =>
		Assert.AreEqual(50, DigitFit.Size(120, 60, 2, 0.6), 0.001);

	[TestMethod]
	[DataRow(0.0)]
	[DataRow(-20.0)]
	public void NoRoomStillGivesAPositiveSize(double width) =>
		Assert.AreEqual(1, DigitFit.Size(120, width, 2, 0.6));

	[TestMethod]
	[DataRow(0.0)]
	[DataRow(double.NaN)]
	public void AnUnmeasuredFontKeepsTheFontSize(double ratio) =>
		Assert.AreEqual(120, DigitFit.Size(120, 60, 2, ratio));
}
