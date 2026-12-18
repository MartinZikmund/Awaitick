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

	[TestMethod]
	public void EnglishAndCzechHaveTheSameKeys()
	{
		var english = new ReswStringLocalizer("en-US").Keys.ToHashSet();
		var czech = new ReswStringLocalizer("cs-CZ").Keys.ToHashSet();

		Assert.IsEmpty(english.Except(czech), "only in English");
		Assert.IsEmpty(czech.Except(english), "only in Czech");
	}

	[TestMethod]
	[DataRow("en-US")]
	[DataRow("cs-CZ")]
	public void TheStoreErrorDialogHasAllItsStrings(string culture)
	{
		ReswStringLocalizer localizer = new(culture);

		foreach (var key in new[] { "StoreError", "PurchaseNetworkError", "PurchaseServerError", "PurchaseUnknownError" })
		{
			Assert.IsFalse(localizer[key].ResourceNotFound, key);
		}
	}
}
