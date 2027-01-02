using Starward.Setup.Core.Github;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Setup.Core;

public class ReleaseClient
{
    public const string RepositoryOwner = "CaiBai-Fish";

    public const string RepositoryName = "Starward";

    private const string Repository = RepositoryOwner + "/" + RepositoryName;

    private const string MetadataBranch = "update-release-metadata";

    private const string MetadataRawPrefix = $"https://raw.githubusercontent.com/{Repository}/{MetadataBranch}/";

    private const string ChangelogBranch = "changelog";

    private const string ChangelogRawUrl = $"https://raw.githubusercontent.com/{Repository}/{ChangelogBranch}/CHANGELOG.md";

    private const string ChangelogBranchApiUrl = $"https://api.github.com/repos/{Repository}/commits/{ChangelogBranch}";

    private static string GetJsDelivrChangelogUrl(string reference) => $"https://cdn.jsdelivr.net/gh/{Repository}@{reference}/CHANGELOG.md";

    public static Uri DefaultBaseAddress { get; set; } = new("https://api.github.com");


    private readonly HttpClient _httpClient;

    public ReleaseClient(HttpClient httpClient)
    {
        if (httpClient is null)
        {
            _httpClient = new HttpClient(new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                EnableMultipleHttp2Connections = true,
                EnableMultipleHttp3Connections = true,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            });
            _httpClient.DefaultRequestHeaders.Add("User-Agent", $"{Path.GetFileNameWithoutExtension(Environment.ProcessPath)}/*");
        }
        else
        {
            _httpClient = httpClient;
        }
        _httpClient.BaseAddress = DefaultBaseAddress;
    }


    public async Task<ReleaseInfo> GetLatestReleaseInfoAsync(bool isPrerelease, string currentVersion, CancellationToken cancellationToken = default)
    {
        string file = isPrerelease ? "release/latest-preview" : "release/latest";
        var info = await _httpClient.GetFromJsonAsync(MetadataRawPrefix + file, ReleaseJsonContext.Default.ReleaseInfo, cancellationToken).ConfigureAwait(false);
        return info ?? throw new NullReferenceException($"Cannot get release metadata from '{MetadataRawPrefix + file}'.");
    }


    public async Task<ReleaseInfoDetail> GetLatestReleaseInfoDetailAsync(bool isPrerelease, string currentVersion, Architecture arch, InstallType type, CancellationToken cancellationToken = default)
    {
        string file = isPrerelease ? "release/latest-preview" : "release/latest";
        var info = await _httpClient.GetFromJsonAsync(MetadataRawPrefix + file, ReleaseJsonContext.Default.ReleaseInfo, cancellationToken).ConfigureAwait(false);
        if (info is null)
        {
            throw new NullReferenceException($"Cannot get release metadata from '{MetadataRawPrefix + file}'.");
        }
        string key = $"{arch}-{type}".ToLower();
        if (info.Releases?.TryGetValue(key, out var value) ?? false)
        {
            if (value.PackageUrl?.Contains("starward-static.scighost.com", StringComparison.OrdinalIgnoreCase) == true)
            {
                // 上游元数据仍指向官方 OSS，Starward-N 不能据此自动更新。
                return NoUpdate(info.Version, arch, type);
            }
            return value;
        }
        return NoUpdate(info.Version, arch, type);
    }


    private static ReleaseInfoDetail NoUpdate(string version, Architecture arch, InstallType type)
    {
        return new ReleaseInfoDetail
        {
            Version = version,
            Architecture = arch,
            InstallType = type,
            DisableAutoUpdate = true,
        };
    }

    public async Task<ReleaseInfo> GetReleaseInfoAsync(string version, CancellationToken cancellationToken = default)
    {
        string url = $"{MetadataRawPrefix}release/version/{version}";
        var info = await _httpClient.GetFromJsonAsync(url, ReleaseJsonContext.Default.ReleaseInfo, cancellationToken).ConfigureAwait(false);
        return info ?? throw new NullReferenceException($"Cannot get json content from '{url}'.");
    }


    public async Task<string> GetChangelogAsync(CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;
        try
        {
            return await _httpClient.GetStringAsync(ChangelogRawUrl, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            lastError = ex;
        }
        // jsDelivr 的分支 URL 会缓存旧内容；先取 changelog 分支的最新 commit SHA，再用不可变 URL 请求。
        try
        {
            string commitJson = await _httpClient.GetStringAsync(ChangelogBranchApiUrl, cancellationToken).ConfigureAwait(false);
            using JsonDocument document = JsonDocument.Parse(commitJson);
            if (document.RootElement.TryGetProperty("sha", out JsonElement shaElement) && shaElement.GetString() is { Length: 40 } sha)
            {
                return await _httpClient.GetStringAsync(GetJsDelivrChangelogUrl(sha), cancellationToken).ConfigureAwait(false);
            }
            throw new InvalidOperationException("GitHub commit response did not contain a SHA.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            lastError = ex;
        }
        try
        {
            // 最后回退到分支 URL（可能命中 jsDelivr 旧缓存）。
            return await _httpClient.GetStringAsync(GetJsDelivrChangelogUrl(ChangelogBranch), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            lastError = ex;
        }
        throw new InvalidOperationException("Failed to load changelog.", lastError);
    }


    public async Task<ReleaseManifest> GetReleaseManifestAsync(string url, CancellationToken cancellationToken = default)
    {
        var manifest = await _httpClient.GetFromJsonAsync(url, ReleaseJsonContext.Default.ReleaseManifest, cancellationToken).ConfigureAwait(false);
        return manifest ?? throw new NullReferenceException($"Cannot get json content from '{url}'.");
    }



    #region Github



    public async Task<GithubRelease?> GetGithubLatestReleaseAsync(CancellationToken cancellationToken = default)
    {
        string url = $"https://api.github.com/repos/{Repository}/releases?page=1&per_page=1";
        var list = await _httpClient.GetFromJsonAsync(url, ReleaseJsonContext.Default.ListGithubRelease, cancellationToken).ConfigureAwait(false);
        return list?.FirstOrDefault();
    }



    public async Task<List<GithubRelease>> GetGithubReleaseAsync(int page, int perPage, CancellationToken cancellationToken = default)
    {
        string url = $"https://api.github.com/repos/{Repository}/releases?page={page}&per_page={perPage}";
        var list = await _httpClient.GetFromJsonAsync(url, ReleaseJsonContext.Default.ListGithubRelease, cancellationToken).ConfigureAwait(false);
        return list ?? new List<GithubRelease>();
    }



    public async Task<GithubRelease?> GetGithubReleaseAsync(string tag, CancellationToken cancellationToken = default)
    {
        string url = $"https://api.github.com/repos/{Repository}/releases/tags/{tag}";
        return await _httpClient.GetFromJsonAsync(url, ReleaseJsonContext.Default.GithubRelease, cancellationToken).ConfigureAwait(false);
    }


    public async Task<string> RenderGithubMarkdownAsync(string markdown, CancellationToken cancellationToken = default)
    {
        const string url = "https://api.github.com/markdown";
        var request = new GithubMarkdownRequest
        {
            Text = markdown,
            Mode = "gfm",
            Context = Repository,
        };
        var content = new StringContent(JsonSerializer.Serialize(request, ReleaseJsonContext.Default.GithubMarkdownRequest), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }



    #endregion


}
