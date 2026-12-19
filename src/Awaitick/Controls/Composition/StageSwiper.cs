using Windows.UI.ViewManagement;

namespace Awaitick.Controls.Composition;

/// <summary>
/// Swiping between events: the text follows the finger or the mouse, the photo follows more slowly,
/// and a swipe past <see cref="Threshold"/> or a flick moves on to the next or previous event, which then slides in.
/// It loops: the page decides which event is next. With animations off nothing moves; the new text only fades in.
/// </summary>
public sealed partial class StageSwiper
{
	private const double Threshold = 40;

	// The photo moves this share of the text's way; it grows just enough to never show an edge.
	private const double PhotoShare = 0.2;

	// How far the text goes, as a share of the stage, before the next event comes in.
	private const double ExitShare = 0.5;

	// Where the next event's text starts, as a share of the stage.
	private const double EntryShare = 0.35;

	private static readonly TimeSpan ExitDuration = TimeSpan.FromMilliseconds(180);
	private static readonly TimeSpan SettleDuration = TimeSpan.FromMilliseconds(260);
	private static readonly TimeSpan EntryDuration = TimeSpan.FromMilliseconds(340);

	private readonly FrameworkElement _input;
	private readonly UIElement _photo;
	private readonly UIElement _text;
	private readonly UISettings _uiSettings = new();
	private Orientation _orientation = Orientation.Horizontal;
	private bool _isEnabled;

	/// <param name="input">Receives the touches and the mouse; usually the area behind the buttons.</param>
	/// <param name="photo">Moves slowly.</param>
	/// <param name="text">Follows the finger.</param>
	public StageSwiper(FrameworkElement input, UIElement photo, UIElement text)
	{
		_input = input;
		_photo = photo;
		_text = text;
		Attach();
	}

	/// <summary>
	/// A swipe went through: 1 for the next event, -1 for the previous one. Show it before this returns.
	/// </summary>
	public event EventHandler<int>? Swiped;

	/// <summary>
	/// Left and right when the previews are at the bottom, up and down when they are on the side.
	/// </summary>
	public Orientation Orientation
	{
		get => _orientation;
		set
		{
			if (_orientation != value)
			{
				_orientation = value;
				Configure();
			}
		}
	}

	public bool IsEnabled
	{
		get => _isEnabled;
		set
		{
			if (_isEnabled != value)
			{
				_isEnabled = value;
				Configure();
			}
		}
	}

	private bool IsAcross => _orientation == Orientation.Horizontal;

	private double Extent => IsAcross ? _input.ActualWidth : _input.ActualHeight;

	private bool AnimationsEnabled => _uiSettings.AnimationsEnabled;

	/// <summary>
	/// Moves on as a swipe would, for the arrow keys: 1 for the next event, -1 for the previous one.
	/// </summary>
	public void Go(int direction) => Commit(direction);

	private void Commit(int direction)
	{
		Swiped?.Invoke(this, direction);
		SlideIn(direction);
	}

	private static int DirectionOf(double distance, double velocity) =>
		Math.Abs(distance) > Threshold ? Math.Sign(distance)
		: Math.Abs(velocity) > 0.5 ? Math.Sign(velocity)
		: 0;

	partial void Attach();

	partial void Configure();

	partial void SlideIn(int direction);
}
