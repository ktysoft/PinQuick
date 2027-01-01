using PinQuick.Core.Models;
using PinQuick.Windows;

namespace PinQuick.Tests;

public sealed class ProcessLauncherTests
{
    private readonly ProcessLauncher _launcher = new();

    [Fact]
    public void BuildStartInfo_Application_UsesShellExecute()
    {
        var pin = new Pin
        {
            Title = "Notepad",
            Type = PinType.Application,
            Target = "notepad.exe",
            Arguments = "C:\\temp\\file.txt",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal("notepad.exe", info!.FileName);
        Assert.True(info.UseShellExecute);
        Assert.Equal("C:\\temp\\file.txt", info.Arguments);
    }

    [Fact]
    public void BuildStartInfo_Administrator_UsesRunAsVerb()
    {
        var pin = new Pin
        {
            Title = "CMD admin",
            Type = PinType.Command,
            Target = "ipconfig /all",
            RunAsAdministrator = true,
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal("runas", info!.Verb);
    }

    [Fact]
    public void BuildStartInfo_Website_UsesUrl()
    {
        var pin = new Pin
        {
            Title = "GitHub",
            Type = PinType.Website,
            Target = "https://github.com",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal("https://github.com", info!.FileName);
        Assert.True(info.UseShellExecute);
    }

    [Fact]
    public void BuildStartInfo_Website_InvalidUrl_ReturnsNull()
    {
        var pin = new Pin
        {
            Title = "Boş",
            Type = PinType.Website,
            Target = "github.com",
        };

        Assert.Null(_launcher.BuildStartInfo(pin));
    }

    [Fact]
    public void BuildStartInfo_WindowsSetting_UsesUri()
    {
        var pin = new Pin
        {
            Title = "Ağ Ayarları",
            Type = PinType.WindowsSetting,
            Target = "ms-settings:network",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal("ms-settings:network", info!.FileName);
        Assert.True(info.UseShellExecute);
    }

    [Fact]
    public void BuildStartInfo_Command_UsesCmdWithArgumentString()
    {
        var pin = new Pin
        {
            Title = "ipconfig",
            Type = PinType.Command,
            Target = "ipconfig /all",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal("cmd.exe", info!.FileName);
        Assert.False(info.UseShellExecute);
        Assert.Contains("ipconfig /all", info.Arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildStartInfo_PowerShell_UsesPowershell()
    {
        var pin = new Pin
        {
            Title = "Get-Process",
            Type = PinType.PowerShell,
            Target = "Get-Process",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal("powershell.exe", info!.FileName);
    }

    [Fact]
    public void BuildStartInfo_EmptyTarget_ReturnsNull()
    {
        var pin = new Pin
        {
            Title = "Boş",
            Type = PinType.Application,
            Target = "   ",
        };

        Assert.Null(_launcher.BuildStartInfo(pin));
    }

    [Fact]
    public void BuildStartInfo_Custom_WithEmptyTarget_ReturnsNull()
    {
        var pin = new Pin
        {
            Title = "Boş özel",
            Type = PinType.Custom,
            Target = "",
        };

        Assert.Null(_launcher.BuildStartInfo(pin));
    }

    [Fact]
    public void BuildStartInfo_Folder_ShellExecutesFolderPath()
    {
        var pin = new Pin
        {
            Title = "Projeler",
            Type = PinType.Folder,
            Target = @"C:\Projects",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal(@"C:\Projects", info!.FileName);
        Assert.True(info.UseShellExecute);
    }

    [Fact]
    public void BuildStartInfo_NetworkPath_ShellExecutesSharePath()
    {
        var pin = new Pin
        {
            Title = "Paylaşım",
            Type = PinType.NetworkPath,
            Target = @"\\server\share",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.Equal(@"\\server\share", info!.FileName);
        Assert.True(info.UseShellExecute);
    }

    [Fact]
    public void BuildStartInfo_Batch_QuotesCommandLine()
    {
        var batchPath = Path.Combine(Path.GetTempPath(), $"pinquick-test-{Guid.NewGuid():N}.bat");
        File.WriteAllText(batchPath, "@echo off\r\n");
        try
        {
            var pin = new Pin
            {
                Title = "Test script",
                Type = PinType.Batch,
                Target = batchPath,
                Arguments = "arg1",
            };

            var info = _launcher.BuildStartInfo(pin);

            Assert.NotNull(info);
            Assert.Equal("cmd.exe", info!.FileName);
            Assert.False(info.UseShellExecute);
            Assert.Contains(batchPath, info.Arguments, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("arg1", info.Arguments, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(batchPath);
        }
    }

    [Fact]
    public void BuildStartInfo_Batch_MissingFile_ReturnsNull()
    {
        var pin = new Pin
        {
            Title = "Yok script",
            Type = PinType.Batch,
            Target = @"C:\nonexistent\script.bat",
        };

        Assert.Null(_launcher.BuildStartInfo(pin));
    }

    [Fact]
    public void BuildStartInfo_DisabledPin_StartReturnsFailed()
    {
        var pin = new Pin
        {
            Title = "Kapalı",
            Type = PinType.Custom,
            Target = @"C:\nothing.exe",
            IsEnabled = false,
        };

        var result = _launcher.Start(pin);

        Assert.False(result.Success);
        Assert.Equal(LaunchError.Disabled, result.Error);
    }

    [Fact]
    public void Start_ShellReusesExistingProcess_IsSuccess()
    {
        // Klasör ya da web adresi açık bir süreçte gösterilince Process.Start null döner.
        var launcher = new ProcessLauncher(_ => null);

        var result = launcher.Start(new Pin { Title = "Klasör", Type = PinType.Folder, Target = @"C:\" });

        Assert.True(result.Success);
        Assert.Null(result.ProcessId);
    }

    [Fact]
    public void Start_InvalidTarget_ReportsReason()
    {
        var result = _launcher.Start(new Pin { Title = "x", Type = PinType.Website, Target = "github.com" });

        Assert.Equal(LaunchError.InvalidTarget, result.Error);
    }

    [Fact]
    public void Start_SystemError_ReportsDetail()
    {
        var launcher = new ProcessLauncher(_ => throw new System.ComponentModel.Win32Exception(2));

        var result = launcher.Start(new Pin { Title = "x", Type = PinType.File, Target = @"C:\yok.txt" });

        Assert.Equal(LaunchError.StartFailed, result.Error);
        Assert.False(string.IsNullOrEmpty(result.ErrorDetail));
    }

    [Fact]
    public void BuildStartInfo_PowerShellScriptPathWithSpaces_Runs()
    {
        var directory = Directory.CreateTempSubdirectory("pin quick ").FullName;
        var script = Path.Combine(directory, "a b.ps1");
        File.WriteAllText(script, "param($x) Write-Output \"sonuc:$x\"");
        try
        {
            Assert.Contains("sonuc:iki kelime", RunPowerShell(script, "\"iki kelime\""), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void BuildStartInfo_PowerShellCommandWithQuotes_Runs()
        => Assert.Contains("a  b", RunPowerShell("Write-Output \"a  b\"", string.Empty), StringComparison.Ordinal);

    private string RunPowerShell(string target, string arguments)
    {
        var info = _launcher.BuildStartInfo(new Pin
        {
            Title = "ps",
            Type = PinType.PowerShell,
            Target = target,
            Arguments = arguments,
        })!;
        // Test penceresi açık kalmasın ve makinenin betik ilkesi sonucu etkilemesin.
        info.Arguments = info.Arguments.Replace("-NoExit", "-ExecutionPolicy Bypass", StringComparison.Ordinal);
        info.RedirectStandardOutput = true;
        info.CreateNoWindow = true;
        using var process = System.Diagnostics.Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return output;
    }

    [Fact]
    public void BuildStartInfo_ElevatedBatch_KeepsQuotedArguments()
    {
        var batchPath = Path.GetTempFileName();
        try
        {
            var info = _launcher.BuildStartInfo(new Pin
            {
                Title = "b",
                Type = PinType.Batch,
                Target = batchPath,
                Arguments = "\"iki kelime\"",
                RunAsAdministrator = true,
            });

            Assert.Equal($"/d /s /c \"\"{batchPath}\" \"iki kelime\"\"", info!.Arguments);
        }
        finally
        {
            File.Delete(batchPath);
        }
    }

    [Fact]
    public void BuildStartInfo_SystemTool_PassesArguments()
    {
        var info = _launcher.BuildStartInfo(new Pin
        {
            Title = "x",
            Type = PinType.SystemTool,
            Target = "devmgmt.msc",
            Arguments = "/s",
        });

        Assert.Equal("/s", info!.Arguments);
    }

    [Fact]
    public void BuildStartInfo_Custom_ExpandsVariablesAndPassesArguments()
    {
        var info = _launcher.BuildStartInfo(new Pin
        {
            Title = "x",
            Type = PinType.Custom,
            Target = @"%SystemRoot%\notepad.exe",
            Arguments = "a.txt",
        });

        Assert.DoesNotContain("%", info!.FileName, StringComparison.Ordinal);
        Assert.Equal("a.txt", info.Arguments);
    }

    [Fact]
    public void BuildStartInfo_SystemTool_ResolvesSystemPath()
    {
        var pin = new Pin
        {
            Title = "Aygıt Yöneticisi",
            Type = PinType.SystemTool,
            Target = "devmgmt.msc",
        };

        var info = _launcher.BuildStartInfo(pin);

        Assert.NotNull(info);
        Assert.EndsWith("devmgmt.msc", info!.FileName, StringComparison.OrdinalIgnoreCase);
        Assert.True(info.UseShellExecute);
    }
}