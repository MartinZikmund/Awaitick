namespace Awaitick.Controls.Editor;

/// <summary>
/// Radio chips for one choice of the editor: each chip's <c>Tag</c> names its value.
/// </summary>
internal sealed class ChipGroup<T> where T : struct, Enum
{
	private readonly RadioButton[] _chips;
	private readonly Func<T> _get;
	private bool _isUpdating;

	public ChipGroup(Func<T> get, Action<T> set, params RadioButton[] chips)
	{
		_get = get;
		_chips = chips;
		foreach (var chip in chips)
		{
			chip.Checked += (_, _) =>
			{
				if (!_isUpdating)
				{
					set(Enum.Parse<T>((string)chip.Tag));
				}
			};
		}
	}

	public void Update()
	{
		var value = _get().ToString();
		_isUpdating = true;
		foreach (var chip in _chips)
		{
			chip.IsChecked = (string)chip.Tag == value;
		}

		_isUpdating = false;
	}
}
