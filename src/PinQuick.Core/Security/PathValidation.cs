namespace PinQuick.Core.Security;

/// <summary>
/// Pin hedeflerinin türüne göre doğrulanmasını sağlar.
/// </summary>
public static partial class PathValidation
{
    public static bool IsValidUrl(string target)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
    }

    public static bool IsValidWindowsUri(string target)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme == "ms-settings";
    }

    /// <summary>
    /// %USERPROFILE% gibi ortam değişkenlerini tam yola dönüştürür.
    /// </summary>
    public static string ResolveEnvironmentVariables(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Environment.ExpandEnvironmentVariables(path);
    }
}