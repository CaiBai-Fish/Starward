using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Core.Manjuu;
using Starward.Core.SilverPalace;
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


    public static bool IsSupported(GameBiz gameBiz) => gameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn" or "azurpromilia_cn" or "arknights_global" or "silverpalace_cn";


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
            "arknights_global" => new LauncherConfig("yostar-en", 1, 1, ServerRegion.HoYoverse),
            "silverpalace_cn" => new LauncherConfig("elementa-cn", 1, 1, ServerRegion.miHoYo),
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
            "silverpalace_cn" => "SilverPalaceClient.exe",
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
            "silverpalace_cn" => "Silver Palace",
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
    public async Task<(string Version, long DownloadBytes)> GetSilverPalaceInstallInfoAsync(CancellationToken cancellation = default)
    {
        using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromMinutes(2),
        };
        var resources = new SilverPalaceResources(http);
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
            if (gameId.GameBiz.Value is "azurpromilia_cn")
            {
                ManjuuGameVersion version = await _manjuuLauncherClient.GetLatestVersionAsync(ManjuuGameConstants.ChinaAzurPromilia, cancellation);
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
            if (gameId.GameBiz.Value is "arknights_global")
            {
                YostarGameConfig config = await _yostarGameClient.GetGameConfigAsync(cancellation);
                YostarCdnInfo cdn = await _yostarGameClient.GetCdnAsync(cancellation);
                string manifestUrl = await _yostarGameClient.GetManifestUrlAsync(config.LatestVersion, config.LatestFilePath, cancellation);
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
