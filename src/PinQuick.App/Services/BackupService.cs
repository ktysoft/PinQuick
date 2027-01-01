using System.IO.Compression;
using PinQuick.Storage;
using PinQuick.Storage.Database;

namespace PinQuick.App.Services;

/// <summary>
/// Uygulama verilerinin (SQLite veritabanı + ayarlar) ZIP yedeğini oluşturur
/// ve geri yükler.
/// </summary>
public static class BackupService
{
    private const string DatabaseEntryName = "pins.db";
    private const string SettingsEntryName = "settings.json";

    public static string BackupDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PinQuick", "Backup");

    /// <summary>
    /// Yedek klasörüne zaman damgalı bir ZIP oluşturur ve dosya yolunu döndürür.
    /// </summary>
    public static string CreateBackup()
    {
        var backupDirectory = BackupDirectory;
        Directory.CreateDirectory(backupDirectory);

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var archivePath = Path.Combine(backupDirectory, $"pinquick-backup-{stamp}.zip");

        // Arşiv geçici klasörde tamamlanır; hata olursa yedek klasöründe yarım dosya kalmaz.
        var tempDirectory = Directory.CreateTempSubdirectory("pinquick-backup-");
        try
        {
            var databaseCopy = Path.Combine(tempDirectory.FullName, DatabaseEntryName);
            DatabaseBackup.Export(StoragePaths.CreateConnectionString(), databaseCopy);

            var tempArchive = Path.Combine(tempDirectory.FullName, "backup.zip");
            using (var archive = ZipFile.Open(tempArchive, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(databaseCopy, DatabaseEntryName);
                if (File.Exists(AppSettings.SettingsPath))
                {
                    archive.CreateEntryFromFile(AppSettings.SettingsPath, SettingsEntryName);
                }
            }

            File.Move(tempArchive, archivePath, overwrite: true);
            return archivePath;
        }
        finally
        {
            tempDirectory.Delete(recursive: true);
        }
    }

    /// <summary>
    /// ZIP yedeğini doğrular ve mevcut verilerin yerine koyar.
    /// Geri yükleme sonrasında uygulamanın yeniden başlatılması gerekir.
    /// </summary>
    public static void RestoreBackup(string archivePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivePath);

        using var archive = ZipFile.OpenRead(archivePath);
        var databaseEntry = archive.GetEntry(DatabaseEntryName)
            ?? throw new InvalidDataException("Yedekte veritabanı yok.");

        var tempDirectory = Directory.CreateTempSubdirectory("pinquick-restore-");
        try
        {
            var databaseCopy = Path.Combine(tempDirectory.FullName, DatabaseEntryName);
            databaseEntry.ExtractToFile(databaseCopy);
            DatabaseBackup.Import(databaseCopy, StoragePaths.CreateConnectionString());
            archive.GetEntry(SettingsEntryName)?.ExtractToFile(AppSettings.SettingsPath, overwrite: true);
        }
        finally
        {
            tempDirectory.Delete(recursive: true);
        }
    }
}
