using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Starward.Core.SilverPalace;

namespace Starward.Helpers.SilverPalaceLaunch;

/// <summary>
/// 复现《白银之城》（Silver Palace）官方启动器与游戏本体之间的本地启动握手。
/// 游戏启动时会校验命令行 -Key 指向的共享内存中的 Ticket；直接启动会在数秒后退出。
/// 参数与流程参考社区逆向文档：https://github.com/WGecy/SilverPalaceQuickLaunch （MIT）。
/// </summary>
public sealed class SilverPalaceLaunchSession : IDisposable
{
    private const int SectionSize = 0x800;
    private const int MaxJsonBytes = 1535;
    private const string KeyBase64 = "dnMwVTlKbzFJejNUcEVmblRPUkhtN0Vo";
    private const string IvBase64 = "MWFPUkZnNXRDMkFUNU1CTQ==";
    private const string TicketTail = KeyBase64;

    private static readonly object _sync = new();
    private static readonly List<SilverPalaceLaunchSession> _sessions = new();

    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private bool _disposed;

    /// <summary>
    /// 传给游戏命令行的 -Key 参数值。
    /// </summary>
    public string KeyArgument { get; }

    private SilverPalaceLaunchSession(MemoryMappedFile file, MemoryMappedViewAccessor view, string keyArgument)
    {
        _file = file;
        _view = view;
        KeyArgument = keyArgument;
    }


    /// <summary>
    /// 根据游戏本体可执行文件路径创建启动会话，进程退出后自动释放。
    /// </summary>
    public static SilverPalaceLaunchSession Create(string exePath, string gameBiz = SilverPalaceGame.ChinaGameBiz)
    {
        SilverPalaceServer server = SilverPalaceGame.GetServer(gameBiz);
        string win64 = Path.GetDirectoryName(Path.GetFullPath(exePath)) ?? throw new ArgumentException("Invalid game exe path.", nameof(exePath));
        DirectoryInfo? dir = new DirectoryInfo(win64);
        // <root>\SilverPalace\Binaries\Win64 -> <root>
        string gameRoot = dir.Parent?.Parent?.Parent?.FullName ?? throw new InvalidOperationException("Unable to locate the Silver Palace game directory.");
        string sectionName = "SilverPalace_" + Guid.NewGuid().ToString("N");
        string deviceUdid = GetDeviceUdid();
        string ticket = string.Join('|', DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), TicketTail);
        string clickId = Guid.NewGuid().ToString("N");
        var payloadObject = new
        {
            InstallDir = gameRoot,
            Ticket = ticket,
            env = server.LaunchEnvironment,
            account = "",
            SubPlatform = "windows_release",
            TrackId = "",
            DeviceUDID = deviceUdid,
            IpcPipeName = "",
            ClickId = clickId,
            heEpicEnv = "",
        };
        var jsonOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(payloadObject, jsonOptions);
        if (json.Length > MaxJsonBytes)
        {
            throw new InvalidOperationException($"Silver Palace launch payload is too large ({json.Length} bytes, max {MaxJsonBytes}).");
        }
        byte[] payload = Encoding.ASCII.GetBytes(Encrypt(json));
        if (payload.Length > SectionSize)
        {
            throw new InvalidOperationException($"Silver Palace launch payload is too large ({payload.Length} bytes).");
        }
        MemoryMappedFile? file = null;
        MemoryMappedViewAccessor? view = null;
        try
        {
            file = MemoryMappedFile.CreateNew(sectionName, SectionSize);
            view = file.CreateViewAccessor(0, SectionSize);
            view.WriteArray(0, payload, 0, payload.Length);
            string keyArgument = Encrypt(Encoding.ASCII.GetBytes(sectionName));
            return new SilverPalaceLaunchSession(file, view, keyArgument);
        }
        catch
        {
            view?.Dispose();
            file?.Dispose();
            throw;
        }
    }


    /// <summary>
    /// 把会话生命周期绑定到游戏进程，进程退出或启动失败时释放共享内存。
    /// </summary>
    public void AttachToProcess(Process process)
    {
        lock (_sync)
        {
            _sessions.Add(this);
        }
        process.EnableRaisingEvents = true;
        process.Exited += (_, _) => Dispose();
        if (process.HasExited)
        {
            Dispose();
        }
    }


    private static string Encrypt(byte[] data)
    {
        using Aes aes = Aes.Create();
        aes.KeySize = 192;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = Convert.FromBase64String(KeyBase64);
        aes.IV = Convert.FromBase64String(IvBase64);
        using ICryptoTransform encryptor = aes.CreateEncryptor();
        return Convert.ToBase64String(encryptor.TransformFinalBlock(data, 0, data.Length));
    }


    private static string GetDeviceUdid()
    {
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Starward-N");
            string path = Path.Combine(folder, "silverpalace_device_udid");
            if (File.Exists(path))
            {
                string stored = File.ReadAllText(path).Trim().ToLowerInvariant();
                if (Regex.IsMatch(stored, "^[0-9a-f]{32}$"))
                {
                    return stored;
                }
            }
            string created = Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, created);
            return created;
        }
        catch
        {
            return Guid.NewGuid().ToString("N");
        }
    }


    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _sessions.Remove(this);
        }
        try { _view.Dispose(); } catch { }
        try { _file.Dispose(); } catch { }
    }
}
