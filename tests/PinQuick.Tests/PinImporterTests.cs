using PinQuick.Core.Models;
using PinQuick.Core.Services;

namespace PinQuick.Tests;

public sealed class PinImporterTests : DatabaseTestBase
{
    [Fact]
    public async Task ImportAsync_RestoresCollectionsAndOrder()
    {
        var source = new Collection { Id = 7, Name = "İş", Color = "#FF0000" };
        var first = CreatePin("Zeta", target: @"C:\z.exe");
        first.CollectionIds.Add(7);
        var json = PinExportService.Export([first, CreatePin("Alfa", target: @"C:\a.exe")], [source]);

        var added = await new PinImporter(PinManager, CollectionManager).ImportAsync(json);

        Assert.Equal(2, added);
        var collection = Assert.Single(await CollectionManager.GetAllAsync());
        Assert.Equal(("İş", "#FF0000"), (collection.Name, collection.Color));
        var pins = await PinManager.GetAllAsync();
        Assert.Equal(["Zeta", "Alfa"], pins.Select(p => p.Title));
        Assert.Equal(collection.Id, Assert.Single(pins[0].CollectionIds));
    }

    [Fact]
    public async Task ImportAsync_ReusesCollectionWithSameName()
    {
        var id = await CollectionManager.AddAsync(new Collection { Name = "iş" });
        var pin = CreatePin();
        pin.CollectionIds.Add(7);
        var json = PinExportService.Export([pin], [new Collection { Id = 7, Name = "İş" }]);

        await new PinImporter(PinManager, CollectionManager).ImportAsync(json);

        Assert.Single(await CollectionManager.GetAllAsync());
        Assert.Equal(id, Assert.Single(Assert.Single(await PinManager.GetAllAsync()).CollectionIds));
    }

    [Fact]
    public async Task ImportAsync_AppendsAfterExistingAndSkipsDuplicates()
    {
        var existing = CreatePin("Mevcut", target: @"C:\m.exe");
        existing.SortOrder = 5;
        await PinManager.AddAsync(existing);
        var json = PinExportService.Export([existing, CreatePin("Aaa", target: @"C:\n.exe")]);

        var added = await new PinImporter(PinManager, CollectionManager).ImportAsync(json);

        Assert.Equal(1, added);
        Assert.Equal(["Mevcut", "Aaa"], (await PinManager.GetAllAsync()).Select(p => p.Title));
    }

    [Fact]
    public async Task ImportAsync_FileWithoutCollections_StillWorks()
    {
        var json = """{"version":1,"pins":[{"title":"A","type":"File","target":"C:\\a.txt"}]}""";

        Assert.Equal(1, await new PinImporter(PinManager, CollectionManager).ImportAsync(json));
    }

    [Fact]
    public async Task ImportAsync_EmptyFile_ThrowsFormatException()
        => await Assert.ThrowsAsync<FormatException>(() => new PinImporter(PinManager, CollectionManager).ImportAsync(""));
}
