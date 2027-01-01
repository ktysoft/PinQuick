namespace PinQuick.App.Services;

/// <summary>
/// Uygulama geneli dil desteği. Şu an Türkçe ve İngilizce içerir.
/// Görünüm başlangıcında <see cref="Language"/> değerine göre seçim yapılır.
/// </summary>
public static class Loc
{
    public static string Language { get; set; } = "tr";

    public static string T(string key)
    {
        if (Language == "en" && _en.TryGetValue(key, out var en))
        {
            return en;
        }

        return _tr.TryGetValue(key, out var tr) ? tr : key;
    }

    private static readonly Dictionary<string, string> _tr = new()
    {
        // Header
        ["HeadNewPin"] = "Yeni Pin",
        ["HeadMenuTooltip"] = "Dışa / içe aktarma",
        ["MenuExport"] = "Pins dışa aktar (JSON)",
        ["MenuImport"] = "Pins içe aktar (JSON)",
        ["MenuBackup"] = "Yedek Al (ZIP)",
        ["MenuRestore"] = "Yedekten Geri Yükle",
        ["MenuShowTour"] = "Eğitimi Göster",
        ["HeadSettingsTooltip"] = "Ayarlar",
        ["HeadRefreshTooltip"] = "Yenile (Ctrl + R): adları ve simgeleri yeniden tara",
        ["SearchPlaceholder"] = "Ne yapmak istiyorsun?  (Ctrl + K)",
        ["SearchHistoryLabel"] = "Son Aramalar",
        ["SearchHistoryClear"] = "Geçmişi temizle",

        // Sidebar
        ["SideCategories"] = "Kategoriler",
        ["SideCollections"] = "Koleksiyonlar",
        ["SideToggleCollectionsTooltip"] = "Koleksiyonları göster / gizle",
        ["SideNewCollectionTooltip"] = "Yeni koleksiyon",
        ["SideAbout"] = "Hakkında",
        ["SideAboutTooltip"] = "Uygulama hakkında",
        ["GridReorderTooltip"] = "Ana görünümde kartları sürükleyerek sıralayabilirsin",

        // Sorting
        ["SortTooltip"] = "Sıralama",
        ["SortDefault"] = "Varsayılan sıra",
        ["SortNameAsc"] = "Ada göre (A→Z)",
        ["SortNameDesc"] = "Ada göre (Z→A)",
        ["SortRecent"] = "Son kullanılanlara göre",
        ["SortType"] = "Türe göre",
        ["CountPins"] = "{0} pin",

        // Filters
        ["FilterAll"] = "Tüm Pinler",
        ["FilterFavorites"] = "Favoriler",
        ["FilterRecent"] = "Son Kullanılanlar",
        ["FilterBroken"] = "Bozuk Pinler",
        ["FilterApplications"] = "Uygulamalar",
        ["FilterFolders"] = "Klasörler",
        ["FilterFiles"] = "Dosyalar",
        ["FilterWebsites"] = "Web Siteleri",
        ["FilterCommands"] = "Komutlar",
        ["FilterScripts"] = "Scripts",
        ["FilterSettings"] = "Ayarlar",

        // Pin types
        ["TypeApplication"] = "Uygulama",
        ["TypeFile"] = "Dosya",
        ["TypeFolder"] = "Klasör",
        ["TypeWebsite"] = "Web Sitesi",
        ["TypeUrl"] = "URL",
        ["TypeCommand"] = "Komut",
        ["TypePowerShell"] = "PowerShell",
        ["TypeBatch"] = "Komut Dosyası",
        ["TypeWindowsSetting"] = "Windows Ayarı",
        ["TypeSystemTool"] = "Sistem Aracı",
        ["TypeNetworkPath"] = "Ağ Yolu",
        ["TypeCustom"] = "Özel",

        // Empty state & detail panel
        ["EmptyNoPins"] = "Henüz pin yok.",
        ["EmptyDescription"] = "Sık kullandığın uygulama, klasör, dosya veya web sitesini buraya ekle.",
        ["EmptyFirstPin"] = "İlk Pini Oluştur",
        ["DetailOpen"] = "Aç",
        ["DetailRunAsAdmin"] = "Yönetici olarak çalıştır",
        ["DetailOpenLocation"] = "Konumu aç",
        ["DetailEdit"] = "Düzenle",
        ["DetailDelete"] = "Sil",
        ["BrokenBadgeTooltip"] = "Hedef bulunamadı veya geçersiz",
        ["ContextAddFavorite"] = "Favorilere ekle",
        ["ContextRemoveFavorite"] = "Favorilerden çıkar",
        ["ContextAddToCollection"] = "Koleksiyona Ekle",
        ["ContextNewCollection"] = "Yeni Koleksiyon Oluştur",
        ["ContextRenameCollection"] = "Yeniden Adlandır",
        ["ContextPickColor"] = "Renk Seç",

        // Status messages
        ["MsgNoPinsFound"] = "Pin bulunamadı.",
        ["MsgNothingToAdd"] = "Eklenecek yeni pin bulunamadı.",
        ["MsgPinAddedOne"] = "1 pin eklendi.",
        ["MsgPinAddedMany"] = "{0} pin eklendi.",
        ["MsgAlreadyPinned"] = "Bu öğe zaten pinlenmiş.",
        ["MsgCollectionExists"] = "Bu isimde bir koleksiyon zaten var.",
        ["MsgImportDone"] = "{0} pin içe aktarıldı.",
        ["MsgImportNothing"] = "Import edilecek yeni pin bulunamadı.",
        ["MsgExportDone"] = "{0} pin dışa aktarıldı.",
        ["MsgExportNothing"] = "Dışa aktarılacak pin yok.",
        ["MsgExportFailed"] = "Dosya yazılamadı.",
        ["MsgImportFailed"] = "Dosya okunamadı veya PinQuick biçiminde değil.",
        ["MsgLaunchFailed"] = "Pin başlatılamadı.",
        ["LaunchErrorDisabled"] = "Pin devre dışı.",
        ["LaunchErrorInvalidTarget"] = "Hedef bulunamadı veya geçersiz.",
        ["MsgOpenLocationFailed"] = "Konum açılamadı.",
        ["MsgBackupCreated"] = "Yedek oluşturuldu.",
        ["MsgBackupFailed"] = "Yedek oluşturulamadı.",
        ["MsgRestoreFailed"] = "Yedek geri yüklenemedi.",
        ["RestoreConfirmMessage"] = "Bu işlem mevcut pinleri seçilen yedekteki verilerle değiştirecek. Emin misiniz?",
        ["RestoreButton"] = "Geri Yükle",

        // Confirmation dialogs
        ["DeletePinTitle"] = "Pini sil",
        ["DeletePinPrompt"] = "'{0}' silinsin mi?",
        ["DeleteSelectedPrompt"] = "Seçili {0} pin silinsin mi?",
        ["SelBarCount"] = "{0} pin seçildi",
        ["SelBarAddToCollection"] = "Koleksiyona ekle",
        ["SelBarClear"] = "Seçimi temizle",
        ["DeleteCollectionTitle"] = "Koleksiyonu sil",
        ["DeleteCollectionPrompt"] = "'{0}' koleksiyonu silinsin mi?",
        ["DeleteCollectionPinsKept"] = "İçindeki pinler korunur.",
        ["SilButton"] = "Sil",
        ["CancelButton"] = "İptal",

        // Pin dialog
        ["NewPinDialogTitle"] = "Yeni Pin",
        ["EditPinDialogTitle"] = "Pini Düzenle",
        ["SaveButton"] = "Kaydet",
        ["ValidationInvalidUrl"] = "Geçerli bir URL girin (http veya https ile başlamalı).",
        ["ValidationInvalidMsSettings"] = "Hedef 'ms-settings:' ile başlamalı.",
        ["ValidationInvalidNetworkPath"] = "Ağ yolu '\\\\sunucu\\paylaşım' biçiminde olmalı.",
        ["ValidationTargetMissing"] = "Hedef şu an bulunamadı. Yine de eklemek istiyorsan Kaydet'e tekrar bas.",
        ["FieldTitle"] = "Başlık",
        ["TitlePlaceholder"] = "Pinin görünen adı",
        ["FieldType"] = "Tür",
        ["FieldTarget"] = "Hedef",
        ["TargetPlaceholder"] = "Uygulama, klasör, dosya, URL veya komut",
        ["BrowseButton"] = "Gözat",
        ["FieldArguments"] = "Parametreler",
        ["ArgumentsPlaceholder"] = "İsteğe bağlı komut satırı parametreleri",
        ["FieldWorkingDirectory"] = "Çalışma dizini",
        ["OptionalPlaceholder"] = "İsteğe bağlı",
        ["FieldDescription"] = "Açıklama",
        ["FieldTags"] = "Etiketler",
        ["TagsPlaceholder"] = "virgülle ayrılmış, ör: kod, sunucu",
        ["FieldCollection"] = "Koleksiyon",
        ["NoCollectionPlaceholder"] = "Koleksiyonsuz",
        ["CollectionAddHint"] = "Düzenleme kaydedilirken seçilen koleksiyona eklenir; mevcut koleksiyonlar korunur.",
        ["FieldFavorite"] = "Favori",
        ["FieldAdmin"] = "Yönetici olarak çalıştır",
        ["FieldIcon"] = "İkon",
        ["IconAutoPlaceholder"] = "Boş bırakılırsa otomatik (uygulamanın ikonu)",
        ["LibraryButton"] = "Kütüphane",
        ["ClearButton"] = "Temizle",
        ["ValidationTitleRequired"] = "Başlık boş olamaz.",
        ["ValidationTypeRequired"] = "Tür seçilmelidir.",
        ["ValidationTargetRequired"] = "Hedef boş olamaz.",
        ["ValidationCollectionNameRequired"] = "Koleksiyon adı boş olamaz.",
        ["TargetHeaderUrl"] = "Hedef (URL)",
        ["TargetHeaderCommand"] = "Komut",
        ["TargetHeaderMsSettings"] = "Hedef (ms-settings:...)",
        ["TargetHeaderNetwork"] = "Hedef (\\\\sunucu\\paylaşım)",
        ["TargetHeaderSystemTool"] = "Hedef (devmgmt.msc vb.)",

        // Collection dialog
        ["NewCollectionDialogTitle"] = "Yeni Koleksiyon",
        ["EditCollectionTitle"] = "Koleksiyonu Düzenle",
        ["CreateButton"] = "Oluştur",
        ["FieldCollectionName"] = "Koleksiyon adı",
        ["CollectionNamePlaceholder"] = "Geliştirme, Sistem, Kişisel...",
        ["FieldCollectionColor"] = "Renk",
        ["NoColorButton"] = "Renksiz",

        // Single instance
        ["AlreadyRunningTitle"] = "PinQuick zaten açık",
        ["AlreadyRunningMessage"] = "Uygulama zaten çalışıyor.",

        // Settings dialog
        ["SettingsDialogTitle"] = "Ayarlar",
        ["ThemeLabel"] = "Tema",
        ["ThemeDark"] = "Koyu",
        ["ThemeSystem"] = "Sistem",
        ["ThemeLight"] = "Açık",
        ["LanguageLabel"] = "Dil",
        ["LanguageTurkish"] = "Türkçe",
        ["LanguageEnglish"] = "İngilizce",
        ["StartupLabel"] = "Windows ile başlat",
        ["CardSizeLabel"] = "Kart boyutu",
        ["CardSizeSmall"] = "Küçük",
        ["CardSizeMedium"] = "Orta",
        ["CardSizeLarge"] = "Büyük",
        ["MinimizeToTrayLabel"] = "Pencere kapatıldığında tepsiye küçült",
        ["GlobalHotkeyLabel"] = "Global kısayol (pencereyi göster/gizle)",
        ["HotkeyModifiersLabel"] = "Değiştirici tuşlar",
        ["HotkeyKeyLabel"] = "Kısayol tuşu",
        ["HotkeyModifierCtrl"] = "Ctrl",
        ["HotkeyModifierShift"] = "Shift",
        ["HotkeyModifierAlt"] = "Alt",
        ["HotkeyInputPlaceholder"] = "Yukarıdaki tuşlarla birlikte bir tuşa basın...",
        ["HotkeyErrorModifierOnly"] = "Yalnızca Ctrl/Shift/Alt kısayol olarak kabul edilmez; en az bir ana tuş seçin.",
        ["HotkeyErrorNeedsModifier"] = "Tek başına bu tuş diğer programlarda yazmayı engeller. Ctrl ya da Alt ekleyin veya F1-F24 kullanın.",
        ["HotkeyMsgInUse"] = "Bu kısayol başka bir program tarafından kullanılıyor veya Windows'a ayrılmış. Global kısayol kapalı bırakıldı; farklı bir kısayol deneyebilirsiniz.",
        ["RestartRequiredMessage"] = "Dil değişikliği için uygulamanın yeniden başlatılması gerekir. Şimdi yeniden başlatılsın mı?",
        ["RestartButton"] = "Yeniden Başlat",

        // Updates
        ["CheckUpdatesButton"] = "Güncellemeleri Kontrol Et",
        ["FooterCheckUpdates"] = "Güncelleme Kontrol Et",
        ["FooterCheckUpdatesTooltip"] = "Güncellemeleri kontrol et",
        ["UpdateCheckTitle"] = "Güncelleme",
        ["UpdateChecking"] = "Güncellemeler kontrol ediliyor...",
        ["UpdateUpToDate"] = "En son sürümü kullanıyorsunuz.",
        ["UpdateAvailable"] = "Yeni sürüm mevcut: {0} (mevcut: {1})",
        ["UpdateCheckFailed"] = "Güncellemeler kontrol edilemedi. İnternet bağlantınızı kontrol edip tekrar deneyin.",
        ["UpdateInstall"] = "Güncelle",
        ["UpdateRetry"] = "Tekrar dene",
        ["UpdateDownloading"] = "İndiriliyor: %{0}",
        ["UpdateInstalling"] = "Kuruluyor. Uygulama kapanıp yeniden açılacak...",
        ["UpdateCancelled"] = "İndirme iptal edildi.",
        ["UpdateVerifyFailed"] = "İndirilen dosya doğrulanamadı ve silindi.",
        ["UpdateInstallFailed"] = "Güncelleme indirilemedi veya başlatılamadı.",
        ["UpdateOpenPage"] = "Sürüm sayfasını aç",

        // Onboarding turu

        ["TourStep1Title"] = "Arama Kutusu",
        ["TourStep1Subtitle"] = "Pinleri başlıklarına, hedeflerine veya etiketlerine göre anında arayın.",
        ["TourStep2Title"] = "Yeni Pin",
        ["TourStep2Subtitle"] = "Dosya, klasör, uygulama, web sitesi ve daha fazlasını tek tıkla pinleyin.",
        ["TourStep3Title"] = "Kategoriler",
        ["TourStep3Subtitle"] = "Tümünü, favorileri, son kullanılanları veya bozuk pinleri buradan filtreleyin.",
        ["TourStep4Title"] = "Koleksiyonlar",
        ["TourStep4Subtitle"] = "Pinleri mantıklı gruplar halinde düzenleyin; koleksiyon ekleyin, yeniden adlandırın veya silin.",
        ["TourStep5Title"] = "Pinler",
        ["TourStep5Subtitle"] = "Bir pini açmak için çift tıklayın veya sağ tıklayarak gelişmiş seçeneklere ulaşın.",
        ["TourStep6Title"] = "Ayarlar",
        ["TourStep6Subtitle"] = "Tema, dil, başlangıç, sistem tepsisi ve global kısayolu buradan yönetin.",
        ["TourStep7Title"] = "Menü",
        ["TourStep7Subtitle"] = "Yedekleme, geri yükleme, dışa ve içe aktarma işlemlerine buradan erişin.",

        ["TourNext"] = "Sonraki",
        ["TourFinish"] = "Tamamla",
        ["TourSkip"] = "Atla",
        ["TourProgress"] = "Adım {0}/{1}",

        // About
        ["AboutTitle"] = "{0} hakkında",
        ["AboutDescription"] = "Sık kullandığın uygulama, klasör, dosya ve web sitelerine tek pencereden hızlı erişim.",
        ["AboutVersion"] = "Sürüm: {0}",
        ["AboutDeveloper"] = "Geliştirici: {0}",
        ["AboutWebsite"] = "Web Sitesi: {0}",
        ["AboutEmail"] = "E-posta: {0}",
        ["AboutLicense"] = "Lisans: {0}",
        ["AboutSponsorLabel"] = "Açık kaynak yazılımı destekle",
        ["FooterWebsite"] = "ktysoft.com.tr",
        ["FooterEmail"] = "info@ktysoft.com.tr",
        ["FooterSponsor"] = "Bağış Yap",
        ["FooterSponsorTooltip"] = "KTYSoft'u GitHub Sponsors üzerinden destekle",
        ["FooterVersion"] = "Sürüm: {0}",
        ["CloseButton"] = "Kapat",
        ["ErrorTitle"] = "Hata",
        ["TrayShow"] = "PinQuick'i Göster",
        ["TrayExit"] = "Çıkış",
        ["TrayTooltip"] = "PinQuick",
        ["ThemeToggleTooltip"] = "Temayı değiştir",
        ["DragToCollection"] = "Koleksiyona sürükle",
        ["ExportFilterTitle"] = "Dışa Aktarılacak Pinleri Seç",
        ["ExportFilterAll"] = "Tüm Pinler",
        ["ExportFilterCurrent"] = "Mevcut Filtre",
        ["MsgExportFiltered"] = "{0} pin dışa aktarıldı (filtreli).",
        ["AutoBackupLabel"] = "Otomatik yedekleme",
        ["AutoBackupNone"] = "Kapalı",
        ["AutoBackupDaily"] = "Günlük",
        ["AutoBackupWeekly"] = "Haftalık",
    };

    private static readonly Dictionary<string, string> _en = new()
    {
        ["HeadNewPin"] = "New Pin",
        ["HeadMenuTooltip"] = "Import / export",
        ["MenuExport"] = "Export pins (JSON)",
        ["MenuImport"] = "Import pins (JSON)",
        ["MenuBackup"] = "Backup (ZIP)",
        ["MenuRestore"] = "Restore from backup",
        ["MenuShowTour"] = "Show tutorial",
        ["HeadSettingsTooltip"] = "Settings",
        ["HeadRefreshTooltip"] = "Refresh (Ctrl + R): re-scan names and icons",
        ["SearchPlaceholder"] = "What do you want to do?  (Ctrl + K)",
        ["SearchHistoryLabel"] = "Recent Searches",
        ["SearchHistoryClear"] = "Clear history",

        ["SideCategories"] = "Categories",
        ["SideCollections"] = "Collections",
        ["SideToggleCollectionsTooltip"] = "Show / hide collections",
        ["SideNewCollectionTooltip"] = "New collection",
        ["SideAbout"] = "About",
        ["SideAboutTooltip"] = "About the app",
        ["GridReorderTooltip"] = "Drag cards to reorder in the main view",

        ["SortTooltip"] = "Sorting",
        ["SortDefault"] = "Default order",
        ["SortNameAsc"] = "By name (A–Z)",
        ["SortNameDesc"] = "By name (Z–A)",
        ["SortRecent"] = "By last used",
        ["SortType"] = "By type",
        ["CountPins"] = "{0} pins",

        ["FilterAll"] = "All Pins",
        ["FilterFavorites"] = "Favorites",
        ["FilterRecent"] = "Recent",
        ["FilterBroken"] = "Broken Pins",
        ["FilterApplications"] = "Applications",
        ["FilterFolders"] = "Folders",
        ["FilterFiles"] = "Files",
        ["FilterWebsites"] = "Websites",
        ["FilterCommands"] = "Commands",
        ["FilterScripts"] = "Scripts",
        ["FilterSettings"] = "Settings",

        ["TypeApplication"] = "Application",
        ["TypeFile"] = "File",
        ["TypeFolder"] = "Folder",
        ["TypeWebsite"] = "Website",
        ["TypeUrl"] = "URL",
        ["TypeCommand"] = "Command",
        ["TypePowerShell"] = "PowerShell",
        ["TypeBatch"] = "Batch",
        ["TypeWindowsSetting"] = "Windows Setting",
        ["TypeSystemTool"] = "System Tool",
        ["TypeNetworkPath"] = "Network Path",
        ["TypeCustom"] = "Custom",

        ["EmptyNoPins"] = "No pins yet.",
        ["EmptyDescription"] = "Add apps, folders, files or websites you use often.",
        ["EmptyFirstPin"] = "Create your first pin",
        ["DetailOpen"] = "Open",
        ["DetailRunAsAdmin"] = "Run as administrator",
        ["DetailOpenLocation"] = "Open location",
        ["DetailEdit"] = "Edit",
        ["DetailDelete"] = "Delete",
        ["BrokenBadgeTooltip"] = "Target not found or invalid",
        ["ContextAddFavorite"] = "Add to favorites",
        ["ContextRemoveFavorite"] = "Remove from favorites",
        ["ContextAddToCollection"] = "Add to collection",
        ["ContextNewCollection"] = "Create New Collection",
        ["ContextRenameCollection"] = "Rename",
        ["ContextPickColor"] = "Pick Color",

        ["MsgNoPinsFound"] = "No pins found.",
        ["MsgNothingToAdd"] = "No new pins to add.",
        ["MsgPinAddedOne"] = "1 pin added.",
        ["MsgPinAddedMany"] = "{0} pins added.",
        ["MsgAlreadyPinned"] = "This item is already pinned.",
        ["MsgCollectionExists"] = "A collection with this name already exists.",
        ["MsgImportDone"] = "Imported {0} pins.",
        ["MsgImportNothing"] = "No new pins to import.",
        ["MsgExportDone"] = "Exported {0} pins.",
        ["MsgExportNothing"] = "No pins to export.",
        ["MsgExportFailed"] = "The file could not be written.",
        ["MsgImportFailed"] = "The file could not be read or is not in PinQuick format.",
        ["MsgLaunchFailed"] = "Failed to launch pin.",
        ["LaunchErrorDisabled"] = "The pin is disabled.",
        ["LaunchErrorInvalidTarget"] = "The target is missing or invalid.",
        ["MsgOpenLocationFailed"] = "Failed to open location.",
        ["MsgBackupCreated"] = "Backup created.",
        ["MsgBackupFailed"] = "Failed to create backup.",
        ["MsgRestoreFailed"] = "Failed to restore backup.",
        ["RestoreConfirmMessage"] = "This will replace your current pins with the data from the selected backup. Are you sure?",
        ["RestoreButton"] = "Restore",

        ["DeletePinTitle"] = "Delete pin",
        ["DeletePinPrompt"] = "Delete '{0}'?",
        ["DeleteSelectedPrompt"] = "Delete {0} selected pins?",
        ["SelBarCount"] = "{0} pins selected",
        ["SelBarAddToCollection"] = "Add to collection",
        ["SelBarClear"] = "Clear selection",
        ["DeleteCollectionTitle"] = "Delete collection",
        ["DeleteCollectionPrompt"] = "Delete collection '{0}'?",
        ["DeleteCollectionPinsKept"] = "Pins inside will be kept.",
        ["SilButton"] = "Delete",
        ["CancelButton"] = "Cancel",

        ["NewPinDialogTitle"] = "New Pin",
        ["EditPinDialogTitle"] = "Edit Pin",
        ["SaveButton"] = "Save",
        ["ValidationInvalidUrl"] = "Enter a valid URL (must start with http or https).",
        ["ValidationInvalidMsSettings"] = "Target must start with 'ms-settings:'.",
        ["ValidationInvalidNetworkPath"] = "Network path must look like '\\\\server\\share'.",
        ["ValidationTargetMissing"] = "Target not found. Click Save again to keep it anyway.",
        ["FieldTitle"] = "Title",
        ["TitlePlaceholder"] = "Display name of the pin",
        ["FieldType"] = "Type",
        ["FieldTarget"] = "Target",
        ["TargetPlaceholder"] = "App, folder, file, URL or command",
        ["BrowseButton"] = "Browse",
        ["FieldArguments"] = "Parameters",
        ["ArgumentsPlaceholder"] = "Optional command line parameters",
        ["FieldWorkingDirectory"] = "Working directory",
        ["OptionalPlaceholder"] = "Optional",
        ["FieldDescription"] = "Description",
        ["FieldTags"] = "Tags",
        ["TagsPlaceholder"] = "comma separated, e.g: code, server",
        ["FieldCollection"] = "Collection",
        ["NoCollectionPlaceholder"] = "No collection",
        ["CollectionAddHint"] = "Saving the edit adds the pin to the selected collection; existing collections are kept.",
        ["FieldFavorite"] = "Favorite",
        ["FieldAdmin"] = "Run as administrator",
        ["FieldIcon"] = "Icon",
        ["IconAutoPlaceholder"] = "Leave empty for automatic (app icon)",
        ["LibraryButton"] = "Library",
        ["ClearButton"] = "Clear",
        ["ValidationTitleRequired"] = "Title cannot be empty.",
        ["ValidationTypeRequired"] = "Select a type.",
        ["ValidationTargetRequired"] = "Target cannot be empty.",
        ["ValidationCollectionNameRequired"] = "Collection name cannot be empty.",
        ["TargetHeaderUrl"] = "Target (URL)",
        ["TargetHeaderCommand"] = "Command",
        ["TargetHeaderMsSettings"] = "Target (ms-settings:...)",
        ["TargetHeaderNetwork"] = "Target (\\\\server\\share)",
        ["TargetHeaderSystemTool"] = "Target (devmgmt.msc etc.)",

        ["NewCollectionDialogTitle"] = "New Collection",
        ["EditCollectionTitle"] = "Edit Collection",
        ["CreateButton"] = "Create",
        ["FieldCollectionName"] = "Collection name",
        ["CollectionNamePlaceholder"] = "Development, System, Personal...",
        ["FieldCollectionColor"] = "Color",
        ["NoColorButton"] = "No color",

        ["AlreadyRunningTitle"] = "PinQuick is already running",
        ["AlreadyRunningMessage"] = "The application is already running.",

        ["SettingsDialogTitle"] = "Settings",
        ["ThemeLabel"] = "Theme",
        ["ThemeDark"] = "Dark",
        ["ThemeSystem"] = "System",
        ["ThemeLight"] = "Light",
        ["LanguageLabel"] = "Language",
        ["LanguageTurkish"] = "Turkish",
        ["LanguageEnglish"] = "English",
        ["StartupLabel"] = "Launch at Windows startup",
        ["CardSizeLabel"] = "Card size",
        ["CardSizeSmall"] = "Small",
        ["CardSizeMedium"] = "Medium",
        ["CardSizeLarge"] = "Large",
        ["MinimizeToTrayLabel"] = "Minimize to tray when the window is closed",
        ["GlobalHotkeyLabel"] = "Global hotkey (show/hide window)",
        ["HotkeyModifiersLabel"] = "Modifier keys",
        ["HotkeyKeyLabel"] = "Shortcut key",
        ["HotkeyModifierCtrl"] = "Ctrl",
        ["HotkeyModifierShift"] = "Shift",
        ["HotkeyModifierAlt"] = "Alt",
        ["HotkeyInputPlaceholder"] = "Press a key together with the modifiers above...",
        ["HotkeyErrorModifierOnly"] = "Ctrl/Shift/Alt alone is not a valid shortcut; choose at least one main key.",
        ["HotkeyErrorNeedsModifier"] = "This key alone would block typing in other programs. Add Ctrl or Alt, or use F1-F24.",
        ["HotkeyMsgInUse"] = "This shortcut is already used by another program or reserved by Windows. The global hotkey was left off; you can try a different shortcut.",
        ["RestartRequiredMessage"] = "The app must restart to apply the language change. Restart now?",
        ["RestartButton"] = "Restart",

        ["CheckUpdatesButton"] = "Check for Updates",
        ["FooterCheckUpdates"] = "Check for Updates",
        ["FooterCheckUpdatesTooltip"] = "Check for updates",
        ["UpdateCheckTitle"] = "Update",
        ["UpdateChecking"] = "Checking for updates...",
        ["UpdateUpToDate"] = "You are up to date.",
        ["UpdateAvailable"] = "New version available: {0} (current: {1})",
        ["UpdateCheckFailed"] = "Could not check for updates. Check your internet connection and try again.",
        ["UpdateInstall"] = "Update",
        ["UpdateRetry"] = "Try again",
        ["UpdateDownloading"] = "Downloading: {0}%",
        ["UpdateInstalling"] = "Installing. The app will close and reopen...",
        ["UpdateCancelled"] = "Download cancelled.",
        ["UpdateVerifyFailed"] = "The downloaded file could not be verified and was deleted.",
        ["UpdateInstallFailed"] = "The update could not be downloaded or started.",
        ["UpdateOpenPage"] = "Open release page",

        ["AboutTitle"] = "About {0}",
        ["AboutDescription"] = "Quick access to your frequently used apps, folders, files and websites in one window.",
        ["AboutVersion"] = "Version: {0}",
        ["AboutDeveloper"] = "Developer: {0}",
        ["AboutWebsite"] = "Website: {0}",
        ["AboutEmail"] = "Email: {0}",
        ["AboutLicense"] = "License: {0}",
        ["AboutSponsorLabel"] = "Support this open source project",
        ["FooterWebsite"] = "ktysoft.com.tr",
        ["FooterEmail"] = "info@ktysoft.com.tr",
        ["FooterSponsor"] = "Donate",
        ["FooterSponsorTooltip"] = "Support KTYSoft via GitHub Sponsors",
        ["FooterVersion"] = "Version: {0}",
        ["CloseButton"] = "Close",
        ["ErrorTitle"] = "Error",
        ["TrayShow"] = "Show PinQuick",
        ["TrayExit"] = "Exit",
        ["TrayTooltip"] = "PinQuick",
        ["ThemeToggleTooltip"] = "Switch theme",
        ["DragToCollection"] = "Drag to collection",
        ["ExportFilterTitle"] = "Select Pins to Export",
        ["ExportFilterAll"] = "All Pins",
        ["ExportFilterCurrent"] = "Current Filter",
        ["MsgExportFiltered"] = "{0} pins exported (filtered).",
        ["AutoBackupLabel"] = "Automatic backup",
        ["AutoBackupNone"] = "Off",
        ["AutoBackupDaily"] = "Daily",
        ["AutoBackupWeekly"] = "Weekly",

        ["TourStep1Title"] = "Search Box",
        ["TourStep1Subtitle"] = "Instantly search pins by title, target or tags.",
        ["TourStep2Title"] = "New Pin",
        ["TourStep2Subtitle"] = "Pin files, folders, apps, websites and more with a single click.",
        ["TourStep3Title"] = "Categories",
        ["TourStep3Subtitle"] = "Filter all pins, favorites, recently used or broken pins here.",
        ["TourStep4Title"] = "Collections",
        ["TourStep4Subtitle"] = "Organize pins into meaningful groups; add, rename or delete collections.",
        ["TourStep5Title"] = "Pins",
        ["TourStep5Subtitle"] = "Double-click a pin to launch it, or right-click for advanced options.",
        ["TourStep6Title"] = "Settings",
        ["TourStep6Subtitle"] = "Manage theme, language, startup, system tray and the global shortcut here.",
        ["TourStep7Title"] = "Menu",
        ["TourStep7Subtitle"] = "Access backup, restore, export and import from here.",

        ["TourNext"] = "Next",
        ["TourFinish"] = "Finish",
        ["TourSkip"] = "Skip",
        ["TourProgress"] = "Step {0}/{1}",
    };
}

/// <summary>
/// XAML statik bağlama (x:Bind) için kullanılan görünüm metinleri.
/// Her property <see cref="Loc.T(string)"/> üzerinden o anki dilde döner.
/// </summary>
public static class Strings
{
    public static string HeadNewPin => Loc.T("HeadNewPin");
    public static string HeadMenuTooltip => Loc.T("HeadMenuTooltip");
    public static string MenuExport => Loc.T("MenuExport");
    public static string MenuImport => Loc.T("MenuImport");
    public static string MenuBackup => Loc.T("MenuBackup");
    public static string MenuRestore => Loc.T("MenuRestore");
    public static string MenuShowTour => Loc.T("MenuShowTour");
    public static string TourNext => Loc.T("TourNext");
    public static string TourSkip => Loc.T("TourSkip");
    public static string HeadSettingsTooltip => Loc.T("HeadSettingsTooltip");
    public static string HeadRefreshTooltip => Loc.T("HeadRefreshTooltip");
    public static string SearchPlaceholder => Loc.T("SearchPlaceholder");

    public static string SideCategories => Loc.T("SideCategories");
    public static string SideCollections => Loc.T("SideCollections");
    public static string SideToggleCollectionsTooltip => Loc.T("SideToggleCollectionsTooltip");
    public static string SideNewCollectionTooltip => Loc.T("SideNewCollectionTooltip");
    public static string SideAbout => Loc.T("SideAbout");
    public static string SideAboutTooltip => Loc.T("SideAboutTooltip");
    public static string GridReorderTooltip => Loc.T("GridReorderTooltip");
    public static string SortTooltip => Loc.T("SortTooltip");
    public static string SortDefault => Loc.T("SortDefault");
    public static string SortNameAsc => Loc.T("SortNameAsc");
    public static string SortNameDesc => Loc.T("SortNameDesc");
    public static string SortRecent => Loc.T("SortRecent");
    public static string SortType => Loc.T("SortType");
    public static string SelBarAddToCollection => Loc.T("SelBarAddToCollection");
    public static string SelBarClear => Loc.T("SelBarClear");

    public static string FooterWebsite => Loc.T("FooterWebsite");
    public static string FooterEmail => Loc.T("FooterEmail");
    public static string FooterSponsor => Loc.T("FooterSponsor");
    public static string FooterSponsorTooltip => Loc.T("FooterSponsorTooltip");
    public static string FooterVersionNumber => string.Format(Loc.T("FooterVersion"), AppInfo.Version);

    public static string EmptyDescription => Loc.T("EmptyDescription");
    public static string EmptyFirstPin => Loc.T("EmptyFirstPin");

    public static string DetailDelete => Loc.T("DetailDelete");
    public static string BrokenBadgeTooltip => Loc.T("BrokenBadgeTooltip");

    public static string NewPinDialogTitle => Loc.T("NewPinDialogTitle");
    public static string SaveButton => Loc.T("SaveButton");
    public static string CancelButton => Loc.T("CancelButton");
    public static string FieldTitle => Loc.T("FieldTitle");
    public static string TitlePlaceholder => Loc.T("TitlePlaceholder");
    public static string FieldType => Loc.T("FieldType");
    public static string FieldTarget => Loc.T("FieldTarget");
    public static string TargetPlaceholder => Loc.T("TargetPlaceholder");
    public static string BrowseButton => Loc.T("BrowseButton");
    public static string FieldArguments => Loc.T("FieldArguments");
    public static string ArgumentsPlaceholder => Loc.T("ArgumentsPlaceholder");
    public static string FieldWorkingDirectory => Loc.T("FieldWorkingDirectory");
    public static string OptionalPlaceholder => Loc.T("OptionalPlaceholder");
    public static string FieldDescription => Loc.T("FieldDescription");
    public static string FieldTags => Loc.T("FieldTags");
    public static string TagsPlaceholder => Loc.T("TagsPlaceholder");
    public static string FieldCollection => Loc.T("FieldCollection");
    public static string NoCollectionPlaceholder => Loc.T("NoCollectionPlaceholder");
    public static string CollectionAddHint => Loc.T("CollectionAddHint");
    public static string FieldFavorite => Loc.T("FieldFavorite");
    public static string FieldAdmin => Loc.T("FieldAdmin");
    public static string FieldIcon => Loc.T("FieldIcon");
    public static string IconAutoPlaceholder => Loc.T("IconAutoPlaceholder");
    public static string LibraryButton => Loc.T("LibraryButton");
    public static string ClearButton => Loc.T("ClearButton");

    public static string NewCollectionDialogTitle => Loc.T("NewCollectionDialogTitle");
    public static string CreateButton => Loc.T("CreateButton");
    public static string FieldCollectionName => Loc.T("FieldCollectionName");
    public static string CollectionNamePlaceholder => Loc.T("CollectionNamePlaceholder");
    public static string FieldCollectionColor => Loc.T("FieldCollectionColor");
    public static string NoColorButton => Loc.T("NoColorButton");

    public static string SettingsDialogTitle => Loc.T("SettingsDialogTitle");
    public static string ThemeLabel => Loc.T("ThemeLabel");
    public static string ThemeSystem => Loc.T("ThemeSystem");
    public static string ThemeDark => Loc.T("ThemeDark");
    public static string ThemeLight => Loc.T("ThemeLight");
    public static string LanguageLabel => Loc.T("LanguageLabel");
    public static string LanguageTurkish => Loc.T("LanguageTurkish");
    public static string LanguageEnglish => Loc.T("LanguageEnglish");
    public static string StartupLabel => Loc.T("StartupLabel");
    public static string CardSizeLabel => Loc.T("CardSizeLabel");
    public static string CardSizeSmall => Loc.T("CardSizeSmall");
    public static string CardSizeMedium => Loc.T("CardSizeMedium");
    public static string CardSizeLarge => Loc.T("CardSizeLarge");
    public static string MinimizeToTrayLabel => Loc.T("MinimizeToTrayLabel");
    public static string GlobalHotkeyLabel => Loc.T("GlobalHotkeyLabel");
    public static string HotkeyModifiersLabel => Loc.T("HotkeyModifiersLabel");
    public static string HotkeyKeyLabel => Loc.T("HotkeyKeyLabel");
    public static string HotkeyModifierCtrl => Loc.T("HotkeyModifierCtrl");
    public static string HotkeyModifierShift => Loc.T("HotkeyModifierShift");
    public static string HotkeyModifierAlt => Loc.T("HotkeyModifierAlt");
    public static string HotkeyInputPlaceholder => Loc.T("HotkeyInputPlaceholder");

    public static string CheckUpdatesButton => Loc.T("CheckUpdatesButton");
    public static string FooterCheckUpdates => Loc.T("FooterCheckUpdates");
    public static string FooterCheckUpdatesTooltip => Loc.T("FooterCheckUpdatesTooltip");
    public static string UpdateCheckTitle => Loc.T("UpdateCheckTitle");
    public static string UpdateOpenPage => Loc.T("UpdateOpenPage");

    public static string ThemeToggleTooltip => Loc.T("ThemeToggleTooltip");
    public static string AutoBackupLabel => Loc.T("AutoBackupLabel");
    public static string AutoBackupNone => Loc.T("AutoBackupNone");
    public static string AutoBackupDaily => Loc.T("AutoBackupDaily");
    public static string AutoBackupWeekly => Loc.T("AutoBackupWeekly");
}