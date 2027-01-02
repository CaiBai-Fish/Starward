using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Core.Manjuu;
using Starward.Core.SilverPalace;
using Starward.Core.WutheringWaves;
using Starward.Core.Yostar;
using Starward.Features.GameInstall;
using Starward.Features.GameSelector;
using Starward.GameInstall.Service;
using Starward.Helpers.EndfieldLaunch;
using Starward.Helpers.SilverPalaceLaunch;
using Starward.Features.GameSetting;
using Starward.Features.Passport;
using Starward.Features.PlayTime;
using Starward.GameInstall;
using Starward.GameInstall.HotUpdate;
using Starward.GameInstall.Model;
using Starward.GameInstall.SilverPalace;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameLauncher;

internal partial class GameLauncherService
{
    private readonly ILogger<GameLauncherService> _logger;

    private readonly HoYoPlayService _hoYoPlayService;

    private readonly GameConfigService _gameConfigService;

    private readonly PassportService _passportService;

    private readonly PlayTimeRecordService _playTimeRecorderService;

    private readonly GenshinHotUpdateService _genshinHotUpdateService;


    private readonly HypergryphLauncherClient _hypergryphLauncherClient = AppConfig.GetService<HypergryphLauncherClient>();

    private readonly ManjuuLauncherClient _manjuuLauncherClient = AppConfig.GetService<ManjuuLauncherClient>();

    private readonly YostarGameClient _yostarGameClient = AppConfig.GetService<YostarGameClient>();


    private readonly YostarGameInstallService _yostarGameInstallService = AppConfig.GetService<YostarGameInstallService>();


    private readonly ManjuuGameInstallService _manjuuGameInstallService = AppConfig.GetService<ManjuuGameInstallService>();


    private readonly SilverPalaceGameInstallService _silverPalaceGameInstallService = AppConfig.GetService<SilverPalaceGameInstallService>();


    private readonly WutheringWavesGameInstallService _wutheringWavesGameInstallService = AppConfig.GetService<WutheringWavesGameInstallService>();


    private readonly ThirdPartyInstallInfoService _thirdPartyInstallInfoService = AppConfig.GetService<ThirdPartyInstallInfoService>();


    public GameLauncherService(ILogger<GameLauncherService> logger,
                               HoYoPlayService hoYoPlayService,
                               PassportService passportService,
                               GameConfigService gameConfigService,
                               PlayTimeRecordService playTimeRecorderService,
                               GenshinHotUpdateService genshinHotUpdateService)
    {
        _logger = logger;
        _hoYoPlayService = hoYoPlayService;
        _gameConfigService = gameConfigService;
        _passportService = passportService;
        _playTimeRecorderService = playTimeRecorderService;
        _genshinHotUpdateService = genshinHotUpdateService;
    }


    #region Install Path


    /// <summary>
    /// 游戏安装目录，为空时未找到
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetGameInstallPath(GameId gameId)
    {
        GameEntry? entry = GameEntryService.GetFromId(gameId);
        if (string.IsNullOrWhiteSpace(entry?.InstallPath))
        {
            return null;
        }
        string path = GetFullPathIfRelativePath(entry.InstallPath);
        if (Directory.Exists(path))
        {
            return Path.GetFullPath(path);
        }
        else if (entry.Removable)
        {
            return path;
        }
        else
        {
            GameEntryService.SetInstallPathNull(gameId);
            return null;
        }
    }


    /// <summary>
    /// 游戏安装目录，为空时未找到
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="storageRemoved">可移动存储设备已移除</param>
    /// <returns></returns>
    public static string? GetGameInstallPath(GameId gameId, out bool storageRemoved)
    {
        storageRemoved = false;
        GameEntry? entry = GameEntryService.GetFromId(gameId);
        if (string.IsNullOrWhiteSpace(entry?.InstallPath))
        {
            return null;
        }
        string path = GetFullPathIfRelativePath(entry.InstallPath);
        if (Directory.Exists(path))
        {
            return path;
        }
        else if (entry.Removable)
        {
            storageRemoved = true;
            return path;
        }
        else
        {
            GameEntryService.SetInstallPathNull(gameId);
            return null;
        }
    }

    /// <summary>
    /// 修改游戏安装目录
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public string? ChangeGameInstallPath(GameId gameId, string? path)
    {
        LauncherConfig? model = _hoYoPlayService.GetLauncherConfig(gameId);
        if (model is null)
        {
            // 占位：第三方游戏没有 HoYoPlay 的启动器配置，用渠道映射代替
            model = _thirdPartyInstallInfoService.GetLauncherConfig(gameId);
        }
        if (model is null)
        {
            throw new ArgumentNullException($"Cannot get LauncherConfig from GameId ({gameId}).");
        }
        if (Directory.Exists(path))
        {
            path = Path.GetFullPath(path);
            string relativePath = GetRelativePathIfInRemovableStorage(path, out bool removable);
            GameEntryService.SetInstallPath(gameId, model.Id, relativePath, removable);
            WeakReferenceMessenger.Default.Send(new PinGameIconMessage(gameId, model, true));
        }
        else
        {
            path = null;
            GameEntryService.SetInstallPath(gameId, model.Id, null, false);
        }
        return path;
    }


    /// <summary>
    /// 如果安装在可移动存储设备中，获取相对路径
    /// </summary>
    /// <param name="path"></param>
    /// <param name="removableStorage"></param>
    /// <returns></returns>
    public static string GetRelativePathIfInRemovableStorage(string path, out bool removableStorage)
    {
        removableStorage = DriveHelper.IsDeviceRemovableOrOnUSB(path);
        if (removableStorage && Path.GetPathRoot(AppConfig.StarwardExecutePath) == Path.GetPathRoot(path))
        {
            path = Path.GetRelativePath(Path.GetDirectoryName(AppConfig.ConfigPath)!, path);
        }
        return path;
    }


    /// <summary>
    /// 如果安装在可移动存储设备中，获取完整路径
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string GetFullPathIfRelativePath(string path)
    {
        if (Path.IsPathFullyQualified(path))
        {
            return Path.GetFullPath(path);
        }
        else
        {
            return Path.GetFullPath(path, Path.GetDirectoryName(AppConfig.ConfigPath)!);
        }
    }


    #endregion



    #region Game Version


    /// <summary>
    /// 本地游戏版本
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public async Task<Version?> GetLocalGameVersionAsync(GameId gameId, string? installPath = null, CancellationToken cancellation = default)
    {
        installPath ??= GetGameInstallPath(gameId);
        if (string.IsNullOrWhiteSpace(installPath))
        {
            return null;
        }
        if (IsThirdPartyGameBiz(gameId.GameBiz))
        {
            return GetThirdPartyLocalVersion(gameId.GameBiz, installPath);
        }
        return (await GameConfigService.GetGameConfigIniAsync(installPath, cancellation))?.GameVersion;
    }


    private static readonly ConcurrentDictionary<string, GameInstallProgress> _thirdPartyInstallTasks = new();


    private static readonly ConcurrentDictionary<string, CancellationTokenSource> _thirdPartyInstallCts = new();


    /// <summary>
    /// 正在进行的第三方游戏下载任务，供启动页显示进度。
    /// </summary>
    public GameInstallProgress? GetThirdPartyInstallTask(GameId gameId)
    {
        return _thirdPartyInstallTasks.TryGetValue(gameId.GameBiz.Value, out GameInstallProgress? task) ? task : null;
    }


    /// <summary>
    /// 暂停第三方游戏下载。任务保留在字典中，继续时复用同一进度对象。
    /// </summary>
    public void PauseThirdPartyDownload(GameInstallProgress task)
    {
        _logger.LogInformation("Pause third-party download: {biz}", task.GameId.GameBiz.Value);
        task.State = RunnerState.Paused;
        task.Step = RunnerStep.None;
        task.NetworkDownloadSpeed = 0;
        task.RemainTimeSeconds = 0;
        if (_thirdPartyInstallCts.TryGetValue(task.GameId.GameBiz.Value, out CancellationTokenSource? cts))
        {
            try
            {
                cts.Cancel();
            }
            catch { }
        }
    }


    /// <summary>
    /// 继续第三方游戏下载。已存在的文件会跳过，未完成的临时文件继续 Range 下载。
    /// 下载在后台启动，不阻塞调用方（界面按钮需要立即恢复状态）。
    /// </summary>
    public Task ResumeThirdPartyDownloadAsync(GameInstallProgress task)
    {
        if (task.InstallPath is null)
        {
            return Task.CompletedTask;
        }
        task.State = RunnerState.Running;
        task.Step = RunnerStep.Verifying;
        task.ErrorMessage = null;
        task.NetworkDownloadSpeed = 0;
        task.RemainTimeSeconds = 0;
        WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(task));
        _ = Task.Run(async () =>
        {
            try
            {
                await StartThirdPartyDownloadAsync(task.GameId.GameBiz, task.InstallPath, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Resume third-party download {biz}", task.GameId.GameBiz.Value);
            }
        });
        return Task.CompletedTask;
    }


    /// <summary>
    /// 占位：第三方游戏下载更新包并解压（不做校验）。
    /// 鹰角来源为 get_latest_game 返回的 pkg.packs；解压使用 SharpSevenZip（与上游游戏安装一致）。
    /// </summary>
    public async Task StartThirdPartyDownloadAsync(GameBiz gameBiz, string installPath, CancellationToken cancellationToken = default)
    {
        GameInstallProgress? resumedTask = _thirdPartyInstallTasks.TryGetValue(gameBiz.Value, out GameInstallProgress? paused)
            && paused.State is RunnerState.Paused ? paused : null;
        CancellationTokenSource? cts = null;
        if (gameBiz.Value is "arknights_global" or "azurpromilia_cn" or "azurpromilia_jp" or "azurpromilia_global" or "endfield_cn" or "endfield_global" or "arknights_cn" or "silverpalace_cn" or "silverpalace_global" or "kirara_cn" or "kirara_global")
        {
            cts = resumedTask is not null
                ? new CancellationTokenSource()
                : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _thirdPartyInstallCts[gameBiz.Value] = cts;
            cancellationToken = cts.Token;
            if (resumedTask is not null)
            {
                resumedTask.State = RunnerState.Running;
                resumedTask.Step = RunnerStep.Verifying;
                resumedTask.ErrorMessage = null;
                resumedTask.NetworkDownloadSpeed = 0;
                resumedTask.RemainTimeSeconds = 0;
            }
        }
        if (gameBiz.Value is "arknights_global" or "azurpromilia_jp")
        {
            YostarGameProfile profile = YostarGameConstants.GetProfile(gameBiz.Value);
            GameInstallProgress yostarProgress = resumedTask ?? new()
            {
                LauncherConfig = new LauncherConfig("yostar-en", 1, 1, ServerRegion.HoYoverse),
                GameId = new GameId(gameBiz.Value, gameBiz),
                InstallPath = installPath,
                Operation = GameInstallOperation.Install,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                State = RunnerState.Running,
                Step = RunnerStep.Pending,
                ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes,
            };
            _thirdPartyInstallTasks[gameBiz.Value] = yostarProgress;
            try
            {
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(yostarProgress));
                await _yostarGameInstallService.DownloadAsync(installPath, yostarProgress, profile, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                yostarProgress.State = RunnerState.Paused;
                yostarProgress.Step = RunnerStep.None;
                yostarProgress.NetworkDownloadSpeed = 0;
                yostarProgress.RemainTimeSeconds = 0;
                _logger.LogInformation("Third-party download paused: {biz}", gameBiz.Value);
            }
            catch (Exception ex)
            {
                yostarProgress.State = RunnerState.Error;
                yostarProgress.ErrorMessage = ex.Message;
                throw;
            }
            finally
            {
                if (yostarProgress.State is not RunnerState.Paused)
                {
                    _thirdPartyInstallTasks.TryRemove(new KeyValuePair<string, GameInstallProgress>(gameBiz.Value, yostarProgress));
                    if (cts is not null)
                    {
                        _thirdPartyInstallCts.TryRemove(new KeyValuePair<string, CancellationTokenSource>(gameBiz.Value, cts));
                    }
                }
            }
            return;
        }

        if (ManjuuGameConstants.IsManjuuGame(gameBiz.Value))
        {
            ManjuuGameProfile profile = ManjuuGameConstants.GetGameProfile(gameBiz.Value);
            GameInstallProgress manjuuProgress = resumedTask ?? new()
            {
                LauncherConfig = new LauncherConfig(profile.GameBiz == "azurpromilia_cn" ? "manjuu-cn" : "jimi-global", 1, 1, profile.GameBiz == "azurpromilia_cn" ? ServerRegion.miHoYo : ServerRegion.HoYoverse),
                GameId = new GameId(gameBiz.Value, gameBiz),
                InstallPath = installPath,
                Operation = GameInstallOperation.Install,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                State = RunnerState.Running,
                Step = RunnerStep.Pending,
                ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes,
            };
            _thirdPartyInstallTasks[gameBiz.Value] = manjuuProgress;
            try
            {
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(manjuuProgress));
                await _manjuuGameInstallService.DownloadAsync(installPath, manjuuProgress, profile, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                manjuuProgress.State = RunnerState.Paused;
                manjuuProgress.Step = RunnerStep.None;
                manjuuProgress.NetworkDownloadSpeed = 0;
                manjuuProgress.RemainTimeSeconds = 0;
                _logger.LogInformation("Third-party download paused: {biz}", gameBiz.Value);
            }
            catch (Exception ex)
            {
                manjuuProgress.State = RunnerState.Error;
                manjuuProgress.ErrorMessage = ex.Message;
                throw;
            }
            finally
            {
                if (manjuuProgress.State is not RunnerState.Paused)
                {
                    _thirdPartyInstallTasks.TryRemove(new KeyValuePair<string, GameInstallProgress>(gameBiz.Value, manjuuProgress));
                    if (cts is not null)
                    {
                        _thirdPartyInstallCts.TryRemove(new KeyValuePair<string, CancellationTokenSource>(gameBiz.Value, cts));
                    }
                }
            }
            return;
        }

        if (SilverPalaceGame.IsSilverPalace(gameBiz.Value))
        {
            GameInstallProgress silverPalaceProgress = resumedTask ?? new()
            {
                LauncherConfig = new LauncherConfig("elementa-cn", 1, 1, ServerRegion.miHoYo),
                GameId = new GameId(gameBiz.Value, gameBiz),
                InstallPath = installPath,
                Operation = GameInstallOperation.Install,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                State = RunnerState.Running,
                Step = RunnerStep.Pending,
                ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes,
            };
            _thirdPartyInstallTasks[gameBiz.Value] = silverPalaceProgress;
            try
            {
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(silverPalaceProgress));
                await _silverPalaceGameInstallService.DownloadAsync(installPath, silverPalaceProgress, gameBiz.Value, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                silverPalaceProgress.State = RunnerState.Paused;
                silverPalaceProgress.Step = RunnerStep.None;
                silverPalaceProgress.NetworkDownloadSpeed = 0;
                silverPalaceProgress.RemainTimeSeconds = 0;
                _logger.LogInformation("Third-party download paused: {biz}", gameBiz.Value);
            }
            catch (Exception ex)
            {
                silverPalaceProgress.State = RunnerState.Error;
                silverPalaceProgress.ErrorMessage = ex.Message;
                throw;
            }
            finally
            {
                if (silverPalaceProgress.State is not RunnerState.Paused)
                {
                    _thirdPartyInstallTasks.TryRemove(new KeyValuePair<string, GameInstallProgress>(gameBiz.Value, silverPalaceProgress));
                    if (cts is not null)
                    {
                        _thirdPartyInstallCts.TryRemove(new KeyValuePair<string, CancellationTokenSource>(gameBiz.Value, cts));
                    }
                }
            }
            return;
        }

        if (WutheringWavesGame.IsWutheringWaves(gameBiz))
        {
            GameInstallProgress wutheringWavesProgress = resumedTask ?? new()
            {
                LauncherConfig = new LauncherConfig("kuro-games", 1, 1, ServerRegion.miHoYo),
                GameId = new GameId(gameBiz.Value, gameBiz),
                InstallPath = installPath,
                Operation = GameInstallOperation.Install,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                State = RunnerState.Running,
                Step = RunnerStep.Pending,
                ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes,
            };
            _thirdPartyInstallTasks[gameBiz.Value] = wutheringWavesProgress;
            try
            {
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(wutheringWavesProgress));
                await _wutheringWavesGameInstallService.DownloadAsync(installPath, wutheringWavesProgress, gameBiz, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                wutheringWavesProgress.State = RunnerState.Paused;
                wutheringWavesProgress.Step = RunnerStep.None;
                wutheringWavesProgress.NetworkDownloadSpeed = 0;
                wutheringWavesProgress.RemainTimeSeconds = 0;
                _logger.LogInformation("Third-party download paused: {biz}", gameBiz.Value);
            }
            catch (Exception ex)
            {
                wutheringWavesProgress.State = RunnerState.Error;
                wutheringWavesProgress.ErrorMessage = ex.Message;
                throw;
            }
            finally
            {
                if (wutheringWavesProgress.State is not RunnerState.Paused)
                {
                    _thirdPartyInstallTasks.TryRemove(new KeyValuePair<string, GameInstallProgress>(gameBiz.Value, wutheringWavesProgress));
                    if (cts is not null)
                    {
                        _thirdPartyInstallCts.TryRemove(new KeyValuePair<string, CancellationTokenSource>(gameBiz.Value, cts));
                    }
                }
            }
            return;
        }

        List<HypergryphPackagePart> parts = [];
        string? latestVersion = null;
        if (gameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn")
        {
            HypergryphGameProfile profile = HypergryphGameConstants.GetProfile(gameBiz.Value);
            Version? localVersion = GetThirdPartyLocalVersion(gameBiz, installPath);
            HypergryphLatestGame latest = await _hypergryphLauncherClient.GetLatestGameAsync(profile, localVersion?.ToString(), cancellationToken);
            parts = latest.Package?.Packs ?? [];
            latestVersion = latest.Version;
        }
        if (parts.Count == 0)
        {
            throw new InvalidOperationException("官方接口没有返回可下载的更新包。");
        }
        string downloadDirectory = Path.Combine(installPath, ".starward", "downloads");
        Directory.CreateDirectory(downloadDirectory);
        _logger.LogInformation("Start third-party download: {biz} parts={count} dir={dir}", gameBiz.Value, parts.Count, downloadDirectory);

        GameInstallProgress progress = resumedTask ?? new()
        {
            LauncherConfig = new LauncherConfig(GameEntryService.GetFromId(new GameId(gameBiz.Value, gameBiz))?.LauncherId ?? "hypergryph-cn", 1, 1, ServerRegion.miHoYo),
            GameId = new GameId(gameBiz.Value, gameBiz),
            InstallPath = installPath,
            Operation = GameInstallOperation.Install,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            State = RunnerState.Running,
            Step = RunnerStep.Downloading,
            ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.NetworkSpeed | ProgressDisplay.NetworkBytes,
            NetworkTotalBytes = parts.Sum(x => long.TryParse(x.PackageSize, out long size) ? size : 0),
        };
        _thirdPartyInstallTasks[gameBiz.Value] = progress;
        progress.Step = RunnerStep.Downloading;
        try
        {
            WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(progress));

            // 分片下载使用独立的默认 HttpClient：应用内的 HttpClient 带 HTTP/3 与连接池配置，
            // 经系统代理下载大文件时会出现连接长期挂起。
            using HttpClient httpClient = new();
            httpClient.Timeout = TimeSpan.FromMinutes(60);
            long[] finishedBytes = [0];
            using CancellationTokenSource speedTokenSource = new();
            Task speedTask = Task.Run(async () =>
            {
                long lastBytes = 0;
                Stopwatch stopwatch = Stopwatch.StartNew();
                while (!speedTokenSource.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(500, CancellationToken.None);
                    }
                    catch { break; }
                    long current = Interlocked.Read(ref finishedBytes[0]);
                    double seconds = stopwatch.Elapsed.TotalSeconds;
                    stopwatch.Restart();
                    long speed = seconds > 0 ? (long)((current - lastBytes) / seconds) : 0;
                    lastBytes = current;
                    progress.NetworkDownloadSpeed = speed;
                    progress.RemainTimeSeconds = speed > 0 ? Math.Max(0, (progress.NetworkTotalBytes - current) / speed) : 0;
                }
            });
            // 机械硬盘上并行写多个大文件会因寻道竞争明显掉速，降到 2 路；固态硬盘保持 4 路
            int parallelism = DriveHelper.IsDeviceSeekPenalty(installPath) is true ? 2 : 4;
            try
            {
                await Parallel.ForEachAsync(parts, new ParallelOptions { MaxDegreeOfParallelism = parallelism, CancellationToken = cancellationToken }, async (part, token) =>
                {
                    string name = Path.GetFileName(new Uri(part.Url).AbsolutePath);
                    string path = Path.Combine(downloadDirectory, name);
                    long expected = long.TryParse(part.PackageSize, out long size) ? size : 0;
                    if (File.Exists(path) && (expected == 0 || new FileInfo(path).Length == expected))
                    {
                        _logger.LogInformation("Skip downloaded part: {name}", name);
                        progress.NetworkFinishedBytes = Interlocked.Add(ref finishedBytes[0], new FileInfo(path).Length);
                        return;
                    }
                    using HttpRequestMessage request = new(HttpMethod.Get, part.Url);
                    request.Version = HttpVersion.Version11;
                    request.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
                    using HttpResponseMessage response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
                    response.EnsureSuccessStatusCode();
                    await using Stream source = await response.Content.ReadAsStreamAsync(token);
                    byte[] buffer = new byte[1 << 20];
                    // 目标文件必须先关闭，下面才能以只读方式计算 MD5
                    {
                        await using FileStream target = File.Create(path);
                        int read;
                        while ((read = await source.ReadAsync(buffer.AsMemory(), token)) > 0)
                        {
                            await target.WriteAsync(buffer.AsMemory(0, read), token);
                            long current = Interlocked.Add(ref finishedBytes[0], read);
                            progress.NetworkFinishedBytes = current;
                            if (progress.NetworkTotalBytes > 0)
                            {
                                progress.PercentProgress = Math.Clamp((double)current / progress.NetworkTotalBytes, 0, 1);
                            }
                        }
                    }
                    _logger.LogInformation("Downloaded part {name}: {size} MB", name, new FileInfo(path).Length / 1024 / 1024);
                    if (!string.IsNullOrWhiteSpace(part.Md5))
                    {
                        string actualMd5;
                        await using (FileStream verifyStream = File.OpenRead(path))
                        {
                            actualMd5 = Convert.ToHexStringLower(await MD5.HashDataAsync(verifyStream, token));
                        }
                        if (!string.Equals(actualMd5, part.Md5, StringComparison.OrdinalIgnoreCase))
                        {
                            File.Delete(path);
                            throw new InvalidDataException($"更新包分片 {name} 的 MD5 校验失败。");
                        }
                        _logger.LogInformation("Verified part {name}: {md5}", name, actualMd5);
                    }
                });
            }
            finally
            {
                speedTokenSource.Cancel();
                await speedTask;
                progress.NetworkDownloadSpeed = 0;
                progress.RemainTimeSeconds = 0;
            }
            string[] partFiles = parts
                .Select(x => Path.Combine(downloadDirectory, Path.GetFileName(new Uri(x.Url).AbsolutePath)))
                .ToArray();
            _logger.LogInformation("Start extracting {count} part files to {dir}", partFiles.Length, installPath);
            progress.Step = RunnerStep.Decompressing;
            progress.PercentProgress = 0;
            progress.ProgressDisplay = ProgressDisplay.Progress | ProgressDisplay.StorageBytes;
            await Task.Run(() => GamePackageExtractor.Extract(partFiles, installPath, percent =>
            {
                progress.PercentProgress = Math.Clamp(percent / 100, 0, 1);
                _logger.LogInformation("Extract progress: {percent}%", percent);
            }), cancellationToken);
            _logger.LogInformation("Extract finished: {dir}", installPath);

            // 安装包已解压完毕，删除分片释放空间；删除失败不影响安装结果
            try
            {
                Directory.Delete(downloadDirectory, true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Delete downloaded parts: {dir}", downloadDirectory);
            }

            // 写入本地版本元数据，更新检查和启动都依赖这个文件
            if (!string.IsNullOrWhiteSpace(latestVersion))
            {
                string metadataDirectory = Path.Combine(installPath, ".starward");
                Directory.CreateDirectory(metadataDirectory);
                File.WriteAllText(Path.Combine(metadataDirectory, "hypergryph.json"),
                    JsonSerializer.Serialize(new { version = latestVersion, install_path = installPath }));
            }
            progress.PercentProgress = 1;
            progress.Step = RunnerStep.Pending;
            progress.State = RunnerState.Finish;
        }
        catch (OperationCanceledException)
        {
            progress.State = RunnerState.Paused;
            progress.Step = RunnerStep.None;
            progress.NetworkDownloadSpeed = 0;
            progress.RemainTimeSeconds = 0;
            _logger.LogInformation("Third-party download paused: {biz}", gameBiz.Value);
        }
        catch (Exception ex)
        {
            progress.State = RunnerState.Error;
            progress.ErrorMessage = ex.Message;
            throw;
        }
        finally
        {
            if (progress.State is not RunnerState.Paused)
            {
                _thirdPartyInstallTasks.TryRemove(new KeyValuePair<string, GameInstallProgress>(gameBiz.Value, progress));
                if (cts is not null)
                {
                    _thirdPartyInstallCts.TryRemove(new KeyValuePair<string, CancellationTokenSource>(gameBiz.Value, cts));
                }
            }
        }
    }


    /// <summary>
    /// 占位：第三方游戏本地版本（与 fork 一致，读取安装目录里的官方版本文件）。
    /// </summary>
    private static Version? GetThirdPartyLocalVersion(GameBiz gameBiz, string installPath)
    {
        try
        {
            if (gameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn")
            {
                // .starward/hypergryph.json
                string path = Path.Combine(installPath, ".starward", "hypergryph.json");
                if (File.Exists(path))
                {
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
                    if (document.RootElement.TryGetProperty("version", out JsonElement version)
                        && Version.TryParse(version.GetString(), out Version? parsed))
                    {
                        return parsed;
                    }
                }
                // 官方启动器安装的游戏：config.ini 为 AES-256-CBC 加密，解密后读取 version
                if (Version.TryParse(HypergryphConfig.ReadVersion(installPath), out Version? configVersion))
                {
                    return configVersion;
                }
                // 两种来源都不可读时返回 null，由调用方跳过更新判断
                return null;
            }
            if (ManjuuGameConstants.IsManjuuGame(gameBiz.Value))
            {
                // _index/version
                string path = Path.Combine(installPath, "_index", "version");
                if (File.Exists(path))
                {
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
                    if (document.RootElement.TryGetProperty("version", out JsonElement version)
                        && Version.TryParse(version.GetString(), out Version? parsed))
                    {
                        return parsed;
                    }
                }
            }
            if (YostarGameConstants.IsYostarGame(gameBiz.Value))
            {
                foreach (string fileName in new[] { "manifest.json", "game-launcher-config.json" })
                {
                    string path = Path.Combine(installPath, fileName);
                    if (!File.Exists(path))
                    {
                        continue;
                    }
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
                    if (document.RootElement.TryGetProperty("version", out JsonElement version)
                        && Version.TryParse(version.GetString(), out Version? parsed))
                    {
                        return parsed;
                    }
                }
            }
            if (SilverPalaceGame.IsSilverPalace(gameBiz.Value))
            {
                // SilverPalace/Content/Paks/version.txt，内容形如 version:1.0.0.0
                string path = Path.Combine(installPath, "SilverPalace", "Content", "Paks", "version.txt");
                if (File.Exists(path))
                {
                    string version = File.ReadAllText(path).Trim();
                    const string prefix = "version:";
                    if (version.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        version = version[prefix.Length..];
                    }
                    if (Version.TryParse(version.Trim(), out Version? parsed))
                    {
                        return parsed;
                    }
                }
            }
            if (WutheringWavesGame.IsWutheringWaves(gameBiz))
            {
                // launcherDownloadConfig.json 顶层 version
                foreach (string dir in new[] { installPath, Path.Combine(installPath, WutheringWavesGame.GameDirectoryName) })
                {
                    string path = Path.Combine(dir, WutheringWavesGame.LauncherConfigFileName);
                    if (!File.Exists(path))
                    {
                        continue;
                    }
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
                    if (document.RootElement.TryGetProperty("version", out JsonElement version)
                        && Version.TryParse(version.GetString(), out Version? parsed))
                    {
                        return parsed;
                    }
                }
                return null;
            }
        }
        catch { }
        return null;
    }


    /// <summary>
    /// 最新游戏版本
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <returns></returns>
    public async Task<(Version? Latest, Version? Predownload)> GetLatestGameVersionAsync(GameId gameId, CancellationToken cancellation)
    {
        if (IsThirdPartyGameBiz(gameId.GameBiz))
        {
            try
            {
                if (gameId.GameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn")
                {
                    Version? localVersion = await GetLocalGameVersionAsync(gameId, cancellation: cancellation);
                    HypergryphLatestGame latest = await _hypergryphLauncherClient.GetLatestGameAsync(
                        HypergryphGameConstants.GetProfile(gameId.GameBiz.Value), localVersion?.ToString(), cancellation);
                    _ = Version.TryParse(latest.Version, out Version? latestVersion);
                    return (latestVersion, null);
                }
                if (ManjuuGameConstants.IsManjuuGame(gameId.GameBiz.Value))
                {
                    ManjuuGameProfile profile = ManjuuGameConstants.GetGameProfile(gameId.GameBiz.Value);
                    ManjuuGameVersion version = await _manjuuLauncherClient.GetLatestVersionAsync(profile, cancellation);
                    _ = Version.TryParse(version.VersionCode, out Version? latestVersion);
                    return (latestVersion, null);
                }
                if (YostarGameConstants.IsYostarGame(gameId.GameBiz.Value))
                {
                    YostarGameProfile profile = YostarGameConstants.GetProfile(gameId.GameBiz.Value);
                    YostarGameConfig yostarConfig = await _yostarGameClient.GetGameConfigAsync(profile, cancellation);
                    _ = Version.TryParse(yostarConfig.LatestVersion, out Version? latestVersion);
                    return (latestVersion, null);
                }
                if (SilverPalaceGame.IsSilverPalace(gameId.GameBiz.Value))
                {
                    using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
                    {
                        Timeout = TimeSpan.FromMinutes(2),
                    };
                    SilverPalaceRelease release = await new SilverPalaceResources(http, gameId.GameBiz.Value).GetReleaseAsync(cancellation);
                    _ = Version.TryParse(release.Version.Current, out Version? latestVersion);
                    return (latestVersion, null);
                }
                if (WutheringWavesGame.IsWutheringWaves(gameId.GameBiz))
                {
                    using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
                    {
                        Timeout = TimeSpan.FromMinutes(2),
                    };
                    WutheringWavesLauncherIndex index = await WutheringWavesManifestClient.GetLauncherIndexAsync(http, gameId.GameBiz, cancellation);
                    _ = Version.TryParse(index.ResourcePacks.TryGetValue("common", out WutheringWavesResourcePack? commonPack) ? commonPack.Version : null, out Version? latestVersion);
                    return (latestVersion, null);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Get third-party latest version ({biz})", gameId.GameBiz.Value);
            }
            return (null, null);
        }
        LauncherConfig? launcher = _hoYoPlayService.GetLauncherConfig(gameId);
        GameConfig? config = await _hoYoPlayService.GetGameConfigAsync(gameId, cancellation);
        if (config is null)
        {
            throw new ArgumentOutOfRangeException($"Game config is null ({gameId.Id}, {gameId.GameBiz}).");
        }
        if (config.DefaultDownloadMode is DownloadMode.DOWNLOAD_MODE_FILE)
        {
            GamePackage? package = await _hoYoPlayService.GetGamePackageAsync(gameId, cancellation);
            _ = Version.TryParse(package?.Main.Major?.Version, out Version? latestVersion);
            _ = Version.TryParse(package?.PreDownload.Major?.Version, out Version? predownloadVersion);
            return (latestVersion, predownloadVersion);
        }
        else
        {
            GameBranch? gameBranch = await _hoYoPlayService.GetGameBranchAsync(gameId, cancellation);
            if (gameBranch is null)
            {
                throw new ArgumentOutOfRangeException($"Game branch is null ({gameId.Id}, {gameId.GameBiz}).");
            }
            if (launcher?.IsBeta is true)
            {
                await _hoYoPlayService.GetGameSophonChunkBuildAsync(gameId, gameBranch.Main, null, cancellation);
            }
            _ = Version.TryParse(gameBranch.Main.Tag, out Version? latestVersion);
            _ = Version.TryParse(gameBranch.PreDownload?.Tag, out Version? predownloadVersion);
            return (latestVersion, predownloadVersion);
        }
    }


    /// <summary>
    /// 检查预下载是否完成
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public async Task<bool> CheckPreDownloadFinishedAsync(GameId gameId, string? installPath = null, CancellationToken cancellation = default)
    {
        installPath ??= GetGameInstallPath(gameId);
        if (string.IsNullOrWhiteSpace(installPath))
        {
            return false;
        }
        var config = await GameConfigService.GetGameConfigIniAsync(installPath, cancellation);
        if (config is null)
        {
            return false;
        }
        (_, Version? pre) = await GetLatestGameVersionAsync(gameId, cancellation);
        AudioLanguage language = await _gameConfigService.GetAudioLanguageAsync(gameId, installPath, cancellation);
        return config.Settings.GetValueOrDefault("predownload") == $"{config.GameVersion},{pre},{language}";
    }


    /// <summary>
    /// 检查插件更新
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="installPath"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    public async Task<bool> CheckPluginUpdateAsync(GameId gameId, string? installPath = null, CancellationToken cancellation = default)
    {
        installPath ??= GetGameInstallPath(gameId);
        if (string.IsNullOrWhiteSpace(installPath))
        {
            return false;
        }
        GamePluginRelease? pluginRelease = await _hoYoPlayService.GetGamePluginAsync(gameId, cancellation);
        if (pluginRelease is null)
        {
            return false;
        }
        GameConfigIni? configIni = await GameConfigService.GetGameConfigIniAsync(installPath, cancellation);
        foreach (var item in pluginRelease.Plugins)
        {
            if (item.PluginPackage.Url.Contains("DXSETUP", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            string key = $"plugin_{item.PluginId}_version";
            if (configIni?.Settings.GetValueOrDefault(key) == item.Version)
            {
                continue;
            }
            if (string.IsNullOrWhiteSpace(item.PluginPackage.Validation))
            {
                return true;
            }
            else if (!await GameResourceService.VerifyPluginAsync(installPath, item.PluginPackage, cancellation))
            {
                return true;
            }
        }
        return false;
    }



    public async Task<bool> CheckGenshinHotUpdateAsync(GameId gameId, string? installPath = null, CancellationToken cancellation = default)
    {
        if (gameId.GameBiz.Game is not GameBiz.hk4e || !AppConfig.GetEnableCutsceneManage(gameId))
        {
            return false;
        }
        var launcher = _hoYoPlayService.GetLauncherConfig(gameId);
        if (launcher is null || launcher.IsBeta)
        {
            return false;
        }
        installPath ??= GetGameInstallPath(gameId);
        if (string.IsNullOrWhiteSpace(installPath))
        {
            return false;
        }
        return await _genshinHotUpdateService.CheckUpdateAsync(gameId, installPath, cancellation);
    }



    #endregion



    #region Start Game


    /// <summary>
    /// 游戏进程名，带 .exe 扩展名
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public async Task<string> GetGameExeNameAsync(GameId gameId, CancellationToken cancellation)
    {
        string? name = GetGameExeName(gameId);
        if (string.IsNullOrWhiteSpace(name))
        {
            var config = await _hoYoPlayService.GetGameConfigAsync(gameId, cancellation);
            name = config?.ExeFileName;
        }
        return name ?? throw new ArgumentOutOfRangeException($"Unknown game ({gameId.Id}, {gameId.GameBiz}).");
    }


    /// <summary>
    /// 游戏进程名，带 .exe 扩展名
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetGameExeName(GameId gameId)
    {
        string? name = gameId.Id switch
        {
            GameId.bh3_cn or GameId.bh3_glb or GameId.bh3_os or GameId.bh3_kr or GameId.bh3_asia or GameId.bh3_jp => "BH3.exe",
            GameId.hk4e_cn or GameId.hk4e_bili => "YuanShen.exe",
            GameId.hk4e_global => "GenshinImpact.exe",
            GameId.hkrpg_cn or GameId.hkrpg_global or GameId.hkrpg_bili => "StarRail.exe",
            GameId.nap_cn or GameId.nap_global or GameId.nap_bili => "ZenlessZoneZero.exe",
            GameId.hyg_cn or GameId.hyg_global => "PetitPlanet.exe",
            _ => GetThirdPartyGameExeName(gameId.GameBiz),
        };
        return name;
    }


    /// <summary>
    /// 游戏进程名，带 .exe 扩展名（兼容按 GameBiz 查询的本地调用方）
    /// </summary>
    public static string? GetGameExeName(GameBiz gameBiz)
    {
        if (GameId.FromGameBiz(gameBiz) is GameId gameId)
        {
            return GetGameExeName(gameId);
        }
        return GetThirdPartyGameExeName(gameBiz);
    }


    /// <summary>
    /// 第三方渠道游戏进程名，带 .exe 扩展名
    /// </summary>
    public static string? GetThirdPartyGameExeName(GameBiz gameBiz)
    {
        string? name = gameBiz.Value switch
        {
            "endfield_cn" or "endfield_global" => "Endfield.exe",
            "arknights_cn" or "arknights_global" => "Arknights.exe",
            "azurpromilia_cn" or "azurpromilia_global" or "azurpromilia_kr" => "AzurPromilia.exe",
            "azurpromilia_jp" => "AzurPromiliaJP.exe",
            "silverpalace_cn" or "silverpalace_global" => "SilverPalaceClient-Win64-Shipping.exe",
            "kirara_cn" or "kirara_global" => WutheringWavesGame.ExecutableName,
            _ => null,
        };
        return name;
    }


    /// <summary>
    /// 占位：是否为第三方渠道游戏。
    /// </summary>
    public static bool IsThirdPartyGameBiz(GameBiz gameBiz) =>
        gameBiz.Value is "endfield_cn" or "endfield_global" or "arknights_cn" or "arknights_global" or "azurpromilia_cn" or "azurpromilia_jp" or "azurpromilia_global" or "azurpromilia_kr" or "silverpalace_cn" or "silverpalace_global" or "kirara_cn" or "kirara_global";


    /// <summary>
    /// 解析第三方游戏可执行文件的完整路径。白银之城的游戏本体位于安装根目录下的 SilverPalace\Binaries\Win64，
    /// 同时兼容直接把 exe 所在目录记录为安装目录的情况。
    /// </summary>
    private static string ResolveGameExePath(GameId gameId, string installPath, string exeName)
    {
        if (WutheringWavesGame.IsWutheringWaves(gameId.GameBiz))
        {
            // 官方启动器安装根目录包含 Wuthering Waves Game 子目录；也兼容直接记录游戏根目录
            foreach (string candidate in WutheringWavesGame.GetExecutableCandidates(installPath))
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            return WutheringWavesGame.GetExecutablePath(installPath);
        }
        if (SilverPalaceGame.IsSilverPalace(gameId.GameBiz.Value))
        {
            string nested = Path.Join(installPath, "SilverPalace", "Binaries", "Win64", exeName);
            if (File.Exists(nested))
            {
                return nested;
            }
            string flat = Path.Join(installPath, exeName);
            if (File.Exists(flat))
            {
                return flat;
            }
            return nested;
        }
        return Path.Join(installPath, exeName);
    }


    /// <summary>
    /// 游戏进程文件是否存在
    /// </summary>
    /// <param name="biz"></param>
    /// <param name="installPath"></param>
    /// <returns></returns>
    public async Task<bool> IsGameExeExistsAsync(GameId gameId, string? installPath = null, CancellationToken cancellation = default)
    {
        installPath ??= GetGameInstallPath(gameId);
        if (!string.IsNullOrWhiteSpace(installPath))
        {
            var exe = ResolveGameExePath(gameId, installPath, await GetGameExeNameAsync(gameId, cancellation));
            return File.Exists(exe);
        }
        return false;
    }


    /// <summary>
    /// 获取游戏进程
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public async Task<Process?> GetGameProcessAsync(GameId gameId, CancellationToken cancellation)
    {
        int currentSessionId = Process.GetCurrentProcess().SessionId;
        var name = (await GetGameExeNameAsync(gameId, cancellation)).Replace(".exe", "");
        return Process.GetProcessesByName(name).Where(x => x.SessionId == currentSessionId && !IsProcessPending(x)).FirstOrDefault();
    }


    /// <summary>
    /// 检测进程挂起
    /// </summary>
    /// <param name="process"></param>
    /// <returns></returns>
    public static bool IsProcessPending(Process process)
    {
        try
        {
            if (process.HasExited)
            {
                return false;
            }
            foreach (ProcessThread thread in process.Threads)
            {
                if (thread.ThreadState is not System.Diagnostics.ThreadState.Wait)
                {
                    return false;
                }
                else if (thread.WaitReason is not ThreadWaitReason.Suspended)
                {
                    return false;
                }
            }
            return true;
        }
        catch { }
        return true;
    }


    /// <summary>
    /// 启动游戏
    /// </summary>
    /// <returns></returns>
    public async Task<Process?> StartGameAsync(GameId gameId, string? installPath = null, CancellationToken cancellation = default)
    {
        const int ERROR_CANCELLED = 0x000004C7;
        try
        {
            if (await GetGameProcessAsync(gameId, cancellation) is Process existingProcess)
            {
                throw new Exception($"Game is running: {existingProcess.ProcessName}.exe ({existingProcess.Id}).");
            }
            string? exe = null, verb = null;
            if (Directory.Exists(installPath))
            {
                var e = ResolveGameExePath(gameId, installPath!, await GetGameExeNameAsync(gameId, cancellation));
                if (File.Exists(e))
                {
                    exe = e;
                }
            }
            bool thirdPartyTool = false;
            if (string.IsNullOrWhiteSpace(exe) && AppConfig.GetEnableThirdPartyTool(gameId))
            {
                exe = GetThirdPartyToolPath(gameId);
                if (File.Exists(exe))
                {
                    thirdPartyTool = true;
                    verb = Path.GetExtension(exe) is ".exe" or ".bat" ? "runas" : "";
                }
                else
                {
                    exe = null;
                    SetThirdPartyToolPath(gameId, null);
                    _logger.LogWarning("Third party tool not found: {path}", exe);
                }
            }
            if (string.IsNullOrWhiteSpace(exe))
            {
                var folder = GetGameInstallPath(gameId);
                var name = await GetGameExeNameAsync(gameId, cancellation);
                exe = ResolveGameExePath(gameId, folder ?? "", name);
                verb = "runas";
                // 占位：蛮啾游戏由游戏自身申请管理员权限，启动器不提权
                if (ManjuuGameConstants.IsManjuuGame(gameId.GameBiz.Value) || gameId.GameBiz.Value is "azurpromilia_jp" or "azurpromilia_kr" || SilverPalaceGame.IsSilverPalace(gameId.GameBiz.Value))
                {
                    verb = null;
                }
                if (!File.Exists(exe))
                {
                    _logger.LogWarning("Game exe not found: {path}", exe);
                    throw new FileNotFoundException("Game exe not found", name);
                }
            }

            bool isThirdParty = IsThirdPartyGameBiz(gameId.GameBiz);
            CancellationToken token = CancellationTokenSource.CreateLinkedTokenSource(cancellation, new CancellationTokenSource(3000).Token).Token;
            var sb = new StringBuilder();
            if (isThirdParty)
            {
                // 占位：第三方游戏使用各自启动参数，不参与 HoYoPlay 的 DX12 / 票证流程
                if (ManjuuGameConstants.IsManjuuGame(gameId.GameBiz.Value) || gameId.GameBiz.Value is "azurpromilia_jp" or "azurpromilia_kr")
                {
                    sb.Append(ManjuuGameConstants.LaunchArgument);
                }
                if (gameId.GameBiz.Value is "endfield_cn" or "endfield_global" && AppConfig.GetEnableDX11(gameId) is true)
                {
                    sb.Append(" -force-d3d11");
                }
                string? userArgument = AppConfig.GetStartArgument(gameId)?.Trim();
                if (WutheringWavesGame.IsWutheringWaves(gameId.GameBiz))
                {
                    // 鸣潮 3.7+ 需要 -krqlv=<sd|hd|uhd> 声明资源档位；未传入时按已安装档位自动补齐。
                    if (string.IsNullOrWhiteSpace(userArgument) || !userArgument.Contains("-krqlv", StringComparison.OrdinalIgnoreCase))
                    {
                        string tier = WutheringWavesGame.GetInstalledResourceTier(GetGameInstallPath(gameId) ?? "");
                        sb.Append($" -krqlv={tier}");
                    }
                    // 与官方启动器“以 DX11 启动游戏”选项一致，勾选后追加 -dx11。
                    if (AppConfig.GetEnableDX11(gameId) is true)
                    {
                        sb.Append(" -dx11");
                    }
                }
                if (!string.IsNullOrWhiteSpace(userArgument))
                {
                    sb.Append(' ').Append(userArgument);
                }
            }
            else
            {
                sb.Append(AppConfig.GetStartArgument(gameId)?.Trim());
                await AppendDX12Async(sb, gameId, token);
                await AppendLoginAuthTicketAsync(sb, gameId, token);
                SetGenshinEnableHDR(gameId);
            }
            string arg = sb.ToString();

            if (!thirdPartyTool && !isThirdParty && AppConfig.StartGameWithCMD)
            {
                arg = $"""/c start "" /d "{Path.GetDirectoryName(exe)}" "{exe}" {arg}""";
                exe = "cmd.exe";
            }

            // 终末地会校验直接父进程必须是官方签名的 Games.exe，直接启动会被拒绝。
            // 通过管理员辅助进程把游戏目录里的官方签名文件伪装成挂起的 Games.exe 父进程。
            if (gameId.GameBiz.Value is "endfield_cn" or "endfield_global")
            {
                string? gamePath = Path.GetDirectoryName(exe);
                if (!string.IsNullOrWhiteSpace(gamePath))
                {
                    string workerArguments = $"{EndfieldLaunchWorker.Command} \"{gamePath}\" \"{arg}\"";
                    _logger.LogInformation("Start Endfield through parent bridge: {path}", gamePath);
                    Process? worker = Process.Start(new ProcessStartInfo
                    {
                        FileName = AppConfig.StarwardExecutePath,
                        Arguments = workerArguments,
                        Verb = "runas",
                        UseShellExecute = true,
                        WorkingDirectory = AppContext.BaseDirectory,
                    });
                    if (worker is not null)
                    {
                        // worker 是辅助进程，不是游戏进程；按游戏 exe 名等待并记录真正的 Endfield.exe。
                        Process? game = await _playTimeRecorderService.StartProcessToLogAsync(gameId);
                        return game ?? worker;
                    }
                }
            }

            SilverPalaceLaunchSession? silverPalaceSession = null;
            if (SilverPalaceGame.IsSilverPalace(gameId.GameBiz.Value))
            {
                // 游戏会校验官方启动器写入共享内存的 Ticket，直接启动会在数秒后无声退出。
                silverPalaceSession = SilverPalaceLaunchSession.Create(exe!, gameId.GameBiz.Value);
                arg = $"SilverPalace -Key={silverPalaceSession.KeyArgument}" + (string.IsNullOrWhiteSpace(arg) ? "" : " " + arg);
                _logger.LogInformation("Start Silver Palace with launcher handshake: {path}", exe);
            }
            var info = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = arg,
                UseShellExecute = !(ManjuuGameConstants.IsManjuuGame(gameId.GameBiz.Value) || gameId.GameBiz.Value is "azurpromilia_jp" or "azurpromilia_kr" || SilverPalaceGame.IsSilverPalace(gameId.GameBiz.Value)),
                Verb = verb,
                WorkingDirectory = Path.GetDirectoryName(exe),
            };
            if (ManjuuGameConstants.IsManjuuGame(gameId.GameBiz.Value))
            {
                ManjuuGameProfile profile = ManjuuGameConstants.GetGameProfile(gameId.GameBiz.Value);
                // 与官方启动器一致地传入渠道信息环境变量；登录态留空，由游戏内 SDK 自行登录。
                info.Environment["manjuu_user_info"] = System.Text.Json.JsonSerializer.Serialize(new
                {
                    uid = "",
                    utoken = "",
                    accountType = 0,
                });
                info.Environment["manjuu_channel_info"] = System.Text.Json.JsonSerializer.Serialize(new
                {
                    channelCode = profile.ChannelCode,
                    subChannelCode = profile.SubChannelCode,
                    tapLoginSwitch = true,
                    initTraceId = "",
                    currentTraceId = "",
                    previousTraceId = "",
                });
            }
            Process? process;
            try
            {
                process = Process.Start(info);
            }
            catch
            {
                silverPalaceSession?.Dispose();
                throw;
            }
            if (process != null)
            {
                silverPalaceSession?.AttachToProcess(process);
                if (thirdPartyTool || AppConfig.StartGameWithCMD)
                {
                    return await _playTimeRecorderService.StartProcessToLogAsync(gameId);
                }
                else
                {
                    await _playTimeRecorderService.StartProcessToLogAsync(gameId, process.Id);
                    return process;
                }
            }
            else
            {
                silverPalaceSession?.Dispose();
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
        {
            // Operation canceled
            _logger.LogInformation("Start game operation canceled.");
        }
        return null;
    }


    private async Task AppendDX12Async(StringBuilder sb, GameId gameId, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested)
        {
            return;
        }
        try
        {
            var gameConfig = await _hoYoPlayService.GetGameConfigAsync(gameId, cancellation, softTimeoutOverrite: TimeSpan.FromSeconds(2));
            if (gameConfig?.EnableDxSwitch is true)
            {
                var dxConfig = await _hoYoPlayService.GetDXConfigAsync(gameId, GPUInfoHelper.GetGPUInfos(), cancellation, softTimeoutOverrite: TimeSpan.FromSeconds(2));
                if (dxConfig?.EnableDXSwitch is true)
                {
                    sb.Append(' ');
                    bool? enable = AppConfig.GetEnableDX12(gameId);
                    if (dxConfig.AutoMode && enable.HasValue)
                    {
                        sb.Append(enable.Value ? dxConfig.CmdArgs : dxConfig.DX11CmdArgs);
                    }
                    else if (enable.HasValue)
                    {
                        sb.Append(enable.Value ? dxConfig.CmdArgs : dxConfig.DX11CmdArgs);
                    }
                    else
                    {
                        sb.Append(dxConfig.UseDX12ByDefault ? dxConfig.CmdArgs : dxConfig.DX11CmdArgs);
                    }
                }
            }
        }
        catch { }
    }


    private async Task AppendLoginAuthTicketAsync(StringBuilder sb, GameId gameId, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested)
        {
            return;
        }
        try
        {
            if (AppConfig.AuthLoginGameByPassportAccount)
            {
                string? ticket = await _passportService.CreateAuthTicketAsync(gameId, cancellation);
                if (!string.IsNullOrWhiteSpace(ticket))
                {
                    sb.Append($" login_auth_ticket={ticket}");
                    if (AppConfig.IsAppInRemovableStorage)
                    {
                        sb.Append(" login_storage_type=session");
                    }
                    else
                    {
                        sb.Append(" login_storage_type=local");
                    }
                    if (gameId.GameBiz.IsGlobalServer())
                    {
                        sb.Append(" login_third_party=email");
                    }
                }
            }
        }
        catch { }
    }


    private void SetGenshinEnableHDR(GameId gameId)
    {
        if (gameId.GameBiz.Game is GameBiz.hk4e)
        {
            GameSettingService.SetGenshinEnableHDR(gameId.GameBiz, AppConfig.EnableGenshinHDR);
        }
    }


    #endregion



    #region Third Party Tool


    /// <summary>
    /// 获取第三方工具路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <returns></returns>
    public static string? GetThirdPartyToolPath(GameId gameId)
    {
        string? path = AppConfig.GetThirdPartyToolPath(gameId);
        if (!string.IsNullOrWhiteSpace(path))
        {
            path = GetFullPathIfRelativePath(path);
        }
        if (File.Exists(path))
        {
            return path;
        }
        else
        {
            AppConfig.SetThirdPartyToolPath(gameId, null);
            return null;
        }
    }


    /// <summary>
    /// 设置第三方工具路径
    /// </summary>
    /// <param name="gameId"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string? SetThirdPartyToolPath(GameId gameId, string? path)
    {
        if (File.Exists(path))
        {
            path = Path.GetFullPath(path);
            string relativePath = GetRelativePathIfInRemovableStorage(path, out bool removable);
            AppConfig.SetThirdPartyToolPath(gameId, relativePath);
        }
        else
        {
            path = null;
            AppConfig.SetThirdPartyToolPath(gameId, null);
        }
        return path;
    }


    #endregion


}
