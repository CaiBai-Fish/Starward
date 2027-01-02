using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using Starward.Core.HoYoPlay;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GamePlugin;

public enum EndfieldDlssCheckStatus
{
    Ok,
    Warning,
    Error,
}

public sealed class EndfieldDlssCheck
{
    public string Name { get; init; } = "";

    public string Detail { get; init; } = "";

    public EndfieldDlssCheckStatus Status { get; init; }

    public string DisplayText => $"{(Status switch { EndfieldDlssCheckStatus.Ok => "✓", EndfieldDlssCheckStatus.Warning => "⚠", _ => "✕" })} {Name}：{Detail}";
}

public sealed class EndfieldDlssRelease
{
    public string Tag { get; init; } = "";

    public string Name { get; init; } = "";

    public string? PackageVersion { get; init; }

    public string AssetName { get; init; } = "";

    public string DownloadUrl { get; init; } = "";

    public string Sha256 { get; init; } = "";

    public long Size { get; init; }

    public DateTimeOffset? PublishedAt { get; init; }
}

public enum EndfieldDlssStage
{
    Downloading,
    Verifying,
    Extracting,
    Installing,
}

public sealed class EndfieldDlssProgress
{
    public EndfieldDlssStage Stage { get; init; }

    public double Percent { get; init; }

    public long Current { get; init; }

    public long Total { get; init; }
}

public sealed class EndfieldDlssStatus
{
    public EndfieldDlssRelease Release { get; init; } = new();

    public bool PluginInstalled { get; init; }

    public bool HasGenericAddon { get; init; }

    public bool HasMfgAddon { get; init; }

    public bool HasBridge { get; init; }

    public string? InstalledVersion { get; init; }

    public bool IsUpToDate { get; init; }

    public string? ReShadeVersion { get; init; }

    public bool ReShadeCompatible => EndfieldDlssPluginService.IsReShade68(ReShadeVersion);

    public bool VulkanLayerEnabled { get; init; }

    public bool IsGameRunning { get; init; }

    public List<EndfieldDlssCheck> Checks { get; init; } = [];
}

public sealed class EndfieldDlssInstallResult
{
    public string Version { get; init; } = "";

    public string Tag { get; init; } = "";
}

/// <summary>
/// 终末地第三方 DLSS 5（NR）与 MFG Unlock 插件管理：状态检测、下载校验、安装/更新与卸载。
/// </summary>
public sealed class EndfieldDlssPluginService
{
    private const string Repository = "Yukikaze20170315/endfield-dlss5-vulkan-plugin";

    private const string LatestReleaseApi = $"https://api.github.com/repos/{Repository}/releases/latest";

    public const string ReShadeDownloadUrl = "https://reshade.me/downloads/ReShade_Setup_6.8.0_Addon.exe";

    public const string ReShadeVersion = "6.8.0";

    public const string MinimumDriverVersionText = "615.00";

    private static readonly Version MinimumDriverVersion = new(615, 0);

    private static readonly Regex SupportedGpuRegex = new(@"\bRTX\s*(?:20|30|40|50)\d{2}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);


    private static readonly EndfieldDlssRelease BuiltInRelease = new()
    {
        Tag = "unified-20261107m",
        Name = "unified-20261107m",
        PackageVersion = "unified2m-20261107",
        AssetName = "unified-20261107m-candidate.zip",
        DownloadUrl = $"https://github.com/{Repository}/releases/download/unified-20261107m/unified-20261107m-candidate.zip",
        Sha256 = "947eb1a5cce0a5158359f12b75e8dd614c453e99333a176720ffbd3492036248",
        Size = 280418774,
        PublishedAt = new DateTimeOffset(2026, 11, 10, 15, 50, 15, TimeSpan.Zero),
    };


    private static readonly HttpClient Http = CreateHttpClient();

    private readonly ILogger<EndfieldDlssPluginService> _logger = AppConfig.GetLogger<EndfieldDlssPluginService>();


    private static string CacheDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Starward-N", "cache", "endfield-dlss5");


    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(20),
        })
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Starward-N");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }


    public static bool IsReShade68(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return false;
        }
        if (Version.TryParse(version.Trim(), out Version? parsed))
        {
            return parsed.Major == 6 && parsed.Minor == 8;
        }
        return version.TrimStart().StartsWith("6.8", StringComparison.Ordinal);
    }


    /// <summary>
    /// 查询 GitHub 最新 Release；失败时回退到内置的已知版本。
    /// </summary>
    public async Task<EndfieldDlssRelease> GetLatestReleaseAsync(CancellationToken cancellation = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            using HttpResponseMessage response = await Http.GetAsync(LatestReleaseApi, timeout.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using Stream stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token).ConfigureAwait(false);
            JsonElement root = document.RootElement;
            string tag = root.TryGetProperty("tag_name", out JsonElement tagElement) ? tagElement.GetString() ?? "" : "";
            string name = root.TryGetProperty("name", out JsonElement nameElement) ? nameElement.GetString() ?? tag : tag;
            DateTimeOffset? published = root.TryGetProperty("published_at", out JsonElement publishedElement)
                && DateTimeOffset.TryParse(publishedElement.GetString(), out DateTimeOffset publishedValue) ? publishedValue : null;
            if (!string.IsNullOrWhiteSpace(tag) && root.TryGetProperty("assets", out JsonElement assets))
            {
                foreach (JsonElement asset in assets.EnumerateArray())
                {
                    string assetName = asset.TryGetProperty("name", out JsonElement assetNameElement) ? assetNameElement.GetString() ?? "" : "";
                    if (!assetName.EndsWith("-candidate.zip", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string? digest = asset.TryGetProperty("digest", out JsonElement digestElement) ? digestElement.GetString() : null;
                    string? url = asset.TryGetProperty("browser_download_url", out JsonElement urlElement) ? urlElement.GetString() : null;
                    long size = asset.TryGetProperty("size", out JsonElement sizeElement) && sizeElement.TryGetInt64(out long parsedSize) ? parsedSize : 0;
                    if (digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string sha256 = digest[7..].Trim().ToLowerInvariant();
                    if (sha256.Length != 64 || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps
                        || !(uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }
                    return new EndfieldDlssRelease
                    {
                        Tag = tag,
                        Name = name,
                        PackageVersion = tag == BuiltInRelease.Tag ? BuiltInRelease.PackageVersion : null,
                        AssetName = assetName,
                        DownloadUrl = uri.AbsoluteUri,
                        Sha256 = sha256,
                        Size = size,
                        PublishedAt = published,
                    };
                }
            }
            _logger.LogInformation("Latest Endfield DLSS plugin release has no usable candidate zip, using built-in release");
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            _logger.LogInformation("Query latest Endfield DLSS plugin release timed out, using built-in release");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "Query latest Endfield DLSS plugin release failed, using built-in release");
        }
        return BuiltInRelease;
    }


    public async Task<EndfieldDlssStatus> GetStatusAsync(string installPath, GameId gameId, EndfieldDlssRelease? release = null, CancellationToken cancellation = default)
    {
        release ??= await GetLatestReleaseAsync(cancellation).ConfigureAwait(false);
        bool hasGeneric = File.Exists(Path.Join(installPath, "renodx-dlss5.addon64"));
        bool hasMfg = File.Exists(Path.Join(installPath, "renodx-mfgunlock.addon64"));
        bool hasBridge = File.Exists(Path.Join(installPath, "dlss5-bridge.addon64"));
        bool hasRuntime = Directory.Exists(Path.Join(installPath, "dlss5"));
        bool hasManifest = File.Exists(Path.Join(installPath, "release-manifest.json"));
        bool installed = hasGeneric || hasMfg || hasBridge || hasRuntime || hasManifest;
        string? installedVersion = ReadManifestVersion(installPath);
        string? markerTag = ReadMarkerTag(installPath);
        bool upToDate = installed && ((release.PackageVersion is not null && installedVersion == release.PackageVersion)
            || (markerTag is not null && markerTag == release.Tag));
        string? reShadeVersion = DetectReShadeVersion(installPath);
        (string? layerPath, int? layerValue) = GetVulkanLayer();
        bool gameRunning = IsGameRunning();
        List<EndfieldDlssCheck> checks =
        [
            BuildLaunchModeCheck(gameId),
            BuildHagsCheck(),
            await BuildGpuCheckAsync(cancellation).ConfigureAwait(false),
            BuildReShadeCheck(reShadeVersion),
            BuildVulkanLayerCheck(layerPath, layerValue),
            new EndfieldDlssCheck
            {
                Name = Lang.EndfieldDlss_Check_Game,
                Detail = gameRunning ? Lang.EndfieldDlss_Check_GameRunning : Lang.EndfieldDlss_Check_GameClosed,
                Status = gameRunning ? EndfieldDlssCheckStatus.Error : EndfieldDlssCheckStatus.Ok,
            },
        ];
        return new EndfieldDlssStatus
        {
            Release = release,
            PluginInstalled = installed,
            HasGenericAddon = hasGeneric,
            HasMfgAddon = hasMfg,
            HasBridge = hasBridge,
            InstalledVersion = installedVersion,
            IsUpToDate = upToDate,
            ReShadeVersion = reShadeVersion,
            VulkanLayerEnabled = layerPath is not null && layerValue == 0,
            IsGameRunning = gameRunning,
            Checks = checks,
        };
    }


    private static EndfieldDlssCheck BuildLaunchModeCheck(GameId gameId)
    {
        bool dx11 = AppConfig.GetEnableDX11(gameId) is true;
        return new EndfieldDlssCheck
        {
            Name = Lang.EndfieldDlss_Check_LaunchMode,
            Detail = dx11 ? Lang.EndfieldDlss_Check_DX11On : Lang.EndfieldDlss_Check_VulkanOk,
            Status = dx11 ? EndfieldDlssCheckStatus.Error : EndfieldDlssCheckStatus.Ok,
        };
    }


    private static EndfieldDlssCheck BuildHagsCheck()
    {
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers");
            if (key?.GetValue("HwSchMode") is int mode)
            {
                if (mode == 2)
                {
                    return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_Hags, Detail = Lang.EndfieldDlss_Check_HagsOn, Status = EndfieldDlssCheckStatus.Ok };
                }
                if (mode == 1)
                {
                    return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_Hags, Detail = Lang.EndfieldDlss_Check_HagsOff, Status = EndfieldDlssCheckStatus.Warning };
                }
            }
        }
        catch { }
        return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_Hags, Detail = Lang.EndfieldDlss_Check_HagsUnknown, Status = EndfieldDlssCheckStatus.Warning };
    }


    private static async Task<EndfieldDlssCheck> BuildGpuCheckAsync(CancellationToken cancellation)
    {
        (string? name, Version? driver) = await GetNvidiaInfoAsync(cancellation).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(name) && driver is null)
        {
            return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_Gpu, Detail = Lang.EndfieldDlss_Check_GpuUnknown, Status = EndfieldDlssCheckStatus.Warning };
        }
        string gpuName = string.IsNullOrWhiteSpace(name) ? "NVIDIA GPU" : name;
        if (driver is not null && driver < MinimumDriverVersion)
        {
            return new EndfieldDlssCheck
            {
                Name = Lang.EndfieldDlss_Check_Gpu,
                Detail = string.Format(Lang.EndfieldDlss_Check_DriverOld, gpuName, driver.ToString(2)),
                Status = EndfieldDlssCheckStatus.Warning,
            };
        }
        if (!string.IsNullOrWhiteSpace(name) && !SupportedGpuRegex.IsMatch(name))
        {
            return new EndfieldDlssCheck
            {
                Name = Lang.EndfieldDlss_Check_Gpu,
                Detail = string.Format(Lang.EndfieldDlss_Check_GpuUnsupported, gpuName),
                Status = EndfieldDlssCheckStatus.Warning,
            };
        }
        if (name is null || driver is null)
        {
            return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_Gpu, Detail = Lang.EndfieldDlss_Check_GpuUnknown, Status = EndfieldDlssCheckStatus.Warning };
        }
        return new EndfieldDlssCheck
        {
            Name = Lang.EndfieldDlss_Check_Gpu,
            Detail = string.Format(Lang.EndfieldDlss_Check_GpuOk, name, driver.ToString(2)),
            Status = EndfieldDlssCheckStatus.Ok,
        };
    }


    private static async Task<(string? Name, Version? Driver)> GetNvidiaInfoAsync(CancellationToken cancellation)
    {
        try
        {
            string nvidiaSmi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
            if (File.Exists(nvidiaSmi))
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = nvidiaSmi,
                        Arguments = "--query-gpu=name,driver_version --format=csv,noheader,nounits",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    },
                };
                if (process.Start())
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                    timeout.CancelAfter(TimeSpan.FromSeconds(8));
                    string line = await process.StandardOutput.ReadLineAsync(timeout.Token).ConfigureAwait(false) ?? "";
                    try
                    {
                        await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        try { if (!process.HasExited) { process.Kill(true); } } catch { }
                    }
                    string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
                    if (parts.Length >= 2 && Version.TryParse(parts[1], out Version? version))
                    {
                        return (parts[0], new Version(version.Major, version.Minor));
                    }
                }
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            throw;
        }
        catch { }
        try
        {
            GPUInfo? gpu = GPUInfoHelper.GetGPUInfos().FirstOrDefault(x =>
                x.Name?.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) == true
                || x.Name?.Contains("GeForce", StringComparison.OrdinalIgnoreCase) == true
                || x.Name?.Contains("RTX", StringComparison.OrdinalIgnoreCase) == true);
            if (gpu is not null)
            {
                return (gpu.Name, TryParseNvidiaDriverVersion(gpu.DriverVersion));
            }
        }
        catch { }
        return (null, null);
    }


    private static Version? TryParseNvidiaDriverVersion(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || !Version.TryParse(raw.Trim(), out Version? version))
        {
            return null;
        }
        if (version.Major <= 40 && version.Build > 0)
        {
            // Windows 驱动版本形如 32.0.15.6636，末 5 位 56636 对应 NVIDIA 566.36
            string digits = $"{version.Build}{Math.Max(version.Revision, 0):D4}";
            if (digits.Length >= 5 && int.TryParse(digits[^5..], out int number))
            {
                return new Version(number / 100, number % 100);
            }
        }
        return new Version(version.Major, version.Minor);
    }


    private static string? DetectReShadeVersion(string installPath)
    {
        string[] candidates = ["ReShade64.dll", "ReShade32.dll", "ReShade.dll", "dxgi.dll", "d3d11.dll", "d3d10.dll", "d3d9.dll", "opengl32.dll", "vulkan-1.dll"];
        foreach (string name in candidates)
        {
            string file = Path.Join(installPath, name);
            if (!File.Exists(file))
            {
                continue;
            }
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(file);
                bool isReShade = name.StartsWith("ReShade", StringComparison.OrdinalIgnoreCase)
                    || (info.ProductName?.Contains("ReShade", StringComparison.OrdinalIgnoreCase) ?? false)
                    || (info.FileDescription?.Contains("ReShade", StringComparison.OrdinalIgnoreCase) ?? false);
                if (!isReShade)
                {
                    continue;
                }
                string? version = !string.IsNullOrWhiteSpace(info.ProductVersion) ? info.ProductVersion : info.FileVersion;
                if (string.IsNullOrWhiteSpace(version))
                {
                    return "6.8.0";
                }
                version = version.Trim();
                int cut = version.IndexOfAny(new[] { '+', ' ', '-' });
                if (cut > 0)
                {
                    version = version[..cut];
                }
                if (Version.TryParse(version, out Version? parsed))
                {
                    return $"{parsed.Major}.{parsed.Minor}.{Math.Max(parsed.Build, 0)}";
                }
                return version;
            }
            catch { }
        }
        return null;
    }


    private static (string? Path, int? Value) GetVulkanLayer()
    {
        RegistryHive[] hives = [RegistryHive.LocalMachine, RegistryHive.CurrentUser];
        RegistryView[] views = [RegistryView.Registry64, RegistryView.Registry32];
        foreach (RegistryHive hive in hives)
        {
            foreach (RegistryView view in views)
            {
                try
                {
                    using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using RegistryKey? key = baseKey.OpenSubKey(@"SOFTWARE\Khronos\Vulkan\ImplicitLayers");
                    if (key is null)
                    {
                        continue;
                    }
                    foreach (string name in key.GetValueNames())
                    {
                        bool isReShade = Path.GetFileName(name).StartsWith("ReShade", StringComparison.OrdinalIgnoreCase);
                        if (!isReShade && File.Exists(name))
                        {
                            try
                            {
                                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(name));
                                isReShade = document.RootElement.TryGetProperty("layer", out JsonElement layer)
                                    && layer.TryGetProperty("name", out JsonElement layerName)
                                    && string.Equals(layerName.GetString(), "VK_LAYER_reshade", StringComparison.OrdinalIgnoreCase);
                            }
                            catch { }
                        }
                        if (!isReShade)
                        {
                            continue;
                        }
                        object? raw = key.GetValue(name);
                        int value = raw switch
                        {
                            int i => i,
                            uint u => unchecked((int)u),
                            _ => 0,
                        };
                        return (name, value);
                    }
                }
                catch { }
            }
        }
        return (null, null);
    }


    private static EndfieldDlssCheck BuildReShadeCheck(string? reShadeVersion)
    {
        if (string.IsNullOrWhiteSpace(reShadeVersion))
        {
            return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_ReShade, Detail = Lang.EndfieldDlss_Check_ReShadeMissing, Status = EndfieldDlssCheckStatus.Error };
        }
        if (IsReShade68(reShadeVersion))
        {
            return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_ReShade, Detail = Lang.EndfieldDlss_Check_ReShadeOk, Status = EndfieldDlssCheckStatus.Ok };
        }
        return new EndfieldDlssCheck
        {
            Name = Lang.EndfieldDlss_Check_ReShade,
            Detail = string.Format(Lang.EndfieldDlss_Check_ReShadeWrong, reShadeVersion),
            Status = EndfieldDlssCheckStatus.Error,
        };
    }


    private static EndfieldDlssCheck BuildVulkanLayerCheck(string? layerPath, int? layerValue)
    {
        if (layerPath is null)
        {
            return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_VulkanLayer, Detail = Lang.EndfieldDlss_Check_VulkanLayerMissing, Status = EndfieldDlssCheckStatus.Warning };
        }
        if (layerValue == 0)
        {
            return new EndfieldDlssCheck { Name = Lang.EndfieldDlss_Check_VulkanLayer, Detail = Lang.EndfieldDlss_Check_VulkanLayerOk, Status = EndfieldDlssCheckStatus.Ok };
        }
        return new EndfieldDlssCheck
        {
            Name = Lang.EndfieldDlss_Check_VulkanLayer,
            Detail = string.Format(Lang.EndfieldDlss_Check_VulkanLayerDisabled, layerValue ?? 0),
            Status = EndfieldDlssCheckStatus.Error,
        };
    }


    private static bool IsGameRunning()
    {
        try
        {
            return Process.GetProcessesByName("Endfield").Length > 0;
        }
        catch
        {
            return false;
        }
    }


    private static string? ReadManifestVersion(string installPath)
    {
        try
        {
            string path = Path.Combine(installPath, "release-manifest.json");
            if (!File.Exists(path))
            {
                return null;
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.TryGetProperty("version", out JsonElement version) ? version.GetString() : null;
        }
        catch
        {
            return null;
        }
    }


    private static string MarkerPath(string installPath)
    {
        string normalized = Path.GetFullPath(installPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToLowerInvariant();
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
        return Path.Combine(CacheDirectory, "installed-" + hash + ".json");
    }


    private static string? ReadMarkerTag(string installPath)
    {
        try
        {
            string path = MarkerPath(installPath);
            if (!File.Exists(path))
            {
                return null;
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.TryGetProperty("tag", out JsonElement tag) ? tag.GetString() : null;
        }
        catch
        {
            return null;
        }
    }


    private static void SaveMarkerTag(string installPath, string tag, string version)
    {
        try
        {
            Directory.CreateDirectory(CacheDirectory);
            File.WriteAllText(MarkerPath(installPath), JsonSerializer.Serialize(new { tag, version, installedAt = DateTimeOffset.Now }));
        }
        catch { }
    }


    private static void DeleteMarker(string installPath)
    {
        try
        {
            string path = MarkerPath(installPath);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch { }
    }


    private static async Task<bool> VerifyFileSha256Async(string path, string expectedSha256, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256))
        {
            return false;
        }
        string actual = await ComputeSha256Async(path, cancellation).ConfigureAwait(false);
        return string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase);
    }


    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellation)
    {
        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, true);
        byte[] hash = await SHA256.HashDataAsync(stream, cancellation).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }


    private static async Task<string> EnsurePackageAsync(EndfieldDlssRelease release, IProgress<EndfieldDlssProgress>? progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(CacheDirectory);
        string zipPath = Path.Combine(CacheDirectory, release.AssetName);
        if (File.Exists(zipPath) && new FileInfo(zipPath).Length == release.Size
            && await VerifyFileSha256Async(zipPath, release.Sha256, cancellation).ConfigureAwait(false))
        {
            return zipPath;
        }
        string partPath = zipPath + ".part";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, release.DownloadUrl);
            using HttpResponseMessage response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            long total = response.Content.Headers.ContentLength ?? release.Size;
            if (total <= 0)
            {
                total = release.Size;
            }
            await using (Stream input = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false))
            await using (FileStream output = new(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
            {
                byte[] buffer = new byte[81920];
                long current = 0;
                long lastPercent = -1;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellation).ConfigureAwait(false)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellation).ConfigureAwait(false);
                    current += read;
                    long percent = total > 0 ? Math.Min(100, current * 100 / total) : 0;
                    if (percent != lastPercent)
                    {
                        lastPercent = percent;
                        progress?.Report(new EndfieldDlssProgress { Stage = EndfieldDlssStage.Downloading, Current = current, Total = total, Percent = percent });
                    }
                }
                await output.FlushAsync(cancellation).ConfigureAwait(false);
            }
            if (!await VerifyFileSha256Async(partPath, release.Sha256, cancellation).ConfigureAwait(false))
            {
                throw new InvalidDataException("SHA-256 checksum mismatch.");
            }
            File.Move(partPath, zipPath, true);
            return zipPath;
        }
        catch
        {
            try { if (File.Exists(partPath)) { File.Delete(partPath); } } catch { }
            throw;
        }
    }


    /// <summary>
    /// 下载、校验并安装（或更新）插件包到游戏目录；更新时保留已有的用户设置文件。
    /// </summary>
    public async Task<EndfieldDlssInstallResult> InstallAsync(string installPath, EndfieldDlssRelease release, IProgress<EndfieldDlssProgress>? progress = null, CancellationToken cancellation = default)
    {
        if (string.IsNullOrWhiteSpace(installPath) || !Directory.Exists(installPath))
        {
            throw new DirectoryNotFoundException(Lang.EndfieldDlss_NoInstallPath);
        }
        if (IsGameRunning())
        {
            throw new InvalidOperationException(Lang.EndfieldDlss_GameRunning);
        }
        string root = Path.GetFullPath(installPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        progress?.Report(new EndfieldDlssProgress { Stage = EndfieldDlssStage.Downloading, Percent = 0, Total = release.Size });
        string zipPath = await EnsurePackageAsync(release, progress, cancellation).ConfigureAwait(false);
        progress?.Report(new EndfieldDlssProgress { Stage = EndfieldDlssStage.Verifying, Percent = 0 });
        string extractDirectory = Path.Combine(CacheDirectory, "extract-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(extractDirectory);
        try
        {
            string extractRoot = Path.GetFullPath(extractDirectory) + Path.DirectorySeparatorChar;
            string manifestVersion;
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                List<ZipArchiveEntry> entries = archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();
                int index = 0;
                foreach (ZipArchiveEntry entry in entries)
                {
                    cancellation.ThrowIfCancellationRequested();
                    string destination = Path.GetFullPath(Path.Combine(extractDirectory, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                    if (!destination.StartsWith(extractRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException($"Invalid zip entry: {entry.FullName}");
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    await using (Stream input = entry.Open())
                    await using (FileStream output = new(destination, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                    {
                        await input.CopyToAsync(output, cancellation).ConfigureAwait(false);
                    }
                    index++;
                    progress?.Report(new EndfieldDlssProgress { Stage = EndfieldDlssStage.Extracting, Percent = entries.Count == 0 ? 0 : index * 100d / entries.Count });
                }
            }
            string manifestPath = Path.Combine(extractDirectory, "release-manifest.json");
            if (!File.Exists(manifestPath))
            {
                throw new InvalidDataException("release-manifest.json not found in package.");
            }
            using (JsonDocument manifest = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath, cancellation).ConfigureAwait(false)))
            {
                manifestVersion = manifest.RootElement.TryGetProperty("version", out JsonElement versionElement) ? versionElement.GetString() ?? "" : "";
                if (manifest.RootElement.TryGetProperty("files", out JsonElement filesElement))
                {
                    foreach (JsonElement file in filesElement.EnumerateArray())
                    {
                        cancellation.ThrowIfCancellationRequested();
                        string relativePath = file.TryGetProperty("path", out JsonElement pathElement) ? pathElement.GetString() ?? "" : "";
                        string expectedSha = file.TryGetProperty("sha256", out JsonElement shaElement) ? shaElement.GetString() ?? "" : "";
                        long expectedSize = file.TryGetProperty("size", out JsonElement sizeElement) && sizeElement.TryGetInt64(out long parsedSize) ? parsedSize : -1;
                        string fullPath = Path.GetFullPath(Path.Combine(extractDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar)));
                        if (!fullPath.StartsWith(extractRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
                        {
                            throw new InvalidDataException($"Package file missing: {relativePath}");
                        }
                        if (expectedSize >= 0 && new FileInfo(fullPath).Length != expectedSize)
                        {
                            throw new InvalidDataException($"Package file size mismatch: {relativePath}");
                        }
                        if (!await VerifyFileSha256Async(fullPath, expectedSha, cancellation).ConfigureAwait(false))
                        {
                            throw new InvalidDataException($"Package file hash mismatch: {relativePath}");
                        }
                    }
                }
            }
            progress?.Report(new EndfieldDlssProgress { Stage = EndfieldDlssStage.Installing, Percent = 0 });
            string[] preservedNames = ["ReShade.ini", "ReShadePreset.ini", "DLSS 5.ini", "vk-present-adapter.ini", "dlss5-bridge.cfg"];
            Dictionary<string, byte[]> preserved = [];
            foreach (string name in preservedNames)
            {
                string path = Path.Combine(root, name);
                if (File.Exists(path))
                {
                    preserved[name] = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(false);
                }
            }
            List<string> files = Directory.EnumerateFiles(extractDirectory, "*", SearchOption.AllDirectories).ToList();
            int copied = 0;
            foreach (string source in files)
            {
                cancellation.ThrowIfCancellationRequested();
                string relative = Path.GetRelativePath(extractDirectory, source);
                string destination = Path.Combine(root, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(source, destination, true);
                copied++;
                progress?.Report(new EndfieldDlssProgress { Stage = EndfieldDlssStage.Installing, Percent = files.Count == 0 ? 0 : copied * 100d / files.Count });
            }
            foreach (KeyValuePair<string, byte[]> item in preserved)
            {
                await File.WriteAllBytesAsync(Path.Combine(root, item.Key), item.Value, cancellation).ConfigureAwait(false);
            }
            SaveMarkerTag(installPath, release.Tag, manifestVersion);
            _logger.LogInformation("Endfield DLSS plugin installed: tag={tag}, version={version}, path={path}", release.Tag, manifestVersion, root);
            return new EndfieldDlssInstallResult { Version = manifestVersion, Tag = release.Tag };
        }
        finally
        {
            try { if (Directory.Exists(extractDirectory)) { Directory.Delete(extractDirectory, true); } } catch { }
        }
    }


    /// <summary>
    /// 调用插件包自带的卸载脚本（-Action Uninstall），通过标准输入确认 Y。
    /// 返回退出码与输出；退出码 9 表示驱动设置或 Windows 显存预算未完全还原。
    /// </summary>
    public async Task<(int ExitCode, string Output)> UninstallAsync(string installPath, CancellationToken cancellation = default)
    {
        if (IsGameRunning())
        {
            throw new InvalidOperationException(Lang.EndfieldDlss_GameRunning);
        }
        string script = Path.Combine(installPath, "DLSS5-Clean-Recovery.ps1");
        if (!File.Exists(script))
        {
            throw new FileNotFoundException("DLSS5-Clean-Recovery.ps1 not found.", script);
        }
        string powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
        var startInfo = new ProcessStartInfo
        {
            FileName = powershell,
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\" -Action Uninstall -Game \"{installPath.TrimEnd('\\')}\"",
            WorkingDirectory = installPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start the uninstall script.");
        }
        using CancellationTokenRegistration registration = cancellation.Register(() =>
        {
            try { if (!process.HasExited) { process.Kill(true); } } catch { }
        });
        try
        {
            await process.StandardInput.WriteLineAsync("Y").ConfigureAwait(false);
            await process.StandardInput.WriteLineAsync().ConfigureAwait(false);
            await process.StandardInput.WriteLineAsync().ConfigureAwait(false);
            await process.StandardInput.FlushAsync().ConfigureAwait(false);
            process.StandardInput.Close();
        }
        catch { }
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync(cancellation).ConfigureAwait(false);
        string output = (await stdoutTask.ConfigureAwait(false)) + Environment.NewLine + (await stderrTask.ConfigureAwait(false));
        if (process.ExitCode == 0)
        {
            DeleteMarker(installPath);
        }
        _logger.LogInformation("Endfield DLSS plugin uninstall exit code {code}", process.ExitCode);
        return (process.ExitCode, output);
    }

}
