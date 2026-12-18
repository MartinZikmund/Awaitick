using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Models.Presets;
using Awaitick.Services.Dialogs;
using Microsoft.UI.Xaml.Automation;

namespace Awaitick.Controls;

/// <summary>
/// A still of a Pro layout for the hint: a made-up trip drawn by the same stage as the real events.
/// </summary>
internal sealed class ProHintPreview : IProHintPreview
{
	public UIElement Create()
	{
		var model = EventPresets.GetByKey("Trip")!.Create();
		model.Id = "pro-hint";
		model.TargetDateTime = DateTimeOffset.Now.AddDays(23).AddHours(5);
		model.Layout = CountdownLayout.Rings;

		EventStage stage = new() { Countdown = new CountdownViewModel(model, null), IsHitTestVisible = false, IsTabStop = false };
		AutomationProperties.SetAccessibilityView(stage, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
		return stage;
	}
}
