using Microsoft.Data.Sqlite;

namespace PinQuick.Storage.Database;

/// <summary>
/// Veritabanını SQLite'ın çevrimiçi yedekleme arayüzüyle kopyalar. Bağlantı havuzu
/// pins.db dosyasını açık tuttuğu için dosya düzeyinde kopyalama ve üzerine yazma
/// "dosya kullanımda" hatası verir.
/// </summary>
public static class DatabaseBackup
{
    /// <summary>
    /// Canlı veritabanının tutarlı bir kopyasını <paramref name="destinationPath"/> yoluna yazar.
    /// </summary>
    public static void Export(string connectionString, string destinationPath)
    {
        try
        {
            using var source = new SqliteConnection(connectionString);
            using var destination = new SqliteConnection(CreateFileConnectionString(destinationPath, SqliteOpenMode.ReadWriteCreate));
            source.Open();
            destination.Open();
            source.BackupDatabase(destination);
        }
        catch (SqliteException ex)
        {
            throw new IOException("Veritabanı yedeklenemedi.", ex);
        }
    }

    /// <summary>
    /// Yedek dosyasını doğrular ve içeriğini canlı veritabanının yerine koyar.
    /// </summary>
    /// <exception cref="InvalidDataException">Dosya geçerli bir PinQuick veritabanı değilse.</exception>
    public static void Import(string sourcePath, string connectionString)
    {
        using var source = new SqliteConnection(CreateFileConnectionString(sourcePath, SqliteOpenMode.ReadOnly));
        try
        {
            source.Open();
            EnsureValid(source);
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException("Yedek geçerli bir veritabanı içermiyor.", ex);
        }

        try
        {
            using var destination = new SqliteConnection(connectionString);
            destination.Open();
            source.BackupDatabase(destination);
        }
        catch (SqliteException ex)
        {
            throw new IOException("Yedek geri yüklenemedi.", ex);
        }
    }

    private static void EnsureValid(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA quick_check(1)";
        var isIntact = command.ExecuteScalar() as string == "ok";

        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('Pins', 'Collections')";
        if (!isIntact || Convert.ToInt32(command.ExecuteScalar()) != 2)
        {
            throw new InvalidDataException("Yedek geçerli bir PinQuick veritabanı içermiyor.");
        }
    }

    // Havuz kapalıdır; aksi halde geçici dosya işlem bittikten sonra da kilitli kalır.
    private static string CreateFileConnectionString(string path, SqliteOpenMode mode)
        => new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ConnectionString;
}
