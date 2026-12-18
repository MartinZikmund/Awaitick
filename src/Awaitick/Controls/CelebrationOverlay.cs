using System.Numerics;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Display;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Hosting;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace Awaitick.Controls;

/// <summary>
/// Plays a celebration effect: shapes moved by the compositor for <see cref="CelebrationPlanner.Length"/>, then taken away.
/// The shapes are kept for the next time. Nothing plays while the system asks for no animations, in high contrast
/// or while the window is hidden.
/// </summary>
public sealed partial class CelebrationOverlay : Grid
{
	private static readonly string[] AnimatedProperties = ["Offset", "Opacity", "RotationAngleInDegrees", "Scale"];

	private readonly List<Piece> _pool = new();
	private readonly DispatcherQueueTimer _end;
	private readonly AccessibilitySettings _accessibility = new();
	private readonly UISettings _uiSettings = new();
	private ContainerVisual? _container;
	private XamlRoot? _xamlRoot;

	public CelebrationOverlay()
	{
		IsHitTestVisible = false;
		AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);
		_end = DispatcherQueue.GetForCurrentThread().CreateTimer();
		_end.IsRepeating = false;
		_end.Tick += (_, _) => Stop();
		SizeChanged += (_, _) => Clip = new RectangleGeometry { Rect = new Rect(0, 0, ActualWidth, ActualHeight) };
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
	}

	public bool IsPlaying { get; private set; }

	public event EventHandler? IsPlayingChanged;

	/// <summary>
	/// Effects may play: the system allows animations and high contrast is off.
	/// </summary>
	public bool CanPlay => _uiSettings.AnimationsEnabled && !_accessibility.HighContrast;

	/// <summary>
	/// Plays the effect from the start, stopping one that is playing.
	/// </summary>
	/// <returns>Whether it started; not when effects cannot play, or the overlay is not on screen or has no size.</returns>
	public bool Play(CelebrationEffect effect)
	{
		Stop();
		if (!IsLoaded || !CanPlay || XamlRoot?.IsHostVisible == false)
		{
			return false;
		}

		var pieces = CelebrationPlanner.Plan(effect, ActualWidth, ActualHeight, Environment.TickCount);
		if (pieces.Count == 0)
		{
			return false;
		}

		var container = _container ??= CreateContainer();
		var linear = container.Compositor.CreateLinearEasingFunction();
		for (var i = 0; i < pieces.Count; i++)
		{
			if (i == _pool.Count)
			{
				_pool.Add(new Piece(container.Compositor));
			}

			_pool[i].Start(pieces[i], linear);
			container.Children.InsertAtTop(_pool[i].Visual);
		}

		_end.Interval = CelebrationPlanner.Length;
		_end.Start();
		SetPlaying(true);
		return true;
	}

	public void Stop()
	{
		_end.Stop();
		if (_container is { } container && container.Children.Count > 0)
		{
			foreach (var piece in _pool)
			{
				piece.Stop();
			}

			container.Children.RemoveAll();
		}

		SetPlaying(false);
	}

	private ContainerVisual CreateContainer()
	{
		var container = ElementCompositionPreview.GetElementVisual(this).Compositor.CreateContainerVisual();
		ElementCompositionPreview.SetElementChildVisual(this, container);
		return container;
	}

	private void SetPlaying(bool isPlaying)
	{
		if (IsPlaying != isPlaying)
		{
			IsPlaying = isPlaying;
			IsPlayingChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		Unhook();
		_xamlRoot = XamlRoot;
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed += OnXamlRootChanged;
		}
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		Unhook();
		Stop();
	}

	private void Unhook()
	{
		if (_xamlRoot is not null)
		{
			_xamlRoot.Changed -= OnXamlRootChanged;
			_xamlRoot = null;
		}
	}

	private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
	{
		if (!sender.IsHostVisible)
		{
			Stop();
		}
	}

	/// <summary>
	/// One shape on its own visual, so it can move, turn, flip over and fade.
	/// </summary>
	private sealed class Piece
	{
		// A share of the way: how quickly a waiting shape appears.
		private const float Blink = 0.001f;

		private readonly CompositionRoundedRectangleGeometry _geometry;
		private readonly CompositionColorBrush _brush;

		public Piece(Compositor compositor)
		{
			_geometry = compositor.CreateRoundedRectangleGeometry();
			_brush = compositor.CreateColorBrush();
			var shape = compositor.CreateSpriteShape(_geometry);
			shape.FillBrush = _brush;
			Visual = compositor.CreateShapeVisual();
			Visual.Shapes.Add(shape);
		}

		public ShapeVisual Visual { get; }

		public void Start(CelebrationPiece piece, CompositionEasingFunction linear)
		{
			var size = new Vector2((float)piece.Width, (float)piece.Height);
			var half = new Vector3(size / 2, 0);
			_geometry.Size = size;
			_geometry.CornerRadius = piece.Shape == CelebrationShape.Dot ? size / 2 : new Vector2(1.5f);
			_brush.Color = piece.Color;
			Visual.Size = size;
			Visual.CenterPoint = half;
			Visual.Offset = Position(piece.Path[0]) - half;
			Visual.Opacity = 0;
			Visual.RotationAngleInDegrees = (float)piece.Angle;
			Visual.Scale = Vector3.One;

			// Uno: KeyFrameAnimation.DelayTime is not implemented, so each animation starts at once and its first part waits.
			var total = piece.Delay + piece.Duration;
			var wait = (float)(piece.Delay / total);
			float At(double progress) => wait + (float)progress * (1 - wait);

			var compositor = Visual.Compositor;
			var offset = compositor.CreateVector3KeyFrameAnimation();
			offset.InsertKeyFrame(0, Position(piece.Path[0]) - half, linear);
			foreach (var point in piece.Path)
			{
				offset.InsertKeyFrame(At(point.Progress), Position(point) - half, linear);
			}

			Run("Offset", offset, total);

			var opacity = compositor.CreateScalarKeyFrameAnimation();
			opacity.InsertKeyFrame(0, 0, linear);
			if (wait > Blink)
			{
				opacity.InsertKeyFrame(wait - Blink, 0, linear);
			}

			foreach (var fade in piece.Fade)
			{
				opacity.InsertKeyFrame(At(fade.Progress), (float)fade.Opacity, linear);
			}

			Run("Opacity", opacity, total);

			if (piece.Spin != 0)
			{
				var spin = compositor.CreateScalarKeyFrameAnimation();
				spin.InsertKeyFrame(0, (float)piece.Angle, linear);
				spin.InsertKeyFrame(At(0), (float)piece.Angle, linear);
				spin.InsertKeyFrame(1, (float)(piece.Angle + piece.Spin), linear);
				Run("RotationAngleInDegrees", spin, total);
			}

			// Flipping over looks like the strip narrowing to an edge and widening again.
			if (piece.Flips > 0)
			{
				var flip = compositor.CreateVector3KeyFrameAnimation();
				flip.InsertKeyFrame(0, Vector3.One, linear);
				var steps = (int)Math.Ceiling(piece.Flips * 8);
				for (var step = 0; step <= steps; step++)
				{
					var progress = (double)step / steps;
					flip.InsertKeyFrame(At(progress), new Vector3((float)Math.Cos(2 * Math.PI * piece.Flips * progress), 1, 1), linear);
				}

				Run("Scale", flip, total);
			}
		}

		public void Stop()
		{
			foreach (var property in AnimatedProperties)
			{
				Visual.StopAnimation(property);
			}

			Visual.Opacity = 0;
		}

		private static Vector3 Position(CelebrationPoint point) => new((float)point.X, (float)point.Y, 0);

		private void Run(string property, KeyFrameAnimation animation, TimeSpan duration)
		{
			animation.Duration = duration;
			Visual.StartAnimation(property, animation);
		}
	}
}
