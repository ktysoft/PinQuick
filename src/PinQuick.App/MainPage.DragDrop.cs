using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PinQuick.App.Services;
using PinQuick.App.ViewModels;
using PinQuick.Core.Models;
using PinQuick.Core.Services;
using PinQuick.Windows;

namespace PinQuick.App;

/// <content>
/// Dosya bırakma ve pin/koleksiyon sürükleme.
/// </content>
public sealed partial class MainPage
{
    private void RootGrid_DragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = e.DataView.Contains(StandardDataFormats.StorageItems)
            ? DataPackageOperation.Copy
            : DataPackageOperation.None;
    }

    private async void RootGrid_Drop(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        var deferral = e.GetDeferral();
        try
        {
            var items = await e.DataView.GetStorageItemsAsync();
            if (items is null || items.Count == 0)
            {
                return;
            }

            var pins = new List<Pin>();
            foreach (var item in items)
            {
                switch (item)
                {
                    case IStorageFile file:
                    {
                        var type = PinTarget.TypeFromFilePath(file.Path);
                        var target = file.Path;
                        var arguments = string.Empty;
                        var icon = string.Empty;

                        // Kısayollar (.lnk/.url) kısayol dosyasının kendisi yerine
                        // işaret ettiği gerçek hedefle eklenir; böylece masaüstündeki
                        // kısayol silinse bile pin hedefe bağlı kalır.
                        if (ShortcutResolver.IsShortcut(file.Path))
                        {
                            var shortcut = ShortcutResolver.ResolveShortcut(file.Path);
                            if (shortcut is not null)
                            {
                                if (Directory.Exists(shortcut.Target))
                                {
                                    type = PinType.Folder;
                                    target = shortcut.Target;
                                }
                                else if (File.Exists(shortcut.Target))
                                {
                                    target = shortcut.Target;
                                    arguments = shortcut.Arguments;
                                    type = PinTarget.TypeFromFilePath(shortcut.Target);
                                }
                                else if (Uri.TryCreate(shortcut.Target, UriKind.Absolute, out var urlUri)
                                         && !string.IsNullOrEmpty(urlUri.Scheme))
                                {
                                    // steam://, com.epicgames.launcher:// vb. oyun/program başlatıcıları
                                    // Web sitesi değil, bir uygulama başlatıcısıdır.
                                    type = ShortcutResolver.IsAppLauncherScheme(urlUri.Scheme)
                                        ? PinType.Application
                                        : PinType.Website;
                                    target = shortcut.Target;

                                    // .url içindeki IconFile'ı koru; steam://, com.epicgames.launcher:// gibi
                                    // hedeflerde kart ikonu hedeften çıkarılamayacağı için bu gerekli.
                                    icon = ShortcutResolver.ResolveIconSource(file.Path) ?? string.Empty;
                                }
                            }
                        }

                        pins.Add(new Pin
                        {
                            Title = Path.GetFileNameWithoutExtension(file.Path),
                            Type = type,
                            Target = target,
                            Arguments = arguments,
                            Icon = icon,
                        });
                        break;
                    }
                    case IStorageFolder folder:
                        pins.Add(new Pin
                        {
                            Title = folder.Name,
                            Type = PinType.Folder,
                            Target = folder.Path,
                        });
                        break;
                }
            }

            if (pins.Count > 0)
            {
                await ViewModel.AddDroppedPinsAsync(pins);
            }
        }
        finally
        {
            deferral.Complete();
        }
    }

    private async void PinGrid_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
    {
        if (args.DropResult == DataPackageOperation.Move)
        {
            await ViewModel.PersistOrderAsync();
        }
    }

    private void PinGrid_DragItemsStarting(object sender, DragItemsStartingEventArgs args)
    {
        var ids = args.Items
            .OfType<PinItemViewModel>()
            .Where(p => p.Id != 0)
            .Select(p => p.Id.ToString())
            .ToList();

        if (ids.Count > 0)
        {
            args.Data.SetText(string.Join(",", ids));
        }
        else
        {
            args.Cancel = true;
        }
    }

    private void CollectionItem_DragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.Text))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            e.DragUIOverride.Caption = Loc.T("DragToCollection");
        }
        else
        {
            e.AcceptedOperation = DataPackageOperation.None;
        }
    }

    private async void CollectionItem_Drop(object sender, DragEventArgs e)
    {
        if (sender is not FrameworkElement element
            || element.Tag is not long collectionId
            || !e.DataView.Contains(StandardDataFormats.Text))
        {
            return;
        }

        var pinIdText = await e.DataView.GetTextAsync();
        var pinIds = new List<long>();
        foreach (var part in pinIdText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (long.TryParse(part, out var id))
            {
                pinIds.Add(id);
            }
        }

        if (pinIds.Count > 0)
        {
            await ViewModel.AddSelectedToCollectionAsync(pinIds.Distinct().ToList(), collectionId);
        }
    }

    private async void CollectionsList_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
    {
        await ViewModel.PersistCollectionsOrderAsync();
    }
}
