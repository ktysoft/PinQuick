using PinQuick.Core.Models;
using PinQuick.Core.Security;

namespace PinQuick.Core.Services;

/// <summary>
/// Pin hedefinin dosya yolundan tür ve konum bilgisi çıkarır.
/// </summary>
public static class PinTarget
{
    public static PinType TypeFromFilePath(string path)
        => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".exe" => PinType.Application,
            ".bat" or ".cmd" => PinType.Batch,
            ".ps1" => PinType.PowerShell,
            _ => PinType.File,
        };

    /// <summary>
    /// "Konumu aç" için gösterilecek klasör. Hedefin dosya sisteminde bir konumu yoksa
    /// (web sitesi, komut, steam:// gibi protokoller) <c>null</c> döner.
    /// </summary>
    public static string? GetLocation(Pin pin)
    {
        ArgumentNullException.ThrowIfNull(pin);

        if (string.IsNullOrWhiteSpace(pin.Target))
        {
            return null;
        }

        switch (pin.Type)
        {
            case PinType.Folder:
            case PinType.NetworkPath:
                return pin.Target;

            case PinType.Application:
            case PinType.File:
            case PinType.Batch:
            case PinType.PowerShell:
            case PinType.SystemTool:
                var path = PathValidation.ResolveEnvironmentVariables(pin.Target);
                if (Path.IsPathFullyQualified(path))
                {
                    return Path.GetDirectoryName(path);
                }

                return pin.Type == PinType.SystemTool
                    ? Environment.GetFolderPath(Environment.SpecialFolder.System)
                    : null;

            default:
                return null;
        }
    }
}
