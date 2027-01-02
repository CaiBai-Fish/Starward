using Microsoft.Extensions.Logging;
using Starward.Core.SilverPalace;
using Starward.GameInstall;
using Starward.GameInstall.SilverPalace;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

/// <summary>
/// 《白银之城》（国服）文件级安装与更新：调用官方启动器接口获取发布信息与文件清单，
/// 逐文件下载到暂存目录、校验大小与 MD5 后移动到安装目录，支持 Range 续传与暂停。
/// </summary>
internal sealed class SilverPalaceGameInstallService
{
    private const int DownloadConcurrency = 12;
    private const int DownloadRetryCount = 3;

    private readonly ILogger<SilverPalaceGameInstallService> _logger;
    private readonly HttpClient _httpClient;

    public SilverPalaceGameInstallService(ILogger<SilverPalaceGameInstallService> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromMinutes(60),
        };
    }


    public async Task DownloadAsync(string installPath, GameInstallProgress progress, string gameBiz, CancellationToken cancellationToken)
    {
        string root = Path.GetFullPath(installPath);
        Directory.CreateDirectory(root);
        var resources = new SilverPalaceResources(_httpClient, gameBiz);
        progress.Step = RunnerStep.Verifying;
        var release = await resources.GetReleaseAsync(cancellationToken);
        var manifest = await resources.GetManifestAsync(release, cancellationToken);
        string staging = GetSafePath(new DirectoryInfo(root), SilverPalaceGame.StagingDirectory);
        string marker = GetSafePath(new DirectoryInfo(root), $"{SilverPalaceGame.StagingDirectory}/{SilverPalaceGame.IncompleteMarker}");
        string inventory = GetSafePath(new DirectoryInfo(root), $"{SilverPalaceGame.StagingDirectory}/files.json");
        string nextInventory = GetSafePath(new DirectoryInfo(root), $"{SilverPalaceGame.StagingDirectory}/files.tmp");
        Directory.CreateDirectory(staging);

        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entries = new List<(SilverPalaceFile File, string Target, string Staged)>();
        for (int i = 0; i < manifest.Files.Length; i++)
        {
            SilverPalaceFile file = manifest.Files[i];
            string target = GetSafePath(new DirectoryInfo(root), file.Path);
            if (file.Path.Equals(SilverPalaceGame.StagingDirectory, StringComparison.OrdinalIgnoreCase)
                || file.Path.StartsWith(SilverPalaceGame.StagingDirectory + "/", StringComparison.OrdinalIgnoreCase)
                || !targets.Add(target))
            {
                throw new InvalidDataException("Invalid or duplicate Silver Palace file path.");
            }
            entries.Add((file, target, GetSafePath(new DirectoryInfo(root), $"{SilverPalaceGame.StagingDirectory}/{manifest.Version}/{i}-{file.Md5}")));
        }

        Version targetVersion = Version.Parse(manifest.Version);
        bool sameBaseVersion = await SilverPalaceGame.ReadInstalledVersionAsync(root, cancellationToken) == targetVersion
            && !SilverPalaceGame.IsInstallationIncomplete(root);
        long totalSize = manifest.Files.Sum(f => f.Size);
        long finishedSize = 0;
        var pending = new List<(SilverPalaceFile File, string Target, string Staged)>();
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SilverPalaceFile file = entry.File;
            // 游戏在游戏内更新资源时会推进该版本标记，基础包重装/修复时保留更新过的运行时版本。
            bool preserveRuntimeVersion = sameBaseVersion
                && file.Path.Equals(SilverPalaceGame.RuntimeVersionPath, StringComparison.OrdinalIgnoreCase)
                && File.Exists(entry.Target)
                && Version.TryParse((await File.ReadAllTextAsync(entry.Target, cancellationToken)).Trim(), out Version? runtimeVersion)
                && runtimeVersion > targetVersion;
            if (!preserveRuntimeVersion && !await MatchesAsync(entry.Target, file, cancellationToken))
            {
                pending.Add(entry);
            }
            else
            {
                finishedSize += file.Size;
            }
        }

        long remainingBytes = pending.Sum(x => x.File.Size);
        if (remainingBytes > 0 && new DriveInfo(root).AvailableFreeSpace < remainingBytes)
        {
            throw new IOException("磁盘空间不足，无法安装《白银之城》。");
        }

        SilverPalaceFile[] previousFiles = [];
        if (File.Exists(inventory))
        {
            try
            {
                await using FileStream stream = File.OpenRead(inventory);
                previousFiles = await JsonSerializer.DeserializeAsync<SilverPalaceFile[]>(stream, cancellationToken: cancellationToken) ?? [];
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                _logger.LogWarning(ex, "Failed to read previous Silver Palace inventory.");
            }
        }

        await File.WriteAllTextAsync(marker, manifest.Version, cancellationToken);
        _logger.LogInformation("Silver Palace install plan: version {version}, {pending} files to download ({pendingBytes} bytes), total {total} bytes, {skipped} already valid.",
            manifest.Version, pending.Count, remainingBytes, totalSize, entries.Count - pending.Count);

        progress.NetworkTotalBytes = totalSize;
        progress.NetworkFinishedBytes = finishedSize;
        progress.StorageTotalBytes = totalSize;
        progress.StorageFinishedBytes = finishedSize;
        progress.PercentProgress = totalSize == 0 ? 1 : (double)finishedSize / totalSize;
        progress.State = RunnerState.Running;
        progress.Step = RunnerStep.Downloading;
        progress.ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes;

        long[] finished = [finishedSize];
        using CancellationTokenSource speedCts = new();
        Task speedTask = Task.Run(async () =>
        {
            long last = 0;
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (!speedCts.IsCancellationRequested)
            {
                try { await Task.Delay(500, CancellationToken.None); } catch { break; }
                long current = Interlocked.Read(ref finished[0]);
                double seconds = stopwatch.Elapsed.TotalSeconds;
                stopwatch.Restart();
                long speed = seconds > 0 ? (long)((current - last) / seconds) : 0;
                last = current;
                progress.NetworkFinishedBytes = current;
                progress.StorageFinishedBytes = current;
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
                    await DownloadWithRetryAsync(release.MainPackageCdnNodes, item.File, item.Staged, finished, totalSize, progress, token);
                    token.ThrowIfCancellationRequested();
                    Directory.CreateDirectory(Path.GetDirectoryName(item.Target)!);
                    File.Move(item.Staged, item.Target, overwrite: true);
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

        cancellationToken.ThrowIfCancellationRequested();
        progress.Step = RunnerStep.Verifying;
        progress.ProgressDisplay = ProgressDisplay.Progress;
        foreach (SilverPalaceFile file in previousFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(file.Path) || file.Md5 is null || file.Md5.Length != 32)
            {
                continue;
            }
            string target = GetSafePath(new DirectoryInfo(root), file.Path);
            if (!targets.Contains(target)
                && !file.Path.StartsWith(SilverPalaceGame.StagingDirectory, StringComparison.OrdinalIgnoreCase)
                && await MatchesAsync(target, file, cancellationToken))
            {
                try { File.Delete(target); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
        await using (FileStream stream = File.Create(nextInventory))
        {
            await JsonSerializer.SerializeAsync(stream, manifest.Files.Select(file => file with { Url = "" }), cancellationToken: cancellationToken);
        }
        File.Move(nextInventory, inventory, overwrite: true);
        File.Delete(marker);
        progress.PercentProgress = 1;
        progress.NetworkFinishedBytes = totalSize;
        progress.StorageFinishedBytes = totalSize;
        progress.Step = RunnerStep.Pending;
        progress.State = RunnerState.Finish;
        _logger.LogInformation("Silver Palace install finished: version {version}, {count} files.", manifest.Version, manifest.Files.Length);
    }


    private async Task DownloadWithRetryAsync(string[] nodes, SilverPalaceFile file, string staged, long[] finished, long totalSize, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(staged)!);
        if (File.Exists(staged) && new FileInfo(staged).Length > file.Size)
        {
            File.Delete(staged);
        }
        long existing = File.Exists(staged) ? new FileInfo(staged).Length : 0;
        long[] fileState = [existing];
        if (existing > 0)
        {
            Interlocked.Add(ref finished[0], existing);
        }
        Exception? lastError = null;
        int attempts = Math.Max(DownloadRetryCount + 1, nodes.Length * (DownloadRetryCount + 1));
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                string url = SilverPalaceResources.GetCdnUri(nodes[attempt % nodes.Length], file.Url).AbsoluteUri;
                await DownloadFileAsync(url, staged, file, finished, fileState, totalSize, progress, cancellationToken);
                if (await VerifyMd5Async(staged, file, cancellationToken))
                {
                    return;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or TaskCanceledException)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                lastError = ex;
                _logger.LogWarning(ex, "Silver Palace download failed ({attempt}/{attempts}), retrying: {path}", attempt + 1, attempts, file.Path);
            }
            if (fileState[0] != 0 && File.Exists(staged) && new FileInfo(staged).Length == fileState[0] && fileState[0] < file.Size)
            {
                // 保留已下载的部分，下次尝试从 Range 续传。
            }
            else if (File.Exists(staged))
            {
                Interlocked.Add(ref finished[0], -fileState[0]);
                fileState[0] = 0;
                try { File.Delete(staged); } catch { }
            }
            try { await Task.Delay(TimeSpan.FromSeconds(Math.Min(10, 1 + attempt)), cancellationToken); } catch (OperationCanceledException) { throw; }
        }
        throw new IOException($"Failed to download Silver Palace file: {file.Path}", lastError);
    }


    private async Task DownloadFileAsync(string url, string staged, SilverPalaceFile file, long[] finished, long[] fileState, long totalSize, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        long existing = fileState[0];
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
            if ((int)response.StatusCode == 416 && existing > 0)
            {
                Interlocked.Add(ref finished[0], -fileState[0]);
                fileState[0] = 0;
                File.Delete(staged);
            }
            throw new HttpRequestException($"HTTP {(int)response.StatusCode} for {url}");
        }
        bool partial = response.StatusCode is HttpStatusCode.PartialContent;
        if (!partial && existing > 0)
        {
            Interlocked.Add(ref finished[0], -fileState[0]);
            fileState[0] = 0;
            existing = 0;
            File.Delete(staged);
        }
        await using (Stream input = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (FileStream output = new(staged, existing > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true))
        {
            byte[] buffer = new byte[1 << 20];
            int read;
            while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                fileState[0] += read;
                long current = Interlocked.Add(ref finished[0], read);
                progress.NetworkFinishedBytes = current;
                if (totalSize > 0)
                {
                    progress.PercentProgress = Math.Clamp((double)current / totalSize, 0, 1);
                }
            }
            await output.FlushAsync(cancellationToken);
        }
        FileInfo info = new(staged);
        if (info.Length != file.Size)
        {
            Interlocked.Add(ref finished[0], -fileState[0]);
            fileState[0] = 0;
            File.Delete(staged);
            throw new InvalidDataException($"Size mismatch for {file.Path}: expected {file.Size}, actual {info.Length}.");
        }
    }


    private static async Task<bool> VerifyMd5Async(string staged, SilverPalaceFile file, CancellationToken cancellationToken)
    {
        string actual;
        await using (FileStream stream = File.OpenRead(staged))
        {
            actual = Convert.ToHexStringLower(await MD5.HashDataAsync(stream, cancellationToken));
        }
        if (string.Equals(actual, file.Md5, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        // 校验失败由调用方重新下载：这里抛出会让调用方删除暂存文件并重试。
        throw new InvalidDataException($"MD5 mismatch for {file.Path}: expected {file.Md5}, actual {actual}.");
    }


    private static async Task<bool> MatchesAsync(string path, SilverPalaceFile file, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return false;
        }
        FileInfo info = new(path);
        if (info.Length != file.Size)
        {
            return false;
        }
        if (file.Size == 0)
        {
            return true;
        }
        await using FileStream stream = File.OpenRead(path);
        string actual = Convert.ToHexStringLower(await MD5.HashDataAsync(stream, cancellationToken));
        return string.Equals(actual, file.Md5, StringComparison.OrdinalIgnoreCase);
    }


    private static string GetSafePath(DirectoryInfo root, string relativePath)
    {
        string[] parts = relativePath.Split('/');
        if (parts.Length == 0 || parts.Any(part => part.Length == 0 || part is "." or ".." || part.EndsWith('.') || part.EndsWith(' ')
            || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.Contains(':') || part.Contains('\\')))
        {
            throw new InvalidDataException("Invalid Silver Palace file path.");
        }
        string full = root.FullName;
        foreach (string part in parts)
        {
            full = Path.Combine(full, part);
        }
        full = Path.GetFullPath(full);
        if (!full.StartsWith(root.FullName.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(full, root.FullName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Invalid Silver Palace file path.");
        }
        return full;
    }
}
