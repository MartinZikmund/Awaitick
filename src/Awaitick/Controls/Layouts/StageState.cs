using Awaitick.Core.Models;
using Awaitick.Core.Services.Display;
using Microsoft.UI.Text;
using Windows.UI;
using Windows.UI.Text;

namespace Awaitick.Controls.Layouts;

/// <summary>
/// What the layouts of one <see cref="EventStage"/> draw with. Lives and dies with its stage.
/// </summary>
public sealed partial class StageState : ObservableObject
{
	[ObservableProperty]
	public partial CountdownViewModel? Countdown { get; set; }

	[ObservableProperty]
	public partial StageMetrics Metrics { get; set; } = StageMetrics.Get(1366, 768);

	/// <summary>
	/// Room for the text across the stage, after insets and side margins.
	/// </summary>
	[ObservableProperty]
	public partial double ContentWidth { get; set; } = 1200;

	[ObservableProperty]
	public partial FontFamily EventFont { get; set; } = new("Segoe UI");

	[ObservableProperty]
	public partial FontWeight EventFontWeight { get; set; } = FontWeights.Bold;

	[ObservableProperty]
	public partial Color TextColor { get; set; } = Microsoft.UI.Colors.White;

	[ObservableProperty]
	public partial Brush TextBrush { get; set; } = new SolidColorBrush(Microsoft.UI.Colors.White);

	/// <summary>
	/// The tinted glass behind tags and cards.
	/// </summary>
	[ObservableProperty]
	public partial Color GlassColor { get; set; } = Color.FromArgb(0x88, 0, 0, 0);

	[ObservableProperty]
	public partial bool IsGlassFrosted { get; set; } = true;

	[ObservableProperty]
	public partial Brush GlassBorderBrush { get; set; } = new SolidColorBrush(Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF));

	[ObservableProperty]
	public partial Color RingTrackColor { get; set; } = Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF);

	[ObservableProperty]
	public partial Brush DiscBrush { get; set; } = new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0));

	[ObservableProperty]
	public partial bool IsNameEditable { get; set; }

	[ObservableProperty]
	public partial string EditableName { get; set; } = "";

	public event EventHandler? DateRequested;

	public void RequestDate() => DateRequested?.Invoke(this, EventArgs.Empty);
}
