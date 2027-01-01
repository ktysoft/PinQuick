using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
using PinQuick.Core.Updates;

namespace PinQuick.App.Services;

/// <summary>
/// GitHub Releases üzerinden sürüm denetler, kurucuyu indirip sessiz kurulumu başlatır.
/// </summary>
public static class UpdateService
{
    private const string LatestReleaseApi = "https://api.github.com/repos/ktysoft/PinQuick/releases/latest";
    private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PinQuick";

    private static readonly HttpClient HttpClient = CreateClient();

    private static string DownloadDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PinQuick", "Updates");

    private static string Runtime => $"win-{RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}";

    /// <summary>
    /// Son sürümü döndürür; GitHub'a ulaşılamazsa <c>null</c>.
    /// </summary>
    public static async Task<ReleaseInfo?> GetLatestReleaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            var json = await HttpClient.GetStringAsync(LatestReleaseApi, cancellationToken);
            return ReleaseInfo.Parse(json, Runtime);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    /// <summary>
    /// Uygulama kurucuyla kurulduğu klasörden çalışıyorsa <c>true</c>. Kopyalanmış ya da
    /// geliştirme klasöründen çalışan uygulamanın üzerine kurulum yapılmaz.
    /// </summary>
    public static bool IsInstalled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(UninstallKeyPath);
        return key?.GetValue("InstallLocation") is string location
            && string.Equals(
                Path.TrimEndingDirectorySeparator(location),
                Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
                StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Kurucuyu indirip doğrular, başlatır ve uygulamayı kapatır. Kurucu, uygulamanın
    /// kapanmasını bekler ve kurulum bitince yeni sürümü açar.
    /// </summary>
    public static async Task InstallAsync(InstallerAsset installer, IProgress<double> progress, CancellationToken cancellationToken)
    {
        var path = await Task.Run(
            () => new InstallerDownloader(HttpClient).DownloadAsync(installer, DownloadDirectory, progress, cancellationToken),
            cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        using var process = Process.Start(new ProcessStartInfo(path, "/S /UPDATE") { WorkingDirectory = DownloadDirectory });
        App.Shutdown();
    }

    /// <summary>
    /// Önceki güncellemeden kalan kurucuyu siler.
    /// </summary>
    public static void DeleteDownloads()
    {
        try
        {
            if (Directory.Exists(DownloadDirectory))
            {
                Directory.Delete(DownloadDirectory, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Kurucu hâlâ kapanıyor olabilir; sonraki açılışta silinir.
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"PinQuick/{AppInfo.Version}");
        return client;
    }
}
