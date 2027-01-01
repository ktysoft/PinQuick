using System.Net;
using System.Security.Cryptography;
using PinQuick.Core.Updates;

namespace PinQuick.Tests;

public sealed class UpdateTests : IDisposable
{
    private static readonly byte[] Content = Enumerable.Range(0, 300_000).Select(i => (byte)i).ToArray();
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"pinquick-update-{Guid.NewGuid():N}");

    [Theory]
    [InlineData("1.5.0", "1.4.2", true)]
    [InlineData("1.10.0", "1.9.9", true)]
    [InlineData("1.4.2", "1.4.2", false)]
    [InlineData("1.4", "1.4.0", false)]
    [InlineData("1.4.0", "1.4", false)]
    [InlineData("1.4.1", "1.4.2", false)]
    [InlineData("bozuk", "1.4.2", false)]
    public void IsNewer_ComparesVersions(string latest, string current, bool expected)
        => Assert.Equal(expected, ReleaseInfo.IsNewer(latest, current));

    [Theory]
    [InlineData("win-x64")]
    [InlineData("win-x86")]
    [InlineData("win-arm64")]
    public void Parse_SelectsInstallerForArchitecture(string runtime)
    {
        var release = ReleaseInfo.Parse(CreateJson(), runtime);

        Assert.Equal("1.5.0", release.Version);
        Assert.Equal("Notlar", release.Notes);
        Assert.Equal($"PinQuickSetup-1.5.0-{runtime}.exe", release.Installer!.FileName);
        Assert.Equal(new string('A', 64), release.Installer.Sha256, ignoreCase: true);
    }

    [Theory]
    [InlineData("https://github.com/", "https://evil.example/")]
    [InlineData("https://github.com/", "http://github.com/")]
    [InlineData("sha256:", "md5:")]
    [InlineData("PinQuickSetup-", "Baska-")]
    public void Parse_UntrustedOrMissingAsset_HasNoInstaller(string oldText, string newText)
        => Assert.Null(ReleaseInfo.Parse(CreateJson().Replace(oldText, newText), "win-x64").Installer);

    [Fact]
    public async Task Download_ValidFile_SavesAndReportsProgress()
    {
        var progress = new ProgressRecorder();

        var path = await CreateDownloader(Content).DownloadAsync(CreateInstaller(), _directory, progress);

        Assert.Equal(Content, File.ReadAllBytes(path));
        Assert.Equal(1.0, progress.Last);
    }

    [Fact]
    public async Task Download_ChangedContent_ThrowsAndLeavesNoFile()
    {
        var changed = (byte[])Content.Clone();
        changed[10] ^= 1;

        await Assert.ThrowsAsync<InvalidDataException>(
            () => CreateDownloader(changed).DownloadAsync(CreateInstaller(), _directory));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task Download_LargerThanAnnounced_Throws()
        => await Assert.ThrowsAsync<InvalidDataException>(
            () => CreateDownloader([.. Content, 1]).DownloadAsync(CreateInstaller(), _directory));

    [Fact]
    public async Task Download_Cancelled_LeavesNoFile()
    {
        using var cancellation = new CancellationTokenSource();
        var progress = new ProgressRecorder { OnReport = cancellation.Cancel };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateDownloader(Content).DownloadAsync(CreateInstaller(), _directory, progress, cancellation.Token));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task Download_ServerError_Throws()
        => await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateDownloader(Content, HttpStatusCode.NotFound).DownloadAsync(CreateInstaller(), _directory));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static InstallerAsset CreateInstaller() => new(
        "PinQuickSetup-1.5.0-win-x64.exe",
        new Uri("https://github.com/ktysoft/PinQuick/releases/download/v1.5.0/PinQuickSetup-1.5.0-win-x64.exe"),
        Content.Length,
        Convert.ToHexString(SHA256.HashData(Content)));

    private static InstallerDownloader CreateDownloader(byte[] content, HttpStatusCode status = HttpStatusCode.OK)
        => new(new HttpClient(new StubHandler(content, status)));

    private static string CreateJson()
    {
        var assets = string.Join(",", new[] { "win-arm64", "win-x64", "win-x86" }.Select(runtime =>
            $$"""
            {"name":"PinQuickSetup-1.5.0-{{runtime}}.exe","size":10,"digest":"sha256:{{new string('a', 64)}}",
             "browser_download_url":"https://github.com/ktysoft/PinQuick/releases/download/v1.5.0/PinQuickSetup-1.5.0-{{runtime}}.exe"}
            """));
        return $$"""{"tag_name":"v1.5.0","html_url":"https://github.com/ktysoft/PinQuick/releases/tag/v1.5.0","body":"Notlar","assets":[{{assets}}]}""";
    }

    private sealed class ProgressRecorder : IProgress<double>
    {
        public double Last { get; private set; }

        public Action? OnReport { get; init; }

        public void Report(double value)
        {
            Last = value;
            OnReport?.Invoke();
        }
    }

    private sealed class StubHandler(byte[] content, HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(content) });
    }
}
