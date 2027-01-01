using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PinQuick.App.Services;
using PinQuick.Core.Updates;

namespace PinQuick.App.Controls;

/// <summary>
/// Güncelleme denetimi, indirme ilerlemesi ve kurulum. Hem ayarlarda hem alt bilgideki
/// güncelleme penceresinde kullanılır.
/// </summary>
public sealed partial class UpdatePanel : UserControl
{
    private const int MaxNotesLength = 1200;

    private CancellationTokenSource? _operation;
    private InstallerAsset? _installer;

    public UpdatePanel()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Süren denetimi ya da indirmeyi durdurur. İçinde bulunduğu pencere kapanınca çağrılmalıdır;
    /// ContentDialog açılırken Unloaded olayını da tetiklediği için o olay kullanılamaz.
    /// </summary>
    public void Cancel() => _operation?.Cancel();

    public async Task CheckAsync()
    {
        if (_operation is not null)
        {
            return;
        }

        using var operation = _operation = new CancellationTokenSource();
        try
        {
            CheckButton.IsEnabled = false;
            SetVisible(InstallButton, false);
            SetVisible(ReleasePageLink, false);
            SetVisible(NotesViewer, false);
            ShowStatus(Loc.T("UpdateChecking"));
            ShowProgress(isIndeterminate: true);

            var release = await UpdateService.GetLatestReleaseAsync(operation.Token);
            ShowRelease(release);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _operation = null;
            CheckButton.IsEnabled = true;
            SetVisible(Progress, false);
        }
    }

    private void ShowRelease(ReleaseInfo? release)
    {
        if (release is null)
        {
            ShowStatus(Loc.T("UpdateCheckFailed"));
            return;
        }

        if (!ReleaseInfo.IsNewer(release.Version, AppInfo.Version))
        {
            ShowStatus(Loc.T("UpdateUpToDate"));
            return;
        }

        ShowStatus(string.Format(Loc.T("UpdateAvailable"), release.Version, AppInfo.Version));

        var notes = MarkdownFormatter.ToPlainText(release.Notes);
        NotesText.Text = notes.Length > MaxNotesLength ? notes[..MaxNotesLength] + "..." : notes;
        SetVisible(NotesViewer, notes.Length > 0);

        if (Uri.TryCreate(release.PageUrl, UriKind.Absolute, out var page) && page.Scheme == Uri.UriSchemeHttps)
        {
            ReleasePageLink.NavigateUri = page;
        }

        _installer = UpdateService.IsInstalled() ? release.Installer : null;
        InstallButton.Content = Loc.T("UpdateInstall");
        SetVisible(InstallButton, _installer is not null);
        SetVisible(CheckButton, _installer is null);

        // Doğrulanabilir kurucu yoksa ya da uygulama kurulu değilse elle indirme kalır.
        SetVisible(ReleasePageLink, _installer is null && ReleasePageLink.NavigateUri is not null);
    }

    private async Task InstallAsync()
    {
        if (_operation is not null || _installer is not { } installer)
        {
            return;
        }

        using var operation = _operation = new CancellationTokenSource();
        try
        {
            SetVisible(InstallButton, false);
            SetVisible(ReleasePageLink, false);
            SetVisible(CancelDownloadButton, true);
            ShowDownloadProgress(0);
            ShowProgress(isIndeterminate: false);

            // Progress<T> olayları indirme bittikten sonra da kuyrukta kalabilir.
            var progress = new Progress<double>(value =>
            {
                if (_operation == operation)
                {
                    ShowDownloadProgress(value);
                }
            });
            await UpdateService.InstallAsync(installer, progress, operation.Token);
        }
        catch (OperationCanceledException)
        {
            ShowInstallRetry(Loc.T("UpdateCancelled"), Loc.T("UpdateInstall"));
        }
        catch (InvalidDataException)
        {
            ShowInstallRetry(Loc.T("UpdateVerifyFailed"), Loc.T("UpdateRetry"));
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException
            or System.ComponentModel.Win32Exception)
        {
            App.LogCrash(ex);
            ShowInstallRetry(Loc.T("UpdateInstallFailed"), Loc.T("UpdateRetry"));
        }
        finally
        {
            _operation = null;
            SetVisible(CancelDownloadButton, false);
            SetVisible(Progress, false);
        }
    }

    private void ShowInstallRetry(string message, string buttonText)
    {
        ShowStatus(message);
        InstallButton.Content = buttonText;
        SetVisible(InstallButton, true);
        SetVisible(ReleasePageLink, ReleasePageLink.NavigateUri is not null);
    }

    private void ShowDownloadProgress(double value)
    {
        Progress.Value = value;
        ShowStatus(value < 1
            ? string.Format(Loc.T("UpdateDownloading"), (int)(value * 100))
            : Loc.T("UpdateInstalling"));
    }

    private void ShowProgress(bool isIndeterminate)
    {
        Progress.IsIndeterminate = isIndeterminate;
        SetVisible(Progress, true);
    }

    private void ShowStatus(string message)
    {
        StatusText.Text = message;
        SetVisible(StatusText, true);
    }

    private static void SetVisible(UIElement element, bool visible)
        => element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private async void CheckButton_Click(object sender, RoutedEventArgs e) => await CheckAsync();

    private async void InstallButton_Click(object sender, RoutedEventArgs e) => await InstallAsync();

    private void CancelDownloadButton_Click(object sender, RoutedEventArgs e) => Cancel();
}
