using Awaitick.Core.Models.Recurrence;

namespace Awaitick.Core.ViewModels;

/// <summary>
/// An entry of the Repeat list. The label follows the picked date, so the instance stays and its text changes.
/// </summary>
public partial class RepeatChoice : ObservableObject
{
	public RepeatChoice(RepeatOption option, string label)
	{
		Option = option;
		Label = label;
	}

	public RepeatOption Option { get; }

	[ObservableProperty]
	public partial string Label { get; set; }
}

public sealed record CelebrationChoice(int? Minutes, string Label, bool IsCustom = false);

/// <summary>
/// Hours or days. The label follows the number next to it ("1 hour", "2 hours").
/// </summary>
public partial class CelebrationUnit : ObservableObject
{
	public CelebrationUnit(int minutes, string key)
	{
		Minutes = minutes;
		Key = key;
		Label = "";
	}

	public int Minutes { get; }

	public string Key { get; }

	[ObservableProperty]
	public partial string Label { get; set; }
}

public sealed record CalculatedDateChoice(CalculatedDate Date, string Label);

/// <summary>
/// Days, weeks, months or years. The label follows the interval ("every 1 week", "every 2 weeks").
/// </summary>
public partial class FrequencyChoice : ObservableObject
{
	public FrequencyChoice(RecurrenceFrequency frequency)
	{
		Frequency = frequency;
		Label = "";
	}

	public RecurrenceFrequency Frequency { get; }

	[ObservableProperty]
	public partial string Label { get; set; }
}
