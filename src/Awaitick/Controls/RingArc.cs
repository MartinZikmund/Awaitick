using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Awaitick.Controls;

/// <summary>
/// A ring filled clockwise from the top by <see cref="Progress"/>, drawn on the compositor.
/// </summary>
public sealed partial class RingArc : UserControl
{
	private static readonly TimeSpan SweepDuration = TimeSpan.FromMilliseconds(450);

	private ShapeVisual? _visual;
	private CompositionEllipseGeometry? _trackGeometry;
	private CompositionEllipseGeometry? _arcGeometry;
	private CompositionSpriteShape? _track;
	private CompositionSpriteShape? _arc;

	public RingArc()
	{
		IsTabStop = false;
		IsHitTestVisible = false;
		SizeChanged += (_, _) => Draw();
	}

	public double Progress
	{
		get => (double)GetValue(ProgressProperty);
		set => SetValue(ProgressProperty, value);
	}

	public static DependencyProperty ProgressProperty { get; } =
		DependencyProperty.Register(nameof(Progress), typeof(double), typeof(RingArc), new PropertyMetadata(0.0, OnProgressChanged));

	public double Thickness
	{
		get => (double)GetValue(ThicknessProperty);
		set => SetValue(ThicknessProperty, value);
	}

	public static DependencyProperty ThicknessProperty { get; } =
		DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(RingArc), new PropertyMetadata(4.0, (d, _) => ((RingArc)d).Draw()));

	public Color RingColor
	{
		get => (Color)GetValue(RingColorProperty);
		set => SetValue(RingColorProperty, value);
	}

	public static DependencyProperty RingColorProperty { get; } =
		DependencyProperty.Register(nameof(RingColor), typeof(Color), typeof(RingArc), new PropertyMetadata(Microsoft.UI.Colors.White, (d, _) => ((RingArc)d).Draw()));

	public Color TrackColor
	{
		get => (Color)GetValue(TrackColorProperty);
		set => SetValue(TrackColorProperty, value);
	}

	public static DependencyProperty TrackColorProperty { get; } =
		DependencyProperty.Register(nameof(TrackColor), typeof(Color), typeof(RingArc), new PropertyMetadata(Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF), (d, _) => ((RingArc)d).Draw()));

	private static void OnProgressChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
	{
		var ring = (RingArc)sender;
		if (ring._arcGeometry is not { } geometry)
		{
			return;
		}

		var from = (float)Math.Clamp((double)args.OldValue, 0, 1);
		var to = (float)Math.Clamp((double)args.NewValue, 0, 1);

		// Counting down sweeps; a unit starting over (59 after 0) jumps.
		if (to < from && new UISettings().AnimationsEnabled)
		{
			var animation = geometry.Compositor.CreateScalarKeyFrameAnimation();
			animation.InsertKeyFrame(0, from);
			animation.InsertKeyFrame(1, to);
			animation.Duration = SweepDuration;
			geometry.StartAnimation(nameof(CompositionGeometry.TrimEnd), animation);
		}
		else
		{
			geometry.StopAnimation(nameof(CompositionGeometry.TrimEnd));
			geometry.TrimEnd = to;
		}
	}

	private void Draw()
	{
		var size = (float)Math.Min(ActualWidth, ActualHeight);
		if (size <= 0)
		{
			return;
		}

		var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;
		if (_visual is null)
		{
			// The ellipse outline starts at the top and runs clockwise.
			_visual = compositor.CreateShapeVisual();
			_trackGeometry = compositor.CreateEllipseGeometry();
			_arcGeometry = compositor.CreateEllipseGeometry();
			_track = compositor.CreateSpriteShape(_trackGeometry);
			_arc = compositor.CreateSpriteShape(_arcGeometry);
			_visual.Shapes.Add(_track);
			_visual.Shapes.Add(_arc);
			ElementCompositionPreview.SetElementChildVisual(this, _visual);
		}

		var thickness = (float)Thickness;
		var center = new Vector2(size / 2);
		var radius = new Vector2((size - thickness) / 2);
		_visual.Size = new Vector2(size);
		_visual.Offset = new Vector3((float)(ActualWidth - size) / 2, (float)(ActualHeight - size) / 2, 0);

		foreach (var (shape, geometry, color) in new[] { (_track!, _trackGeometry!, TrackColor), (_arc!, _arcGeometry!, RingColor) })
		{
			geometry.Center = center;
			geometry.Radius = radius;
			shape.StrokeThickness = thickness;
			shape.StrokeBrush = compositor.CreateColorBrush(color);
		}

		_arcGeometry!.TrimEnd = (float)Math.Clamp(Progress, 0, 1);
	}
}
