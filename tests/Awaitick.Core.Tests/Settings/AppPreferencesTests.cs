using Awaitick.Core.Services.Settings;
using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Settings;

[TestClass]
public class AppPreferencesTests
{
	[TestMethod]
	public void SwitchingMovingBackgroundsTellsWhoeverIsShowingAPhoto()
	{
		AppPreferences preferences = new(new FakePreferences());
		var raised = 0;
		preferences.MovingBackgroundsChanged += (_, _) => raised++;

		preferences.MovingBackgrounds = false;

		Assert.AreEqual(1, raised);
		Assert.IsFalse(preferences.MovingBackgrounds);
	}

	[TestMethod]
	public void SettingTheSameValueAgainIsNoChange()
	{
		AppPreferences preferences = new(new FakePreferences());
		var raised = 0;
		preferences.MovingBackgroundsChanged += (_, _) => raised++;

		preferences.MovingBackgrounds = true;

		Assert.AreEqual(0, raised);
	}
}
