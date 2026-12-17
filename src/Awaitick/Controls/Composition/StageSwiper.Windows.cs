#if !HAS_UNO
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Interactions;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Awaitick.Controls.Composition;

/// <summary>
/// An <see cref="InteractionTracker"/> holds the swipe: touch, pen and precision touchpads run on the compositor with
/// real inertia, the mouse moves the tracker from manipulation events. Expressions tie the text and the photo to it.
/// </summary>
public sealed partial class StageSwiper
{
	private Compositor _compositor = null!;
	private InteractionTracker _tracker = null!;
	private TrackerOwner _owner = null!;
	private VisualInteractionSource _source = null!;
	private Visual _photoVisual = null!;
	private Visual _textVisual = null!;
	private CompositionEasingFunction _easeIn = null!;
	private CompositionEasingFunction _easeOut = null!;
	private bool _isFollowing;
	private bool _isDragging;
	private float _dragStart;

	private float Limit => (float)(Extent * ExitShare);

	partial void Attach()
	{
		var inputVisual = ElementCompositionPreview.GetElementVisual(_input);
		_compositor = inputVisual.Compositor;
		_owner = new TrackerOwner(this);
		_tracker = InteractionTracker.CreateWithOwner(_compositor, _owner);
		_source = VisualInteractionSource.Create(inputVisual);
		_source.ManipulationRedirectionMode = VisualInteractionSourceRedirectionMode.CapableTouchpadOnly;
		_tracker.InteractionSources.Add(_source);
		_easeIn = _compositor.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0), new Vector2(1, 1));
		_easeOut = _compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0.8f), new Vector2(0.2f, 1));

		ElementCompositionPreview.SetIsTranslationEnabled(_photo, true);
		ElementCompositionPreview.SetIsTranslationEnabled(_text, true);
		_photoVisual = ElementCompositionPreview.GetElementVisual(_photo);
		_textVisual = ElementCompositionPreview.GetElementVisual(_text);

		_input.PointerPressed += OnPointerPressed;
		_input.ManipulationStarted += OnManipulationStarted;
		_input.ManipulationDelta += OnManipulationDelta;
		_input.ManipulationCompleted += OnManipulationCompleted;
		_input.SizeChanged += (_, _) => Configure();
		Configure();
	}

	partial void Configure()
	{
		var limit = Limit;
		var mode = _isEnabled ? InteractionSourceMode.EnabledWithInertia : InteractionSourceMode.Disabled;
		_source.PositionXSourceMode = IsAcross ? mode : InteractionSourceMode.Disabled;
		_source.PositionYSourceMode = IsAcross ? InteractionSourceMode.Disabled : mode;
		_input.ManipulationMode = !_isEnabled ? ManipulationModes.System
			: IsAcross ? ManipulationModes.TranslateX : ManipulationModes.TranslateY;
		if (limit <= 0)
		{
			return;
		}

		_tracker.MinPosition = Along(-limit);
		_tracker.MaxPosition = Along(limit);
		var axis = IsAcross ? "X" : "Y";
		InteractionTrackerInertiaRestingValue[] modifiers =
		[
			Rest($"this.Target.NaturalRestingPosition.{axis} > {Threshold}", $"this.Target.MaxPosition.{axis}"),
			Rest($"this.Target.NaturalRestingPosition.{axis} < -{Threshold}", $"this.Target.MinPosition.{axis}"),
			Rest("true", "0"),
		];
		if (IsAcross)
		{
			_tracker.ConfigurePositionXInertiaModifiers(modifiers);
		}
		else
		{
			_tracker.ConfigurePositionYInertiaModifiers(modifiers);
		}

		_photoVisual.CenterPoint = new Vector3(_photo.ActualSize / 2, 0);
		if (_isFollowing)
		{
			_isFollowing = false;
			Follow();
		}
	}

	partial void SlideIn(int direction)
	{
		if (!AnimationsEnabled || Limit <= 0)
		{
			Unfollow();
			_tracker.TryUpdatePosition(Vector3.Zero);
			FadeTextIn();
			return;
		}

		Follow();
		_tracker.TryUpdatePosition(Along((float)(-direction * Extent * EntryShare)));
		MoveTo(0, EntryDuration, _easeOut);
	}

	private InteractionTrackerInertiaRestingValue Rest(string condition, string value)
	{
		var rest = InteractionTrackerInertiaRestingValue.Create(_compositor);
		rest.Condition = _compositor.CreateExpressionAnimation(condition);
		rest.RestingValue = _compositor.CreateExpressionAnimation(value);
		return rest;
	}

	private Vector3 Along(float value) => IsAcross ? new Vector3(value, 0, 0) : new Vector3(0, value, 0);

	private float Axis(Vector3 value) => IsAcross ? value.X : value.Y;

	private double Axis(Point value) => IsAcross ? value.X : value.Y;

	// Ties the text and the photo to the tracker, or lets them go when animations are off.
	private void Prepare()
	{
		if (AnimationsEnabled)
		{
			Follow();
		}
		else
		{
			Unfollow();
		}
	}

	private void Follow()
	{
		if (_isFollowing || Limit <= 0)
		{
			return;
		}

		_isFollowing = true;
		var position = IsAcross ? "tracker.Position.X" : "tracker.Position.Y";
		var away = IsAcross ? $"Vector3(-{position}, 0, 0)" : $"Vector3(0, -{position}, 0)";
		var slowly = IsAcross ? $"Vector3(-{position} * share, 0, 0)" : $"Vector3(0, -{position} * share, 0)";
		Start(_textVisual, "Translation", away);
		Start(_textVisual, "Opacity", $"1 - Min(Abs({position}) / limit, 1) * 0.8");
		Start(_photoVisual, "Translation", slowly);
		Start(_photoVisual, "Scale", $"Vector3(1 + Abs({position}) * share * 2 / extent, 1 + Abs({position}) * share * 2 / extent, 1)");
	}

	private void Start(Visual visual, string property, string expression)
	{
		var animation = _compositor.CreateExpressionAnimation(expression);
		animation.SetReferenceParameter("tracker", _tracker);
		animation.SetScalarParameter("share", (float)PhotoShare);
		animation.SetScalarParameter("limit", Limit);
		animation.SetScalarParameter("extent", (float)Extent);
		visual.StartAnimation(property, animation);
	}

	private void Unfollow()
	{
		if (!_isFollowing)
		{
			return;
		}

		_isFollowing = false;
		_textVisual.StopAnimation("Translation");
		_textVisual.StopAnimation("Opacity");
		_photoVisual.StopAnimation("Translation");
		_photoVisual.StopAnimation("Scale");
		_textVisual.Properties.InsertVector3("Translation", Vector3.Zero);
		_textVisual.Opacity = 1;
		_photoVisual.Properties.InsertVector3("Translation", Vector3.Zero);
		_photoVisual.Scale = Vector3.One;
	}

	private void FadeTextIn()
	{
		var fade = _compositor.CreateScalarKeyFrameAnimation();
		fade.InsertKeyFrame(0, 0);
		fade.InsertKeyFrame(1, 1);
		fade.Duration = SettleDuration;
		_textVisual.StartAnimation("Opacity", fade);
	}

	private void MoveTo(float position, TimeSpan duration, CompositionEasingFunction easing)
	{
		var animation = _compositor.CreateVector3KeyFrameAnimation();
		animation.InsertKeyFrame(1, Along(position), easing);
		animation.Duration = duration;
		_tracker.TryUpdatePositionWithAnimation(animation);
	}

	// Touch and pen go to the compositor; the mouse stays with the manipulation events below.
	private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
	{
		if (!_isEnabled || e.Pointer.PointerDeviceType == PointerDeviceType.Mouse)
		{
			return;
		}

		Prepare();
		_source.TryRedirectForManipulation(e.GetCurrentPoint(_input));
	}

	private void OnManipulationStarted(object sender, ManipulationStartedRoutedEventArgs e)
	{
		if (!_isEnabled)
		{
			return;
		}

		Prepare();
		_isDragging = true;
		_dragStart = Axis(_tracker.Position);
		e.Handled = true;
	}

	private void OnManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
	{
		if (!_isDragging)
		{
			return;
		}

		if (_isFollowing)
		{
			var position = Math.Clamp(_dragStart - (float)Axis(e.Cumulative.Translation), -Limit, Limit);
			_tracker.TryUpdatePosition(Along(position));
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
		if (!_isFollowing)
		{
			if (direction != 0)
			{
				Commit(direction);
			}

			return;
		}

		if (direction == 0)
		{
			MoveTo(0, SettleDuration, _easeOut);
		}
		else
		{
			MoveTo(direction * Limit, ExitDuration, _easeIn);
		}
	}

	// At rest on either end the swipe went through; anywhere else it came back.
	private void OnIdle()
	{
		var position = Axis(_tracker.Position);
		var limit = Limit;
		if (limit > 0 && Math.Abs(position) >= limit - 1)
		{
			Commit(Math.Sign(position));
		}
	}

	private sealed partial class TrackerOwner(StageSwiper swiper) : IInteractionTrackerOwner
	{
		public void IdleStateEntered(InteractionTracker sender, InteractionTrackerIdleStateEnteredArgs args) =>
			swiper._input.DispatcherQueue.TryEnqueue(swiper.OnIdle);

		public void CustomAnimationStateEntered(InteractionTracker sender, InteractionTrackerCustomAnimationStateEnteredArgs args)
		{
		}

		public void InertiaStateEntered(InteractionTracker sender, InteractionTrackerInertiaStateEnteredArgs args)
		{
		}

		public void InteractingStateEntered(InteractionTracker sender, InteractionTrackerInteractingStateEnteredArgs args)
		{
		}

		public void RequestIgnored(InteractionTracker sender, InteractionTrackerRequestIgnoredArgs args)
		{
		}

		public void ValuesChanged(InteractionTracker sender, InteractionTrackerValuesChangedArgs args)
		{
		}
	}
}
#endif
