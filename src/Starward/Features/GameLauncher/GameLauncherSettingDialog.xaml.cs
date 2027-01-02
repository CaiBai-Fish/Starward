using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Display;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Features.Background;
using Starward.Features.GameInstall;
using Starward.Features.GamePlugin;
using Starward.Features.GameSelector;
using Starward.Features.GameSetting;
using Starward.GameInstall;
using Starward.GameInstall.HotUpdate;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.System;

namespace Starward.Features.GameLauncher;


public sealed partial class GameLauncherSettingDialog : ContentDialogBase
{

    private readonly ILogger<GameLauncherSettingDialog> _logger = AppConfig.GetLogger<GameLauncherSettingDialog>();

    private readonly HoYoPlayService _hoyoPlayService = AppConfig.GetService<HoYoPlayService>();

    private readonly GameLauncherService _gameLauncherService = AppConfig.GetService<GameLauncherService>();

    private readonly GameInstallService _gameInstallService = AppConfig.GetService<GameInstallService>();

    private readonly BackgroundService _backgroundService = AppConfig.GetService<BackgroundService>();

    private readonly GenshinDispatchClient _genshinDispatchClient = AppConfig.GetService<GenshinDispatchClient>();

    private readonly EndfieldDlssPluginService _endfieldDlssPluginService = new();


    public GameLauncherSettingDialog()
    {
        this.InitializeComponent();
    }


    public GameId CurrentGameId { get; set; }

    public GameBiz CurrentGameBiz { get; set; }



    private void FlipView_Settings_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var grid = VisualTreeHelper.GetChild(FlipView_Settings, 0);
            if (grid != null)
            {
                var count = VisualTreeHelper.GetChildrenCount(grid);
                if (count > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var child = VisualTreeHelper.GetChild(grid, i);
                        if (child is Button button)
                        {
                            button.IsHitTestVisible = false;
                            button.Opacity = 0;
                        }
                        else if (child is ScrollViewer scrollViewer)
                        {
                            scrollViewer.PointerWheelChanged += (_, e) => e.Handled = true;
                        }
                    }
                }
            }
        }
        catch { }
    }


    private void NavigationView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        try
        {
            if (args.InvokedItemContainer?.Tag is string index && int.TryParse(index, out int target))
            {
                int steps = target - FlipView_Settings.SelectedIndex;
                if (steps > 0)
                {
                    for (int i = 0; i < steps; i++)
                    {
                        FlipView_Settings.SelectedIndex++;
                    }
                }
                else
                {
                    for (int i = 0; i < -steps; i++)
                    {
                        FlipView_Settings.SelectedIndex--;
                    }
                }
            }
        }
        catch { }
    }


    protected override async void OnLoaded()
    {
        CurrentGameBiz = CurrentGameId?.GameBiz ?? default;
        CheckCanRepairGame();
        await InitializeBasicInfoAsync();
        InitializeStartArgument();
        InitializeCustomBg();
        await InitializeGraphicsSettingAsync();
        await InitializeResourceManageAsync();
        await InitializeEndfieldDlssAsync();
    }


    protected override void OnUnloaded()
    {
        FlipView_Settings.Items.Clear();
        UnloadGraphicsSetting();
    }



    #region 基本信息


    public PinnedGameIcon CurrentGameBizIcon { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 安装路径
    /// </summary>
    public string? InstallPath { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 文件夹大小
    /// </summary>
    public string? GameSize { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 是否可以卸载和修复
    /// </summary>
    public bool UninstallAndRepairEnabled { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 是否启用公告
    /// </summary>
    public bool EnableBannerAndPost
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.EnableBannerAndPost = value;
                WeakReferenceMessenger.Default.Send(new GameAnnouncementSettingChangedMessage());
            }
        }
    } = AppConfig.EnableBannerAndPost;

    /// <summary>
    /// 是否启用游戏公告红点
    /// </summary>
    public bool DisableGameNoticeRedHot
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.DisableGameNoticeRedHot = value;
                WeakReferenceMessenger.Default.Send(new GameAnnouncementSettingChangedMessage());
            }
        }
    } = AppConfig.DisableGameNoticeRedHot;


    private async Task InitializeBasicInfoAsync()
    {
        try
        {
            InstallPath = GameLauncherService.GetGameInstallPath(CurrentGameId, out bool storageRemoved);
            GameSize = GetSize(InstallPath);
            if (await _gameLauncherService.GetGameProcessAsync(CurrentGameId, UnloadCancellationToken) is null)
            {
                UninstallAndRepairEnabled = InstallPath != null && !storageRemoved;
            }
            else
            {
                UninstallAndRepairEnabled = false;
            }
            var gameInfo = await _hoyoPlayService.GetGameInfoAsync(CurrentGameId);
            var launcher = LauncherConfigModel.FromId(_hoyoPlayService.GetLauncherConfig(CurrentGameId)?.Id);
            if (gameInfo is not null && launcher is not null)
            {
                var icon = new PinnedGameIcon(launcher, gameInfo);
                if (gameInfo.GameServerConfigs?.FirstOrDefault(x => x.GameId == CurrentGameId.Id) is GameServerConfig serverConfig)
                {
                    icon.GameName = serverConfig.I18nName;
                }
                CurrentGameBizIcon = icon;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "InitializeBasicInfoAsync ({biz})", CurrentGameBiz);
        }
    }


    private static string? GetSize(string? path)
    {
        if (!Directory.Exists(path))
        {
            return null;
        }
        var size = new DirectoryInfo(path).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
        var gb = (double)size / (1 << 30);
        return $"{gb:F2}GB";
    }


    /// <summary>
    /// 打开游戏安装文件夹
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenInstalGameFolderAsync()
    {
        try
        {
            if (Directory.Exists(InstallPath))
            {
                await Launcher.LaunchUriAsync(new Uri(InstallPath));
            }
        }
        catch { }
    }


    /// <summary>
    /// 删除游戏安装路径
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task DeleteGameInstllPathAsync()
    {
        try
        {
            _gameLauncherService.ChangeGameInstallPath(CurrentGameId, null);
            WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
            await InitializeBasicInfoAsync();
            await TryStopGameInstallTaskAsync();
        }
        catch { }
    }


    /// <summary>
    /// 定位游戏路径
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task LocateGameAsync()
    {
        try
        {
            string? previousInstallPath = InstallPath;
            string? folder = await FileDialogHelper.PickFolderAsync(this.XamlRoot);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                if (DriveHelper.GetDriveType(folder) is DriveType.Network && !new Uri(folder).IsUnc)
                {
                    TextBlock_NetworkDriveWarning.Visibility = Visibility.Visible;
                }
                else
                {
                    TextBlock_NetworkDriveWarning.Visibility = Visibility.Collapsed;
                    _gameLauncherService.ChangeGameInstallPath(CurrentGameId, folder);
                    await InitializeBasicInfoAsync();
                    WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
                    if (previousInstallPath != folder)
                    {
                        await TryStopGameInstallTaskAsync();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Locate game failed {GameBiz}", CurrentGameBiz);
        }
    }


    /// <summary>
    /// 检查是否可以修复游戏
    /// </summary>
    private void CheckCanRepairGame()
    {
        if (_gameInstallService.GetGameInstallTask(CurrentGameId) is GameInstallProgress task)
        {
            if (task.State is not RunnerState.Stop and not RunnerState.Finish)
            {
                Button_RepairGame.IsEnabled = false;
            }
        }
    }


    /// <summary>
    /// 修复游戏
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task RepairGameAsync()
    {
        try
        {
            if (!Directory.Exists(InstallPath))
            {
                return;
            }
            GameInstallProgress? task = await _gameInstallService.StartRepairAsync(CurrentGameId, InstallPath, UnloadCancellationToken);
            if (task is not null && task.State is not RunnerState.Stop and not RunnerState.Error)
            {
                WeakReferenceMessenger.Default.Send(new GameInstallTaskStartedMessage(task));
                Close();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Repair game internal {GameBiz}", CurrentGameBiz);
        }
    }


    public string? UninstallError { get; set => SetProperty(ref field, value); }


    [RelayCommand]
    private void ShowUninstallGameWarning()
    {
        try
        {
            if (Directory.Exists(InstallPath))
            {
                string installPath = Path.GetFullPath(InstallPath);
                if (Path.GetPathRoot(InstallPath) == InstallPath)
                {
                    // 不能删除驱动器根目录
                    UninstallError = Lang.GameLauncherSettingDialog_CannotDeleteTheDriveRootDirectory;
                    return;
                }
                if (Directory.Exists(AppConfig.UserDataFolder))
                {
                    string userDataFolder = Path.GetFullPath(AppConfig.UserDataFolder);
                    if (userDataFolder.StartsWith(installPath))
                    {
                        // Starward 数据文件夹位于游戏文件夹内，删除游戏时会一并删除。请在设置页面修改数据文件夹位置后重试。
                        UninstallError = Lang.GameLauncherSettingDialog_UninstallGameUserDataFolderWarning;
                        return;
                    }
                }
                string baseFolder = AppContext.BaseDirectory.TrimEnd('/', '\\');
                if (baseFolder.StartsWith(installPath))
                {
                    // Starward 程序位于游戏文件夹内，删除游戏时会一并被删除。请将程序移出游戏文件夹后重试。
                    UninstallError = Lang.GameLauncherSettingDialog_UninstallGameStarwardProgramFolderWarning;
                    return;
                }
                Grid_UninstallWarning.Visibility = Visibility.Visible;
            }
            else
            {
                _ = InitializeBasicInfoAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Show uninstall game warning {GameBiz}", CurrentGameBiz);
        }
    }


    [RelayCommand]
    private async Task UninstallGameAsync()
    {
        try
        {
            UninstallError = null;
            if (await _gameLauncherService.GetGameProcessAsync(CurrentGameId, UnloadCancellationToken) is not null)
            {
                UninstallError = Lang.LauncherPage_GameIsRunning;
                await InitializeBasicInfoAsync();
                return;
            }
            if (Directory.Exists(InstallPath))
            {
                if (await _gameInstallService.StartUninstallAsync(CurrentGameId, InstallPath, UnloadCancellationToken))
                {
                    _logger.LogInformation("""
                        Uninstall game finished:
                        GameId: {gameId} {gameBiz}
                        InstallPath: {installPath}
                        """, CurrentGameId.Id, CurrentGameId.GameBiz, InstallPath);
                    Grid_UninstallWarning.Visibility = Visibility.Collapsed;
                    WeakReferenceMessenger.Default.Send(new GameInstallPathChangedMessage());
                    CheckCanRepairGame();
                    await InitializeBasicInfoAsync();
                }
            }
            else
            {
                await InitializeBasicInfoAsync();
            }
        }
        catch (Exception ex)
        {
            UninstallError = ex.Message;
            _logger.LogError(ex, "Uninstall game failed {GameBiz}", CurrentGameBiz);
        }
    }


    private async Task TryStopGameInstallTaskAsync()
    {
        try
        {
            if (_gameInstallService.GetGameInstallTask(CurrentGameId) is GameInstallProgress task)
            {
                if (task.State is not RunnerState.Stop and not RunnerState.Finish)
                {
                    await _gameInstallService.StopTaskAsync(task);
                    await Task.Delay(1000);
                    CheckCanRepairGame();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Try stop game install task {GameBiz}", CurrentGameBiz);
        }
    }


    #endregion



    #region 启动参数


    /// <summary>
    /// 命令行启动参数
    /// </summary>
    public string? StartGameArgument
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.SetStartArgument(CurrentGameId, value);
            }
        }
    }

    /// <summary>
    /// 是否启用第三方工具
    /// </summary>
    public bool EnableThirdPartyTool
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.SetEnableThirdPartyTool(CurrentGameId, value);
            }
        }
    }

    /// <summary>
    /// 第三方工具路径
    /// </summary>
    public string? ThirdPartyToolPath
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                GameLauncherService.SetThirdPartyToolPath(CurrentGameId, value);
            }
        }
    }

    /// <summary>
    /// 使用 CMD 启动游戏
    /// </summary>
    public bool StartGameWithCMD
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.StartGameWithCMD = value;
            }
        }
    } = AppConfig.StartGameWithCMD;



    private void InitializeStartArgument()
    {
        StartGameArgument = AppConfig.GetStartArgument(CurrentGameId);
        EnableThirdPartyTool = AppConfig.GetEnableThirdPartyTool(CurrentGameId);
        ThirdPartyToolPath = GameLauncherService.GetThirdPartyToolPath(CurrentGameId);
    }


    /// <summary>
    /// 修改第三方启动工具路径
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task ChangeThirdPartyPathAsync()
    {
        try
        {
            var file = await FileDialogHelper.PickSingleFileAsync(this.XamlRoot);
            if (File.Exists(file))
            {
                ThirdPartyToolPath = file;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change third party tool path ({biz})", CurrentGameBiz);
        }
    }


    /// <summary>
    /// 打开第三方工具文件夹
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenThirdPartyToolFolderAsync()
    {
        try
        {
            if (File.Exists(ThirdPartyToolPath))
            {
                var folder = Path.GetDirectoryName(ThirdPartyToolPath);
                var file = await StorageFile.GetFileFromPathAsync(ThirdPartyToolPath);
                var option = new FolderLauncherOptions();
                option.ItemsToSelect.Add(file);
                await Launcher.LaunchFolderPathAsync(folder, option);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open third party tool folder {folder}", ThirdPartyToolPath);
        }
    }


    /// <summary>
    /// 删除第三方工具路径
    /// </summary>
    [RelayCommand]
    private void DeleteThirdPartyToolPath()
    {
        ThirdPartyToolPath = null;
    }


    #endregion



    #region 自定义背景


    /// <summary>
    /// 自定义背景，文件名，存储在 UserDataFolder/bg
    /// </summary>
    public string? CustomBg { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// 修改背景错误信息
    /// </summary>
    public string? ChangeBgError { get; set => SetProperty(ref field, value); }


    private void InitializeCustomBg()
    {
        try
        {
            CustomBg = AppConfig.GetCustomBg(CurrentGameId);
        }
        catch { }
    }


    /// <summary>
    /// 修改自定义背景
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task ChangeCustomBgAsync()
    {
        try
        {
            ChangeBgError = null;
            string? name = await _backgroundService.ChangeCustomBackgroundFileAsync(this.XamlRoot);
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }
            CustomBg = name;
            AppConfig.SetCustomBg(CurrentGameId, name);
            await AppBackground.Current.UpdateBackgroundAsync();
        }
        catch (COMException ex)
        {
            ChangeBgError = Lang.GameLauncherSettingDialog_CannotDecodeFile;
            _logger.LogError(ex, "Change custom background failed");
        }
        catch (Exception ex)
        {
            ChangeBgError = Lang.GameLauncherSettingDialog_AnUnknownErrorOccurredPleaseCheckTheLogs;
            _logger.LogError(ex, "Change custom background failed");
        }
    }


    /// <summary>
    /// 打开自定义背景文件
    /// </summary>
    /// <returns></returns>
    [RelayCommand]
    private async Task OpenCustomBgAsync()
    {
        try
        {
            string path = Path.Join(AppConfig.UserDataFolder, "bg", CustomBg);
            if (File.Exists(path))
            {
                await Launcher.LaunchUriAsync(new Uri(path));
            }
        }
        catch { }
    }


    /// <summary>
    /// 删除自定义背景
    /// </summary>
    [RelayCommand]
    private void DeleteCustomBg()
    {
        CustomBg = null;
        AppConfig.SetCustomBg(CurrentGameId, null);
        _ = AppBackground.Current.UpdateBackgroundAsync();
    }


    /// <summary>
    /// 视频背景音量
    /// </summary>
    public int VideoBgVolume
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(VideoBgVolumeButtonIcon));
                AppBackground.Current.VideoBgVolume = value;
            }
        }
    } = AppConfig.VideoBgVolume;


    /// <summary>
    /// 音量图标
    /// </summary>
    public string VideoBgVolumeButtonIcon => VideoBgVolume switch
    {
        > 66 => "\uE995",
        > 33 => "\uE994",
        > 1 => "\uE993",
        _ => "\uE992",
    };


    private int notMuteVolume = 100;

    /// <summary>
    /// 静音
    /// </summary>
    [RelayCommand]
    private void Mute()
    {
        if (VideoBgVolume > 0)
        {
            notMuteVolume = VideoBgVolume;
            VideoBgVolume = 0;
        }
        else
        {
            VideoBgVolume = notMuteVolume;
        }
    }


    #endregion



    #region 图形设置


    private async Task InitializeGraphicsSettingAsync()
    {
        try
        {
            if (CurrentGameId.GameBiz.Game is GameBiz.hk4e)
            {
                StackPanel_GenshinHDR.Visibility = Visibility.Visible;
                NavigationViewItem_GraphicsSetting.Visibility = Visibility.Visible;
                _displayInformation = DisplayInformation.CreateForWindowId(this.XamlRoot.GetAppWindow().Id);
                _displayInformation.AdvancedColorInfoChanged += DisplayInformation_AdvancedColorInfoChanged;
                UpdateHdrState(_displayInformation);
            }
            if (CurrentGameId.GameBiz.Game is GameBiz.hkrpg)
            {
                StackPanel_StarRailFPS.Visibility = Visibility.Visible;
                NavigationViewItem_GraphicsSetting.Visibility = Visibility.Visible;
                ComboBox_StarRailFPS.SelectedIndex = GameSettingService.GetStarRailFPSIndex(CurrentGameId.GameBiz);
                ComboBox_StarRailFPS.SelectionChanged += ComboBox_StarRailFPS_SelectionChanged;
            }
            var gameConfig = await _hoyoPlayService.GetGameConfigAsync(CurrentGameId, UnloadCancellationToken);
            if (gameConfig?.EnableDxSwitch is true)
            {
                var dxConfig = await _hoyoPlayService.GetDXConfigAsync(CurrentGameId, GPUInfoHelper.GetGPUInfos(), UnloadCancellationToken);
                if (dxConfig?.EnableDXSwitch is true && dxConfig.AutoMode)
                {
                    ComboBox_DXRenderMode.Visibility = Visibility.Visible;
                    NavigationViewItem_GraphicsSetting.Visibility = Visibility.Visible;
                    ComboBox_DXRenderMode.SelectedIndex = AppConfig.GetEnableDX12(CurrentGameId) switch
                    {
                        null => 0,
                        false => 1,
                        true => 2,
                    };
                    ComboBox_DXRenderMode.SelectionChanged += ComboBox_DXRenderMode_SelectionChanged;
                }
            }
        }
        catch { }
    }


    private void UnloadGraphicsSetting()
    {
        try
        {
            if (_displayInformation is not null)
            {
                _displayInformation.AdvancedColorInfoChanged -= DisplayInformation_AdvancedColorInfoChanged;
                _displayInformation.Dispose();
                _displayInformation = null;
            }
            ComboBox_DXRenderMode.SelectionChanged -= ComboBox_DXRenderMode_SelectionChanged;
            ComboBox_StarRailFPS.SelectionChanged -= ComboBox_StarRailFPS_SelectionChanged;
        }
        catch { }
    }



    private DisplayInformation? _displayInformation;

    public bool EnableGenshinHDR
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.EnableGenshinHDR = value;
            }
        }
    } = AppConfig.EnableGenshinHDR;

    public bool HDRNotSupported { get; set => SetProperty(ref field, value); }

    public bool HDRNotEnabled { get; set => SetProperty(ref field, value); }

    private void DisplayInformation_AdvancedColorInfoChanged(DisplayInformation sender, object args)
    {
        UpdateHdrState(sender);
    }

    private void UpdateHdrState(DisplayInformation displayInformation)
    {
        try
        {
            HDRNotEnabled = false;
            HDRNotSupported = false;
            var info = displayInformation.GetAdvancedColorInfo();
            if (!info.IsAdvancedColorKindAvailable(DisplayAdvancedColorKind.HighDynamicRange))
            {
                HDRNotSupported = true;
            }
            else if (info.CurrentAdvancedColorKind is not DisplayAdvancedColorKind.HighDynamicRange)
            {
                HDRNotEnabled = true;
            }
        }
        catch { }
    }



    private void ComboBox_StarRailFPS_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            GameSettingService.SetStarRailFPSIndex(CurrentGameId.GameBiz, ComboBox_StarRailFPS.SelectedIndex);
        }
        catch { }
    }



    private void ComboBox_DXRenderMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        AppConfig.SetEnableDX12(CurrentGameId, ComboBox_DXRenderMode.SelectedIndex switch
        {
            1 => false,
            2 => true,
            _ => null,
        });
    }


    #endregion



    #region 资源管理



    public bool EnableCutsceneManage
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                AppConfig.SetEnableCutsceneManage(CurrentGameId, value);
            }
        }
    }

    public string? ResourceManageError { get; set => SetProperty(ref field, value); }

    public string CutsceneSizeText { get; set => SetProperty(ref field, value); }



    private async Task InitializeResourceManageAsync()
    {
        const double GB = 1 << 30;
        try
        {
            if (CurrentGameId.GameBiz.Game is not GameBiz.hk4e)
            {
                return;
            }
            if (InstallPath is null)
            {
                return;
            }
            var launcher = _hoyoPlayService.GetLauncherConfig(CurrentGameId);
            if (launcher is null || launcher.IsBeta)
            {
                return;
            }
            EnableCutsceneManage = AppConfig.GetEnableCutsceneManage(CurrentGameId);
            NavigationViewItem_ResourceManagement.Visibility = Visibility.Visible;

            var branch = await _hoyoPlayService.GetGameBranchAsync(CurrentGameId, UnloadCancellationToken);
            if (branch is not null)
            {
                var collection = await _genshinDispatchClient.GetCutsceneCollectionAsync(CultureInfo.CurrentUICulture.Name, UnloadCancellationToken);
                var dispatchInfo = collection.Dispatch.GetValueOrDefault($"{(CurrentGameId.GameBiz.IsChinaServer() ? "CN" : "OS")}RELWin{branch.Main.Tag}");
                if (dispatchInfo is not null)
                {
                    long size = dispatchInfo.Cutscene.Sum(x => x.Size);
                    long existSize = 0;
                    long count = 0;
                    foreach (CutsceneInfo item in dispatchInfo.Cutscene)
                    {
                        string path = Path.Join(InstallPath, item.Path);
                        if (File.Exists(path))
                        {
                            existSize += item.Size;
                            count++;
                        }
                    }
                    CutsceneSizeText = $"{(existSize) / GB:F2}/{size / GB:F2} GB";
                    StackPanel_CutsceneSize.Visibility = Visibility.Visible;
                    if (_gameInstallService.GetGameInstallTask(CurrentGameId) is null && await _gameLauncherService.GetGameProcessAsync(CurrentGameId, UnloadCancellationToken) is null)
                    {
                        Button_ManageResource.IsEnabled = true;
                        TextBlock_GameOrInstallRunning.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        Button_ManageResource.IsEnabled = false;
                        TextBlock_GameOrInstallRunning.Visibility = Visibility.Visible;
                    }
                    Button_ManageResource.Visibility = Visibility.Visible;
                }
                else
                {
                    ResourceManageError = Lang.GameLauncherSettingDialog_CutsceneResourceManifestIsUnavailable;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "InitializeResourceManageAsync");
            ResourceManageError = ex.Message;
        }
    }



    [RelayCommand]
    private void OpenCutsceneWindow()
    {
        new CutsceneResourceWindow() { CurrentGameId = CurrentGameId }.Show();
    }



    /// <summary>
    /// 打开当前游戏的日志文件夹，并选中主日志文件。
    /// </summary>
    [RelayCommand]
    private async Task OpenLogFolderAsync()
    {
        try
        {
            string? logFolder = null;
            if (!string.IsNullOrWhiteSpace(InstallPath) && Directory.Exists(InstallPath))
            {
                // Unity 在 * _Data/app.info 中记录公司名和产品名，游戏日志位于 LocalLow 下的同名目录。
                string? appInfo = Directory.EnumerateDirectories(InstallPath, "*_Data")
                    .Select(x => Path.Join(x, "app.info"))
                    .FirstOrDefault(File.Exists);
                if (appInfo is not null)
                {
                    string[] lines = await File.ReadAllLinesAsync(appInfo);
                    if (lines.Length >= 2 && !string.IsNullOrWhiteSpace(lines[0]) && !string.IsNullOrWhiteSpace(lines[1]))
                    {
                        string folder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", lines[0].Trim(), lines[1].Trim());
                        if (Directory.Exists(folder))
                        {
                            logFolder = folder;
                        }
                    }
                }
            }
            if (logFolder is null)
            {
                InAppToast.MainWindow?.Warning(null, Lang.GameSettingPage_GameLogNotFound);
                return;
            }
            string? logFile = new[] { "output_log.txt", "Player.log" }
                .Select(x => Path.Join(logFolder, x))
                .FirstOrDefault(File.Exists);
            if (logFile is not null)
            {
                var item = await StorageFile.GetFileFromPathAsync(logFile);
                var options = new FolderLauncherOptions();
                options.ItemsToSelect.Add(item);
                await Launcher.LaunchFolderPathAsync(logFolder, options);
            }
            else
            {
                await Launcher.LaunchFolderPathAsync(logFolder);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open game log folder {GameBiz}", CurrentGameBiz);
        }
    }




    #endregion



    #region 终末地 DLSS 插件


    private EndfieldDlssStatus? _endfieldDlssStatus;

    private string? _endfieldDlssPendingAction;

    public string? EndfieldDlssStatusText { get; set => SetProperty(ref field, value); }

    public string? EndfieldDlssChecksText { get; set => SetProperty(ref field, value); }

    public string? EndfieldDlssInstallButtonText { get; set => SetProperty(ref field, value); }

    public string? EndfieldDlssMessage { get; set => SetProperty(ref field, value); }

    public string? EndfieldDlssConfirmText { get; set => SetProperty(ref field, value); }

    public string? EndfieldDlssConfirmButtonText { get; set => SetProperty(ref field, value); }

    public bool CanInstallEndfieldDlss { get; set => SetProperty(ref field, value); }

    public bool CanUninstallEndfieldDlss { get; set => SetProperty(ref field, value); }

    public bool IsEndfieldDlssBusy { get; set => SetProperty(ref field, value); }

    public double EndfieldDlssProgressValue { get; set => SetProperty(ref field, value); }


    private static bool IsEndfieldGame(GameBiz gameBiz) => gameBiz.Value is "endfield_cn" or "endfield_global";


    private async Task InitializeEndfieldDlssAsync()
    {
        try
        {
            if (!IsEndfieldGame(CurrentGameBiz))
            {
                return;
            }
            NavigationViewItem_EndfieldDlss.Visibility = Visibility.Visible;
            await LoadEndfieldDlssStatusAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize Endfield DLSS plugin settings");
        }
    }


    [RelayCommand]
    private async Task RefreshEndfieldDlssAsync()
    {
        await LoadEndfieldDlssStatusAsync();
    }


    private async Task LoadEndfieldDlssStatusAsync()
    {
        if (!IsEndfieldGame(CurrentGameBiz))
        {
            return;
        }
        try
        {
            CanInstallEndfieldDlss = false;
            CanUninstallEndfieldDlss = false;
            _endfieldDlssStatus = null;
            if (string.IsNullOrWhiteSpace(InstallPath) || !Directory.Exists(InstallPath))
            {
                EndfieldDlssStatusText = Lang.EndfieldDlss_NoInstallPath;
                EndfieldDlssChecksText = "";
                EndfieldDlssInstallButtonText = Lang.EndfieldDlss_Install;
                return;
            }
            EndfieldDlssStatusText = "…";
            EndfieldDlssStatus status = await _endfieldDlssPluginService.GetStatusAsync(InstallPath, CurrentGameId, cancellation: UnloadCancellationToken);
            _endfieldDlssStatus = status;
            string versionText = string.IsNullOrWhiteSpace(status.InstalledVersion) ? status.Release.Tag : status.InstalledVersion;
            if (!status.PluginInstalled)
            {
                EndfieldDlssStatusText = Lang.EndfieldDlss_NotInstalled;
                EndfieldDlssInstallButtonText = Lang.EndfieldDlss_Install;
            }
            else if (status.IsUpToDate)
            {
                EndfieldDlssStatusText = string.Format(Lang.EndfieldDlss_UpToDate, versionText);
                EndfieldDlssInstallButtonText = Lang.EndfieldDlss_UpToDate;
            }
            else
            {
                EndfieldDlssStatusText = string.Format(Lang.EndfieldDlss_UpdateAvailable, versionText, status.Release.Tag);
                EndfieldDlssInstallButtonText = Lang.EndfieldDlss_Update;
            }
            EndfieldDlssChecksText = string.Join("\n", status.Checks.Select(x => x.DisplayText));
            CanInstallEndfieldDlss = !status.IsGameRunning && !IsEndfieldDlssBusy && (!status.PluginInstalled || !status.IsUpToDate);
            CanUninstallEndfieldDlss = status.PluginInstalled && !status.IsGameRunning && !IsEndfieldDlssBusy;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load Endfield DLSS plugin status failed");
            EndfieldDlssMessage = string.Format(Lang.EndfieldDlss_OpFailed, ex.Message);
        }
    }


    [RelayCommand]
    private void InstallEndfieldDlssPlugin()
    {
        if (IsEndfieldDlssBusy || _endfieldDlssStatus is null)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(InstallPath) || !Directory.Exists(InstallPath))
        {
            return;
        }
        _endfieldDlssPendingAction = "install";
        EndfieldDlssConfirmText = Lang.EndfieldDlss_Risk;
        EndfieldDlssConfirmButtonText = _endfieldDlssStatus.PluginInstalled && !_endfieldDlssStatus.IsUpToDate ? Lang.EndfieldDlss_ConfirmUpdate : Lang.EndfieldDlss_ConfirmInstall;
        StackPanel_EndfieldDlssConfirm.Visibility = Visibility.Visible;
    }


    [RelayCommand]
    private void UninstallEndfieldDlssPlugin()
    {
        if (IsEndfieldDlssBusy || _endfieldDlssStatus is null)
        {
            return;
        }
        _endfieldDlssPendingAction = "uninstall";
        EndfieldDlssConfirmText = Lang.EndfieldDlss_ConfirmUninstallMessage;
        EndfieldDlssConfirmButtonText = Lang.EndfieldDlss_ConfirmUninstall;
        StackPanel_EndfieldDlssConfirm.Visibility = Visibility.Visible;
    }


    private void Button_EndfieldDlssConfirm_Click(object sender, RoutedEventArgs e)
    {
        StackPanel_EndfieldDlssConfirm.Visibility = Visibility.Collapsed;
        _ = ExecuteEndfieldDlssActionAsync();
    }


    private void Button_EndfieldDlssCancel_Click(object sender, RoutedEventArgs e)
    {
        _endfieldDlssPendingAction = null;
        StackPanel_EndfieldDlssConfirm.Visibility = Visibility.Collapsed;
    }


    private async Task ExecuteEndfieldDlssActionAsync()
    {
        if (IsEndfieldDlssBusy || _endfieldDlssStatus is null || string.IsNullOrWhiteSpace(InstallPath))
        {
            return;
        }
        string? action = _endfieldDlssPendingAction;
        _endfieldDlssPendingAction = null;
        if (action is null)
        {
            return;
        }
        string installPath = InstallPath;
        IsEndfieldDlssBusy = true;
        CanInstallEndfieldDlss = false;
        CanUninstallEndfieldDlss = false;
        EndfieldDlssMessage = null;
        EndfieldDlssProgressValue = 0;
        ProgressBar_EndfieldDlss.Visibility = Visibility.Visible;
        try
        {
            if (action is "install")
            {
                if (!_endfieldDlssStatus.ReShadeCompatible)
                {
                    EndfieldDlssMessage = Lang.EndfieldDlss_NeedReShade;
                    return;
                }
                var progress = new Progress<EndfieldDlssProgress>(UpdateEndfieldDlssProgress);
                await _endfieldDlssPluginService.InstallAsync(installPath, _endfieldDlssStatus.Release, progress, UnloadCancellationToken);
                EndfieldDlssMessage = Lang.EndfieldDlss_InstalledOk;
            }
            else if (action is "uninstall")
            {
                EndfieldDlssMessage = Lang.EndfieldDlss_Uninstalling;
                (int exitCode, string output) = await _endfieldDlssPluginService.UninstallAsync(installPath, UnloadCancellationToken);
                if (exitCode == 0)
                {
                    EndfieldDlssMessage = Lang.EndfieldDlss_UninstalledOk;
                }
                else if (exitCode == 9)
                {
                    EndfieldDlssMessage = string.Format(Lang.EndfieldDlss_UninstallIncomplete, exitCode);
                }
                else
                {
                    string detail = output.Trim();
                    if (detail.Length > 600)
                    {
                        detail = detail[^600..];
                    }
                    EndfieldDlssMessage = string.Format(Lang.EndfieldDlss_UninstallFailed, exitCode, detail);
                }
                _logger.LogInformation("Endfield DLSS plugin uninstall exit code {code}: {output}", exitCode, output);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Endfield DLSS plugin {action} failed", action);
            EndfieldDlssMessage = string.Format(Lang.EndfieldDlss_OpFailed, ex.Message);
        }
        finally
        {
            IsEndfieldDlssBusy = false;
            ProgressBar_EndfieldDlss.Visibility = Visibility.Collapsed;
            await LoadEndfieldDlssStatusAsync();
        }
    }


    private void UpdateEndfieldDlssProgress(EndfieldDlssProgress progress)
    {
        EndfieldDlssProgressValue = progress.Percent;
        EndfieldDlssMessage = progress.Stage switch
        {
            EndfieldDlssStage.Downloading => string.Format(Lang.EndfieldDlss_Downloading, progress.Current / 1048576.0, progress.Total / 1048576.0),
            EndfieldDlssStage.Verifying => Lang.EndfieldDlss_Verifying,
            EndfieldDlssStage.Extracting => string.Format(Lang.EndfieldDlss_Extracting, progress.Percent),
            EndfieldDlssStage.Installing => string.Format(Lang.EndfieldDlss_Installing, progress.Percent),
            _ => null,
        };
    }


    #endregion

}
