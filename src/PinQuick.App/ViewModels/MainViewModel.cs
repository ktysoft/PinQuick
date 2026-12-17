using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using PinQuick.Core.Models;
using PinQuick.Core.Security;
using PinQuick.Core.Services;
using PinQuick.Windows;
using PinQuick.App.Services;

namespace PinQuick.App.ViewModels;

/// <summary>
/// Pin listesinin sıralama düzeni.
/// </summary>
public enum PinSortMode
{
    Default,
    NameAsc,
    NameDesc,
    Recent,
    Type,
}

public sealed partial class SidebarFilterItemViewModel : ObservableObject
{
    public PinFilter Filter { get; }

    public string Name { get; }

    public string Glyph { get; }

    public SidebarFilterItemViewModel(PinFilter filter)
    {
        Filter = filter;
        Name = PinFilterMapping.GetDisplayName(filter);
        Glyph = PinFilterMapping.GetIconGlyph(filter);
    }
}

/// <summary>
/// Sol menüdeki bir koleksiyon satırının sarmalayıcısı. Yerinde yeniden adlandırma
/// (inline rename) durumunu koleksiyon modeline dokunmadan taşır.
/// </summary>
public sealed partial class CollectionItemViewModel : ObservableObject
{
    public Collection Item { get; }

    public long Id => Item.Id;

    public string Name => Item.Name;

    public string Color => Item.Color;

    [ObservableProperty]
    public partial string RenameText { get; set; }

    [ObservableProperty]
    public partial bool IsRenaming { get; set; }

    public CollectionItemViewModel(Collection collection)
    {
        Item = collection ?? throw new ArgumentNullException(nameof(collection));
        RenameText = collection.Name;
    }

    public void BeginRename()
    {
        RenameText = Item.Name;
        IsRenaming = true;
    }

    public void EndRename() => IsRenaming = false;
}

/// <summary>
/// Ana sayfanın ViewModel'i: pin listesi, filtreleme, arama ve pin işlemleri.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly PinManager _pinManager;
    private readonly CollectionManager _collectionManager;
    private readonly ProcessLauncher _launcher;
    private List<Pin>? _allPins;
    private int _filterVersion;
    private CancellationTokenSource? _searchHistoryCts;

    /// <summary>
    /// Pin Id'sine göre "bozuk" durumu. Dosya sistemi kontrolü pahalı olduğu için
    /// yüklemede bir kez, arka planda hesaplanır; Yenile ile temizlenir.
    /// </summary>
    private readonly ConcurrentDictionary<long, bool> _healthCache = new();

    /// <summary>
    /// Liste gösterilmeden önce ikonlar için beklenecek en uzun süre. Kalan ikonlar
    /// hazır olunca kartta kendiliğinden belirir; yavaş yollar listeyi bekletmez.
    /// </summary>
    private static readonly TimeSpan IconWaitBudget = TimeSpan.FromMilliseconds(300);

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PinFilter CurrentFilter { get; set; } = PinFilter.All;

    [ObservableProperty]
    public partial PinSortMode SortMode { get; set; } = PinSortMode.Default;

    [ObservableProperty]
    public partial ObservableCollection<SidebarFilterItemViewModel> Filters { get; set; } = new();

    [ObservableProperty]
    public partial SidebarFilterItemViewModel? SelectedFilterItem { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<PinItemViewModel> Pins { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<CollectionItemViewModel> Collections { get; set; } = new();

    [ObservableProperty]
    public partial CollectionItemViewModel? SelectedCollectionItem { get; set; }

    [ObservableProperty]
    public partial Collection? SelectedCollection { get; set; }

    [ObservableProperty]
    public partial PinItemViewModel? SelectedPin { get; set; }

    [ObservableProperty]
    public partial ElementTheme RequestedTheme { get; set; } = ElementTheme.Default;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool CanReorder { get; set; }

public MainViewModel(
        PinManager pinManager,
        CollectionManager collectionManager,
        ProcessLauncher launcher)
    {
        _pinManager = pinManager ?? throw new ArgumentNullException(nameof(pinManager));
        _collectionManager = collectionManager ?? throw new ArgumentNullException(nameof(collectionManager));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));

        foreach (var filter in Enum.GetValues<PinFilter>())
        {
            if (filter == PinFilter.WindowsSettings)
            {
                continue;
            }

            Filters.Add(new SidebarFilterItemViewModel(filter));
        }

        SelectedFilterItem = Filters.FirstOrDefault(f => f.Filter == CurrentFilter);
        SetTheme(AppSettings.Current.Theme);
    }

    partial void OnSearchQueryChanged(string value)
    {
        ScheduleRecordSearch(value);
        _ = ApplyFilterAsync();
    }

    /// <summary>
    /// Aramayı, yazım durduktan sonra geçmişe kaydeder. Her tuş vuruşunda kaydetmek
    /// geçmişi yarım sorgularla ("a", "ab", "abc") doldurur ve ayar dosyasını her
    /// tuşta diske yazar.
    /// </summary>
    private async void ScheduleRecordSearch(string? value)
    {
        _searchHistoryCts?.Cancel();
        _searchHistoryCts?.Dispose();
        _searchHistoryCts = null;

        var query = value?.Trim();
        if (string.IsNullOrEmpty(query))
        {
            return;
        }

        var cts = new CancellationTokenSource();
        _searchHistoryCts = cts;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(1.5), cts.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        RecordSearch(query);
    }

    private void RecordSearch(string query)
    {
        var settings = AppSettings.Current;
        var history = settings.SearchHistory;
        history.RemoveAll(q => string.Equals(q, query, StringComparison.CurrentCultureIgnoreCase));
        history.Insert(0, query);

        const int maxEntries = 10;
        if (history.Count > maxEntries)
        {
            history.RemoveRange(maxEntries, history.Count - maxEntries);
        }

        settings.Save();
    }

    partial void OnCurrentFilterChanged(PinFilter value) => _ = ApplyFilterAsync();

    partial void OnSortModeChanged(PinSortMode value) => _ = ApplyFilterAsync();

    partial void OnSelectedFilterItemChanged(SidebarFilterItemViewModel? value)
    {
        if (value is null)
        {
            return;
        }

        SelectedCollection = null;
        SelectedCollectionItem = null;
        if (value.Filter != CurrentFilter)
        {
            CurrentFilter = value.Filter;
        }
    }

    partial void OnSelectedCollectionChanged(Collection? value) => _ = ApplyFilterAsync();

    partial void OnSelectedCollectionItemChanged(CollectionItemViewModel? value)
    {
        if (SelectedCollection?.Id == value?.Item.Id)
        {
            return;
        }

        SelectedCollection = value?.Item;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            await LoadCollectionsAsync();
            // Microsoft.Data.Sqlite "async" çağrıları aslında eşzamanlı çalışır; UI'yi
            // bekletmemek için okuma arka planda yapılır.
            var pins = await Task.Run(() => _pinManager.GetAllAsync());
            _allPins = pins.ToList();
            _healthCache.Clear();
            await ApplyFilterAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadCollectionsAsync()
    {
        var collections = await Task.Run(() => _collectionManager.GetAllAsync());
        var selectedId = SelectedCollection?.Id;
        Collections.Clear();
        foreach (var collection in collections)
        {
            var wrapper = new CollectionItemViewModel(collection);
            Collections.Add(wrapper);
            if (selectedId is long id && wrapper.Id == id)
            {
                SelectedCollectionItem = wrapper;
            }
        }
    }

    /// <summary>
    /// Filtre/sıralama/arama sonucunu uygular. Kart ikonları (hesaplanan pinler için)
    /// listeye eklenmeden önce paralel yüklenir; böylece özellikle uygulamanın ilk
    /// açılışında ikonların görülmemesi sorunu ortadan kalkar. İkincil filtrelerde
    /// önbellekteki ikonlar hazır olduğundan işlem anında tamamlanır.
    /// </summary>
    private async Task ApplyFilterAsync()
    {
        if (_allPins is null)
        {
            return;
        }

        var version = ++_filterVersion;

        var query = SearchQuery?.Trim() ?? string.Empty;
        var filter = CurrentFilter;
        var sortMode = SortMode;
        var selectedCollectionId = SelectedCollection?.Id;
        var snapshot = _allPins.ToArray();
        var healthCache = _healthCache;

        // Filtreleme, sıralama ve bozuk pin kontrolü (File.Exists) arka planda yapılır.
        var (sortedPins, brokenIds) = await Task.Run(() =>
        {
            bool IsBroken(Pin pin) => healthCache.GetOrAdd(pin.Id, _ => SafeIsBroken(pin));

            IEnumerable<Pin> pinned = snapshot
                .Where(pin => filter == PinFilter.Broken ? IsBroken(pin) : PinFilterMapping.Matches(pin, filter))
                .Where(pin => selectedCollectionId is null || pin.CollectionIds.Contains(selectedCollectionId.Value));

            if (!string.IsNullOrEmpty(query))
            {
                pinned = pinned.Where(pin => MatchesQuery(pin, query));
            }

            var sorted = filter == PinFilter.Recent && sortMode == PinSortMode.Default
                ? pinned.OrderByDescending(pin => pin.LastUsedAt ?? DateTime.MinValue)
                : sortMode switch
                {
                    PinSortMode.NameAsc => pinned.OrderBy(pin => pin.Title, StringComparer.CurrentCultureIgnoreCase),
                    PinSortMode.NameDesc => pinned.OrderByDescending(pin => pin.Title, StringComparer.CurrentCultureIgnoreCase),
                    PinSortMode.Recent => pinned.OrderByDescending(pin => pin.LastUsedAt ?? DateTime.MinValue),
                    PinSortMode.Type => pinned.OrderBy(pin => pin.Type).ThenBy(pin => pin.Title, StringComparer.CurrentCultureIgnoreCase),
                    _ => pinned
                        .OrderBy(pin => pin.SortOrder)
                        .ThenBy(pin => pin.Title, StringComparer.CurrentCultureIgnoreCase),
                };

            var list = sorted.ToList();
            var broken = list.Where(IsBroken).Select(pin => pin.Id).ToHashSet();
            return (list, broken);
        });

        if (version != _filterVersion)
        {
            return;
        }

        var canReorder = filter == PinFilter.All
            && selectedCollectionId is null
            && string.IsNullOrEmpty(query)
            && sortMode == PinSortMode.Default;
        if (CanReorder != canReorder)
        {
            CanReorder = canReorder;
        }

        var collectionMap = Collections.ToDictionary(c => c.Id, c => c.Item);
        var items = new List<PinItemViewModel>(sortedPins.Count);
        foreach (var pin in sortedPins)
        {
            var item = new PinItemViewModel(pin);
            item.ToggleFavoriteRequested = OnToggleFavoriteRequested;
            item.SetCollections(collectionMap, pin.CollectionIds);
            item.SetBroken(brokenIds.Contains(pin.Id));

            items.Add(item);
        }

        // İkonların çoğu önbellekten anında gelir. Soğuk açılışta en fazla kısa bir süre
        // beklenir; geç kalan ikonlar kart listede görünürken kendiliğinden yerine oturur.
        var iconLoad = Task.WhenAll(items.Select(item => item.LoadIconAsync()));
        await Task.WhenAny(iconLoad, Task.Delay(IconWaitBudget));

        if (version != _filterVersion)
        {
            return;
        }

        Pins.Clear();
        foreach (var item in items)
        {
            Pins.Add(item);
        }

        StatusMessage = Pins.Count == 0 && _allPins.Count > 0 ? Loc.T("MsgNoPinsFound") : string.Empty;
    }

    private async void OnToggleFavoriteRequested(PinItemViewModel item)
    {
        try
        {
            await PersistPinAsync(item.Pin);
        }
        catch (Exception ex)
        {
            // Kayıt başarısızsa kartı eski durumuna döndür; aksi halde ekran ile veritabanı ayrışır.
            item.IsFavorite = !item.IsFavorite;
            StatusMessage = ex.Message;
            return;
        }

        await ApplyFilterAsync();
    }

    private static bool SafeIsBroken(Pin pin)
    {
        try
        {
            return PinHealth.IsBroken(pin);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    private static bool MatchesQuery(Pin pin, string query)
    {
        return pin.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || pin.Description.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || pin.Target.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || pin.Tags.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || PinItemViewModel.GetTypeDisplay(pin.Type).Contains(query, StringComparison.CurrentCultureIgnoreCase);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        PinItemViewModel.ClearIconCache();
        await LoadAsync();
    }

    /// <summary>
    /// Mevcut filtre, arama ve koleksiyon koşullarını koruyarak kart listesini yeniden
    /// oluşturur. Kart boyutu gibi UI değerlerinin yansıması için kullanılır.
    /// </summary>
    public void RecreatePins() => _ = ApplyFilterAsync();

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedPin = null;
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync()
    {
        if (SelectedPin is null)
        {
            return;
        }

        SelectedPin.IsFavorite = !SelectedPin.IsFavorite;
        await PersistPinAsync(SelectedPin.Pin);
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (SelectedPin is null)
        {
            return;
        }

        var id = SelectedPin.Id;
        await _pinManager.DeleteAsync(id);
        _allPins?.RemoveAll(pin => pin.Id == id);
        SelectedPin = null;
        await ApplyFilterAsync();
    }

    [RelayCommand]
    private async Task LaunchAsync()
    {
        if (SelectedPin is null)
        {
            return;
        }

        await LaunchPinAsync(SelectedPin.Pin);
    }

    [RelayCommand]
    private async Task LaunchAsAdminAsync()
    {
        if (SelectedPin is null)
        {
            return;
        }

        await LaunchPinAsync(SelectedPin.Pin, asAdministrator: true);
    }

    private async Task LaunchPinAsync(Pin pin, bool asAdministrator = false)
    {
        // "Yönetici olarak çalıştır" tek seferliktir: bayrak yalnızca başlatma için açılır
        // ve kayıttan önce geri alınır. Önceden pine kalıcı olarak yazılıyordu.
        var originalRunAsAdministrator = pin.RunAsAdministrator;
        LaunchResult result;
        try
        {
            pin.RunAsAdministrator = originalRunAsAdministrator || asAdministrator;
            result = _launcher.Start(pin);
        }
        finally
        {
            pin.RunAsAdministrator = originalRunAsAdministrator;
        }

        if (!result.Success)
        {
            StatusMessage = result.ErrorMessage is null
                ? Loc.T("MsgLaunchFailed")
                : $"{Loc.T("MsgLaunchFailed")}: {result.ErrorMessage}";
            return;
        }

        pin.LastUsedAt = DateTime.UtcNow;
        pin.UseCount++;
        await PersistPinAsync(pin);
        StatusMessage = string.Empty;

        if (CurrentFilter == PinFilter.Recent)
        {
            var selectedId = SelectedPin?.Id;
            await ApplyFilterAsync();
            SelectedPin = selectedId is long id
                ? Pins.FirstOrDefault(item => item.Id == id)
                : null;
        }
    }

    private async Task PersistPinAsync(Pin pin)
    {
        if (pin.Id == 0)
        {
            return;
        }

        await _pinManager.UpdateAsync(pin);
    }

    [RelayCommand]
    private async Task OpenLocationAsync()
    {
        if (SelectedPin is null)
        {
            return;
        }

        var pin = SelectedPin.Pin;
        var locationPin = new Pin
        {
            Title = pin.Title,
            Type = PinType.Folder,
            Target = GetFolderTarget(pin),
        };

        var result = _launcher.Start(locationPin);
        if (!result.Success)
        {
            StatusMessage = result.ErrorMessage is null
                ? Loc.T("MsgOpenLocationFailed")
                : $"{Loc.T("MsgOpenLocationFailed")}: {result.ErrorMessage}";
        }
    }

    /// <summary>
    /// Bir pinin hedefinin dosya sistemi üzerinde kullanılabilir olup olmadığını tip bilgisiyle birlikte değerlendirir.
    /// Yalnızca fiziksel hedefe sahip pin türleri için "konumu aç" anlamlıdır.
    /// </summary>
    public static bool CanOpenLocation(Pin pin)
        => pin.Type is PinType.Application or PinType.File or PinType.Folder
            or PinType.NetworkPath or PinType.Batch or PinType.PowerShell or PinType.SystemTool;

    /// <summary>
    /// Yönetici yetkisi gerektirebilecek pin türleri.
    /// </summary>
    public static bool CanRunAsAdmin(Pin pin)
        => pin.Type is PinType.Application or PinType.Command or PinType.PowerShell or PinType.Batch;

    private static string GetFolderTarget(Pin pin)
    {
        if (pin.Type is PinType.Folder or PinType.NetworkPath)
        {
            return pin.Target;
        }

        var path = PinQuick.Core.Security.PathValidation.ResolveEnvironmentVariables(pin.Target);
        var directory = Path.GetDirectoryName(path);
        return string.IsNullOrEmpty(directory) ? path : directory;
    }

    [RelayCommand]
    private void SetTheme(string value)
    {
        RequestedTheme = value switch
        {
            "Light" => ElementTheme.Light,
            "Dark" => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
    }

    public static string GetSortDisplayName(PinSortMode mode)
        => mode switch
        {
            PinSortMode.NameAsc => Loc.T("SortNameAsc"),
            PinSortMode.NameDesc => Loc.T("SortNameDesc"),
            PinSortMode.Recent => Loc.T("SortRecent"),
            PinSortMode.Type => Loc.T("SortType"),
            _ => Loc.T("SortDefault"),
        };

    public async Task<int> NextSortOrderAsync()
    {
        var pins = await _pinManager.GetAllAsync();
        return pins.Count == 0 ? 0 : pins.Max(pin => pin.SortOrder) + 1;
    }

    /// <summary>
    /// Kartların sürükle-bırak sonrası yeni sırasını veritabanına yazar.
    /// Yalnızca tüm pinler görünümünde (filtre, arama ve koleksiyon kapalıyken) anlamlıdır.
    /// </summary>
    public async Task PersistOrderAsync()
    {
        if (!CanReorder)
        {
            return;
        }

        var orderedItems = new List<(long Id, int SortOrder)>();
        for (var i = 0; i < Pins.Count; i++)
        {
            var pin = Pins[i].Pin;
            if (pin.Id == 0)
            {
                continue;
            }

            pin.SortOrder = i;
            orderedItems.Add((pin.Id, i));
        }

        if (orderedItems.Count > 0)
        {
            await _pinManager.ReorderAsync(orderedItems);
        }
    }

    /// <summary>
    /// Koleksiyonların sürükle-bırak sonrası yeni sırasını veritabanına yazar.
    /// </summary>
    public async Task PersistCollectionsOrderAsync()
    {
        var orderedItems = new List<(long Id, int SortOrder)>();
        for (var i = 0; i < Collections.Count; i++)
        {
            var collection = Collections[i].Item;
            if (collection.Id == 0)
            {
                continue;
            }

            collection.SortOrder = i;
            orderedItems.Add((collection.Id, i));
        }

        if (orderedItems.Count > 0)
        {
            await _collectionManager.ReorderAsync(orderedItems);
        }
    }

    public async Task AddOrUpdatePinAsync(Pin pin)
    {
        try
        {
            if (pin.Id == 0)
            {
                pin.SortOrder = await NextSortOrderAsync();
                await _pinManager.AddAsync(pin);
            }
            else
            {
                await _pinManager.UpdateAsync(pin);
                foreach (var collectionId in pin.CollectionIds.Distinct())
                {
                    await _pinManager.AddToCollectionAsync(pin.Id, collectionId);
                }
            }

            await LoadAsync();
        }
        catch (DuplicatePinException)
        {
            StatusMessage = Loc.T("MsgAlreadyPinned");
            throw;
        }
    }

    /// <summary>
    /// Sürükle-bırak yoluyla gelen pinleri topluca ekler.
    /// </summary>
    public async Task AddDroppedPinsAsync(IReadOnlyList<Pin> pins)
    {
        if (pins is null || pins.Count == 0)
        {
            return;
        }

        var added = 0;
        var nextSortOrder = await NextSortOrderAsync();
        foreach (var pin in pins)
        {
            try
            {
                pin.SortOrder = nextSortOrder++;
                await _pinManager.AddAsync(pin);
                added++;
            }
            catch (DuplicatePinException)
            {
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
        }

        await LoadAsync();

        if (added == 0)
        {
            StatusMessage = Loc.T("MsgNothingToAdd");
        }
        else if (added == 1)
        {
            StatusMessage = Loc.T("MsgPinAddedOne");
        }
        else
        {
            StatusMessage = string.Format(Loc.T("MsgPinAddedMany"), added);
        }
    }

    public async Task<Collection?> AddCollectionAsync(string name, string? color = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var existing = await _collectionManager.GetAllAsync();
        if (existing.Any(collection =>
                string.Equals(collection.Name.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase)))
        {
            StatusMessage = Loc.T("MsgCollectionExists");
            return null;
        }

        var collection = new Collection { Name = name.Trim(), Color = string.IsNullOrWhiteSpace(color) ? string.Empty : color.Trim() };
        var id = await _collectionManager.AddAsync(collection);
        await LoadCollectionsAsync();
        return Collections.FirstOrDefault(c => c.Id == id)?.Item;
    }

    public async Task UpdateCollectionAsync(Collection collection, string newName, string? color = null)
    {
        if (collection is null || string.IsNullOrWhiteSpace(newName))
        {
            return;
        }

        var existing = await _collectionManager.GetAllAsync();
        if (existing.Any(c =>
                c.Id != collection.Id
                && string.Equals(c.Name.Trim(), newName.Trim(), StringComparison.CurrentCultureIgnoreCase)))
        {
            StatusMessage = Loc.T("MsgCollectionExists");
            return;
        }

        var selectedId = SelectedCollection?.Id;
        collection.Name = newName.Trim();
        collection.Color = string.IsNullOrWhiteSpace(color) ? string.Empty : color.Trim();
        await _collectionManager.UpdateAsync(collection);
        await LoadCollectionsAsync();
        SelectedCollection = selectedId is long id
            ? Collections.FirstOrDefault(c => c.Id == id)?.Item
            : null;
        await ApplyFilterAsync();
    }

    /// <summary>
    /// Kart üzerindeki bir koleksiyon rozetine tıklanınca ilgili koleksiyona geçer.
    /// </summary>
    public void SelectCollection(Collection collection)
    {
        if (collection is null)
        {
            return;
        }

        SelectedCollectionItem = Collections.FirstOrDefault(c => c.Id == collection.Id);
        if (SelectedCollectionItem is not null && SelectedCollection?.Id != collection.Id)
        {
            SelectedCollection = collection;
        }
    }

    /// <summary>
/// Bir pini koleksiyona ekler (üyelik). Pin zaten üyeyse tekrar eklenmez.
/// </summary>
public async Task AddPinToCollectionAsync(Pin pin, long collectionId)
    {
        if (pin is null || collectionId <= 0 || pin.Id == 0 || pin.CollectionIds.Contains(collectionId))
        {
            return;
        }

        await _pinManager.AddToCollectionAsync(pin.Id, collectionId);
        pin.CollectionIds.Add(collectionId);
        await ApplyFilterAsync();
    }

    /// <summary>
    /// Birden çok pini bir koleksiyona ekler. Zaten üye olan pinler atlanır.
    /// </summary>
    public async Task AddSelectedToCollectionAsync(IReadOnlyList<long> ids, long collectionId)
    {
        if (ids is null || ids.Count == 0 || collectionId <= 0 || _allPins is null)
        {
            return;
        }

        var idSet = ids.ToHashSet();
        var changed = false;
        foreach (var pin in _allPins.Where(p => idSet.Contains(p.Id)))
        {
            if (pin.CollectionIds.Contains(collectionId))
            {
                continue;
            }

            await _pinManager.AddToCollectionAsync(pin.Id, collectionId);
            pin.CollectionIds.Add(collectionId);
            changed = true;
        }

        if (changed)
        {
            await ApplyFilterAsync();
        }
    }

    /// <summary>
    /// Birden çok pini bir koleksiyondan çıkarır. Üye olmayan pinler atlanır.
    /// </summary>
    public async Task RemoveSelectedFromCollectionAsync(IReadOnlyList<long> ids, long collectionId)
    {
        if (ids is null || ids.Count == 0 || collectionId <= 0 || _allPins is null)
        {
            return;
        }

        var idSet = ids.ToHashSet();
        var changed = false;
        foreach (var pin in _allPins.Where(p => idSet.Contains(p.Id)))
        {
            if (!pin.CollectionIds.Contains(collectionId))
            {
                continue;
            }

            await _pinManager.RemoveFromCollectionAsync(pin.Id, collectionId);
            pin.CollectionIds.Remove(collectionId);
            changed = true;
        }

        if (changed)
        {
            await ApplyFilterAsync();
        }
    }

    public async Task DeleteSelectedAsync(IReadOnlyList<long> ids)
    {
        if (ids is null || ids.Count == 0)
        {
            return;
        }

        foreach (var id in ids)
        {
            await _pinManager.DeleteAsync(id);
            _allPins?.RemoveAll(pin => pin.Id == id);
        }

        SelectedPin = null;
        await ApplyFilterAsync();
    }

    public async Task DeleteCollectionAsync(Collection collection)
    {
        if (collection is null || collection.Id == 0)
        {
            return;
        }

        await _collectionManager.DeleteAsync(collection.Id);
        await _pinManager.ClearCollectionAsync(collection.Id);

        if (SelectedCollection?.Id == collection.Id)
        {
            SelectedCollection = null;
            SelectedCollectionItem = null;
        }

        await LoadAsync();
    }

    public async Task<int> ImportAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return 0;
        }

        var json = await File.ReadAllTextAsync(filePath);
        var items = PinExportService.Parse(json);

        var added = 0;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            try
            {
                await _pinManager.AddAsync(PinExportService.ToPin(item));
                added++;
            }
            catch (DuplicatePinException)
            {
            }
            catch (FormatException)
            {
            }
        }

        await LoadAsync();
        if (added == 0)
        {
            StatusMessage = Loc.T("MsgImportNothing");
        }
        else
        {
            StatusMessage = string.Format(Loc.T("MsgImportDone"), added);
        }

        return added;
    }

    public async Task ExportAsync(string filePath, PinFilter? filter = null, Collection? collection = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        var pins = await _pinManager.GetAllAsync();
        IEnumerable<Pin> selected = pins;

        if (filter is not null && filter != PinFilter.All)
        {
            selected = selected.Where(pin => PinFilterMapping.Matches(pin, filter.Value));
        }

        if (collection is not null && collection.Id != 0)
        {
            selected = selected.Where(pin => pin.CollectionIds.Contains(collection.Id));
        }

        var list = selected.ToList();
        var json = PinExportService.Export(list);
        await File.WriteAllTextAsync(filePath, json);

        if (list.Count == 0)
        {
            StatusMessage = Loc.T("MsgExportNothing");
        }
        else if (filter is not null || collection is not null)
        {
            StatusMessage = string.Format(Loc.T("MsgExportFiltered"), list.Count);
        }
        else
        {
            StatusMessage = string.Format(Loc.T("MsgExportDone"), list.Count);
        }
    }
}