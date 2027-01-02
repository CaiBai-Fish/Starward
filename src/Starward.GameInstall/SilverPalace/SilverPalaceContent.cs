using System.Globalization;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Starward.Core.SilverPalace;

namespace Starward.GameInstall.SilverPalace;

/// <summary>
/// 《白银之城》启动器模板内容（轮播图、公告、活动、资讯）。
/// 通过渠道对应的 launch-server 的 template/getCurrentVersionV2 获取模板 zip，读取其中的 manifest.json。
/// </summary>
public sealed class SilverPalaceContentClient
{
    private readonly HttpClient _http;
    private readonly SilverPalaceServer _server;
    private const string ServerPublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEQ8VBykKJbU402qE1GM6+3Z7D4P+PDhuzi9ibuJzpNXCtsThy+I4c5DQhzA9OkjWq3QU+4TFoXU3f4lluzsACPg==";
    private const string RequestSignatureKey = "dnMwVTlKbzFJejNUcEVmblRPUkhtN0Vo";
    private const string Service = "launch-server";
    private const string DefaultUdid = "00b5ee286d80b849cbf5dac7276cca5df64a";

    private static readonly SemaphoreSlim _cacheLock = new(1, 1);
    private static readonly Dictionary<string, (string Version, string Manifest)> _memoryCache = new(StringComparer.Ordinal);
    private static readonly object _diskLock = new();


    public SilverPalaceContentClient(HttpClient http, string gameBiz = SilverPalaceGame.ChinaGameBiz)
    {
        _http = http;
        _server = SilverPalaceGame.GetServer(gameBiz);
    }


    private static string DiskCachePath(string gameBiz) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Starward-N", "cache",
            $"silverpalace-template-{SilverPalaceGame.GetServer(gameBiz).IsGlobal switch { true => "global", false => "cn" }}.json");


    /// <summary>
    /// 尝试读取上次成功获取的模板 manifest（内存 → 磁盘），用于首屏立即渲染，不发起网络请求。
    /// </summary>
    public static string? TryReadCachedManifestJson(string gameBiz = SilverPalaceGame.ChinaGameBiz)
    {
        lock (_memoryCache)
        {
            if (_memoryCache.TryGetValue(gameBiz, out var cached))
            {
                return cached.Manifest;
            }
        }
        LoadDiskCache(gameBiz);
        lock (_memoryCache)
        {
            return _memoryCache.TryGetValue(gameBiz, out var cached) ? cached.Manifest : null;
        }
    }


    private static void LoadDiskCache(string gameBiz)
    {
        try
        {
            string path = DiskCachePath(gameBiz);
            if (!File.Exists(path))
            {
                return;
            }
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllBytes(path));
            string? version = doc.RootElement.TryGetProperty("templateVersion", out JsonElement v) ? v.GetString() : null;
            if (!string.IsNullOrWhiteSpace(version)
                && doc.RootElement.TryGetProperty("manifest", out JsonElement manifest)
                && manifest.ValueKind is JsonValueKind.Object
                && manifest.TryGetProperty("modules", out _))
            {
                lock (_memoryCache)
                {
                    _memoryCache[gameBiz] = (version, manifest.GetRawText());
                }
            }
        }
        catch
        {
            // 缓存损坏时忽略，后续网络刷新会覆盖。
        }
    }


    private static void SaveDiskCache(string gameBiz, string version, string manifestJson)
    {
        try
        {
            lock (_diskLock)
            {
                string path = DiskCachePath(gameBiz);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using JsonDocument doc = JsonDocument.Parse(manifestJson);
                byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new
                {
                    templateVersion = version,
                    manifest = doc.RootElement,
                });
                string temporary = path + ".tmp";
                File.WriteAllBytes(temporary, bytes);
                File.Move(temporary, path, overwrite: true);
            }
        }
        catch
        {
            // 写缓存失败不影响本次显示。
        }
    }


    /// <summary>
    /// 获取并返回当前模板的 manifest.json 文本，同一模板版本在进程内缓存。
    /// </summary>
    public async Task<string> GetTemplateManifestJsonAsync(CancellationToken cancellation)
    {
        string templateJson = await GetTemplateInfoJsonAsync(cancellation);
        using JsonDocument templateDoc = JsonDocument.Parse(templateJson);
        JsonElement root = templateDoc.RootElement;
        string version = root.GetProperty("templateVersion").GetString() ?? throw new InvalidDataException("Missing Silver Palace template version.");
        string cdnPath = root.GetProperty("cdnPath").GetString() ?? throw new InvalidDataException("Missing Silver Palace template URL.");
        if (!_memoryCache.ContainsKey(_server.GameBiz))
        {
            LoadDiskCache(_server.GameBiz);
        }
        if (_memoryCache.TryGetValue(_server.GameBiz, out var cached) && cached.Version == version)
        {
            return cached.Manifest;
        }
        await _cacheLock.WaitAsync(cancellation);
        try
        {
            if (_memoryCache.TryGetValue(_server.GameBiz, out cached) && cached.Version == version)
            {
                return cached.Manifest;
            }
            byte[] zipBytes = await _http.GetByteArrayAsync(cdnPath, cancellation);
            using ZipArchive zip = new(new MemoryStream(zipBytes), ZipArchiveMode.Read);
            ZipArchiveEntry? manifestEntry = zip.Entries.FirstOrDefault(x => x.Name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase));
            if (manifestEntry is null)
            {
                throw new InvalidDataException("Silver Palace template zip does not contain manifest.json.");
            }
            using Stream stream = manifestEntry.Open();
            using StreamReader reader = new(stream, Encoding.UTF8);
            string manifestJson = await reader.ReadToEndAsync(cancellation);
            using JsonDocument check = JsonDocument.Parse(manifestJson);
            if (!check.RootElement.TryGetProperty("modules", out _))
            {
                throw new InvalidDataException("Invalid Silver Palace template manifest.");
            }
            _memoryCache[_server.GameBiz] = (version, manifestJson);
            SaveDiskCache(_server.GameBiz, version, manifestJson);
            return manifestJson;
        }
        finally
        {
            _cacheLock.Release();
        }
    }


    private async Task<string> GetTemplateInfoJsonAsync(CancellationToken cancellation)
    {
        string endpoint = _server.LaunchServerBaseUrl.TrimEnd('/') + "/api/v2/template/getCurrentVersionV2";
        using var clientKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        using var serverKey = ECDiffieHellman.Create();
        serverKey.ImportSubjectPublicKeyInfo(Convert.FromBase64String(ServerPublicKey), out _);
        using var cipher = new AesGcm(clientKey.DeriveKeyFromHash(serverKey.PublicKey, HashAlgorithmName.SHA256), 16);
        byte[] plain = JsonSerializer.SerializeToUtf8Bytes(new
        {
            appId = "silver", clientIp = "127.0.0.1", launchPlatform = "official", udid = DefaultUdid,
        });
        byte[] body = new byte[12 + plain.Length + 16];
        RandomNumberGenerator.Fill(body.AsSpan(0, 12));
        cipher.Encrypt(body.AsSpan(0, 12), plain, body.AsSpan(12, plain.Length), body.AsSpan(^16));
        string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        string nonce = Guid.NewGuid().ToString();
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(Convert.ToBase64String(body), Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Lys-Client-Pub", Convert.ToBase64String(clientKey.ExportSubjectPublicKeyInfo()));
        request.Headers.Add("Lys-Sign", Sign(body, timestamp, nonce));
        request.Headers.Add("Lys-Timestamp", timestamp);
        request.Headers.Add("Lys-Nonce", nonce);
        request.Headers.Add("Lys-Service", Service);
        request.Headers.Add("lys-request-base64encoded", "true");
        request.Headers.Add("X-Launch-Version", _server.LauncherVersion);
        request.Headers.Add("sdk-udid", DefaultUdid);
        request.Headers.Add("sdk-launch-id", Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(DefaultUdid))));
        request.Headers.Add("sdk-launch-lang", _server.Language);
        using HttpResponseMessage response = await _http.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
        var envelope = await response.Content.ReadFromJsonAsync<LauncherEnvelope>(cancellationToken: cancellation);
        if (envelope is not { Code: 0, Data: not null })
        {
            throw new InvalidDataException($"Silver Palace template request failed ({envelope?.Code}).");
        }
        byte[] encrypted = Convert.FromBase64String(envelope.Data);
        if (encrypted.Length < 28)
        {
            throw new InvalidDataException("Invalid Silver Palace template response.");
        }
        if (response.Headers.TryGetValues("Lys-Sign", out var signatures)
            && !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(signatures.Single()),
                Encoding.ASCII.GetBytes(Sign(encrypted, timestamp, nonce))))
        {
            throw new InvalidDataException("Invalid Silver Palace template response signature.");
        }
        byte[] decoded = new byte[encrypted.Length - 28];
        cipher.Decrypt(encrypted.AsSpan(0, 12), encrypted.AsSpan(12, decoded.Length), encrypted.AsSpan(^16), decoded);
        return Encoding.UTF8.GetString(decoded);
    }


    private static string Sign(byte[] bytes, string timestamp, string nonce)
    {
        string digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
        byte[] message = Encoding.UTF8.GetBytes($"{timestamp}\n{nonce}\n{Service}\n{digest}");
        return Convert.ToHexStringLower(HMACSHA256.HashData(Convert.FromBase64String(RequestSignatureKey), message));
    }


    private sealed record LauncherEnvelope(int Code, string? Data);
}
