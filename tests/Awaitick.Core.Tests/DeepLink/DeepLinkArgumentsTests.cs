using Awaitick.Core.Services.DeepLink;

namespace Awaitick.Core.Tests.DeepLink;

[TestClass]
public class DeepLinkArgumentsTests
{
	[TestMethod]
	public void ReadsTheEventOfANotification() =>
		Assert.AreEqual("0d8c50c5-6934", DeepLinkArguments.GetCountdownId("action=viewCountdown&countdownId=0d8c50c5-6934"));

	[TestMethod]
	public void ReadsTheEventAlone() =>
		Assert.AreEqual("abc", DeepLinkArguments.GetCountdownId("countdownId=abc"));

	[TestMethod]
	public void IgnoresSpacesAroundTheText() =>
		Assert.AreEqual("abc", DeepLinkArguments.GetCountdownId("  countdownId=abc "));

	[TestMethod]
	public void TakesTheFirstOfRepeatedKeys() =>
		Assert.AreEqual("abc", DeepLinkArguments.GetCountdownId("countdownId=abc&countdownId=def"));

	[TestMethod]
	[DataRow(null)]
	[DataRow("")]
	[DataRow("action=viewCountdown")]
	[DataRow("countdownId=")]
	[DataRow("-ServerName:App.AppXabc.mca")]
	[DataRow("something")]
	public void NoEventWithoutAnId(string? arguments) =>
		Assert.IsNull(DeepLinkArguments.GetCountdownId(arguments));
}
