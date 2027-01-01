using System.Diagnostics;
using System.Text.RegularExpressions;
using PinQuick.Core.Models;

namespace PinQuick.Windows;

/// <summary>
/// Pin hedeflerini Windows mekanizmalarıyla başlatır (ShellExecute, URL, komut, PowerShell).
/// UAC atlatmaz; yönetici gerektiğinde standart "runas" elevation kullanır.
/// </summary>
public sealed class ProcessLauncher
{
    private readonly Func<ProcessStartInfo, Process?> _start;

    public ProcessLauncher(Func<ProcessStartInfo, Process?>? start = null)
    {
        _start = start ?? Process.Start;
    }

    /// <summary>
    /// Pini başlatır. Başlatılamazsa LaunchResult hata bilgisiyle döner; exception fırlatmaz.
    /// </summary>
    public LaunchResult Start(Pin pin)
    {
        ArgumentNullException.ThrowIfNull(pin);

        if (!pin.IsEnabled)
        {
            return LaunchResult.Failed(LaunchError.Disabled);
        }

        var startInfo = BuildStartInfo(pin);
        if (startInfo is null)
        {
            return LaunchResult.Failed(LaunchError.InvalidTarget);
        }

        try
        {
            // Klasör, web adresi ve Windows ayarı çoğunlukla açık olan bir süreçte gösterilir;
            // Process.Start o zaman null döner. Gerçek hatalar exception olarak gelir.
            using var process = _start(startInfo);
            return LaunchResult.Started(process?.Id);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception
                                       or System.IO.IOException
                                       or InvalidOperationException)
        {
            return LaunchResult.Failed(LaunchError.StartFailed, ex.Message);
        }
    }

    /// <summary>
    /// Pin türüne göre ProcessStartInfo üretir. Geçersiz hedeflerde null döner.
    /// </summary>
    public ProcessStartInfo? BuildStartInfo(Pin pin)
    {
        if (string.IsNullOrWhiteSpace(pin.Target))
        {
            return null;
        }

        var target = Core.Security.PathValidation.ResolveEnvironmentVariables(pin.Target);

        if (string.IsNullOrWhiteSpace(target))
        {
            return null;
        }

        var startInfo = pin.Type switch
        {
            PinType.Application or PinType.File => CreateApplicationStartInfo(pin, target),
            PinType.Folder or PinType.NetworkPath => CreateExplorerStartInfo(target),
            PinType.Website or PinType.Url => CreateUrlStartInfo(pin, target),
            PinType.WindowsSetting => CreateUriStartInfo(target),
            PinType.SystemTool => CreateSystemToolStartInfo(pin, target),
            PinType.Command => CreateCmdStartInfo(pin, target),
            PinType.PowerShell => CreatePowerShellStartInfo(pin, target),
            PinType.Batch => CreateBatchStartInfo(pin, target),
            PinType.Custom => CreateApplicationStartInfo(pin, target),
            _ => null,
        };

        if (startInfo is null)
        {
            return null;
        }

        ApplyCommonOptions(startInfo, pin);
        return startInfo;
    }

    private static ProcessStartInfo CreateApplicationStartInfo(Pin pin, string target)
    {
        var startInfo = new ProcessStartInfo(target)
        {
            UseShellExecute = true,
            Verb = GetVerb(pin),
        };

        if (!string.IsNullOrWhiteSpace(pin.Arguments))
        {
            startInfo.Arguments = pin.Arguments;
        }

        return startInfo;
    }

    private static ProcessStartInfo CreateExplorerStartInfo(string target)
    {
        return new ProcessStartInfo(target)
        {
            UseShellExecute = true,
        };
    }

    private static ProcessStartInfo? CreateUrlStartInfo(Pin pin, string target)
    {
        if (!Core.Security.PathValidation.IsValidUrl(target))
        {
            return null;
        }

        return new ProcessStartInfo(target)
        {
            UseShellExecute = true,
            Verb = GetVerb(pin),
        };
    }

    private static ProcessStartInfo? CreateUriStartInfo(string target)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out _))
        {
            return null;
        }

        return new ProcessStartInfo(target)
        {
            UseShellExecute = true,
        };
    }

    private static ProcessStartInfo? CreateSystemToolStartInfo(Pin pin, string target)
    {
        if (target.EndsWith(".msc", StringComparison.OrdinalIgnoreCase) && !File.Exists(target))
        {
            target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), target);
        }

        if (!File.Exists(target))
        {
            return null;
        }

        return CreateApplicationStartInfo(pin, target);
    }

    private static ProcessStartInfo CreateCmdStartInfo(Pin pin, string target)
        => CreateConsoleStartInfo(pin, "cmd.exe", $"/d /s /c \"{CombineCommand(target, pin.Arguments)}\"");

    private static ProcessStartInfo CreatePowerShellStartInfo(Pin pin, string target)
    {
        // Betik dosyası -File ile verilir; -Command, yolu boşluktan böler.
        var scriptPath = target.Trim().Trim('"');
        var isScriptFile = scriptPath.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) && File.Exists(scriptPath);
        var invocation = isScriptFile
            ? CombineCommand($"-File \"{scriptPath}\"", pin.Arguments)
            : $"-Command {QuoteArgument(CombineCommand(target, pin.Arguments))}";

        return CreateConsoleStartInfo(pin, "powershell.exe", $"-NoExit -NoProfile {invocation}");
    }

    private static ProcessStartInfo? CreateBatchStartInfo(Pin pin, string target)
        => File.Exists(target)
            ? CreateConsoleStartInfo(pin, "cmd.exe", $"/d /s /c \"{CombineCommand($"\"{target}\"", pin.Arguments)}\"")
            : null;

    private static ProcessStartInfo CreateConsoleStartInfo(Pin pin, string fileName, string arguments)
    {
        var startInfo = new ProcessStartInfo(fileName) { Arguments = arguments };
        if (pin.RunAsAdministrator)
        {
            startInfo.UseShellExecute = true;
            startInfo.Verb = "runas";
        }

        return startInfo;
    }

    /// <summary>
    /// Metni tek bir komut satırı argümanı yapar: içteki tırnaklar ve tırnaktan önceki
    /// ters bölüler Windows kurallarına göre kaçırılır.
    /// </summary>
    private static string QuoteArgument(string value)
        => $"\"{Regex.Replace(value, @"(\\*)(""|$)", match =>
            match.Groups[1].Value + match.Groups[1].Value + (match.Groups[2].Length > 0 ? "\\\"" : string.Empty))}\"";

    private static string CombineCommand(string command, string arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments))
        {
            return command;
        }

        return $"{command} {arguments}";
    }

    private static void ApplyCommonOptions(ProcessStartInfo startInfo, Pin pin)
    {
        if (!string.IsNullOrWhiteSpace(pin.WorkingDirectory)
            && Directory.Exists(Core.Security.PathValidation.ResolveEnvironmentVariables(pin.WorkingDirectory)))
        {
            startInfo.WorkingDirectory = Core.Security.PathValidation.ResolveEnvironmentVariables(pin.WorkingDirectory);
        }
    }

    private static string GetVerb(Pin pin)
        => pin.RunAsAdministrator ? "runas" : "open";
}

/// <summary>
/// Pinin başlatılamama nedeni. Kullanıcıya gösterilecek metni arayüz seçer.
/// </summary>
public enum LaunchError
{
    None,
    Disabled,
    InvalidTarget,
    StartFailed,
}

/// <summary>
/// Çalıştırma girişiminin sonucu.
/// </summary>
public sealed record LaunchResult
{
    public LaunchError Error { get; private init; }

    /// <summary>
    /// Windows'un verdiği hata metni; yalnız <see cref="LaunchError.StartFailed"/> için doludur.
    /// </summary>
    public string? ErrorDetail { get; private init; }

    public int? ProcessId { get; private init; }

    public bool Success => Error == LaunchError.None;

    public static LaunchResult Started(int? processId) => new() { ProcessId = processId };

    public static LaunchResult Failed(LaunchError error, string? detail = null)
        => new() { Error = error, ErrorDetail = detail };
}
