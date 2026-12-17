using System.ComponentModel;
using Awaitick.Core.Models;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Awaitick.Controls;

/// <summary>
/// Gives the container of each tile the screen reader name of its event, and keeps it up to date while the event ticks.
/// </summary>
internal sealed class TileDescriber
{
	private readonly Dictionary<CountdownViewModel, SelectorItem> _containers = new();

	public bool IsTracking(CountdownViewModel countdown) => _containers.ContainsKey(countdown);

	public void Attach(SelectorItem container, CountdownViewModel countdown)
	{
		Detach(container);
		_containers[countdown] = container;
		countdown.PropertyChanged += OnCountdownPropertyChanged;
		Describe(container, countdown);
	}

	public void Detach(SelectorItem container)
	{
		foreach (var (countdown, _) in _containers.Where(pair => pair.Value == container).ToList())
		{
			countdown.PropertyChanged -= OnCountdownPropertyChanged;
			_containers.Remove(countdown);
		}
	}

	public void DetachAll()
	{
		foreach (var countdown in _containers.Keys)
		{
			countdown.PropertyChanged -= OnCountdownPropertyChanged;
		}

		_containers.Clear();
	}

	private void OnCountdownPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(CountdownViewModel.SpokenSummary) && sender is CountdownViewModel countdown && _containers.TryGetValue(countdown, out var container))
		{
			Describe(container, countdown);
		}
	}

	// An idea without a date has no days to speak of.
	private static void Describe(SelectorItem container, CountdownViewModel countdown)
	{
		AutomationProperties.SetName(container, countdown.IdeaGlyph is null ? countdown.SpokenSummary : countdown.Name);
		AutomationProperties.SetAutomationId(container, $"EventPreview_{countdown.Id}");
	}
}
