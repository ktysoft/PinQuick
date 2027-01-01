using PinQuick.Core.Models;
using PinQuick.Core.Services;

namespace PinQuick.Tests;

public sealed class PinTargetTests
{
    [Theory]
    [InlineData(@"C:\a\b.EXE", PinType.Application)]
    [InlineData(@"C:\a\b.bat", PinType.Batch)]
    [InlineData(@"C:\a\b.cmd", PinType.Batch)]
    [InlineData(@"C:\a\b.ps1", PinType.PowerShell)]
    [InlineData(@"C:\a\b.txt", PinType.File)]
    public void TypeFromFilePath_UsesExtension(string path, PinType expected)
        => Assert.Equal(expected, PinTarget.TypeFromFilePath(path));

    [Theory]
    [InlineData(PinType.Application, @"C:\a\b.exe", @"C:\a")]
    [InlineData(PinType.Folder, @"C:\a", @"C:\a")]
    [InlineData(PinType.NetworkPath, @"\\s\p", @"\\s\p")]
    [InlineData(PinType.PowerShell, @"C:\a\b.ps1", @"C:\a")]
    public void GetLocation_FileSystemTarget_ReturnsFolder(PinType type, string target, string expected)
        => Assert.Equal(expected, PinTarget.GetLocation(new Pin { Type = type, Target = target }));

    [Theory]
    [InlineData(PinType.Website, "https://github.com")]
    [InlineData(PinType.Command, "ipconfig /all")]
    [InlineData(PinType.PowerShell, "Get-Process")]
    [InlineData(PinType.PowerShell, @"Get-Content C:\a\b.txt")]
    [InlineData(PinType.WindowsSetting, "ms-settings:display")]
    [InlineData(PinType.Application, "steam://rungameid/10")]
    [InlineData(PinType.Custom, "")]
    public void GetLocation_NoFolder_ReturnsNull(PinType type, string target)
        => Assert.Null(PinTarget.GetLocation(new Pin { Type = type, Target = target }));

    [Fact]
    public void GetLocation_SystemToolByName_ReturnsSystemFolder()
        => Assert.Equal(
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            PinTarget.GetLocation(new Pin { Type = PinType.SystemTool, Target = "devmgmt.msc" }));
}
