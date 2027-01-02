using Microsoft.Extensions.Logging;
using Starward.Core.Yostar;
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
/// 明日方舟国际服（Yostar）安装/更新：按 manifest 逐文件下载，CRC-64/XZ 校验，Range 续传。
/// 接口与流程参考 fork 分支的 YostarArknightsGameInstallService。
/// </summary>
internal sealed class YostarGameInstallService
{

    private const int DownloadConcurrency = 3;

    private const int MaxAttempts = 5;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly ILogger<YostarGameInstallService> _logger;

    private readonly YostarGameClient _client;


    public YostarGameInstallService(ILogger<YostarGameInstallService> logger, YostarGameClient client)
    {
        _logger = logger;
        _client = client;
    }


    public async Task DownloadAsync(string installPath, GameInstallProgress progress, YostarGameProfile profile, CancellationToken cancellationToken)
    {
        progress.Step = RunnerStep.Verifying;
        Directory.CreateDirectory(installPath);
        foreach (string file in Directory.EnumerateFiles(installPath, "*", SearchOption.AllDirectories))
        {
            try
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            catch { }
        }

        YostarGameConfig config;
        YostarCdnInfo cdn;
        YostarManifest manifest;
        try
        {
            config = await _client.GetGameConfigAsync(profile, cancellationToken);
            if (config.IsEmpty)
            {
                throw new InvalidDataException("Yostar 启动器没有返回游戏配置。");
            }
            cdn = await _client.GetCdnAsync(profile, cancellationToken);
            if (string.IsNullOrWhiteSpace(cdn.PrimaryCdn) && string.IsNullOrWhiteSpace(cdn.BackupCdn))
            {
                throw new InvalidDataException("Yostar 启动器没有返回下载 CDN。");
            }
            string manifestUrl = await _client.GetManifestUrlAsync(profile, config.LatestVersion, config.LatestFilePath, cancellationToken);
            manifest = await _client.GetManifestAsync(manifestUrl, cancellationToken);
            if (manifest.Files.Count == 0)
            {
                throw new InvalidDataException("Yostar manifest 为空。");
            }
            TrySaveCache(profile, config, cdn, manifest);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (!TryLoadCache(profile, out config, out cdn, out manifest))
            {
                throw;
            }
            _logger.LogWarning(ex, "Yostar launcher API is unavailable, using cached config and manifest (version {version}).", config.LatestVersion);
        }

        LocalManifest local = ReadLocalManifest(installPath);
        Dictionary<string, YostarManifestFile> localFiles = local.Files
            .GroupBy(x => Normalize(x.Path), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.Last(), StringComparer.OrdinalIgnoreCase);
        bool noLocalManifest = local.Files.Count == 0;
        List<YostarManifestFile> downloadFiles = [];
        foreach (YostarManifestFile file in manifest.Files)
        {
            string key = Normalize(file.Path);
            bool upToDate = localFiles.TryGetValue(key, out YostarManifestFile? localFile)
                && string.Equals(localFile.Hash, file.Hash, StringComparison.Ordinal)
                && localFile.Size == file.Size
                && File.Exists(GetTargetPath(installPath, file.Path));
            if (!upToDate && noLocalManifest)
            {
                string targetPath = GetTargetPath(installPath, file.Path);
                if (File.Exists(targetPath) && new FileInfo(targetPath).Length == file.Size)
                {
                    string crc = await Crc64Xz.ComputeFileAsync(targetPath, cancellationToken);
                    upToDate = string.Equals(crc, file.Hash, StringComparison.Ordinal);
                    if (!upToDate)
                    {
                        File.Delete(targetPath);
                    }
                }
            }
            if (!upToDate)
            {
                downloadFiles.Add(file);
            }
        }

        List<string> deleteFiles = localFiles
            .Where(x => !manifest.Files.Any(f => string.Equals(Normalize(f.Path), x.Key, StringComparison.OrdinalIgnoreCase)))
            .Select(x => x.Value.Path)
            .ToList();

        long totalBytes = downloadFiles.Sum(x => x.Size);
        long[] finishedBytes = [0];
        progress.NetworkTotalBytes = totalBytes;
        progress.NetworkFinishedBytes = 0;
        progress.StorageTotalBytes = totalBytes;
        progress.StorageFinishedBytes = 0;
        progress.PercentProgress = 0;
        progress.State = RunnerState.Running;
        progress.Step = RunnerStep.Downloading;
        progress.ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes;

        _logger.LogInformation("Yostar install ({game}): version {version}, download {count} files ({bytes} bytes), delete {delete} files.",
            profile.GameBiz, config.LatestVersion, downloadFiles.Count, totalBytes, deleteFiles.Count);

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
                long current = Interlocked.Read(ref finishedBytes[0]);
                double seconds = stopwatch.Elapsed.TotalSeconds;
                stopwatch.Restart();
                long speed = seconds > 0 ? (long)((current - last) / seconds) : 0;
                last = current;
                progress.NetworkFinishedBytes = current;
                progress.NetworkDownloadSpeed = speed;
                progress.RemainTimeSeconds = speed > 0 ? Math.Max(0, (totalBytes - current) / speed) : 0;
                if (totalBytes > 0)
                {
                    progress.PercentProgress = Math.Clamp((double)current / totalBytes, 0, 1);
                }
            }
        });

        try
        {
            if (downloadFiles.Count > 0)
            {
                await DownloadFilesAsync(installPath, manifest.Source, cdn, downloadFiles, finishedBytes, totalBytes, progress, cancellationToken);
            }
        }
        finally
        {
            speedCts.Cancel();
            await speedTask;
            progress.NetworkDownloadSpeed = 0;
            progress.RemainTimeSeconds = 0;
        }

        progress.Step = RunnerStep.Patching;
        progress.ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.StorageBytes;
        foreach (string relative in deleteFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                string path = GetTargetPath(installPath, relative);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete obsolete file {path}", relative);
            }
        }

        WriteManifest(installPath, profile, config, manifest);
        WriteGameConfig(installPath, profile, config);

        progress.PercentProgress = 1;
        progress.Step = RunnerStep.Pending;
        progress.State = RunnerState.Finish;
    }


    private async Task DownloadFilesAsync(string installPath, string source, YostarCdnInfo cdn, List<YostarManifestFile> files, long[] finishedBytes, long totalBytes, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        using SemaphoreSlim semaphore = new(DownloadConcurrency);
        List<Task> tasks = [];
        foreach (YostarManifestFile file in files)
        {
            tasks.Add(Task.Run(async () =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    await DownloadFileWithRetryAsync(installPath, source, cdn, file, finishedBytes, totalBytes, progress, cancellationToken);
                }
                finally
                {
                    semaphore.Release();
                }
            }, cancellationToken));
        }
        await Task.WhenAll(tasks);
    }


    private async Task DownloadFileWithRetryAsync(string installPath, string source, YostarCdnInfo cdn, YostarManifestFile file, long[] finishedBytes, long totalBytes, GameInstallProgress progress, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            long added = 0;
            try
            {
                await DownloadFileCoreAsync(installPath, source, cdn, file, bytes =>
                {
                    added += bytes;
                    long current = Interlocked.Add(ref finishedBytes[0], bytes);
                    progress.NetworkFinishedBytes = current;
                    if (totalBytes > 0)
                    {
                        progress.PercentProgress = Math.Clamp((double)current / totalBytes, 0, 1);
                    }
                }, cancellationToken);
                return;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                Interlocked.Add(ref finishedBytes[0], -added);
                _logger.LogWarning(ex, "Failed to download {path} (attempt {attempt}/{max})", file.Path, attempt, MaxAttempts);
                if (attempt < MaxAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
                }
            }
        }
        throw new InvalidDataException($"下载 {file.Path} 失败：{lastError?.Message}", lastError);
    }


    private async Task DownloadFileCoreAsync(string installPath, string source, YostarCdnInfo cdn, YostarManifestFile file, Action<long> onBytes, CancellationToken cancellationToken)
    {
        string targetPath = GetTargetPath(installPath, file.Path);
        string tempPath = targetPath + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

        long existing = File.Exists(tempPath) ? new FileInfo(tempPath).Length : 0;
        if (existing > file.Size)
        {
            File.Delete(tempPath);
            existing = 0;
        }
        if (existing > 0)
        {
            onBytes(existing);
        }

        List<string> domains = [cdn.PrimaryCdn, cdn.BackupCdn];
        Exception? lastError = null;
        foreach (string domain in domains.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            try
            {
                long currentLength = File.Exists(tempPath) ? new FileInfo(tempPath).Length : 0;
                if (currentLength > file.Size)
                {
                    File.Delete(tempPath);
                    onBytes(-currentLength);
                    currentLength = 0;
                }
                string url = YostarGameClient.BuildFileUrl(domain, source, file.Path);
                using HttpRequestMessage request = new(HttpMethod.Get, url)
                {
                    Version = HttpVersion.Version11,
                    VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                };
                if (currentLength > 0)
                {
                    request.Headers.Range = new RangeHeaderValue(currentLength, null);
                }
                using HttpResponseMessage response = await _client.HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException($"HTTP {(int)response.StatusCode} for {url}");
                }
                bool partial = response.StatusCode is HttpStatusCode.PartialContent;
                long appendFrom = partial ? currentLength : 0;
                if (!partial && currentLength > 0)
                {
                    File.Delete(tempPath);
                    onBytes(-currentLength);
                    currentLength = 0;
                }
                await using Stream input = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using FileStream output = new(tempPath, appendFrom > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true);
                byte[] buffer = new byte[1 << 20];
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    onBytes(read);
                }
                await output.FlushAsync(cancellationToken);
                lastError = null;
                break;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                _logger.LogWarning(ex, "Download {path} from {domain} failed", file.Path, domain);
            }
        }
        if (lastError is not null)
        {
            throw lastError;
        }

        FileInfo info = new(tempPath);
        if (info.Length != file.Size)
        {
            File.Delete(tempPath);
            throw new InvalidDataException($"Size mismatch for {file.Path}: expected {file.Size}, actual {info.Length}.");
        }
        string crc = await Crc64Xz.ComputeFileAsync(tempPath, cancellationToken);
        if (!string.Equals(crc, file.Hash, StringComparison.Ordinal))
        {
            File.Delete(tempPath);
            throw new InvalidDataException($"CRC mismatch for {file.Path}: expected {file.Hash}, actual {crc}.");
        }
        File.Move(tempPath, targetPath, overwrite: true);
    }


    private sealed class LocalManifest
    {
        public string Version { get; set; } = "";

        public List<YostarManifestFile> Files { get; set; } = [];
    }


    private static LocalManifest ReadLocalManifest(string installPath)
    {
        LocalManifest result = new();
        string manifestPath = Path.Combine(installPath, YostarGameConstants.ManifestFileName);
        if (File.Exists(manifestPath))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(manifestPath));
                JsonElement root = document.RootElement;
                if (root.TryGetProperty("version", out JsonElement version))
                {
                    result.Version = version.GetString() ?? "";
                }
                if (root.TryGetProperty("files", out JsonElement files) && files.ValueKind is JsonValueKind.Array)
                {
                    foreach (JsonElement item in files.EnumerateArray())
                    {
                        result.Files.Add(new YostarManifestFile
                        {
                            Path = item.TryGetProperty("path", out JsonElement path) ? path.GetString() ?? "" : "",
                            Hash = item.TryGetProperty("hash", out JsonElement hash) ? hash.GetString() ?? "" : "",
                            Size = item.TryGetProperty("size", out JsonElement size) && long.TryParse(size.GetString(), out long parsed) ? parsed : 0,
                        });
                    }
                }
            }
            catch
            {
                result = new LocalManifest();
            }
        }
        if (string.IsNullOrWhiteSpace(result.Version))
        {
            string configPath = Path.Combine(installPath, YostarGameConstants.ConfigFileName);
            if (File.Exists(configPath))
            {
                try
                {
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(configPath));
                    if (document.RootElement.TryGetProperty("version", out JsonElement version))
                    {
                        result.Version = version.GetString() ?? "";
                    }
                }
                catch { }
            }
        }
        return result;
    }


    private static void WriteManifest(string installPath, YostarGameProfile profile, YostarGameConfig config, YostarManifest manifest)
    {
        string name = profile.GameTag;
        string vc = ObjectHash(name, config.LatestVersion, config.LatestFilePath);
        var files = manifest.Files.Select(file => new
        {
            path = file.Path,
            hash = file.Hash,
            size = file.Size.ToString(),
            vc = ObjectHash(file.Path, file.Hash, file.Size.ToString()),
        }).ToArray();
        var data = new
        {
            name,
            version = config.LatestVersion,
            basis = config.LatestFilePath,
            vc,
            files,
        };
        WriteJson(Path.Combine(installPath, YostarGameConstants.ManifestFileName), data);
    }


    private static void WriteGameConfig(string installPath, YostarGameProfile profile, YostarGameConfig config)
    {
        string[] parameters = config.StartParams.ToArray();
        string gameName = string.IsNullOrWhiteSpace(config.StartExeName)
            ? profile.ExeName
            : Path.GetFileNameWithoutExtension(config.StartExeName);
        string vc = ObjectHash(profile.GameTag, gameName, string.Join(",", parameters), config.LatestVersion, config.UninstallScript);
        var data = new
        {
            tag = profile.GameTag,
            name = gameName,
            @params = parameters,
            version = config.LatestVersion,
            gameUninstallScript = config.UninstallScript,
            vc,
        };
        WriteJson(Path.Combine(installPath, YostarGameConstants.ConfigFileName), data);
    }


    private static void WriteJson(string path, object data)
    {
        string json = JsonSerializer.Serialize(data, JsonOptions);
        string temp = path + ".tmp";
        File.WriteAllText(temp, json, new UTF8Encoding(false));
        File.Move(temp, path, overwrite: true);
    }


    private static string ObjectHash(params string[] values)
    {
        return Convert.ToBase64String(MD5.HashData(Encoding.UTF8.GetBytes(string.Join(";", values))));
    }


    private static string Normalize(string path)
    {
        return path.Replace('\\', '/').TrimStart('/');
    }


    private static string GetTargetPath(string installPath, string relativePath)
    {
        string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar, '/');
        string root = Path.GetFullPath(installPath);
        string full = Path.GetFullPath(Path.Combine(root, normalized));
        string rootPrefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Invalid manifest path: {relativePath}");
        }
        return full;
    }


    private static string CacheFilePath(YostarGameProfile profile) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Starward-N", "Yostar", profile.GameDirectoryName, "latest-cache.json");


    private static void TrySaveCache(YostarGameProfile profile, YostarGameConfig config, YostarCdnInfo cdn, YostarManifest manifest)
    {
        try
        {
            string path = CacheFilePath(profile);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var files = manifest.Files.Select(x => new { path = x.Path, hash = x.Hash, size = x.Size.ToString() }).ToArray();
            var data = new
            {
                config = new
                {
                    lowest_version = config.LowestVersion,
                    latest_version = config.LatestVersion,
                    latest_file_path = config.LatestFilePath,
                    start_exe_name = config.StartExeName,
                    start_params = config.StartParams,
                    decompression_size = config.DecompressionSize,
                    uninstall_script = config.UninstallScript,
                },
                cdn = new { primary = cdn.PrimaryCdn, backup = cdn.BackupCdn },
                manifest = new { source = manifest.Source, file = files },
                cached_at = DateTimeOffset.UtcNow,
            };
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(data, JsonOptions), new UTF8Encoding(false));
            File.Move(temp, path, overwrite: true);
        }
        catch { }
    }


    private static bool TryLoadCache(YostarGameProfile profile, out YostarGameConfig config, out YostarCdnInfo cdn, out YostarManifest manifest)
    {
        config = new YostarGameConfig();
        cdn = new YostarCdnInfo();
        manifest = new YostarManifest();
        try
        {
            string path = CacheFilePath(profile);
            if (!File.Exists(path))
            {
                return false;
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;
            JsonElement configElement = root.GetProperty("config");
            config.LowestVersion = configElement.TryGetProperty("lowest_version", out JsonElement lowest) ? lowest.GetString() ?? "" : "";
            config.LatestVersion = configElement.TryGetProperty("latest_version", out JsonElement latest) ? latest.GetString() ?? "" : "";
            config.LatestFilePath = configElement.TryGetProperty("latest_file_path", out JsonElement latestPath) ? latestPath.GetString() ?? "" : "";
            config.StartExeName = configElement.TryGetProperty("start_exe_name", out JsonElement exeName) ? exeName.GetString() ?? "" : "";
            config.DecompressionSize = configElement.TryGetProperty("decompression_size", out JsonElement decompression) ? decompression.GetString() ?? "" : "";
            config.UninstallScript = configElement.TryGetProperty("uninstall_script", out JsonElement uninstall) ? uninstall.GetString() ?? "" : "";
            if (configElement.TryGetProperty("start_params", out JsonElement parameters) && parameters.ValueKind is JsonValueKind.Array)
            {
                config.StartParams.AddRange(parameters.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0));
            }
            JsonElement cdnElement = root.GetProperty("cdn");
            cdn.PrimaryCdn = cdnElement.TryGetProperty("primary", out JsonElement primary) ? primary.GetString() ?? "" : "";
            cdn.BackupCdn = cdnElement.TryGetProperty("backup", out JsonElement backup) ? backup.GetString() ?? "" : "";
            JsonElement manifestElement = root.GetProperty("manifest");
            manifest.Source = manifestElement.TryGetProperty("source", out JsonElement source) ? source.GetString() ?? "" : "";
            if (manifestElement.TryGetProperty("file", out JsonElement files) && files.ValueKind is JsonValueKind.Array)
            {
                foreach (JsonElement item in files.EnumerateArray())
                {
                    string sizeText = item.TryGetProperty("size", out JsonElement size) ? (size.ValueKind is JsonValueKind.String ? size.GetString() ?? "0" : size.GetRawText()) : "0";
                    manifest.Files.Add(new YostarManifestFile
                    {
                        Path = item.TryGetProperty("path", out JsonElement filePath) ? filePath.GetString() ?? "" : "",
                        Hash = item.TryGetProperty("hash", out JsonElement hash) ? hash.GetString() ?? "" : "",
                        Size = long.TryParse(sizeText, out long parsed) ? parsed : 0,
                    });
                }
            }
            return !config.IsEmpty && manifest.Files.Count > 0;
        }
        catch
        {
            return false;
        }
    }

}
