#if HAS_UNO
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace Awaitick.Controls.Composition;

/// <summary>
/// Manipulation events move render transforms, and storyboards finish the swipe.
/// </summary>
// Uno: InteractionTracker with VisualInteractionSource redirection is not used here (not tried on Uno yet).
public sealed partial class StageSwiper
{
	private readonly TranslateTransform _textShift = new();
	private readonly CompositeTransform _photoShift = new();
	private Storyboard? _running;
	private bool _isDragging;

	private double Limit => Extent * ExitShare;

	partial void Attach()
	{
		_text.RenderTransform = _textShift;
		_photo.RenderTransform = _photoShift;
		_photo.RenderTransformOrigin = new Point(0.5, 0.5);
		_input.ManipulationStarted += OnManipulationStarted;
		_input.ManipulationDelta += OnManipulationDelta;
		_input.ManipulationCompleted += OnManipulationCompleted;
		Configure();
	}

	partial void Configure() =>
		_input.ManipulationMode = !_isEnabled ? ManipulationModes.System
			: IsAcross ? ManipulationModes.TranslateX : ManipulationModes.TranslateY;

	partial void SlideIn(int direction)
	{
		if (!AnimationsEnabled || Limit <= 0)
		{
			Place(0);
			FadeTextIn();
			return;
		}

		Slide(direction * Extent * EntryShare, 0, EntryDuration, new CubicEase { EasingMode = EasingMode.EaseOut }, null);
	}

	private double Axis(Point value) => IsAcross ? value.X : value.Y;

	// The text's offset along the swipe; the photo and the text's fade follow from it.
	private void Place(double offset)
	{
		StopRunning();
		if (IsAcross)
		{
			_textShift.X = offset;
			_photoShift.TranslateX = offset * PhotoShare;
		}
		else
		{
			_textShift.Y = offset;
			_photoShift.TranslateY = offset * PhotoShare;
		}

		_text.Opacity = OpacityAt(offset);
		_photoShift.ScaleX = _photoShift.ScaleY = ScaleAt(offset);
	}

	private double OpacityAt(double offset) => Limit <= 0 ? 1 : 1 - Math.Min(Math.Abs(offset) / Limit, 1) * 0.8;

	private double ScaleAt(double offset) => Extent <= 0 ? 1 : 1 + Math.Abs(offset) * PhotoShare * 2 / Extent;

	private double CurrentOffset => IsAcross ? _textShift.X : _textShift.Y;

	private void Slide(double from, double to, TimeSpan duration, EasingFunctionBase easing, Action? done)
	{
		Place(from);
		var axis = IsAcross ? "X" : "Y";
		Storyboard storyboard = new();
		storyboard.Children.Add(Animation(_textShift, axis, to, duration, easing));
		storyboard.Children.Add(Animation(_text, nameof(UIElement.Opacity), OpacityAt(to), duration, easing));
		storyboard.Children.Add(Animation(_photoShift, $"Translate{axis}", to * PhotoShare, duration, easing));
		storyboard.Children.Add(Animation(_photoShift, nameof(CompositeTransform.ScaleX), ScaleAt(to), duration, easing));
		storyboard.Children.Add(Animation(_photoShift, nameof(CompositeTransform.ScaleY), ScaleAt(to), duration, easing));
		storyboard.Completed += (_, _) =>
		{
			if (_running == storyboard)
			{
				Place(to);
				done?.Invoke();
			}
		};
		_running = storyboard;
		storyboard.Begin();
	}

	private void FadeTextIn()
	{
		var fade = Animation(_text, nameof(UIElement.Opacity), 1, SettleDuration, null);
		fade.From = 0;
		Storyboard storyboard = new();
		storyboard.Children.Add(fade);
		_running = storyboard;
		storyboard.Begin();
	}

	private static DoubleAnimation Animation(DependencyObject target, string property, double to, TimeSpan duration, EasingFunctionBase? easing)
	{
		DoubleAnimation animation = new() { To = to, Duration = duration, EasingFunction = easing };
		Storyboard.SetTarget(animation, target);
		Storyboard.SetTargetProperty(animation, property);
		return animation;
	}

	private void StopRunning()
	{
		var running = _running;
		_running = null;
		running?.Stop();
	}

	private void OnManipulationStarted(object sender, ManipulationStartedRoutedEventArgs e)
	{
		if (!_isEnabled)
		{
			return;
		}

		_isDragging = true;
		e.Handled = true;
	}

	private void OnManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
	{
		if (!_isDragging)
		{
			return;
		}

		if (AnimationsEnabled)
		{
			Place(Math.Clamp(Axis(e.Cumulative.Translation), -Limit, Limit));
		}

		e.Handled = true;
	}

	private void OnManipulationCompleted(object sender, ManipulationCompletedRoutedEventArgs e)
	{
		if (!_isDragging)
		{
			return;
		}

		_isDragging = false;
		e.Handled = true;
		var direction = DirectionOf(-Axis(e.Cumulative.Translation), -Axis(e.Velocities.Linear));
		if (!AnimationsEnabled)
		{
			if (direction != 0)
			{
				Commit(direction);
			}

			return;
		}

		var from = CurrentOffset;
		if (direction == 0)
		{
			Slide(from, 0, SettleDuration, new CubicEase { EasingMode = EasingMode.EaseOut }, null);
		}
		else
		{
			Slide(from, -direction * Limit, ExitDuration, new CubicEase { EasingMode = EasingMode.EaseIn }, () => Commit(direction));
		}
	}
}
#endif
