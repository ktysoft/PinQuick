using System.Collections.Concurrent;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using PinQuick.Core.Models;
using PinQuick.Core.Security;
using PinQuick.App.Services;
using PinQuick.Windows;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace PinQuick.App.ViewModels;

public enum PinFilter
{
    All,
    Favorites,
    Recent,
    Broken,
    Applications,
    Folders,
    Files,
    Websites,
    Commands,
    Scripts,
    WindowsSettings,
}

/// <summary>
/// UI için bir pinin sarmalayıcısı. Pin modeli değişmeden görünüm durumunu taşır.
/// </summary>
public sealed partial class PinItemViewModel : ObservableObject
{
    public Pin Pin { get; }

    public long Id => Pin.Id;
    public string Title => Pin.Title;
    public PinType Type => Pin.Type;
    public string TypeDisplay => GetTypeDisplay(Pin.Type);
    public string Target => Pin.Target;
    public string Description => Pin.Description;
    public string Tags => Pin.Tags;
    public DateTime? LastUsedAt => Pin.LastUsedAt;

    public bool IsFavorite
    {
        get => Pin.IsFavorite;
        set
        {
            if (Pin.IsFavorite == value)
            {
                return;
            }

            Pin.IsFavorite = value;
            OnPropertyChanged();
        }
    }

    public string IconGlyph => IsGlyphCode(Pin.Icon) ? GlyphFromCode(Pin.Icon) : GetIconGlyph(Pin.Type);

    public BitmapImage? IconSource { get; private set; }

    public bool HasIconSource => IconSource is not null;

    /// <summary>
    /// Pinin hedefi şu an erişilemez veya geçersiz ise <c>true</c> (bozuk pin).
    /// </summary>
    /// <remarks>
    /// Değer arka planda hesaplanıp <see cref="SetBroken"/> ile verilir. Bağlama sırasında
    /// dosya sistemine dokunulmaz; ağ yolu ya da takılı olmayan sürücü UI'yi dondurmaz.
    /// </remarks>
    public bool IsBroken { get; private set; }

    public void SetBroken(bool value)
    {
        if (IsBroken == value)
        {
            return;
        }

        IsBroken = value;
        OnPropertyChanged(nameof(IsBroken));
    }

    /// <summary>
    /// Pinin dahil olduğu koleksiyonlar. Kartta en fazla iki tanesi rozet olarak
    /// gösterilir; fazlası <see cref="CardCollectionsExtra"/> ile özetlenir.
    /// </summary>
    public IReadOnlyList<Collection> CardCollections { get; private set; } = Array.Empty<Collection>();

    /// <summary>
    /// Kartta gösterilen rozetlerin ardına eklenen özet (+N) metni.
    /// </summary>
    public string CardCollectionsExtra { get; private set; } = string.Empty;

    /// <summary>
    /// Pin en az bir koleksiyona dahil ise <c>true</c>.
    /// </summary>
    public bool HasCardCollections => CardCollections.Count > 0;

    /// <summary>
    /// Rozetlerin ardına eklenmesi gereken ek sayı rozeti var ise <c>true</c>.
    /// </summary>
    public bool HasExtraCollections => !string.IsNullOrEmpty(CardCollectionsExtra);

    /// <summary>
    /// Pinin koleksiyon bilgisini günceller ve görünümü yeniler.
    /// </summary>
    public void SetCollections(IReadOnlyDictionary<long, Collection> collectionMap, IEnumerable<long> collectionIds)
    {
        const int maxShown = 2;
        var collections = new List<Collection>(maxShown + 1);
        foreach (var collectionId in collectionIds)
        {
            if (collectionMap.TryGetValue(collectionId, out var collection) && collection is not null)
            {
                collections.Add(collection);
            }
        }

        var shown = collections.Take(maxShown).ToList();
        var extra = collections.Count - shown.Count;

        CardCollections = shown;
        CardCollectionsExtra = extra > 0 ? $"+{extra}" : string.Empty;
        OnPropertyChanged(nameof(CardCollections));
        OnPropertyChanged(nameof(CardCollectionsExtra));
        OnPropertyChanged(nameof(HasCardCollections));
        OnPropertyChanged(nameof(HasExtraCollections));
    }

    /// <summary>
    /// Uygulama ayarına göre kart genişliği. Ayar değişince liste yeniden oluşturulur.
    /// </summary>
    public double CardWidth => AppSettings.Current.CardSize switch
    {
        "Small" => 160,
        "Large" => 260,
        _ => 200,
    };

    /// <summary>
    /// Uygulama ayarına göre kart yüksekliği.
    /// </summary>
    public double CardHeight => AppSettings.Current.CardSize switch
    {
        "Small" => 120,
        "Large" => 190,
        _ => 150,
    };

    public Action<PinItemViewModel>? ToggleFavoriteRequested { get; set; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    private bool _isSelected;

    [RelayCommand]
    private void ToggleFavorite()
    {
        IsFavorite = !IsFavorite;
        ToggleFavoriteRequested?.Invoke(this);
    }

    public PinItemViewModel(Pin pin)
    {
        Pin = pin ?? throw new ArgumentNullException(nameof(pin));
    }

    private static readonly ConcurrentDictionary<string, BitmapImage> IconCache = new();

    /// <summary>
    /// Kart ikonunu yükler. Kullanıcı arayüzüne eklenmeden önce beklenir,
    /// böylece kart gerçeklenirken ikon hazır olur. Windows ikon/önbelleği
    /// henüz soğukken (ilk açılış) çıkarma başarısız olabilir; bu durumda
    /// kısa bir gecikmeyle otomatik bir kez daha denenir. Böylece "Yenile"
    /// butonuna gerek kalmadan ikonlar kendiliğinden görünür.
    /// </summary>
    public async Task LoadIconAsync()
    {
        if (await TryLoadIconAsync())
        {
            return;
        }

        if (!_iconRetryScheduled)
        {
            _iconRetryScheduled = true;
            _ = ScheduleIconRetryAsync();
        }
    }

    private bool _iconRetryScheduled;

    private async Task ScheduleIconRetryAsync()
    {
        await Task.Delay(1500);
        if (await TryLoadIconAsync())
        {
            OnPropertyChanged(nameof(IconSource));
            OnPropertyChanged(nameof(HasIconSource));
        }
    }

    private async Task<bool> TryLoadIconAsync()
    {
        var iconValue = Pin.Icon?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(iconValue) && !IsGlyphCode(iconValue))
        {
            var image = await LoadIconImageAsync(iconValue);
            if (image is not null)
            {
                IconSource = image;
                OnPropertyChanged(nameof(IconSource));
                OnPropertyChanged(nameof(HasIconSource));
                return true;
            }
        }

        if (string.IsNullOrEmpty(iconValue) && SupportsIcon(Pin.Type) && !string.IsNullOrWhiteSpace(Pin.Target))
        {
            var image = await LoadIconImageAsync(Pin.Target);
            if (image is not null)
            {
                IconSource = image;
                OnPropertyChanged(nameof(IconSource));
                OnPropertyChanged(nameof(HasIconSource));
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// İkonu yükler. Kısayol çözme, dosya varlık kontrolü ve küçük resim alma
    /// arka plan iş parçacığında yapılır; yalnızca BitmapImage UI iş parçacığında oluşturulur.
    /// Böylece yavaş ya da erişilemeyen yollar pencerenin çizilmesini engellemez.
    /// </summary>
    private static async Task<BitmapImage?> LoadIconImageAsync(string path)
    {
        if (IconCache.TryGetValue(path, out var cached))
        {
            return cached;
        }

        StorageItemThumbnail? thumbnail;
        try
        {
            thumbnail = await Task.Run(async () =>
            {
                var iconPath = ShortcutResolver.ResolveIconSource(path) ?? Environment.ExpandEnvironmentVariables(path);
                if (Directory.Exists(iconPath))
                {
                    var folder = await StorageFolder.GetFolderFromPathAsync(iconPath);
                    return await folder.GetThumbnailAsync(ThumbnailMode.SingleItem, IconThumbnailSize);
                }

                if (File.Exists(iconPath))
                {
                    var file = await StorageFile.GetFileFromPathAsync(iconPath);
                    return await file.GetThumbnailAsync(ThumbnailMode.SingleItem, IconThumbnailSize);
                }

                return null;
            });
        }
        catch
        {
            return null;
        }

        if (thumbnail is null)
        {
            return null;
        }

        try
        {
            using (thumbnail)
            {
                // Kart ikonu 34 px; yüksek DPI için 96 px'e çözmek yeterli, bellek tasarrufu sağlar.
                var bitmap = new BitmapImage { DecodePixelWidth = 96 };
                await bitmap.SetSourceAsync(thumbnail);
                IconCache[path] = bitmap;
                return bitmap;
            }
        }
        catch
        {
            return null;
        }
    }

    private const uint IconThumbnailSize = 96;

    public static void ClearIconCache() => IconCache.Clear();

    private static bool SupportsIcon(PinType type)
        => type is PinType.Application or PinType.File or PinType.Folder or PinType.Batch;

    public static bool IsGlyphCode(string? value)
        => !string.IsNullOrEmpty(value) && value.Length == 4 && value.All(Uri.IsHexDigit);

    public static string GlyphFromCode(string code)
        => char.ConvertFromUtf32(Convert.ToInt32(code, 16));

    public static string GetTypeDisplay(PinType type)
        => type switch
        {
            PinType.Application => Loc.T("TypeApplication"),
            PinType.File => Loc.T("TypeFile"),
            PinType.Folder => Loc.T("TypeFolder"),
            PinType.Website => Loc.T("TypeWebsite"),
            PinType.Url => Loc.T("TypeUrl"),
            PinType.Command => Loc.T("TypeCommand"),
            PinType.PowerShell => Loc.T("TypePowerShell"),
            PinType.Batch => Loc.T("TypeBatch"),
            PinType.WindowsSetting => Loc.T("TypeWindowsSetting"),
            PinType.SystemTool => Loc.T("TypeSystemTool"),
            PinType.NetworkPath => Loc.T("TypeNetworkPath"),
            PinType.Custom => Loc.T("TypeCustom"),
            _ => Loc.T("TypeCustom"),
        };

    public static string GetIconGlyph(PinType type)
        => type switch
        {
            PinType.Application => "\uE7F4",
            PinType.File => "\uE7C3",
            PinType.Folder => "\uE8B7",
            PinType.Website => "\uE774",
            PinType.Url => "\uE71B",
            PinType.Command => "\uE756",
            PinType.PowerShell => "\uE756",
            PinType.Batch => "\uE756",
            PinType.WindowsSetting => "\uE713",
            PinType.SystemTool => "\uE968",
            PinType.NetworkPath => "\uE968",
            PinType.Custom => "\uE8A7",
            _ => "\uE8A7",
        };
}

public static class PinFilterMapping
{
    public static bool Matches(Pin pin, PinFilter filter)
        => filter switch
        {
            PinFilter.All => true,
            PinFilter.Favorites => pin.IsFavorite,
            PinFilter.Recent => pin.LastUsedAt.HasValue,
            PinFilter.Broken => PinHealth.IsBroken(pin),
            PinFilter.Applications => pin.Type == PinType.Application,
            PinFilter.Folders => pin.Type == PinType.Folder,
            PinFilter.Files => pin.Type == PinType.File,
            PinFilter.Websites => pin.Type is PinType.Website or PinType.Url,
            PinFilter.Commands => pin.Type is PinType.Command or PinType.PowerShell or PinType.Batch,
            PinFilter.WindowsSettings => pin.Type is PinType.WindowsSetting or PinType.SystemTool,
            PinFilter.Scripts => pin.Type is PinType.PowerShell or PinType.Batch,
            _ => true,
        };

    public static string GetDisplayName(PinFilter filter)
        => filter switch
        {
            PinFilter.All => Loc.T("FilterAll"),
            PinFilter.Favorites => Loc.T("FilterFavorites"),
            PinFilter.Recent => Loc.T("FilterRecent"),
            PinFilter.Broken => Loc.T("FilterBroken"),
            PinFilter.Applications => Loc.T("FilterApplications"),
            PinFilter.Folders => Loc.T("FilterFolders"),
            PinFilter.Files => Loc.T("FilterFiles"),
            PinFilter.Websites => Loc.T("FilterWebsites"),
            PinFilter.Commands => Loc.T("FilterCommands"),
            PinFilter.WindowsSettings => Loc.T("FilterSettings"),
            PinFilter.Scripts => Loc.T("FilterScripts"),
            _ => Loc.T("FilterAll"),
        };

    public static string GetIconGlyph(PinFilter filter)
        => filter switch
        {
            PinFilter.All => "\uE8A5",
            PinFilter.Favorites => "\uE734",
            PinFilter.Recent => "\uE823",
            PinFilter.Broken => "\uE7BA",
            PinFilter.Applications => "\uE7F4",
            PinFilter.Folders => "\uE8B7",
            PinFilter.Files => "\uE7C3",
            PinFilter.Websites => "\uE774",
            PinFilter.Commands => "\uE756",
            PinFilter.WindowsSettings => "\uE713",
            PinFilter.Scripts => "\uE943",
            _ => "\uE8A5",
        };
}