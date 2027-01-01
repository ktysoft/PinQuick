using System.Text.Json;

namespace PinQuick.Core.Updates;

/// <summary>
/// İndirilebilir kurucu ve GitHub'ın bildirdiği boyutu ile SHA-256 özeti.
/// </summary>
public sealed record InstallerAsset(string FileName, Uri Url, long Size, string Sha256);

/// <summary>
/// GitHub Releases'taki bir sürüm. <see cref="Installer"/>, bu mimari için doğrulanabilir
/// bir kurucu yoksa <c>null</c> olur.
/// </summary>
public sealed record ReleaseInfo(string? Version, string? PageUrl, string? Notes, InstallerAsset? Installer)
{
    private const string DigestPrefix = "sha256:";
    private const int Sha256HexLength = 64;

    /// <param name="json">GitHub "releases/latest" yanıtı.</param>
    /// <param name="runtime">Kurucu adındaki mimari, ör. <c>win-x64</c>.</param>
    public static ReleaseInfo Parse(string json, string runtime)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var version = GetString(root, "tag_name")?.TrimStart('v', 'V');

        return new ReleaseInfo(
            version,
            GetString(root, "html_url"),
            GetString(root, "body"),
            FindInstaller(root, $"PinQuickSetup-{version}-{runtime}.exe"));
    }

    public static bool IsNewer(string? latest, string? current)
        => ParseVersion(latest) is { } latestVersion
            && ParseVersion(current) is { } currentVersion
            && latestVersion > currentVersion;

    private static InstallerAsset? FindInstaller(JsonElement root, string fileName)
    {
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var asset in assets.EnumerateArray())
        {
            if (GetString(asset, "name") != fileName)
            {
                continue;
            }

            var digest = GetString(asset, "digest");
            if (!Uri.TryCreate(GetString(asset, "browser_download_url"), UriKind.Absolute, out var url)
                || url.Scheme != Uri.UriSchemeHttps
                || url.Host != "github.com"
                || digest is null
                || !digest.StartsWith(DigestPrefix, StringComparison.Ordinal)
                || digest.Length != DigestPrefix.Length + Sha256HexLength
                || !asset.TryGetProperty("size", out var size)
                || !size.TryGetInt64(out var length))
            {
                return null;
            }

            return new InstallerAsset(fileName, url, length, digest[DigestPrefix.Length..]);
        }

        return null;
    }

    private static string? GetString(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>
    /// "1.4" ile "1.4.0" eşit sayılsın diye eksik bölümler sıfırla tamamlanır; "-beta" gibi ekler atılır.
    /// </summary>
    private static Version? ParseVersion(string? value)
    {
        var parts = value?.Split('-', '+')[0].Split('.');
        if (parts is not { Length: >= 2 and <= 4 })
        {
            return null;
        }

        var numbers = new int[4];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out numbers[i]) || numbers[i] < 0)
            {
                return null;
            }
        }

        return new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
    }
}
