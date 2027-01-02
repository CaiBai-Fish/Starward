using Starward.Core;
using Starward.Features.GameLauncher;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Starward.Features.Screenshot;

/// <summary>
/// NVIDIA Overlay 图库的目录读取与游戏目录匹配。
/// Overlay 的图库设置保存在 GallerySettings.json，图库下按游戏名分目录存放截图与录屏。
/// </summary>
internal static class NvidiaOverlayGallery
{

    private static readonly string SettingsFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NVIDIA Corporation", "NVIDIA Overlay", "GallerySettings.json");


    /// <summary>
    /// NVIDIA Overlay 图库设置文件路径。
    /// </summary>
    public static string SettingsPath => SettingsFilePath;


    /// <summary>
    /// 读取 GallerySettings.json 中记录的图库根目录，文件不存在、字段缺失或目录失效时返回 null。
    /// </summary>
    public static string? GetGalleryRoot()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return null;
            }
            using FileStream stream = File.OpenRead(SettingsFilePath);
            using JsonDocument document = JsonDocument.Parse(stream);
            if (document.RootElement.TryGetProperty("settings", out JsonElement settings)
                && settings.TryGetProperty("currentDirectoryV2", out JsonElement directory)
                && directory.ValueKind is JsonValueKind.String)
            {
                string? root = directory.GetString();
                if (!string.IsNullOrWhiteSpace(root) && Directory.Exists(root))
                {
                    return Path.GetFullPath(root);
                }
            }
        }
        catch { }
        return null;
    }


    /// <summary>
    /// 在图库根目录下查找当前游戏的目录。
    /// 目录名可能带有多余空格（如 "Arknights  Endfield"），比较前会移除所有空白并忽略大小写。
    /// 优先精确匹配，其次前缀匹配，最后包含匹配；返回全部命中的目录。
    /// </summary>
    public static IReadOnlyList<string> FindGameFolders(string galleryRoot, GameBiz gameBiz)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(galleryRoot) || !Directory.Exists(galleryRoot))
            {
                return [];
            }
            string[] names = GetGameNames(gameBiz).Select(NormalizeNameKey)
                .Where(x => x.Length >= 2).Distinct().ToArray();
            if (names.Length == 0)
            {
                return [];
            }
            var folders = Directory.GetDirectories(galleryRoot)
                .Select(x => (Path: x, Key: NormalizeNameKey(Path.GetFileName(x))))
                .ToList();
            List<string> exact = folders.Where(x => names.Contains(x.Key)).Select(x => x.Path).ToList();
            if (exact.Count > 0)
            {
                return exact;
            }
            List<string> prefix = folders
                .Where(x => names.Any(name => x.Key.StartsWith(name, StringComparison.Ordinal)))
                .Select(x => x.Path).ToList();
            if (prefix.Count > 0)
            {
                return prefix;
            }
            return folders
                .Where(x => names.Any(name => x.Key.Contains(name, StringComparison.Ordinal)))
                .Select(x => x.Path).ToList();
        }
        catch
        {
            return [];
        }
    }


    private static IEnumerable<string> GetGameNames(GameBiz gameBiz)
    {
        string? exeName = GameLauncherService.GetGameExeName(gameBiz);
        if (!string.IsNullOrWhiteSpace(exeName))
        {
            yield return Path.GetFileNameWithoutExtension(exeName);
        }
        string displayName = gameBiz.ToGameName();
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            yield return displayName;
        }
        switch (gameBiz.Game)
        {
            case "hk4e":
                yield return "Genshin Impact";
                yield return "Yuan Shen";
                break;
            case "hkrpg":
                yield return "Honkai Star Rail";
                break;
            case "nap":
                yield return "Zenless Zone Zero";
                break;
            case "bh3":
                yield return "Honkai Impact 3rd";
                break;
            case "hyg":
                yield return "Petit Planet";
                break;
            default:
                switch (gameBiz.Value)
                {
                    case "endfield_cn" or "endfield_global":
                        yield return "Arknights Endfield";
                        yield return "Endfield";
                        break;
                    case "arknights_cn" or "arknights_global":
                        yield return "Arknights";
                        break;
                    case "azurpromilia_cn" or "azurpromilia_jp" or "azurpromilia_global" or "azurpromilia_kr":
                        yield return "Azur Promilia";
                        break;
                    case "silverpalace_cn" or "silverpalace_global":
                        yield return "Silver Palace";
                        break;
                    case "kirara_cn" or "kirara_global":
                        yield return "Wuthering Waves";
                        break;
                }
                break;
        }
    }


    private static string NormalizeNameKey(string value)
    {
        return string.Concat(value.Where(c => !char.IsWhiteSpace(c))).ToLowerInvariant();
    }

}
