using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Resources;

[TestClass]
public class ResourceStringsTests
{
	[TestMethod]
	[DataRow("en-US")]
	[DataRow("cs-CZ")]
	public void ProDialogHasItsDefaultDescription(string culture) =>
		Assert.IsFalse(new ReswStringLocalizer(culture)["ProOnlyFeatureDescription"].ResourceNotFound);
}
