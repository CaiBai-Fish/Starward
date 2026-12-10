using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using Starward.Core.Manjuu;
using Starward.GameInstall;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

/// <summary>
/// 蛮啾网络游戏（蓝色星原：旅谣）的安装与更新。
/// 下载模式为文件级索引：下载加密索引，AES 解密后逐文件按大小与 MD5 校验、下载。
/// 接口与流程参考 fork 分支的 ManjuuGameInstallService。
/// </summary>
internal sealed class ManjuuGameInstallService
{

    private const int DownloadConcurrency = 8;

    private const int DownloadRetryCount = 3;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static readonly ManjuuExcludedEntry[] ExcludedEntries =
    [
        new(1, "CrashSightLog"),
        new(1, "PersistentDataPath"),
        new(2, "pcsdk_log.txt"),
        new(2, "pcsdklni.ini"),
    ];

    private readonly ILogger<ManjuuGameInstallService> _logger;

    private readonly ManjuuLauncherClient _client;

    private readonly HttpClient _httpClient;


    public ManjuuGameInstallService(ILogger<ManjuuGameInstallService> logger, ManjuuLauncherClient client)
    {
        _logger = logger;
        _client = client;
        // 默认 HttpClientHandler 会在构造时访问证书存储，部分环境下会长时间阻塞，
        // 这里改用 SocketsHttpHandler，避免启动阶段卡在服务容器实例化。
        _httpClient = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
        })
        {
            Timeout = TimeSpan.FromMinutes(60),
        };
    }


    private readonly record struct ManjuuExcludedEntry(int FileType, string FilePath);


    public async Task DownloadAsync(string installPath, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        ManjuuGameProfile profile = ManjuuGameConstants.ChinaAzurPromilia;
        progress.Step = RunnerStep.Verifying;
        Directory.CreateDirectory(installPath);
        foreach (string file in Directory.EnumerateFiles(installPath, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            catch { }
        }

        ManjuuGameVersion latest = await _client.GetLatestVersionAsync(profile, cancellationToken);
        ManjuuPackageConfig packageConfig = await _client.GetPackageConfigAsync(profile, null, cancellationToken);
        ManjuuGameVersion version = packageConfig.Released ?? latest;
        string versionCode = version.VersionCode ?? latest.VersionCode ?? "";
        string versionName = version.VersionName ?? latest.VersionName ?? "";

        ManjuuGamePackage? indexPackage = version.GamePackageList?.FirstOrDefault(x => x.PackageType == 2);
        if (indexPackage is null)
        {
            throw new NotSupportedException("当前渠道下发的不是文件级索引包（packageType=2），暂不支持分片整包模式。");
        }
        string cdnBaseUrl = version.DomainList?.FirstOrDefault()
            ?? packageConfig.Preload?.DomainList?.FirstOrDefault()
            ?? ManjuuGameConstants.CdnBaseUrl;
        if (!cdnBaseUrl.EndsWith('/'))
        {
            cdnBaseUrl += "/";
        }

        string indexDirectory = Path.Combine(installPath, "_index");
        Directory.CreateDirectory(indexDirectory);
        string indexFile = Path.Combine(indexDirectory, versionCode);
        byte[] indexBytes = await ReadOrDownloadIndexAsync(profile, indexPackage, indexFile, cdnBaseUrl, cancellationToken);
        ManjuuGameIndex index = ManjuuGameIndexParser.Parse(indexBytes);
        _logger.LogInformation("Manjuu index parsed: {fileCount} files, {directoryCount} directories, package size {packageSize}.",
            index.Files.Count, index.Directories.Count, index.PackageSize);

        string localVersion = ReadLocalVersion(installPath);
        ManjuuGameIndex? oldIndex = null;
        if (!string.IsNullOrWhiteSpace(localVersion) && localVersion != versionCode)
        {
            string oldIndexFile = Path.Combine(indexDirectory, localVersion);
            if (File.Exists(oldIndexFile))
            {
                try
                {
                    oldIndex = ManjuuGameIndexParser.Parse(await File.ReadAllBytesAsync(oldIndexFile, cancellationToken));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse local Manjuu index {version}", localVersion);
                }
            }
        }

        List<ManjuuIndexEntry> files = index.Files.Where(x => !IsExcluded(x.Name)).ToList();
        long totalSize = files.Sum(x => x.Size);
        long[] finishedSize = [0];
        List<(ManjuuIndexEntry Entry, string Path, string Url)> pending = [];
        foreach (ManjuuIndexEntry entry in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string path = Path.Combine(installPath, entry.Name);
            if (File.Exists(path) && new FileInfo(path).Length == entry.Size)
            {
                finishedSize[0] += entry.Size;
                continue;
            }
            pending.Add((entry, path, cdnBaseUrl + entry.RemotePath.TrimStart('/')));
        }

        // 索引中同一路径可能重复出现（不同资源包），并发写同一临时文件会触发 Range 越界。
        pending = pending.GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToList();

        progress.NetworkTotalBytes = totalSize;
        progress.NetworkFinishedBytes = finishedSize[0];
        progress.StorageTotalBytes = totalSize;
        progress.StorageFinishedBytes = finishedSize[0];
        progress.PercentProgress = totalSize == 0 ? 1 : (double)finishedSize[0] / totalSize;
        progress.State = RunnerState.Running;
        progress.Step = RunnerStep.Downloading;
        progress.ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes;
        _logger.LogInformation("Manjuu install plan: {pendingCount} files to download, {pendingSize} bytes, total {totalSize}.",
            pending.Count, pending.Sum(x => x.Entry.Size), totalSize);

        using CancellationTokenSource speedCts = new();
        Task speedTask = Task.Run(async () =>
        {
            long last = 0;
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (!speedCts.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(500, CancellationToken.None);
                }
                catch
                {
                    break;
                }
                long current = Interlocked.Read(ref finishedSize[0]);
                double seconds = stopwatch.Elapsed.TotalSeconds;
                stopwatch.Restart();
                long speed = seconds > 0 ? (long)((current - last) / seconds) : 0;
                last = current;
                progress.NetworkFinishedBytes = current;
                progress.NetworkDownloadSpeed = speed;
                progress.RemainTimeSeconds = speed > 0 ? Math.Max(0, (totalSize - current) / speed) : 0;
                if (totalSize > 0)
                {
                    progress.PercentProgress = Math.Clamp((double)current / totalSize, 0, 1);
                }
            }
        });

        try
        {
            if (pending.Count > 0)
            {
                await Parallel.ForEachAsync(pending, new ParallelOptions
                {
                    MaxDegreeOfParallelism = DownloadConcurrency,
                    CancellationToken = cancellationToken,
                }, async (item, token) =>
                {
                    await DownloadWithRetryAsync(item.Path, item.Url, item.Entry.Size, item.Entry.MD5, finishedSize, totalSize, progress, token);
                });
            }
        }
        finally
        {
            speedCts.Cancel();
            await speedTask;
            progress.NetworkDownloadSpeed = 0;
            progress.RemainTimeSeconds = 0;
        }

        progress.Step = RunnerStep.Verifying;
        if (oldIndex is not null)
        {
            await CleanDeprecatedFilesAsync(installPath, index, oldIndex, cancellationToken);
        }

        progress.PercentProgress = 1;
        progress.Step = RunnerStep.Pending;
        progress.State = RunnerState.Finish;
        WriteInstallMetadata(installPath, versionCode, versionName, version.LaunchEntry ?? ManjuuGameConstants.ExeName);
    }


    private async Task<byte[]> ReadOrDownloadIndexAsync(ManjuuGameProfile profile, ManjuuGamePackage indexPackage, string indexFile, string cdnBaseUrl, CancellationToken cancellationToken)
    {
        if (File.Exists(indexFile) && new FileInfo(indexFile).Length == indexPackage.FileSize)
        {
            try
            {
                byte[] cached = await File.ReadAllBytesAsync(indexFile, cancellationToken);
                _ = ManjuuGameIndexParser.Parse(cached);
                return cached;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cached Manjuu index is invalid, re-downloading.");
            }
        }
        byte[] bytes = await _client.DownloadIndexAsync(profile, indexPackage, cdnBaseUrl, cancellationToken);
        string temporary = indexFile + "_tmp";
        await File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
        File.Move(temporary, indexFile, true);
        return bytes;
    }


    private async Task DownloadWithRetryAsync(string path, string url, long size, string md5, long[] finishedSize, long totalSize, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                await DownloadFileAsync(path, url, size, md5, finishedSize, totalSize, progress, cancellationToken);
                return;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (attempt < DownloadRetryCount)
            {
                _logger.LogWarning(ex, "Manjuu download failed ({attempt}/{retry}), retrying: {url}", attempt + 1, DownloadRetryCount, url);
                await Task.Delay(TimeSpan.FromSeconds(2 * (attempt + 1)), cancellationToken);
            }
        }
    }


    private async Task DownloadFileAsync(string path, string url, long size, string md5, long[] finishedSize, long totalSize, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        long existing = File.Exists(temporary) ? new FileInfo(temporary).Length : 0;
        if (existing > size)
        {
            File.Delete(temporary);
            existing = 0;
        }
        if (existing == size && size > 0)
        {
            // 临时文件已完整，校验通过后直接落盘；否则会发出越界的 Range 请求（HTTP 416）。
            if (await VerifyMd5Async(temporary, md5, cancellationToken))
            {
                File.Move(temporary, path, overwrite: true);
                return;
            }
            File.Delete(temporary);
            existing = 0;
        }
        using HttpRequestMessage request = new(HttpMethod.Get, url)
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        if (existing > 0)
        {
            request.Headers.Range = new RangeHeaderValue(existing, null);
        }
        using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            if ((int)response.StatusCode == 416)
            {
                // 本地临时文件已超出目标大小，删除后重试。
                File.Delete(temporary);
            }
            throw new HttpRequestException($"HTTP {(int)response.StatusCode} for {url}");
        }
        bool partial = response.StatusCode is HttpStatusCode.PartialContent;
        if (!partial && existing > 0)
        {
            existing = 0;
            File.Delete(temporary);
        }
        await using (Stream input = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (FileStream output = new(temporary, existing > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true))
        {
            byte[] buffer = new byte[1 << 20];
            int read;
            while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                long current = Interlocked.Add(ref finishedSize[0], read);
                progress.NetworkFinishedBytes = current;
                if (totalSize > 0)
                {
                    progress.PercentProgress = Math.Clamp((double)current / totalSize, 0, 1);
                }
            }
            await output.FlushAsync(cancellationToken);
        }
        FileInfo info = new(temporary);
        if (info.Length != size)
        {
            Interlocked.Add(ref finishedSize[0], existing + info.Length - size);
            File.Delete(temporary);
            throw new InvalidDataException($"Size mismatch for {Path.GetFileName(path)}: expected {size}, actual {info.Length}.");
        }
        string actual;
        await using (FileStream stream = File.OpenRead(temporary))
        {
            actual = Convert.ToHexStringLower(await MD5.HashDataAsync(stream, cancellationToken));
        }
        if (!string.Equals(actual, md5, StringComparison.OrdinalIgnoreCase))
        {
            Interlocked.Add(ref finishedSize[0], -size);
            File.Delete(temporary);
            throw new InvalidDataException($"MD5 mismatch for {Path.GetFileName(path)}: expected {md5}, actual {actual}.");
        }
        File.Move(temporary, path, overwrite: true);
    }


    private static async Task<bool> VerifyMd5Async(string path, string md5, CancellationToken cancellationToken)
    {
        try
        {
            await using FileStream stream = File.OpenRead(path);
            string actual = Convert.ToHexStringLower(await MD5.HashDataAsync(stream, cancellationToken));
            return string.Equals(actual, md5, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }


    private async Task CleanDeprecatedFilesAsync(string installPath, ManjuuGameIndex newIndex, ManjuuGameIndex oldIndex, CancellationToken cancellationToken)
    {
        HashSet<string> newFiles = new(newIndex.Files.Select(x => x.Name), StringComparer.OrdinalIgnoreCase);
        int deleted = 0;
        foreach (ManjuuIndexEntry entry in oldIndex.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (newFiles.Contains(entry.Name) || IsExcluded(entry.Name))
            {
                continue;
            }
            string path = Path.Combine(installPath, entry.Name);
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    deleted++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete deprecated file {path}", path);
            }
        }
        _logger.LogInformation("Manjuu install cleanup: deleted {count} deprecated files.", deleted);
        await Task.CompletedTask;
    }


    private static bool IsExcluded(string name)
    {
        string normalized = name.Replace('/', Path.DirectorySeparatorChar);
        foreach (ManjuuExcludedEntry item in ExcludedEntries)
        {
            string path = item.FilePath.Replace('/', Path.DirectorySeparatorChar);
            if (item.FileType == 1)
            {
                if (string.Equals(normalized, path, StringComparison.OrdinalIgnoreCase)
                    || normalized.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            else if (string.Equals(normalized, path, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }


    private static string ReadLocalVersion(string installPath)
    {
        try
        {
            string versionFile = Path.Combine(installPath, "_index", "version");
            if (File.Exists(versionFile))
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(versionFile));
                if (document.RootElement.TryGetProperty("version", out JsonElement version) && version.ValueKind is JsonValueKind.String)
                {
                    return version.GetString() ?? "";
                }
            }
        }
        catch { }
        return "";
    }


    private void WriteInstallMetadata(string installPath, string versionCode, string versionName, string launchEntry)
    {
        try
        {
            string versionFile = Path.Combine(installPath, "_index", "version");
            Directory.CreateDirectory(Path.GetDirectoryName(versionFile)!);
            var payload = new { version = versionCode, versionName };
            File.WriteAllText(versionFile, JsonSerializer.Serialize(payload, JsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write Manjuu version file.");
        }
        try
        {
            string subKey = string.Join(Path.DirectorySeparatorChar, "SOFTWARE", "AzurPromilia", $"{ManjuuGameConstants.GameId}_{ManjuuGameConstants.ChannelCode}");
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey, true);
            key.SetValue("Path", installPath, RegistryValueKind.String);
            key.SetValue("Version", versionCode, RegistryValueKind.String);
            key.SetValue("VersionName", versionName, RegistryValueKind.String);
            key.SetValue("Exe", launchEntry, RegistryValueKind.String);
            _logger.LogInformation("Manjuu install metadata written: {version} at {path}", versionCode, installPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write Manjuu install registry.");
        }
    }

}
