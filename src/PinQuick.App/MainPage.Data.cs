using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;
using PinQuick.App.Services;

namespace PinQuick.App;

/// <content>
/// Dışa/içe aktarma, yedekleme ve geri yükleme.
/// </content>
public sealed partial class MainPage
{
    private async void ExportMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var currentViewOnly = await ShowExportFilterDialogAsync();
        if (currentViewOnly is null)
        {
            return;
        }

        var picker = new FileSavePicker(App.Window.AppWindow.Id)
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = "pinquick-pins",
        };
        picker.FileTypeChoices.Add("JSON", new List<string> { ".json" });

        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return;
        }

        try
        {
            await (currentViewOnly.Value
                ? ViewModel.ExportAsync(file.Path, ViewModel.CurrentFilter, ViewModel.SelectedCollection)
                : ViewModel.ExportAsync(file.Path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await ShowErrorAsync(Loc.T("MsgExportFailed"));
        }
    }

    /// <summary>
    /// Yalnız görünen filtre ve koleksiyon aktarılacaksa <c>true</c>, tüm pinler için
    /// <c>false</c>, vazgeçilirse <c>null</c>.
    /// </summary>
    private async Task<bool?> ShowExportFilterDialogAsync()
    {
        var dialog = new ContentDialog
        {
            Title = Loc.T("ExportFilterTitle"),
            Content = new RadioButtons
            {
                ItemsSource = new List<string> { Loc.T("ExportFilterAll"), Loc.T("ExportFilterCurrent") },
                SelectedIndex = 0,
            },
            PrimaryButtonText = Loc.T("MenuExport"),
            CloseButtonText = Loc.T("CancelButton"),
            XamlRoot = RootGrid.XamlRoot,
        };

        var result = await ShowDialogAsync(dialog);
        if (result != ContentDialogResult.Primary)
        {
            return null;
        }

        return dialog.Content is RadioButtons { SelectedIndex: 1 };
    }

    private async void ImportMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker(App.Window.AppWindow.Id)
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeFilter.Add(".json");

        var file = await picker.PickSingleFileAsync();
        if (file is not null)
        {
            try
            {
                await ViewModel.ImportAsync(file.Path);
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
            {
                await ShowErrorAsync(Loc.T("MsgImportFailed"));
            }
        }
    }

    private async void BackupMenuItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = await Task.Run(BackupService.CreateBackup);
            var dialog = new ContentDialog
            {
                Title = Loc.T("MsgBackupCreated"),
                Content = path,
                CloseButtonText = Loc.T("CloseButton"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = RootGrid.XamlRoot,
            };
            await ShowDialogAsync(dialog);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await ShowErrorAsync(Loc.T("MsgBackupFailed"));
        }
    }

    private async void RestoreMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker(App.Window.AppWindow.Id)
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeFilter.Add(".zip");

        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        var confirm = new ContentDialog
        {
            Title = Loc.T("MenuRestore"),
            Content = Loc.T("RestoreConfirmMessage"),
            PrimaryButtonText = Loc.T("RestoreButton"),
            CloseButtonText = Loc.T("CancelButton"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = RootGrid.XamlRoot,
        };

        if (await ShowDialogAsync(confirm) != ContentDialogResult.Primary)
        {
            return;
        }

        try
        {
            await Task.Run(() => BackupService.RestoreBackup(file.Path));

            // Yeniden başlatırken pencere durumu kaydedilir; eski ayarlar geri yüklenenin üzerine yazılmasın.
            AppSettings.Reload();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.IO.InvalidDataException)
        {
            await ShowErrorAsync(Loc.T("MsgRestoreFailed"));
            return;
        }

        App.Restart();
    }
}
