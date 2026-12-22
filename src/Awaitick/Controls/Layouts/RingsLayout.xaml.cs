namespace Awaitick.Controls.Layouts;

public sealed partial class RingsLayout : UserControl
{
	public RingsLayout(StageState state)
	{
		State = state;
		InitializeComponent();
		Loaded += (_, _) => Bindings.Update();
		Unloaded += (_, _) => Bindings.StopTracking();
	}

	public StageState State { get; }
}
