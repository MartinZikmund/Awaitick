using System.Numerics;
using Awaitick.Core.Services.Display;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Windows.Foundation;
using Windows.UI;

namespace Awaitick.Controls;

/// <summary>
/// The soft shade under the text: full strength behind the text, fading out above, below and beside it.
/// Drawn as a colour gradient masked by a second gradient, so it fades both ways.
/// </summary>
public sealed partial class StageShade : UserControl
{
	private SpriteVisual? _visual;
	private CompositionLinearGradientBrush? _across;
	private CompositionLinearGradientBrush? _down;

	public StageShade()
	{
		IsTabStop = false;
		IsHitTestVisible = false;
	}

	/// <param name="area">Where the text is, in this control's coordinates.</param>
	/// <param name="isCentred">Fades on both sides; otherwise the text is on the left and the shade runs to the left edge.</param>
	public void Show(Rect area, Color color, double strength, bool isCentred)
	{
		var width = ActualWidth;
		var height = ActualHeight;
		if (width <= 0 || height <= 0 || area.IsEmpty)
		{
			return;
		}

		EnsureVisual();
		var fadeAcross = Math.Max(area.Width * 0.8, width * 0.25);
		var fadeDown = Math.Max(area.Height * 0.8, height * 0.2);
		var left = area.Left / width;
		var right = area.Right / width;

		var across = isCentred
			? ShadeRamp.Get(left - fadeAcross / width, left, right, right + fadeAcross / width)
			: ShadeRamp.Get(-1, -1, right, right + fadeAcross / width);
		var down = ShadeRamp.Get((area.Top - fadeDown) / height, area.Top / height, area.Bottom / height, (area.Bottom + fadeDown) / height);

		Fill(_across!, across, Color.FromArgb((byte)Math.Round(strength * 255), color.R, color.G, color.B));
		Fill(_down!, down, Microsoft.UI.Colors.Black);
		_visual!.Size = new Vector2((float)width, (float)height);
		_visual.IsVisible = true;
	}

	public void Hide()
	{
		if (_visual is not null)
		{
			_visual.IsVisible = false;
		}
	}

	private static void Fill(CompositionLinearGradientBrush brush, IReadOnlyList<ShadeStop> stops, Color color)
	{
		brush.ColorStops.Clear();
		foreach (var stop in stops)
		{
			var alpha = (byte)Math.Round(color.A * stop.Strength);
			brush.ColorStops.Add(brush.Compositor.CreateColorGradientStop((float)stop.Offset, Color.FromArgb(alpha, color.R, color.G, color.B)));
		}
	}

	private void EnsureVisual()
	{
		if (_visual is not null)
		{
			return;
		}

		var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;
		_across = compositor.CreateLinearGradientBrush();
		_across.StartPoint = new Vector2(0, 0.5f);
		_across.EndPoint = new Vector2(1, 0.5f);
		_down = compositor.CreateLinearGradientBrush();
		_down.StartPoint = new Vector2(0.5f, 0);
		_down.EndPoint = new Vector2(0.5f, 1);

		var mask = compositor.CreateMaskBrush();
		mask.Source = _across;
		mask.Mask = _down;
		_visual = compositor.CreateSpriteVisual();
		_visual.Brush = mask;
		ElementCompositionPreview.SetElementChildVisual(this, _visual);
	}
}
