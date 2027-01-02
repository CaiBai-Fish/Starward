using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.WutheringWaves;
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
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

/// <summary>
/// 《鸣潮》官方启动器资源协议的安装与更新：下载 index.json 与各分包 indexFile.json，
/// 按文件清单逐文件下载到暂存目录、校验大小与 MD5 后移动到游戏根目录，支持 Range 续传与暂停。
/// 默认安装 HD 组合包（common + hd）。
/// </summary>
internal sealed class WutheringWavesGameInstallService
{

    private const int DownloadConcurrency = 8;

    private const int DownloadRetryCount = 3;

    private const string StagingDirectory = ".starward-wuthering-waves";

    private readonly ILogger<WutheringWavesGameInstallService> _logger;

    private readonly HttpClient _httpClient;


    public WutheringWavesGameInstallService(ILogger<WutheringWavesGameInstallService> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            MaxConnectionsPerServer = 16,
        })
        {
            Timeout = TimeSpan.FromMinutes(60),
        };
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Starward-N");
    }


    private sealed record InstallFile(string RelativePath, string UrlPath, string Md5, long Size, string Target, string Staged);


    public async Task DownloadAsync(string installPath, GameInstallProgress progress, GameBiz gameBiz, CancellationToken cancellationToken)
    {
        progress.Step = RunnerStep.Verifying;
        string root = Path.GetFullPath(installPath);
        Directory.CreateDirectory(root);

        WutheringWavesLauncherIndex index = await WutheringWavesManifestClient.GetLauncherIndexAsync(_httpClient, gameBiz, cancellationToken);
        string version = index.ResourcePacks.TryGetValue("common", out WutheringWavesResourcePack? commonPack) ? commonPack.Version : "";
        if (string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidDataException("鸣潮启动器索引缺少 common 资源包版本。");
        }
        List<string> cdnNodes = index.CdnList.Select(x => x.Url).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        if (cdnNodes.Count == 0)
        {
            throw new InvalidDataException("鸣潮启动器索引缺少 CDN 节点。");
        }
        IReadOnlyList<string> packNames = WutheringWavesGame.GetBundlePacks(index, WutheringWavesGame.DefaultResourceTier);
        DirectoryInfo rootInfo = new(root);
        string staging = GetSafePath(rootInfo, StagingDirectory);

        List<InstallFile> files = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (string packName in packNames)
        {
            (WutheringWavesResourcePack pack, WutheringWavesManifest manifest, _) = await WutheringWavesManifestClient.GetManifestAsync(_httpClient, index, packName, cancellationToken);
            string baseUrl = pack.BaseUrl.Trim('/');
            foreach (WutheringWavesManifestFile file in manifest.Resource)
            {
                if (string.IsNullOrWhiteSpace(file.Dest) || file.Size < 0 || string.IsNullOrWhiteSpace(file.Md5))
                {
                    continue;
                }
                string dest = file.Dest.Replace('\\', '/').TrimStart('/');
                if (!seen.Add(dest))
                {
                    continue;
                }
                string target = GetSafePath(rootInfo, dest);
                string staged = GetSafePath(new DirectoryInfo(staging), dest);
                string urlPath = string.IsNullOrEmpty(baseUrl) ? dest : $"{baseUrl}/{dest}";
                files.Add(new InstallFile(dest, urlPath, file.Md5.ToLowerInvariant(), file.Size, target, staged));
            }
        }
        if (files.Count == 0)
        {
            throw new InvalidDataException("鸣潮资源清单为空。");
        }

        long totalSize = files.Sum(x => x.Size);
        long[] finishedSize = [0];
        List<InstallFile> pending = [];
        foreach (InstallFile file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await MatchesAsync(file.Target, file.Size, file.Md5, cancellationToken))
            {
                finishedSize[0] += file.Size;
                continue;
            }
            if (File.Exists(file.Staged) && new FileInfo(file.Staged).Length > file.Size)
            {
                File.Delete(file.Staged);
            }
            pending.Add(file);
        }
        _logger.LogInformation("Wuthering Waves install plan: version {version}, bundles [{packs}], {pending} pending files of {total} files, {bytes} bytes.",
            version, string.Join(',', packNames), pending.Count, files.Count, totalSize);

        progress.NetworkTotalBytes = totalSize;
        progress.NetworkFinishedBytes = finishedSize[0];
        progress.StorageTotalBytes = totalSize;
        progress.StorageFinishedBytes = finishedSize[0];
        progress.PercentProgress = totalSize == 0 ? 1 : Math.Clamp((double)finishedSize[0] / totalSize, 0, 1);
        progress.State = RunnerState.Running;
        progress.Step = RunnerStep.Downloading;
        progress.ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes;

        using CancellationTokenSource speedCts = new();
        Task speedTask = Task.Run(async () =>
        {
            long last = Interlocked.Read(ref finishedSize[0]);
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
                    await DownloadWithRetryAsync(cdnNodes, item, finishedSize, totalSize, progress, token);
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

        progress.Step = RunnerStep.Verifying;
        WriteLauncherMetadata(root, gameBiz, version, packNames);
        try
        {
            if (Directory.Exists(staging) && !Directory.EnumerateFileSystemEntries(staging).Any())
            {
                Directory.Delete(staging);
            }
        }
        catch { }
        progress.PercentProgress = 1;
        progress.NetworkFinishedBytes = totalSize;
        progress.StorageFinishedBytes = totalSize;
        progress.Step = RunnerStep.Pending;
        progress.State = RunnerState.Finish;
        _logger.LogInformation("Wuthering Waves install finished: version {version}, {count} files.", version, files.Count);
    }


    private async Task DownloadWithRetryAsync(IReadOnlyList<string> cdnNodes, InstallFile file, long[] finished, long totalSize, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file.Staged)!);
        long existing = File.Exists(file.Staged) ? new FileInfo(file.Staged).Length : 0;
        long[] fileState = [existing];
        if (existing > 0)
        {
            Interlocked.Add(ref finished[0], existing);
            if (existing == file.Size && await MatchesAsync(file.Staged, file.Size, file.Md5, cancellationToken))
            {
                return;
            }
        }
        Exception? lastError = null;
        int attempts = Math.Max(DownloadRetryCount + 1, cdnNodes.Count * (DownloadRetryCount + 1));
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                string relative = file.UrlPath.TrimStart('/');
                string url = WutheringWavesManifestClient.CombineUrl(cdnNodes[attempt % cdnNodes.Count], relative);
                await DownloadFileAsync(url, file, finished, fileState, totalSize, progress, cancellationToken);
                if (await VerifyMd5Async(file.Staged, file, cancellationToken))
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
                _logger.LogWarning(ex, "Wuthering Waves download failed ({attempt}/{attempts}), retrying: {path}", attempt + 1, attempts, file.RelativePath);
            }
            if (fileState[0] != 0 && File.Exists(file.Staged) && new FileInfo(file.Staged).Length == fileState[0] && fileState[0] < file.Size)
            {
                // 保留已下载部分，下次尝试从 Range 续传。
            }
            else if (File.Exists(file.Staged))
            {
                Interlocked.Add(ref finished[0], -fileState[0]);
                fileState[0] = 0;
                try { File.Delete(file.Staged); } catch { }
            }
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(10, 1 + attempt)), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }
        throw new IOException($"Failed to download Wuthering Waves file: {file.RelativePath}", lastError);
    }


    private async Task DownloadFileAsync(string url, InstallFile file, long[] finished, long[] fileState, long totalSize, GameInstallProgress progress, CancellationToken cancellationToken)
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
                existing = 0;
                File.Delete(file.Staged);
            }
            throw new HttpRequestException($"HTTP {(int)response.StatusCode} for {url}");
        }
        bool partial = response.StatusCode is HttpStatusCode.PartialContent;
        if (!partial && existing > 0)
        {
            Interlocked.Add(ref finished[0], -fileState[0]);
            fileState[0] = 0;
            existing = 0;
            File.Delete(file.Staged);
        }
        await using (Stream input = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (FileStream output = new(file.Staged, existing > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true))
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
        FileInfo info = new(file.Staged);
        if (info.Length != file.Size)
        {
            Interlocked.Add(ref finished[0], -fileState[0]);
            fileState[0] = 0;
            File.Delete(file.Staged);
            throw new InvalidDataException($"Size mismatch for {file.RelativePath}: expected {file.Size}, actual {info.Length}.");
        }
    }


    private static async Task<bool> VerifyMd5Async(string staged, InstallFile file, CancellationToken cancellationToken)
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
        throw new InvalidDataException($"MD5 mismatch for {file.RelativePath}: expected {file.Md5}, actual {actual}.");
    }


    private static async Task<bool> MatchesAsync(string path, long size, string md5, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return false;
        }
        FileInfo info = new(path);
        if (info.Length != size)
        {
            return false;
        }
        if (size == 0)
        {
            return true;
        }
        await using FileStream stream = File.OpenRead(path);
        string actual = Convert.ToHexStringLower(await MD5.HashDataAsync(stream, cancellationToken));
        return string.Equals(actual, md5, StringComparison.OrdinalIgnoreCase);
    }


    private static string GetSafePath(DirectoryInfo root, string relativePath)
    {
        string[] parts = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(part => part is "." or ".." || part.EndsWith('.') || part.EndsWith(' ')
            || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.Contains(':')))
        {
            throw new InvalidDataException("Invalid Wuthering Waves file path.");
        }
        string full = root.FullName;
        foreach (string part in parts)
        {
            full = Path.Combine(full, part);
        }
        full = Path.GetFullPath(full);
        string prefix = root.FullName.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Invalid Wuthering Waves file path.");
        }
        return full;
    }


    private void WriteLauncherMetadata(string root, GameBiz gameBiz, string version, IReadOnlyList<string> packNames)
    {
        string path = Path.Combine(root, WutheringWavesGame.LauncherConfigFileName);
        JsonObject obj;
        try
        {
            obj = File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject existing ? existing : new JsonObject();
        }
        catch
        {
            obj = new JsonObject();
        }
        obj["appId"] = WutheringWavesGame.GetAppId(gameBiz);
        obj["version"] = version;
        if (obj["bundles"] is not JsonObject bundles)
        {
            bundles = new JsonObject();
            obj["bundles"] = bundles;
        }
        JsonArray packs = [];
        foreach (string pack in packNames)
        {
            packs.Add(pack);
        }
        bundles[WutheringWavesGame.DefaultResourceTier.ToUpperInvariant()] = new JsonObject
        {
            ["resourcePacks"] = packs,
        };
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, path, true);
    }
}
