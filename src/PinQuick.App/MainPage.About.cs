using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PinQuick.App.Controls;
using PinQuick.App.Services;

namespace PinQuick.App;

/// <content>
/// Hakkında ve güncelleme pencereleri, alt bilgi bağlantıları.
/// </content>
public sealed partial class MainPage
{
    private async void AboutMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var content = new StackPanel { Spacing = 8, MinWidth = 320 };

        content.Children.Add(new TextBlock
        {
            Text = AppInfo.Title,
            FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
        });
        content.Children.Add(new TextBlock
        {
            Text = Loc.T("AboutDescription"),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.8,
        });
        content.Children.Add(new TextBlock { Text = string.Format(Loc.T("AboutVersion"), AppInfo.Version), Margin = new Thickness(0, 8, 0, 0) });
        content.Children.Add(new TextBlock { Text = string.Format(Loc.T("AboutDeveloper"), AppInfo.Developer) });
        content.Children.Add(CreateLinkText(Loc.T("AboutWebsite"), $"https://{AppInfo.Website}"));
        content.Children.Add(CreateLinkText(Loc.T("AboutEmail"), $"mailto:{AppInfo.Email}"));
        content.Children.Add(new TextBlock { Text = string.Format(Loc.T("AboutLicense"), AppInfo.License) });
        content.Children.Add(new TextBlock
        {
            Text = Loc.T("AboutSponsorLabel"),
            Margin = new Thickness(0, 8, 0, 0),
            Opacity = 0.8,
        });
        var sponsorLink = new HyperlinkButton
        {
            Content = "GitHub Sponsors",
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        sponsorLink.Click += (_, _) => LaunchUri(AppInfo.SponsorUrl);
        content.Children.Add(sponsorLink);

        var dialog = new ContentDialog
        {
            Title = string.Format(Loc.T("AboutTitle"), AppInfo.Title),
            Content = content,
            CloseButtonText = Loc.T("CloseButton"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = RootGrid.XamlRoot,
        };

        await ShowDialogAsync(dialog);
    }

    private static StackPanel CreateLinkText(string labelFormat, string uri)
    {
        var start = labelFormat.IndexOf("{0}", StringComparison.Ordinal);
        var prefix = start > 0 ? labelFormat[..start] : string.Empty;
        var suffix = start >= 0 ? labelFormat[(start + 3)..] : string.Empty;
        var link = uri;
        var display = link.Contains("mailto:", StringComparison.OrdinalIgnoreCase)
            ? link[7..]
            : link.Replace("https://", string.Empty, StringComparison.OrdinalIgnoreCase);

        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 0,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (!string.IsNullOrEmpty(prefix))
        {
            content.Children.Add(new TextBlock { Text = prefix, VerticalAlignment = VerticalAlignment.Center });
        }

        var hyperlink = new HyperlinkButton
        {
            Content = display,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        hyperlink.Click += (_, _) => LaunchUri(link);
        content.Children.Add(hyperlink);

        if (!string.IsNullOrEmpty(suffix))
        {
            content.Children.Add(new TextBlock { Text = suffix, VerticalAlignment = VerticalAlignment.Center });
        }

        return content;
    }

    private static async void LaunchUri(string uri)
    {
        try
        {
            await global::Windows.System.Launcher.LaunchUriAsync(new Uri(uri));
        }
        catch (Exception)
        {
        }
    }

    private void FooterWebsiteLink_Click(object sender, RoutedEventArgs e)
        => LaunchUri($"https://{AppInfo.Website}");

    private void FooterEmailLink_Click(object sender, RoutedEventArgs e)
        => LaunchUri($"mailto:{AppInfo.Email}");

    private void FooterSponsorLink_Click(object sender, RoutedEventArgs e)
        => LaunchUri(AppInfo.SponsorUrl);

    private async void FooterCheckUpdates_Click(object sender, RoutedEventArgs e)
        => await CheckForUpdatesAsync();

    private async Task CheckForUpdatesAsync()
    {
        var panel = new UpdatePanel();
        var dialog = new ContentDialog
        {
            Title = Loc.T("UpdateCheckTitle"),
            Content = panel,
            CloseButtonText = Loc.T("CloseButton"),
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = ViewModel.RequestedTheme,
        };
        dialog.Opened += async (_, _) => await panel.CheckAsync();
        dialog.Closed += (_, _) => panel.Cancel();
        await ShowDialogAsync(dialog);
    }
}
