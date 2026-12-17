namespace Awaitick.Core.ViewModels;

public partial class CountdownEditorViewModel
{
	public class NavigationModel
	{
		public NavigationModel()
		{
		}

		private NavigationModel(string id)
		{
			if (id == null) throw new ArgumentNullException(nameof(id));
			Mode = EditorMode.Edit;
			Id = id;
		}

		public static NavigationModel CreateAdd() => new();

		public static NavigationModel CreateAddFromPreset(string presetKey, EditorPanel? openPanel = null) =>
			new() { Mode = EditorMode.Add, PresetKey = presetKey, OpenPanel = openPanel };

		public static NavigationModel CreateEdit(string id) => new(id);

		public string Id { get; set; } = "";

		public EditorMode Mode { get; set; } = EditorMode.Add;

		public string? PresetKey { get; set; }

		/// <summary>
		/// The panel the editor opens on; null leaves all closed.
		/// </summary>
		public EditorPanel? OpenPanel { get; set; }
	}
}
