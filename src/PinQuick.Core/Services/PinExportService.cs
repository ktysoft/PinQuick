using System.Text.Json;
using System.Text.Json.Serialization;
using PinQuick.Core.Models;

namespace PinQuick.Core.Services;

/// <summary>
/// Pinlerin JSON biçiminde dışa/içe aktarılması.
/// </summary>
public static class PinExportService
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Pinleri verilen sırayla yazar. <paramref name="collections"/> verilirse pinlerin üye
    /// olduğu koleksiyonlar da adları ve renkleriyle eklenir.
    /// </summary>
    public static string Export(IEnumerable<Pin> pins, IEnumerable<Collection>? collections = null)
    {
        ArgumentNullException.ThrowIfNull(pins);

        var pinList = pins.ToList();
        var usedIds = pinList.SelectMany(pin => pin.CollectionIds).ToHashSet();
        var used = (collections ?? []).Where(collection => usedIds.Contains(collection.Id)).ToList();
        var names = used.ToDictionary(collection => collection.Id, collection => collection.Name);

        var export = new PinExportDocument
        {
            Version = CurrentVersion,
            Collections = used.Count == 0
                ? null
                : used.Select(collection => new CollectionExportItem { Name = collection.Name, Color = collection.Color }).ToList(),
            Pins = pinList.Select(pin => Map(pin, names)).ToList(),
        };

        return JsonSerializer.Serialize(export, JsonOptions);
    }

    public static IReadOnlyList<PinExportItem> Parse(string json) => ParseDocument(json).Pins!;

    internal static PinExportDocument ParseDocument(string json)
    {
        PinExportDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<PinExportDocument>(json, JsonOptions);
        }
        catch (JsonException)
        {
            throw new FormatException("Import edilecek dosya geçersiz JSON içeriyor.");
        }

        if (document?.Pins is null || document.Version != CurrentVersion)
        {
            throw new FormatException("Import edilecek dosya beklenen PinQuick formatında değil.");
        }

        return document;
    }

    public static Pin ToPin(PinExportItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (string.IsNullOrWhiteSpace(item.Title))
        {
            throw new FormatException("Başlığı boş olan pin atlandı.");
        }

        if (string.IsNullOrWhiteSpace(item.Target) && item.Type != nameof(PinType.Custom))
        {
            throw new FormatException($"'{item.Title}' pininin hedefi boş bırakılamaz.");
        }

        return new Pin
        {
            Title = item.Title.Trim(),
            Type = Enum.TryParse<PinType>(item.Type, ignoreCase: true, out var type) ? type : PinType.Custom,
            Target = item.Target?.Trim() ?? string.Empty,
            Description = item.Description?.Trim() ?? string.Empty,
            Tags = item.Tags?.Trim() ?? string.Empty,
            Arguments = item.Arguments?.Trim() ?? string.Empty,
            WorkingDirectory = item.WorkingDirectory?.Trim() ?? string.Empty,
            Icon = item.Icon?.Trim() ?? string.Empty,
            IsFavorite = item.IsFavorite,
            RunAsAdministrator = item.RunAsAdministrator,
            IsEnabled = item.IsEnabled ?? true,
        };
    }

    private static PinExportItem Map(Pin pin, IReadOnlyDictionary<long, string> collectionNames)
    {
        var collections = pin.CollectionIds.Where(collectionNames.ContainsKey).Select(id => collectionNames[id]).ToList();
        return new PinExportItem
        {
            Title = pin.Title,
            Type = pin.Type.ToString(),
            Target = pin.Target,
            Description = pin.Description,
            Tags = pin.Tags,
            Arguments = pin.Arguments,
            WorkingDirectory = pin.WorkingDirectory,
            Icon = pin.Icon,
            IsFavorite = pin.IsFavorite,
            RunAsAdministrator = pin.RunAsAdministrator,
            IsEnabled = pin.IsEnabled,
            Collections = collections.Count == 0 ? null : collections,
        };
    }

}

internal sealed class PinExportDocument
{
    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("collections")]
    public List<CollectionExportItem>? Collections { get; set; }

    [JsonPropertyName("pins")]
    public List<PinExportItem>? Pins { get; set; }
}

internal sealed class CollectionExportItem
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("color")]
    public string? Color { get; set; }
}

public sealed class PinExportItem
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("target")]
    public string? Target { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("tags")]
    public string? Tags { get; set; }

    [JsonPropertyName("arguments")]
    public string? Arguments { get; set; }

    [JsonPropertyName("workingDirectory")]
    public string? WorkingDirectory { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("favorite")]
    public bool IsFavorite { get; set; }

    [JsonPropertyName("runAsAdministrator")]
    public bool RunAsAdministrator { get; set; }

    [JsonPropertyName("enabled")]
    public bool? IsEnabled { get; set; }

    [JsonPropertyName("collections")]
    public List<string>? Collections { get; set; }
}