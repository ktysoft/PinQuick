using Microsoft.Data.Sqlite;
using PinQuick.Storage.Database;

namespace PinQuick.Tests;

public sealed class DatabaseBackupTests : DatabaseTestBase
{
    private readonly string _copyPath = Path.Combine(Path.GetTempPath(), $"pinquick-copy-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task Export_WhileConnectionsArePooled_CopiesPins()
    {
        await PinManager.AddAsync(CreatePin());

        DatabaseBackup.Export(Database.ConnectionString, _copyPath);

        Assert.Equal(1L, CountPins(_copyPath));
        File.Delete(_copyPath);
        Assert.False(File.Exists(_copyPath));
    }

    [Fact]
    public async Task Import_WhileConnectionsArePooled_ReplacesPins()
    {
        await PinManager.AddAsync(CreatePin());
        DatabaseBackup.Export(Database.ConnectionString, _copyPath);
        await PinManager.AddAsync(CreatePin("Sonradan eklenen", target: @"C:\other.exe"));

        DatabaseBackup.Import(_copyPath, Database.ConnectionString);

        Assert.Equal("Visual Studio Code", Assert.Single(await PinManager.GetAllAsync()).Title);
        File.Delete(_copyPath);
    }

    [Fact]
    public async Task Import_InvalidFile_ThrowsAndKeepsCurrentPins()
    {
        await PinManager.AddAsync(CreatePin());
        File.WriteAllText(_copyPath, "bu bir veritabanı değil");

        Assert.Throws<InvalidDataException>(() => DatabaseBackup.Import(_copyPath, Database.ConnectionString));

        Assert.Single(await PinManager.GetAllAsync());
        File.Delete(_copyPath);
    }

    private static long CountPins(string path)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Pins";
        return (long)command.ExecuteScalar()!;
    }
}
