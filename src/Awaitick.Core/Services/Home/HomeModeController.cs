namespace Awaitick.Core.Services.Home;

public enum HomeMode
{
	Previews,
	Dots,
}

/// <summary>
/// What the home page shows and when its buttons fade. Has no timer: the page waits <see cref="IdleDelay"/>
/// and calls <see cref="IdleElapsed"/>.
/// </summary>
public class HomeModeController
{
	private static readonly TimeSpan PreviewsDelay = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan DotsDelay = TimeSpan.FromSeconds(3);

	private HomeMode _mode = HomeMode.Previews;
	private bool _faded;
	private int _eventCount;
	private bool _isHeld;

	public event EventHandler? Changed;

	public HomeMode Mode => _eventCount == 1 ? HomeMode.Dots : _mode;

	public bool IsChromeVisible => !_faded || _eventCount == 0;

	public int EventCount
	{
		get => _eventCount;
		set
		{
			if (_eventCount == value)
			{
				return;
			}

			var gotSecond = _eventCount < 2 && value >= 2;
			_eventCount = value;
			if (gotSecond)
			{
				_mode = HomeMode.Previews;
			}

			if (gotSecond || value <= 1)
			{
				_faded = false;
			}

			OnChanged();
		}
	}

	public bool IsHeld
	{
		get => _isHeld;
		set
		{
			if (_isHeld == value)
			{
				return;
			}

			_isHeld = value;
			if (value)
			{
				_faded = false;
			}

			OnChanged();
		}
	}

	public TimeSpan? IdleDelay
	{
		get
		{
			if (_eventCount == 0 || _isHeld || !IsChromeVisible)
			{
				return null;
			}

			return Mode == HomeMode.Previews ? PreviewsDelay : DotsDelay;
		}
	}

	public void TapStage()
	{
		if (_eventCount == 0 || _faded)
		{
			return;
		}

		if (Mode == HomeMode.Previews)
		{
			_mode = HomeMode.Dots;
		}
		else if (_isHeld)
		{
			return;
		}
		else
		{
			_faded = true;
		}

		OnChanged();
	}

	public void TapDots()
	{
		if (_eventCount < 2 || Mode != HomeMode.Dots)
		{
			return;
		}

		_mode = HomeMode.Previews;
		_faded = false;
		OnChanged();
	}

	/// <returns>True when faded buttons came back, so the caller swallows the tap.</returns>
	public bool WakeUp()
	{
		if (!_faded || _eventCount == 0)
		{
			return false;
		}

		_faded = false;
		OnChanged();
		return true;
	}

	public void IdleElapsed()
	{
		if (IdleDelay is null)
		{
			return;
		}

		// Previews calm down to the dots first; the buttons go one wait later.
		if (Mode == HomeMode.Previews)
		{
			_mode = HomeMode.Dots;
		}
		else
		{
			_faded = true;
		}

		OnChanged();
	}

	/// <returns>True when it did something.</returns>
	public bool GoBack()
	{
		if (_eventCount < 2 || Mode != HomeMode.Dots)
		{
			return false;
		}

		_mode = HomeMode.Previews;
		_faded = false;
		OnChanged();
		return true;
	}

	public void ShowEventOnly()
	{
		_mode = HomeMode.Dots;
		_faded = false;
		OnChanged();
	}

	private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
