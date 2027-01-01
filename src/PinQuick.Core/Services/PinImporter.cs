using PinQuick.Core.Models;

namespace PinQuick.Core.Services;

/// <summary>
/// Dışa aktarılmış JSON içeriğini pinlere ve koleksiyonlara ekler.
/// </summary>
public sealed class PinImporter(PinManager pinManager, CollectionManager collectionManager)
{
    /// <summary>
    /// Yeni pinleri dosyadaki sırayla mevcutların sonuna ekler; zaten var olan ve geçersiz
    /// pinler atlanır. Eklenen pin sayısını döndürür.
    /// </summary>
    /// <exception cref="FormatException">Dosya PinQuick biçiminde değilse.</exception>
    public async Task<int> ImportAsync(string json, CancellationToken cancellationToken = default)
    {
        var document = PinExportService.ParseDocument(json);
        var collectionIds = await EnsureCollectionsAsync(document, cancellationToken);
        var existing = await pinManager.GetAllAsync(cancellationToken);
        var sortOrder = existing.Count == 0 ? 0 : existing.Max(pin => pin.SortOrder) + 1;

        var added = 0;
        foreach (var item in document.Pins!)
        {
            if (item is null)
            {
                continue;
            }

            try
            {
                var pin = PinExportService.ToPin(item);
                pin.SortOrder = sortOrder;
                pin.CollectionIds.AddRange((item.Collections ?? [])
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => collectionIds[name.Trim()])
                    .Distinct());
                await pinManager.AddAsync(pin, cancellationToken);
                sortOrder++;
                added++;
            }
            catch (Exception ex) when (ex is DuplicatePinException or FormatException)
            {
            }
        }

        return added;
    }

    private async Task<Dictionary<string, long>> EnsureCollectionsAsync(PinExportDocument document, CancellationToken cancellationToken)
    {
        var existing = await collectionManager.GetAllAsync(cancellationToken);
        var ids = new Dictionary<string, long>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var collection in existing)
        {
            ids.TryAdd(collection.Name.Trim(), collection.Id);
        }

        var sortOrder = existing.Count == 0 ? 0 : existing.Max(collection => collection.SortOrder) + 1;
        var imported = (document.Collections ?? [])
            .Where(item => item is not null)
            .Concat(document.Pins!
                .SelectMany(pin => pin?.Collections ?? [])
                .Select(name => new CollectionExportItem { Name = name }));
        foreach (var item in imported)
        {
            var name = item.Name?.Trim();
            if (string.IsNullOrEmpty(name) || ids.ContainsKey(name))
            {
                continue;
            }

            ids[name] = await collectionManager.AddAsync(
                new Collection
                {
                    Name = name,
                    Color = item.Color?.Trim() ?? string.Empty,
                    SortOrder = sortOrder++,
                },
                cancellationToken);
        }

        return ids;
    }
}
