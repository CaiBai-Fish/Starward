using System.Security.Cryptography;
using System.Text;

namespace Starward.Core.Hypergryph;

/// <summary>
/// 读取鹰角官方启动器安装的游戏配置（config.ini）。
/// 该文件为 AES-256-CBC 加密，解密后为明文 INI，包含 version、entry、appcode 等字段。
/// </summary>
public static class HypergryphConfig
{

    // 与官方启动器一致的 AES-256-CBC 密钥与 IV
    private static readonly byte[] AesKey =
    [
        0xC0, 0xF3, 0x0E, 0x1C, 0xE7, 0x63, 0xBB, 0xC2, 0x1C, 0xC3, 0x55, 0xA3, 0x43, 0x03, 0xAC, 0x50,
        0x39, 0x94, 0x44, 0xBF, 0xF6, 0x8C, 0x4A, 0x22, 0xAF, 0x39, 0x8C, 0x0A, 0x16, 0x6E, 0xE1, 0x43,
    ];

    private static readonly byte[] AesIv =
    [
        0x33, 0x46, 0x78, 0x61, 0x19, 0x27, 0x50, 0x64, 0x95, 0x01, 0x93, 0x72, 0x64, 0x60, 0x84, 0x00,
    ];


    /// <summary>
    /// 读取安装目录 config.ini 中的游戏版本，读取失败返回 null。
    /// </summary>
    public static string? ReadVersion(string? installPath)
    {
        if (string.IsNullOrWhiteSpace(installPath))
        {
            return null;
        }
        string path = Path.Combine(installPath, "config.ini");
        if (!File.Exists(path))
        {
            return null;
        }
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            using Aes aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = AesIv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using ICryptoTransform decryptor = aes.CreateDecryptor();
            string text = Encoding.UTF8.GetString(decryptor.TransformFinalBlock(bytes, 0, bytes.Length));
            foreach (string line in text.Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("version=", StringComparison.OrdinalIgnoreCase))
                {
                    string version = trimmed["version=".Length..].Trim();
                    return string.IsNullOrWhiteSpace(version) ? null : version;
                }
            }
        }
        catch
        {
        }
        return null;
    }

}
