using Awaitick.Core.Infrastructure;
using Awaitick.Extensions;
using Awaitick.Services.Localization;
using Awaitick.Services.Navigation;
using Awaitick.ViewModels;

namespace Awaitick.Services.Dialogs;

public sealed partial class ProOnlyFeatureDialog : ContentDialog
{
	public ProOnlyFeatureDialog()
	{
		this.InitializeComponent();

		UpdateDescription();
		PreviewHost.Child = IoC.GetService<IProHintPreview>()?.Create();
	}

	private void UpdateDescription()
	{
		var description = Localizer.Instance.GetString(DescriptionKey);
		DescriptionTextBlock.Text = description;
	}

	/// <summary>
	/// The event the person was on, so the Pro page can show it.
	/// </summary>
	public string? EventId { get; set; }

	public string DescriptionKey
	{
		get => (string)GetValue(DescriptionKeyProperty);
		set => SetValue(DescriptionKeyProperty, value);
	}

	public static DependencyProperty DescriptionKeyProperty { get; } =
		DependencyProperty.Register(nameof(DescriptionKey), typeof(string), typeof(ProOnlyFeatureDialog), new PropertyMetadata("ProOnlyFeatureDescription", OnDescriptionChanged));

	private static void OnDescriptionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((ProOnlyFeatureDialog)sender).UpdateDescription();

	private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
	{
		sender.GetServiceProvider()?.GetRequiredService<INavigationService>().Navigate<GetProViewModel>(new GetProViewModel.NavigationModel(EventId));
	}
}
