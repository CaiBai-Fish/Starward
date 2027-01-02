using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Core.Manjuu;
using Starward.Core.SilverPalace;
using Starward.Core.WutheringWaves;
using Starward.Core.Yostar;
using Starward.GameInstall.SilverPalace;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameInstall;

/// <summary>
/// 第三方游戏（鹰角 / 蛮啾 / Yostar）的安装信息。
/// 接口形状与 <see cref="Starward.GameInstall.HoYoPlayService"/> 对应，供 InstallGameDialog 等安装流程复用。
/// </summary>
public class ThirdPartyInstallInfoService
{

    private readonly ILogger<ThirdPartyInstallInfoService> _logger = AppConfig.GetLogger<ThirdPartyInstallInfoService>();

    private readonly HypergryphLauncherClient _hypergryphLauncherClient = AppConfig.GetService<HypergryphLauncherClient>();

    private readonly ManjuuLauncherClient _manjuuLauncherClient = AppConfig.GetService<ManjuuLauncherClient>();

    private readonly YostarGameClient _yostarGameClient = AppConfig.GetService<YostarGameClient>();


    /// <summary>
    /// 是否支持由 Starward 安装/更新。蓝原韩服（Nexon）依赖 Nexon 账号与 NGM，
    /// 不提供匿名公开清单，因此仅支持本地识别与启动，不计入安装渠道。
    /// </summary>
    public static bool IsSupported(GameBiz gameBiz) => gameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn" or "azurpromilia_cn" or "azurpromilia_global" or "azurpromilia_jp" or "arknights_global" or "silverpalace_cn" or "silverpalace_global" or "kirara_cn" or "kirara_global";


    /// <summary>
    /// 第三方游戏对应的启动器渠道配置。
    /// </summary>
    public LauncherConfig? GetLauncherConfig(GameId gameId)
    {
        return gameId.GameBiz.Value switch
        {
            "endfield_cn" or "arknights_cn" => new LauncherConfig("hypergryph-cn", 1, 1, ServerRegion.miHoYo),
            "endfield_global" => new LauncherConfig("hypergryph-global", 6, 6, ServerRegion.HoYoverse),
            "azurpromilia_cn" => new LauncherConfig("manjuu-cn", 1, 1, ServerRegion.miHoYo),
            "azurpromilia_global" => new LauncherConfig("jimi-global", 1, 0, ServerRegion.HoYoverse),
            "arknights_global" or "azurpromilia_jp" => new LauncherConfig("yostar-en", 1, 1, ServerRegion.HoYoverse),
            "silverpalace_cn" => new LauncherConfig("elementa-cn", 1, 1, ServerRegion.miHoYo),
            "silverpalace_global" => new LauncherConfig("elementa-cn", 1, 1, ServerRegion.miHoYo),
            "kirara_cn" or "kirara_global" => new LauncherConfig("kuro-games", 1, 1, ServerRegion.miHoYo),
            _ => null,
        };
    }


    /// <summary>
    /// 游戏配置（exe、默认安装目录、下载模式）。
    /// </summary>
    public Task<GameConfig?> GetGameConfigAsync(GameId gameId, CancellationToken cancellation = default)
    {
        string? exeName = gameId.GameBiz.Value switch
        {
            "endfield_cn" or "endfield_global" => "Endfield.exe",
            "arknights_cn" or "arknights_global" => "Arknights.exe",
            "azurpromilia_cn" => "AzurPromilia.exe",
            "azurpromilia_global" => "AzurPromilia.exe",
            "azurpromilia_jp" => "AzurPromiliaJP.exe",
            "silverpalace_cn" => "SilverPalaceClient.exe",
            "silverpalace_global" => "SilverPalaceClient.exe",
            "kirara_cn" or "kirara_global" => WutheringWavesGame.ExecutableName,
            _ => null,
        };
        if (exeName is null)
        {
            return Task.FromResult<GameConfig?>(null);
        }
        string installationDir = gameId.GameBiz.Value switch
        {
            "endfield_cn" or "endfield_global" => "Endfield Game",
            "arknights_cn" or "arknights_global" => "Arknights",
            "azurpromilia_cn" => "AzurPromilia_Game",
            "azurpromilia_global" => "AzurPromilia_TC_game",
            "azurpromilia_jp" => "AZUPRO_JP",
            "silverpalace_cn" => "Silver Palace",
            "silverpalace_global" => "Silver Palace",
            "kirara_cn" or "kirara_global" => WutheringWavesGame.GameDirectoryName,
            _ => "Game",
        };
        return Task.FromResult<GameConfig?>(new GameConfig
        {
            GameId = gameId,
            ExeFileName = exeName,
            InstallationDir = installationDir,
            DefaultDownloadMode = DownloadMode.DOWNLOAD_MODE_FILE,
        });
    }


    /// <summary>
    /// 《白银之城》安装信息：最新版本与文件清单总大小（字节）。
    /// </summary>
    public async Task<(string Version, long DownloadBytes)> GetSilverPalaceInstallInfoAsync(GameBiz gameBiz, CancellationToken cancellation = default)
    {
        using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromMinutes(2),
        };
        var resources = new SilverPalaceResources(http, gameBiz.Value);
        SilverPalaceRelease release = await resources.GetReleaseAsync(cancellation);
        SilverPalaceManifest manifest = await resources.GetManifestAsync(release, cancellation);
        return (manifest.Version, manifest.Files.Sum(file => file.Size));
    }


    /// <summary>
    /// 安装包信息（完整包分片列表）。
    /// </summary>
    public async Task<GamePackage?> GetGamePackageAsync(GameId gameId, CancellationToken cancellation = default)
    {
        try
        {
            if (gameId.GameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn")
            {
                HypergryphGameProfile profile = HypergryphGameConstants.GetProfile(gameId.GameBiz.Value);
                HypergryphLatestGame latest = await _hypergryphLauncherClient.GetLatestGameAsync(profile, null, cancellation);
                List<HypergryphPackagePart> parts = latest.Package?.Packs ?? [];
                if (parts.Count == 0)
                {
                    return null;
                }
                return new GamePackage
                {
                    GameId = gameId,
                    Main = new GamePackageVersion
                    {
                        Major = new GamePackageResource
                        {
                            Version = latest.Version,
                            GamePackages = parts.Select(x => new GamePackageFile
                            {
                                Url = x.Url,
                                MD5 = x.Md5,
                                Size = long.TryParse(x.PackageSize, out long size) ? size : 0,
                            }).ToList(),
                            AudioPackages = [],
                            ResListUrl = "",
                        },
                        Patches = [],
                    },
                };
            }
            if (ManjuuGameConstants.IsManjuuGame(gameId.GameBiz.Value))
            {
                ManjuuGameProfile profile = ManjuuGameConstants.GetGameProfile(gameId.GameBiz.Value);
                ManjuuGameVersion version = await _manjuuLauncherClient.GetLatestVersionAsync(profile, cancellation);
                return new GamePackage
                {
                    GameId = gameId,
                    Main = new GamePackageVersion
                    {
                        Major = new GamePackageResource
                        {
                            Version = version.VersionCode,
                            GamePackages = version.PackageSize > 0
                                ? [new GamePackageFile { Url = "", Size = version.PackageSize, DecompressedSize = version.PackageInstallSize }]
                                : [],
                            AudioPackages = [],
                            ResListUrl = "",
                        },
                        Patches = [],
                    },
                };
            }
            if (YostarGameConstants.IsYostarGame(gameId.GameBiz.Value))
            {
                YostarGameProfile profile = YostarGameConstants.GetProfile(gameId.GameBiz.Value);
                YostarGameConfig config = await _yostarGameClient.GetGameConfigAsync(profile, cancellation);
                YostarCdnInfo cdn = await _yostarGameClient.GetCdnAsync(profile, cancellation);
                string manifestUrl = await _yostarGameClient.GetManifestUrlAsync(profile, config.LatestVersion, config.LatestFilePath, cancellation);
                YostarManifest manifest = await _yostarGameClient.GetManifestAsync(manifestUrl, cancellation);
                return new GamePackage
                {
                    GameId = gameId,
                    Main = new GamePackageVersion
                    {
                        Major = new GamePackageResource
                        {
                            Version = config.LatestVersion,
                            GamePackages = manifest.Files.Select(file => new GamePackageFile
                            {
                                Url = YostarGameClient.BuildFileUrl(cdn.PrimaryCdn, manifest.Source, file.Path),
                                Size = file.Size,
                                DecompressedSize = file.Size,
                            }).ToList(),
                            AudioPackages = [],
                            ResListUrl = "",
                        },
                        Patches = [],
                    },
                };
            }
            if (WutheringWavesGame.IsWutheringWaves(gameId.GameBiz))
            {
                using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All })
                {
                    Timeout = TimeSpan.FromMinutes(2),
                };
                WutheringWavesLauncherIndex index = await WutheringWavesManifestClient.GetLauncherIndexAsync(http, gameId.GameBiz, cancellation);
                string version = index.ResourcePacks.TryGetValue("common", out WutheringWavesResourcePack? commonPack) ? commonPack.Version : "";
                if (string.IsNullOrWhiteSpace(version))
                {
                    return null;
                }
                List<GamePackageFile> files = [];
                foreach (string packName in WutheringWavesGame.GetBundlePacks(index, WutheringWavesGame.DefaultResourceTier))
                {
                    (WutheringWavesResourcePack pack, WutheringWavesManifest manifest, string cdnBase) = await WutheringWavesManifestClient.GetManifestAsync(http, index, packName, cancellation);
                    foreach (WutheringWavesManifestFile file in manifest.Resource)
                    {
                        if (string.IsNullOrWhiteSpace(file.Dest) || file.Size < 0 || string.IsNullOrWhiteSpace(file.Md5))
                        {
                            continue;
                        }
                        files.Add(new GamePackageFile
                        {
                            Url = WutheringWavesManifestClient.GetFileUrl(cdnBase, pack, file),
                            MD5 = file.Md5.ToLowerInvariant(),
                            Size = file.Size,
                            DecompressedSize = file.Size,
                        });
                    }
                }
                if (files.Count == 0)
                {
                    return null;
                }
                return new GamePackage
                {
                    GameId = gameId,
                    Main = new GamePackageVersion
                    {
                        Major = new GamePackageResource
                        {
                            Version = version,
                            GamePackages = files,
                            AudioPackages = [],
                            ResListUrl = "",
                        },
                        Patches = [],
                    },
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get third-party game package ({biz})", gameId.GameBiz.Value);
        }
        return null;
    }


    /// <summary>
    /// 第三方游戏没有分支概念。
    /// </summary>
    public Task<GameBranch?> GetGameBranchAsync(GameId gameId, CancellationToken cancellation = default)
    {
        return Task.FromResult<GameBranch?>(null);
    }


    /// <summary>
    /// 第三方游戏没有 Sophon 分块下载。
    /// </summary>
    public Task<GameSophonChunkBuild?> GetGameSophonChunkBuildAsync(GameId gameId, string? tag, string? audioLanguage, CancellationToken cancellation = default)
    {
        return Task.FromResult<GameSophonChunkBuild?>(null);
    }

}
