namespace Awaitick.Core.Services.Home;

public enum EditorPanelPlacement
{
	/// <summary>Across the width, under the event, above the buttons.</summary>
	Below,

	/// <summary>Full height on the right, the event on the left.</summary>
	Right,

	/// <summary>Centred at the bottom, the event above it.</summary>
	Bottom,

	/// <summary>Floating on the right above the buttons, the event on the left.</summary>
	Floating,
}

/// <summary>
/// Where the editor's panel and its four buttons go, following the spec's size table and the approved mockup.
/// Sizes are before <see cref="Scale"/>, which grows the panel and the buttons on very wide screens.
/// </summary>
public sealed record EditorMetrics(
	StageSizeClass Size,
	EditorPanelPlacement Placement,
	double PanelWidth,
	double PanelMaxHeight,
	Thickness PanelMargin,
	bool StacksButtonLabels,
	bool CentresButtons,
	Thickness ButtonsMargin,
	double ButtonsHeight,
	double Scale)
{
	public const double ButtonHeight = 40;
	public const double StackedButtonHeight = 52;
	private const double TrayChrome = 14;
	private const double Gap = 10;
	private const double PanelWidthDefault = 480;
	private const double ShortPanelWidth = 370;
	private const double RoomForTheEvent = 150;
	private const double VeryWideScale = 1.25;

	/// <param name="topBarBottom">Where Cancel and Done end; the panel stays below it.</param>
	public static EditorMetrics Get(double width, double height, double topBarBottom)
	{
		var size = StageSize.Get(width, height);
		switch (size)
		{
			case StageSizeClass.Narrow:
			{
				var buttons = StackedButtonHeight + TrayChrome;
				var bottom = 12 + buttons + 8;
				var maxHeight = Math.Max(160, Math.Min(0.56 * height, height - topBarBottom - bottom - RoomForTheEvent));
				return new(size, EditorPanelPlacement.Below, double.NaN, maxHeight, new Thickness(Gap, 0, Gap, bottom),
					StacksButtonLabels: true, CentresButtons: true, new Thickness(0, 0, 0, 12), buttons, 1);
			}

			case StageSizeClass.Short:
			{
				var buttons = StackedButtonHeight + TrayChrome;
				var panelWidth = Math.Min(ShortPanelWidth, 0.5 * width);
				return new(size, EditorPanelPlacement.Right, panelWidth, height - topBarBottom - Gap, new Thickness(0, topBarBottom, Gap, Gap),
					StacksButtonLabels: true, CentresButtons: false, new Thickness(Gap, 0, 0, 8), buttons, 1);
			}

			case StageSizeClass.Medium:
			{
				var buttons = ButtonHeight + TrayChrome;
				var bottom = 20 + buttons + Gap;
				var maxHeight = Math.Max(200, Math.Min(0.5 * height, height - topBarBottom - bottom - RoomForTheEvent));
				return new(size, EditorPanelPlacement.Bottom, Math.Min(PanelWidthDefault, width - 2 * Gap), maxHeight, new Thickness(0, 0, 0, bottom),
					StacksButtonLabels: false, CentresButtons: true, new Thickness(0, 0, 0, 20), buttons, 1);
			}

			default:
			{
				var scale = size == StageSizeClass.VeryWide ? VeryWideScale : 1;
				var buttons = ButtonHeight + TrayChrome;
				var bottom = 20 + scale * buttons + Gap;
				var maxHeight = (height - topBarBottom - bottom - Gap) / scale;
				return new(size, EditorPanelPlacement.Floating, PanelWidthDefault, maxHeight, new Thickness(0, 0, Math.Round(0.05 * width), bottom),
					StacksButtonLabels: false, CentresButtons: true, new Thickness(0, 0, 0, 20), buttons, scale);
			}
		}
	}

	/// <summary>
	/// The space the event's text keeps clear of, given how big the open panel really is (zero when closed).
	/// </summary>
	public Thickness ContentInset(double topBarBottom, double panelWidth, double panelHeight)
	{
		var buttons = ButtonsMargin.Bottom + Scale * ButtonsHeight + 8;
		var isOpen = panelWidth > 0 && panelHeight > 0;
		return Placement switch
		{
			EditorPanelPlacement.Right when isOpen => new Thickness(0, topBarBottom, Scale * panelWidth + PanelMargin.Right + Gap, buttons),
			EditorPanelPlacement.Below or EditorPanelPlacement.Bottom when isOpen => new Thickness(0, topBarBottom, 0, PanelMargin.Bottom + Scale * panelHeight + 8),
			EditorPanelPlacement.Floating when isOpen => new Thickness(0, topBarBottom, PanelMargin.Right + Scale * panelWidth + 24, buttons),
			_ => new Thickness(0, topBarBottom, 0, buttons),
		};
	}
}
