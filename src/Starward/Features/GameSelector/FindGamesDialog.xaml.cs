using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.Win32;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Core.Manjuu;
using Starward.Core.WutheringWaves;
using Starward.GameInstall;
using Starward.GameInstall.Model;
using Starward.GameInstall.Service;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;


namespace Starward.Features.GameSelector;


public sealed partial class FindGamesDialog : ContentDialogBase
{

    private readonly ILogger<FindGamesDialog> _logger = AppConfig.GetLogger<FindGamesDialog>();

    private readonly HoYoPlayService _hoYoPlayService = AppConfig.GetService<HoYoPlayService>();


    public FindGamesDialog() : base()
    {
        InitializeComponent();
    }



    public List<FindGameModel> FindGames { get; set => SetProperty(ref field, value); }


    public bool GameInstallPathChanged { get; set; }




    private async Task<List<GameInfo>?> TryGetGameInfosAsync(LauncherConfigModel launcher, CancellationToken cancellationToken)
    {
        try
        {
            return await _hoYoPlayService.GetGameInfosAsync(launcher.ToLauncherConfig(), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Get game infos failed for launcher {launcher}.", launcher.Id);
            return null;
        }
    }


    private async Task<GameConfig?> TryGetGameConfigAsync(GameId gameId, CancellationToken cancellationToken)
    {
        try
        {
            return await _hoYoPlayService.GetGameConfigAsync(gameId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Get game config failed for {gameId}.", gameId.GameBiz);
            return null;
        }
    }


    private async Task<GameScanInfo?> TryGetGameScanInfoAsync(GameId gameId, CancellationToken cancellationToken)
    {
        try
        {
            return await _hoYoPlayService.GetGameScanInfoAsync(gameId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Get game scan info failed for {gameId}.", gameId.GameBiz);
            return null;
        }
    }


    [RelayCommand]
    private async Task FindFromRegistryAsync()
    {
        try
        {
            Grid_SelectFolder.Visibility = Visibility.Collapsed;
            StackPanel_Searching.Visibility = Visibility.Visible;

            List<LauncherConfigModel> launchers = LauncherConfigModel.GetAll();
            List<FindGameModel> models = [];
            List<GameEntry> installedEntries = GameEntryService.GetInstalledEntries();

            foreach (LauncherConfigModel launcher in launchers)
            {
                if (launcher.Provider is not LauncherProvider.HoYoPlay)
                {
                    // 1) Starward 已记录的安装路径：鹰角 / Yostar / 蛮啾没有可读的安装注册表
                    foreach (GameEntry entry in installedEntries.Where(x => x.LauncherId == launcher.Id))
                    {
                        if (string.IsNullOrWhiteSpace(entry.InstallPath) || !Directory.Exists(entry.InstallPath))
                        {
                            continue;
                        }
                        GameInfo? info = LauncherConfigModel.GetBuiltInGames(launcher.Provider)
                            .FirstOrDefault(x => string.Equals(x.GameBiz.Value, entry.GameBiz, StringComparison.OrdinalIgnoreCase));
                        if (info is null || models.Any(x => string.Equals(x.GameInfo.GameBiz.Value, info.GameBiz.Value, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }
                        models.Add(new FindGameModel
                        {
                            IsSelected = true,
                            LauncherConfig = launcher,
                            GameInfo = info,
                            GameConfig = CreateThirdPartyGameConfig(info),
                            Paths = [new FindGameModelPath
                            {
                                InstallPath = entry.InstallPath,
                                SizeText = GetFolderSize(entry.InstallPath),
                            }],
                        });
                    }

                    // 2) 可读的注册表来源（目前仅蛮啾）
                    foreach (GameInfo thirdPartyGame in LauncherConfigModel.GetBuiltInGames(launcher.Provider))
                    {
                    string? installPath = FindThirdPartyInstallPath(thirdPartyGame);
                        if (!string.IsNullOrWhiteSpace(installPath) && Directory.Exists(installPath)
                            && !models.Any(x => string.Equals(x.GameInfo.GameBiz.Value, thirdPartyGame.GameBiz.Value, StringComparison.OrdinalIgnoreCase)))
                        {
                            models.Add(new FindGameModel
                            {
                                IsSelected = true,
                                LauncherConfig = launcher,
                                GameInfo = thirdPartyGame,
                                GameConfig = CreateThirdPartyGameConfig(thirdPartyGame),
                                Paths = [new FindGameModelPath
                                {
                                    InstallPath = installPath,
                                    SizeText = GetFolderSize(installPath),
                                }],
                            });
                        }
                    }
                    continue;
                }

                List<GameInfo>? gameInfos = await TryGetGameInfosAsync(launcher, UnloadCancellationToken);
                if (gameInfos is null)
                {
                    continue;
                }

                // 1) Starward 已记录的安装路径
                foreach (GameEntry entry in installedEntries.Where(x => x.LauncherId == launcher.Id))
                {
                    if (string.IsNullOrWhiteSpace(entry.InstallPath) || !Directory.Exists(entry.InstallPath))
                    {
                        continue;
                    }
                    GameInfo? info = gameInfos.FirstOrDefault(x => string.Equals(x.GameBiz.Value, entry.GameBiz, StringComparison.OrdinalIgnoreCase));
                    if (info is null || models.Any(x => string.Equals(x.GameInfo.GameBiz.Value, info.GameBiz.Value, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }
                    GameConfig? config = await TryGetGameConfigAsync(info, UnloadCancellationToken);
                    if (config is null)
                    {
                        continue;
                    }
                    models.Add(new FindGameModel
                    {
                        IsSelected = true,
                        LauncherConfig = launcher,
                        GameInfo = info,
                        GameConfig = config,
                        Paths = [new FindGameModelPath
                        {
                            InstallPath = entry.InstallPath,
                            SizeText = GetFolderSize(entry.InstallPath),
                        }],
                    });
                }

                // 2) 注册表
                string? registryKey = launcher.Id switch
                {
                    "jGHBHlcOq1" => @"Software\miHoYo\HYP\1_1",
                    "VYTpXlbWo8" => @"Software\Cognosphere\HYP\1_0",
                    _ => null,
                };
                if (registryKey is null)
                {
                    continue;
                }
                using RegistryKey? launcherKey = Registry.CurrentUser.OpenSubKey(registryKey);
                if (launcherKey is null)
                {
                    continue;
                }
                string[] gameBizs = launcherKey.GetSubKeyNames();
                foreach (string gameBiz in gameBizs)
                {
                    using var gameKey = launcherKey.OpenSubKey(gameBiz);
                    string? installPath = gameKey?.GetValue("GameInstallPath") as string;
                    if (Directory.Exists(installPath) && gameInfos.FirstOrDefault(x => x.GameBiz == gameBiz) is GameInfo gameInfo)
                    {
                        GameConfig? gameConfig = await TryGetGameConfigAsync(gameInfo, UnloadCancellationToken);
                        if (gameConfig is not null)
                        {
                            models.Add(new FindGameModel
                            {
                                IsSelected = true,
                                LauncherConfig = launcher,
                                GameInfo = gameInfo,
                                GameConfig = gameConfig,
                                Paths = [new FindGameModelPath
                                {
                                    InstallPath = installPath,
                                    Version = (await GameConfigService.GetGameConfigIniAsync(installPath, UnloadCancellationToken))?.GameVersion?.ToString(),
                                    SizeText = GetFolderSize(installPath),
                                }],
                            });
                        }
                    }
                }
            }

            if (models.Count is 0)
            {
                Grid_SelectFolder.Visibility = Visibility.Visible;
                TextBlock_NoGameResource.Visibility = Visibility.Visible;
                TextBlock_NoGameResource.Text = Lang.FindGamesDialog_NoGameFilesWereFound;
                return;
            }
            FindGames = models;
        }
        catch (OperationCanceledException)
        {
            Grid_SelectFolder.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            Grid_SelectFolder.Visibility = Visibility.Visible;
            TextBlock_NoGameResource.Visibility = Visibility.Visible;
            TextBlock_NoGameResource.Text = ex is System.Net.Http.HttpRequestException or System.Security.Authentication.AuthenticationException
                ? "无法连接官方服务，请检查网络、系统时间与代理设置。"
                : ex.Message;
            _logger.LogError(ex, "Find game resource.");
        }
        finally
        {
            StackPanel_Searching.Visibility = Visibility.Collapsed;
        }
    }

    [RelayCommand]
    private async Task FindFolderAsync()
    {
        try
        {
            string? folder = await FileDialogHelper.PickFolderAsync(XamlRoot);
            if (Directory.Exists(folder))
            {
                await FindByFolderAsync([folder], UnloadCancellationToken);
            }
        }
        catch { }
    }



    [RelayCommand]
    private async Task FindAllDriveAsync()
    {
        try
        {
            DriveInfo[] drives = DriveInfo.GetDrives();
            IEnumerable<string> folders = drives.Where(x => x.DriveType is DriveType.Fixed && !DriveHelper.IsDeviceRemovableOrOnUSB(x.RootDirectory.FullName)).Select(x => x.RootDirectory.FullName);
            await FindByFolderAsync(folders, UnloadCancellationToken);
        }
        catch { }
    }



    private async Task FindByFolderAsync(IEnumerable<string> folders, CancellationToken cancellation)
    {
        try
        {
            Grid_SelectFolder.Visibility = Visibility.Collapsed;
            StackPanel_Searching.Visibility = Visibility.Visible;

            List<FindGameModel> models = await GetFindGameModelsAsync(cancellation);
            HashSet<string> exes = [];
            foreach (FindGameModel item in models)
            {
                exes.Add(item.GameConfig.ExeFileName);
            }

            List<FindGameModel> result = await GetResultAsync(folders, exes, models, cancellation);
            if (result.Count is 0)
            {
                Grid_SelectFolder.Visibility = Visibility.Visible;
                TextBlock_NoGameResource.Visibility = Visibility.Visible;
                TextBlock_NoGameResource.Text = Lang.FindGamesDialog_NoGameFilesWereFound;
                return;
            }
            result.ForEach(x => x.IsSelected = true);
            FindGames = result;
        }
        catch (OperationCanceledException)
        {
            Grid_SelectFolder.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            Grid_SelectFolder.Visibility = Visibility.Visible;
            TextBlock_NoGameResource.Visibility = Visibility.Visible;
            TextBlock_NoGameResource.Text = ex.Message;
            _logger.LogError(ex, "Find game resource.");
        }
        finally
        {
            StackPanel_Searching.Visibility = Visibility.Collapsed;
        }
    }



    private async Task<List<FindGameModel>> GetFindGameModelsAsync(CancellationToken cancellation)
    {
        List<LauncherConfigModel> launchers = LauncherConfigModel.GetAll();
        List<FindGameModel> models = [];

        foreach (LauncherConfigModel launcher in launchers)
        {
            if (launcher.Provider is not LauncherProvider.HoYoPlay)
            {
                // 占位：第三方渠道使用内置游戏清单，exe 名称用于本地扫描匹配
                foreach (GameInfo thirdPartyGame in LauncherConfigModel.GetBuiltInGames(launcher.Provider))
                {
                    models.Add(new FindGameModel
                    {
                        LauncherConfig = launcher,
                        GameInfo = thirdPartyGame,
                        GameConfig = CreateThirdPartyGameConfig(thirdPartyGame),
                    });
                }
                continue;
            }

            var gameInfos = await TryGetGameInfosAsync(launcher, cancellation);
            if (gameInfos is null)
            {
                continue;
            }
            foreach (GameInfo gameInfo in gameInfos)
            {
                if (gameInfo.DisplayStatus is GameInfoDisplayStatus.LAUNCHER_GAME_DISPLAY_STATUS_AVAILABLE)
                {
                    if (gameInfo.GameServerConfigs?.Count > 0)
                    {
                        foreach (GameServerConfig server in gameInfo.GameServerConfigs)
                        {
                            GameId gameId = new GameId(server.GameId, gameInfo.GameBiz);
                            GameConfig? config = await TryGetGameConfigAsync(gameId, cancellation);
                            if (config is not null)
                            {
                                FindGameModel model = new()
                                {
                                    LauncherConfig = launcher,
                                    GameInfo = gameInfo,
                                    GameConfig = config,
                                    ScanInfo = await TryGetGameScanInfoAsync(gameId, cancellation)
                                };
                                models.Add(model);
                            }
                        }
                    }
                    else
                    {
                        GameConfig? config = await TryGetGameConfigAsync(gameInfo, cancellation);
                        if (config is not null)
                        {
                            FindGameModel model = new()
                            {
                                LauncherConfig = launcher,
                                GameInfo = gameInfo,
                                GameConfig = config,
                                ScanInfo = await TryGetGameScanInfoAsync(gameInfo, cancellation)
                            };
                            models.Add(model);
                        }
                    }
                }
            }
        }

        return models;
    }


    private static GameConfig CreateThirdPartyGameConfig(GameInfo gameInfo)
    {
        string exeFileName = gameInfo.GameBiz.Value switch
        {
            "azurpromilia_cn" or "azurpromilia_global" or "azurpromilia_kr" => "AzurPromilia.exe",
            "azurpromilia_jp" => "AzurPromiliaJP.exe",
            "silverpalace_cn" or "silverpalace_global" => "SilverPalaceClient-Win64-Shipping.exe",
            "endfield_cn" or "endfield_global" => "Endfield.exe",
            "arknights_cn" or "arknights_global" => "Arknights.exe",
            "kirara_cn" or "kirara_global" => WutheringWavesGame.ExecutableName,
            _ => "",
        };
        return new GameConfig
        {
            GameId = gameInfo,
            ExeFileName = exeFileName,
            InstallationDir = "",
        };
    }


    /// <summary>
    /// 占位：快速查找第三方游戏安装路径。
    /// 只采用官方写入注册表、可跨机器迁移的来源（目前仅蛮啾）；
    /// 鹰角 / Yostar 没有可读的安装记录，请使用「选择文件夹」或「全盘扫描」。
    /// </summary>
    private static string? FindThirdPartyInstallPath(GameInfo gameInfo)
    {
        if (ManjuuGameConstants.IsManjuuGame(gameInfo.GameBiz.Value))
        {
            ManjuuGameProfile profile = ManjuuGameConstants.GetGameProfile(gameInfo.GameBiz.Value);
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey($@"SOFTWARE\AzurPromilia\{profile.GameId}_{profile.ChannelCode}");
            return key?.GetValue("Path") as string;
        }
        if (gameInfo.GameBiz.Value is "azurpromilia_kr")
        {
            // Nexon 将游戏安装到系统盘的 Nexon\AzurPromilia；Starward 仅识别该渠道，不接管 Nexon 安装。
            string systemRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";
            string path = Path.Combine(systemRoot, "Nexon", "AzurPromilia");
            return Directory.Exists(path) ? path : null;
        }
        if (WutheringWavesGame.IsWutheringWaves(gameInfo.GameBiz.Value))
        {
            return FindWutheringWavesInstallPath(gameInfo.GameBiz.Value);
        }
        return null;
    }


    private static readonly (RegistryHive Hive, RegistryView View, string SubKey, string Channel)[] WutheringWavesUninstallKeys =
    [
        (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves", "cn"),
        (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves Overseas", "global"),
        (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves", "cn"),
        (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves Overseas", "global"),
        (RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves", "cn"),
        (RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves Overseas", "global"),
        (RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves", "cn"),
        (RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KRInstall Wuthering Waves Overseas", "global"),
    ];


    /// <summary>
    /// 鸣潮官方启动器的安装记录：卸载注册表项 KRInstall Wuthering Waves（国服）与
    /// KRInstall Wuthering Waves Overseas（国际服）的 InstallPath，以及旧版写入的
    /// HKCU\Software\Kuro-Game\Wuthering Waves 的 GameInstallPath。
    /// </summary>
    private static string? FindWutheringWavesInstallPath(string gameBiz)
    {
        string expected = gameBiz == WutheringWavesGame.GlobalGameBiz ? "global" : "cn";
        try
        {
            foreach (var item in WutheringWavesUninstallKeys)
            {
                using RegistryKey? baseKey = RegistryKey.OpenBaseKey(item.Hive, item.View);
                using RegistryKey? key = baseKey.OpenSubKey(item.SubKey);
                if (key?.GetValue("InstallPath") is not string installPath || string.IsNullOrWhiteSpace(installPath) || !Directory.Exists(installPath))
                {
                    continue;
                }
                string root = WutheringWavesGame.NormalizeGameRoot(installPath);
                if (!File.Exists(WutheringWavesGame.GetExecutablePath(root)))
                {
                    continue;
                }
                string channel = WutheringWavesGame.DetectChannel(root) ?? item.Channel;
                if (channel == expected)
                {
                    return root;
                }
            }
            using RegistryKey? legacyKey = Registry.CurrentUser.OpenSubKey(@"Software\Kuro-Game\Wuthering Waves");
            if (legacyKey?.GetValue("GameInstallPath") is string legacyPath && !string.IsNullOrWhiteSpace(legacyPath) && Directory.Exists(legacyPath))
            {
                string root = WutheringWavesGame.NormalizeGameRoot(legacyPath);
                if (File.Exists(WutheringWavesGame.GetExecutablePath(root))
                    && (WutheringWavesGame.DetectChannel(root) ?? "cn") == expected)
                {
                    return root;
                }
            }
        }
        catch { }
        return null;
    }


    /// <summary>
    /// 判断目录内的 Client-Win64-Shipping.exe 是否为鸣潮，并识别其渠道。
    /// 该 exe 名称在 UE 游戏中很常见，必须同时具备启动器配置、库洛 SDK 目录或注册表记录之一。
    /// </summary>
    private static bool TryGetWutheringWavesChannel(string dir, out string channel)
    {
        channel = "";
        try
        {
            string root = WutheringWavesGame.NormalizeGameRoot(dir);
            string? detected = WutheringWavesGame.DetectChannel(root);
            if (detected is not null)
            {
                channel = detected;
                return true;
            }
            foreach (var item in WutheringWavesUninstallKeys)
            {
                using RegistryKey? baseKey = RegistryKey.OpenBaseKey(item.Hive, item.View);
                using RegistryKey? key = baseKey.OpenSubKey(item.SubKey);
                if (key?.GetValue("InstallPath") is string installPath && Directory.Exists(installPath)
                    && string.Equals(WutheringWavesGame.NormalizeGameRoot(installPath), root, StringComparison.OrdinalIgnoreCase))
                {
                    channel = item.Channel;
                    return true;
                }
            }
        }
        catch { }
        return false;
    }


    private static List<FindGameModel> GetMatchesModel(List<FindGameModel> models, string name, string? md5)
    {
        List<FindGameModel> list = new();
        foreach (FindGameModel item in models)
        {
            if (string.Equals(item.GameConfig.ExeFileName, name, StringComparison.OrdinalIgnoreCase))
            {
                if (item.ScanInfo is null)
                {
                    list.Add(item);
                }
                else
                {
                    foreach (GameScanInfoExe scan in item.ScanInfo.GameExeList)
                    {
                        if (string.Equals(scan.MD5, md5, StringComparison.OrdinalIgnoreCase))
                        {
                            list.Add(item);
                            break;
                        }
                    }
                }
            }
        }
        return list;
    }


    /// <summary>
    /// 第三方游戏目录内的 Starward 元数据（.starward/hypergryph.json 的 app_code）是否与候选游戏匹配。
    /// 没有元数据时不作判断，保持扫描结果。
    /// </summary>
    private static bool IsThirdPartyPathMatched(FindGameModel model, string dir)
    {
        if (model.LauncherConfig.Provider is LauncherProvider.HoYoPlay)
        {
            return true;
        }
        try
        {
            if (WutheringWavesGame.IsWutheringWaves(model.GameInfo.GameBiz.Value))
            {
                if (!TryGetWutheringWavesChannel(dir, out string channel))
                {
                    return false;
                }
                return model.GameInfo.GameBiz.Value switch
                {
                    WutheringWavesGame.ChinaGameBiz => channel is "cn",
                    WutheringWavesGame.GlobalGameBiz => channel is "global",
                    _ => false,
                };
            }
            if (model.GameInfo.GameBiz.Value is "azurpromilia_cn" or "azurpromilia_global" or "azurpromilia_kr")
            {
                string fullPath = Path.GetFullPath(dir);
                string folderName = new DirectoryInfo(fullPath).Name;
                bool isTc = folderName.Equals("AzurPromilia_TC_game", StringComparison.OrdinalIgnoreCase);
                bool isNexon = fullPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(part => part.Equals("Nexon", StringComparison.OrdinalIgnoreCase));
                return model.GameInfo.GameBiz.Value switch
                {
                    "azurpromilia_cn" => !isTc && !isNexon,
                    "azurpromilia_global" => isTc,
                    "azurpromilia_kr" => isNexon,
                    _ => true,
                };
            }
            string metadata = Path.Combine(dir, ".starward", "hypergryph.json");
            if (!File.Exists(metadata))
            {
                return true;
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(metadata));
            if (!document.RootElement.TryGetProperty("app_code", out JsonElement appCode))
            {
                return true;
            }
            string code = appCode.GetString() ?? "";
            return model.GameInfo.GameBiz.Value switch
            {
                "arknights_cn" => string.Equals(code, HypergryphGameConstants.ChinaArknights.GameAppCode, StringComparison.OrdinalIgnoreCase),
                "endfield_cn" => string.Equals(code, HypergryphGameConstants.ChinaEndfield.GameAppCode, StringComparison.OrdinalIgnoreCase),
                "endfield_global" => string.Equals(code, HypergryphGameConstants.GlobalEndfield.GameAppCode, StringComparison.OrdinalIgnoreCase),
                _ => true,
            };
        }
        catch
        {
            return true;
        }
    }


    private static List<FindGameModel> GetFallbackMatches(List<FindGameModel> models, string name, string gameBiz)
    {
        List<FindGameModel> list = new();
        foreach (FindGameModel item in models)
        {
            if (string.Equals(item.GameConfig.ExeFileName, name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.GameInfo.GameBiz.Value, gameBiz, StringComparison.OrdinalIgnoreCase))
            {
                list.Add(item);
            }
        }
        return list;
    }


    private static string? GetGameVersion(FindGameModel model, string? md5, GameConfigIni? configIni)
    {
        string? version = model.ScanInfo?.GameExeList?.FirstOrDefault(x => string.Equals(x.MD5, md5, StringComparison.OrdinalIgnoreCase))?.Version;
        if (string.IsNullOrWhiteSpace(version))
        {
            return configIni?.GameVersion?.ToString();
        }
        else
        {
            return version;
        }
    }



    private async Task<List<FindGameModel>> GetResultAsync(IEnumerable<string> folders, HashSet<string> exes, List<FindGameModel> models, CancellationToken cancellation)
    {
        EnumerationOptions option = new EnumerationOptions
        {
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint | FileAttributes.Offline | (FileAttributes)0x440000,
            IgnoreInaccessible = true,
            RecurseSubdirectories = true,
        };

        List<FindGameModel> result = new();

        await Task.Run(async () =>
        {
            foreach (string folder in folders)
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*.exe", option))
                {
                    cancellation.ThrowIfCancellationRequested();
                    string name = Path.GetFileName(file);
                    if (exes.Contains(name))
                    {
                        string? md5 = await HashService.GetFileMD5Async(file, cancellation);
                        string dir = Path.GetDirectoryName(file)!;
                        GameConfigIni? configIni = await GameConfigService.GetGameConfigIniAsync(dir, cancellation);
                        var list = GetMatchesModel(models, name, md5);
                        // 终末地国服与国际服的 exe 同名，有 Starward 元数据时按 app_code 区分
                        list = list.Where(x => IsThirdPartyPathMatched(x, dir)).ToList();
                        if (list.Count == 0 && configIni is not null && !string.IsNullOrWhiteSpace(configIni.GameBiz))
                        {
                            list = GetFallbackMatches(models, name, configIni.GameBiz);
                        }
                        if (list.Count == 1)
                        {
                            FindGameModel item = list[0];
                            item.Paths.Add(new FindGameModelPath
                            {
                                InstallPath = NormalizeThirdPartyInstallPath(item, dir),
                                Version = GetGameVersion(item, md5, configIni),
                                SizeText = GetFolderSize(dir),
                            });
                            if (!result.Contains(item))
                            {
                                result.Add(item);
                            }
                        }
                        else if (list.Count > 0)
                        {
                            if (configIni is not null && list.FirstOrDefault(x => x.LauncherConfig.Channel == configIni.Channel && x.LauncherConfig.SubChannel == configIni.SubChannel) is FindGameModel item)
                            {
                                item.Paths.Add(new FindGameModelPath
                                {
                                    InstallPath = NormalizeThirdPartyInstallPath(item, dir),
                                    Version = GetGameVersion(item, md5, configIni),
                                    SizeText = GetFolderSize(dir),
                                });
                                if (!result.Contains(item))
                                {
                                    result.Add(item);
                                }
                            }
                            else
                            {
                                foreach (FindGameModel item1 in list)
                                {
                                    item1.Paths.Add(new FindGameModelPath
                                    {
                                        InstallPath = NormalizeThirdPartyInstallPath(item1, dir),
                                        Version = GetGameVersion(item1, md5, configIni),
                                        SizeText = GetFolderSize(dir),
                                    });
                                    if (!result.Contains(item1))
                                    {
                                        result.Add(item1);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }, cancellation);

        return result;
    }


    private static string GetFolderSize(string folder)
    {
        long size = new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(x => x.Length);
        return $"{(double)size / (1 << 30):F2} GB";
    }


    /// <summary>
    /// 扫描结果默认记录 exe 所在目录；白银之城的 exe 位于游戏根目录下的 SilverPalace\Binaries\Win64，
    /// 这里统一转回游戏根目录，Starward 启动时再定位到子目录里的游戏本体。
    /// </summary>
    private static string NormalizeThirdPartyInstallPath(FindGameModel model, string dir)
    {
        if (Starward.Core.SilverPalace.SilverPalaceGame.IsSilverPalace(model.GameInfo.GameBiz.Value))
        {
            DirectoryInfo info = new(dir);
            if (string.Equals(info.Name, "Win64", StringComparison.OrdinalIgnoreCase)
                && string.Equals(info.Parent?.Name, "Binaries", StringComparison.OrdinalIgnoreCase)
                && string.Equals(info.Parent?.Parent?.Name, "SilverPalace", StringComparison.OrdinalIgnoreCase))
            {
                return info.Parent!.Parent!.Parent?.FullName ?? dir;
            }
        }
        if (WutheringWavesGame.IsWutheringWaves(model.GameInfo.GameBiz.Value))
        {
            return WutheringWavesGame.NormalizeGameRoot(dir);
        }
        return dir;
    }



    [RelayCommand]
    private async Task AddGames()
    {
        try
        {
            if (FindGames is null)
            {
                return;
            }
            if (FindGames.Count(x => x.IsSelected) is 0)
            {
                return;
            }

            List<string> enabledIds;
            string? enabled = AppConfig.EnabledLauncherIds;
            if (enabled is null)
            {
                enabledIds = LauncherConfigModel.GetDefault().Select(x => x.Id).ToList();
            }
            else
            {
                enabledIds = enabled.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            }
            bool launcherEnabledChanged = false;
            foreach (FindGameModel? item in FindGames.Where(x => x.IsSelected))
            {
                string path = item.Paths[item.SelectIndex].InstallPath;
                GameEntryService.SetInstallPath(item.GameInfo, item.LauncherConfig.Id, path, false);
                WeakReferenceMessenger.Default.Send(new PinGameIconMessage(item.GameInfo, item.LauncherConfig, true));
                if (!enabledIds.Contains(item.LauncherConfig.Id, StringComparer.Ordinal))
                {
                    enabledIds.Add(item.LauncherConfig.Id);
                    launcherEnabledChanged = true;
                }
            }
            if (launcherEnabledChanged)
            {
                AppConfig.EnabledLauncherIds = string.Join(',', enabledIds);
                WeakReferenceMessenger.Default.Send(new EnabledLauncherConfigChangedMessage());
            }
            GameInstallPathChanged = true;
            Close();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Find games: add games.");
        }
    }
}



public class FindGameModel : ObservableObject
{
    public LauncherConfigModel LauncherConfig { get; set; }

    public GameInfo GameInfo { get; set; }

    public GameConfig GameConfig { get; set; }

    public GameScanInfo? ScanInfo { get; set; }

    public bool IsSelected { get; set; }

    public int SelectIndex { get; set; }

    public List<FindGameModelPath> Paths { get; set; } = new();
}


public class FindGameModelPath
{
    public string InstallPath { get; set; }

    public string? Version { get; set; }

    public string SizeText { get; set; }
}
