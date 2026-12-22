using Awaitick.Services.Navigation;

namespace Awaitick.Controls;

public sealed partial class PageHeaderControl : UserControl
{
	public PageHeaderControl()
	{
		InitializeComponent();
		Loaded += (_, _) => BackButton.Visibility = Shell is { HasCustomTitleBar: false } shell && shell.RootFrame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
	}

	private WindowShell? Shell => XamlRoot?.Content as WindowShell;

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public static DependencyProperty TitleProperty { get; } =
		DependencyProperty.Register(
			nameof(Title),
			typeof(string),
			typeof(PageHeaderControl),
			new PropertyMetadata(""));

	private void OnBackClick(object sender, RoutedEventArgs e) =>
		Shell?.ServiceProvider.GetRequiredService<INavigationService>().RequestBack();
}
