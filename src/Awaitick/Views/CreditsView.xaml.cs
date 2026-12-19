using Awaitick.Core.Models.Credits;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Localization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Windows.Storage;
using VirtualKey = Windows.System.VirtualKey;

namespace Awaitick.Views;

/// <summary>
/// Who made the photos and fonts. The licence texts ship with the app, so the page works offline.
/// </summary>
public sealed partial class CreditsView : CreditsViewBase
{
	private const string LicenceTextId = "LicenceText";

	public CreditsView()
	{
		InitializeComponent();
	}

	public static string By(string authors) => string.Format(Localizer.Instance.GetString("Credits_By"), authors);

	public static Uri? UriOf(string? source) => source is null ? null : new Uri(source);

	public static Visibility HideWhen(bool condition) => condition ? Visibility.Collapsed : Visibility.Visible;

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (!e.Handled && e.Key == VirtualKey.Escape)
		{
			ViewModel?.GoBack();
			e.Handled = true;
		}
	}

	private async void OnLicenceExpanding(Expander sender, ExpanderExpandingEventArgs args)
	{
		if (sender.DataContext is not FontCredit credit || sender.Content is not Panel panel)
		{
			return;
		}

		var text = panel.Children.OfType<TextBlock>().FirstOrDefault(t => AutomationProperties.GetAutomationId(t) == LicenceTextId);
		if (text is null || text.Tag is true)
		{
			return;
		}

		try
		{
			var file = await StorageFile.GetFileFromApplicationUriAsync(credit.LicenceUri);
			text.Text = await FileIO.ReadTextAsync(file);
			text.Tag = true;
		}
		catch (Exception)
		{
			// Tag stays unset, so the next open tries again.
			text.Text = Localizer.Instance.GetString("Credits_LicenceUnavailable");
		}
	}
}

public abstract partial class CreditsViewBase : PageBase<CreditsViewModel>
{
}
