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

public sealed record CelebrationUnit(int Minutes, string Label);

public sealed record CalculatedDateChoice(CalculatedDate Date, string Label);

public sealed record FrequencyChoice(RecurrenceFrequency Frequency, string Label);
