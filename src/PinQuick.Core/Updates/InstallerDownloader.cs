using System.Security.Cryptography;

namespace PinQuick.Core.Updates;

/// <summary>
/// Kurucuyu indirir ve çalıştırılmadan önce boyutunu ve SHA-256 özetini doğrular.
/// </summary>
public sealed class InstallerDownloader(HttpClient httpClient)
{
    private const int BufferSize = 81920;

    /// <summary>
    /// Bu süre boyunca hiç veri gelmezse indirme başarısız sayılır.
    /// </summary>
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Doğrulanmış kurucunun yolunu döndürür. Hata ya da iptalde geriye dosya bırakmaz.
    /// </summary>
    /// <exception cref="InvalidDataException">İndirilen dosya bildirilen boyut veya özetle uyuşmazsa.</exception>
    public async Task<string> DownloadAsync(
        InstallerAsset installer,
        string directory,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(directory);
        var targetPath = Path.Combine(directory, installer.FileName);
        var partialPath = targetPath + ".part";

        try
        {
            await DownloadToFileAsync(installer, partialPath, progress, cancellationToken);
            File.Move(partialPath, targetPath, overwrite: true);
            return targetPath;
        }
        catch
        {
            File.Delete(partialPath);
            throw;
        }
    }

    private async Task DownloadToFileAsync(
        InstallerAsset installer,
        string path,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(StallTimeout);

        try
        {
            using var response = await httpClient.GetAsync(installer.Url, HttpCompletionOption.ResponseHeadersRead, stall.Token);
            response.EnsureSuccessStatusCode();

            await using var source = await response.Content.ReadAsStreamAsync(stall.Token);
            await using var target = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            var buffer = new byte[BufferSize];
            long received = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, stall.Token)) > 0)
            {
                stall.CancelAfter(StallTimeout);
                received += read;
                if (received > installer.Size)
                {
                    break;
                }

                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read), stall.Token);
                progress?.Report((double)received / installer.Size);
            }

            if (received != installer.Size
                || !Convert.ToHexString(hash.GetHashAndReset()).Equals(installer.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("İndirilen kurucu doğrulanamadı.");
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IOException("İndirme zaman aşımına uğradı.");
        }
    }
}
