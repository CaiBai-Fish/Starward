using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core.HoYoPlay;
using Starward.Features.Background;
using Starward.Features.Gacha.Endfield;
using Starward.Features.GameLauncher;
using Starward.Features.Overlay;
using Starward.Features.Screenshot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Vanara.PInvoke;
using Windows.Graphics;


namespace Starward.Features.ViewHost;

[INotifyPropertyChanged]
public sealed partial class MainWindow : WindowBase
{


    public static new MainWindow Current { get; private set; }


    private readonly DispatcherQueue _uiDispatcherQueue;


    private readonly GameLauncherService _gameLauncherService = AppConfig.GetService<GameLauncherService>();


    private readonly object _gameExitMonitorLock = new();
    private readonly List<GameExitMonitor> _gameExitMonitors = new();
    private bool _gameExitMonitorRunning;


    public MainWindow()
    {
        _uiDispatcherQueue = DispatcherQueue.GetForCurrentThread();
        Current = this;
        MainWindowId = AppWindow.Id;
        this.InitializeComponent();
        InitializeMainWindow();
        App.Current.EnsureSystemTray();
        WeakReferenceMessenger.Default.Register<AccentColorChangedMessage>(this, OnAccentColorChanged);
        WeakReferenceMessenger.Default.Register<GameStartedMessage>(this, OnGameStarted);
    }



    private void InitializeMainWindow()
    {
        Title = AppConfig.AppName;
        AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
        AppWindow.TitleBar.IconShowOptions = IconShowOptions.ShowIconAndSystemMenu;
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.Closing += AppWindow_Closing;
        Content.KeyDown += Content_KeyDown;
        CenterInScreen(1200, 676);
        AdaptTitleBarButtonColorToActuallTheme();
        SetDragRectangles(new RectInt32(0, 0, 100000, (int)(48 * UIScale)));
        SetIcon();
        WTSRegisterSessionNotification(WindowHandle, 0);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMaximizable = false;
            presenter.IsResizable = false;
        }
    }



    public override void Show()
    {
        double uiScale = UIScale;
        if (Math.Abs(AppWindow.Size.Width - 1200 * uiScale) > 10 || Math.Abs(AppWindow.Size.Height - 676 * uiScale) > 10)
        {
            CenterInScreen(1200, 676);
        }
        base.Show();
    }



    public void ShowByGamepad()
    {
        CenterInScreen(1200, 676);
        User32.SetCursorPos(AppWindow.Position.X + AppWindow.Size.Width / 2, AppWindow.Position.Y + AppWindow.Size.Height / 2);
        base.Show();
    }



    private void OnGameStarted(object _, GameStartedMessage message)
    {
        if (message.GameId is not null && message.GameId.GameBiz.Value is "endfield_cn" or "endfield_global")
        {
            _ = AutoRefreshEndfieldAccountRecordsAsync();
        }
        StartGameAction action = AppConfig.StartGameAction;
        if (action is StartGameAction.Hide or StartGameAction.HideAndRestoreOnExit)
        {
            this.Hide();
        }
        else if (action is StartGameAction.Minimize)
        {
            this.Minimize();
        }
        if (action is StartGameAction.HideAndRestoreOnExit)
        {
            MonitorGameExit(message);
        }
    }


    /// <summary>
    /// 等待游戏进程真正退出后恢复窗口。
    /// 部分游戏（如蓝色星原）启动时会先运行引导进程，再拉起正式进程，
    /// 直接监听启动时返回的 Process.Exited 会在引导进程退出时误触发恢复，
    /// 因此改为按游戏进程名轮询，直到没有游戏进程在运行。
    /// </summary>
    /// <summary>
    /// 启动终末地后自动刷新当前账号的森空岛账号记录，不阻塞游戏启动。
    /// </summary>
    private static async Task AutoRefreshEndfieldAccountRecordsAsync()
    {
        try
        {
            await AppConfig.GetService<EndfieldGachaService>().AutoRefreshAccountRecordsAsync();
        }
        catch
        {
        }
    }


    private void MonitorGameExit(GameStartedMessage message)
    {
        if (message.Process is null && message.GameId is null)
        {
            return;
        }

        bool startMonitor = false;
        lock (_gameExitMonitorLock)
        {
            _gameExitMonitors.Add(new GameExitMonitor(message.GameId, message.Process));
            if (!_gameExitMonitorRunning)
            {
                _gameExitMonitorRunning = true;
                startMonitor = true;
            }
        }

        if (startMonitor)
        {
            _ = Task.Run(MonitorGameExitAsync);
        }
    }

    private async Task MonitorGameExitAsync()
    {
        bool monitorCompleted = false;
        try
        {
            while (true)
            {
                GameExitMonitor[] monitors;
                bool restoreWindow;
                lock (_gameExitMonitorLock)
                {
                    if (_gameExitMonitors.Count == 0)
                    {
                        _gameExitMonitorRunning = false;
                        monitorCompleted = true;
                        restoreWindow = true;
                        monitors = Array.Empty<GameExitMonitor>();
                    }
                    else
                    {
                        restoreWindow = false;
                        monitors = _gameExitMonitors.ToArray();
                    }
                }
                if (restoreWindow)
                {
                    _uiDispatcherQueue.TryEnqueue(RestoreAfterGameExit);
                    return;
                }

                foreach (GameExitMonitor monitor in monitors)
                {
                    bool isGameRunning = await IsGameRunningAsync(monitor.GameId, monitor.StartedProcess).ConfigureAwait(false);
                    if (isGameRunning)
                    {
                        monitor.Detected = true;
                        monitor.MissingTicks = 0;
                        continue;
                    }

                    if (!monitor.Detected)
                    {
                        monitor.StartupTicks++;
                        monitor.MissingTicks++;
                        bool startedExited = false;
                        try
                        {
                            startedExited = monitor.StartedProcess is not null && monitor.StartedProcess.HasExited;
                        }
                        catch { }

                        if ((startedExited && monitor.StartupTicks >= 20) || monitor.StartupTicks >= 60)
                        {
                            RemoveGameExitMonitor(monitor);
                        }
                        continue;
                    }

                    // 连续两次确认没有游戏进程后才结束此项监听，避免进程重启的间隙误判。
                    monitor.MissingTicks++;
                    if (monitor.MissingTicks >= 2)
                    {
                        RemoveGameExitMonitor(monitor);
                    }
                }

                await Task.Delay(1000).ConfigureAwait(false);
            }
        }
        catch { }
        finally
        {
            if (!monitorCompleted)
            {
                bool restartMonitor = false;
                bool restoreWindow = false;
                lock (_gameExitMonitorLock)
                {
                    if (_gameExitMonitorRunning)
                    {
                        _gameExitMonitorRunning = false;
                        if (_gameExitMonitors.Count > 0)
                        {
                            _gameExitMonitorRunning = true;
                            restartMonitor = true;
                        }
                        else
                        {
                            restoreWindow = true;
                        }
                    }
                }

                if (restoreWindow)
                {
                    _uiDispatcherQueue.TryEnqueue(RestoreAfterGameExit);
                }
                if (restartMonitor)
                {
                    _ = Task.Run(MonitorGameExitAsync);
                }
            }
        }
    }

    private void RemoveGameExitMonitor(GameExitMonitor monitor)
    {
        lock (_gameExitMonitorLock)
        {
            _gameExitMonitors.Remove(monitor);
        }
    }

    private sealed class GameExitMonitor(GameId? gameId, Process? startedProcess)
    {
        public GameId? GameId { get; } = gameId;
        public Process? StartedProcess { get; } = startedProcess;
        public bool Detected { get; set; }
        public int StartupTicks { get; set; }
        public int MissingTicks { get; set; }
    }


    private async Task<bool> IsGameRunningAsync(GameId? gameId, Process? startedProcess)
    {
        try
        {
            if (startedProcess is not null && !startedProcess.HasExited)
            {
                return true;
            }
        }
        catch { }
        if (gameId is not null)
        {
            try
            {
                Process? process = await _gameLauncherService.GetGameProcessAsync(gameId, CancellationToken.None).ConfigureAwait(false);
                return process is not null;
            }
            catch { }
        }
        return false;
    }


    private void RestoreAfterGameExit()
    {
        lock (_gameExitMonitorLock)
        {
            if (_gameExitMonitors.Count > 0)
            {
                return;
            }
        }

        try
        {
            this.Show();
            this.Activate();
        }
        catch { }
    }



    private async void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        try
        {
            args.Cancel = true;
            MainWindowCloseOption option = AppConfig.CloseWindowOption;
            if (option is not MainWindowCloseOption.Hide and not MainWindowCloseOption.Exit)
            {
                var dialog = new MainWindowCloseDialog
                {
                    Title = Lang.ExperienceSettingPage_CloseWindowOption,
                    PrimaryButtonText = Lang.Common_Confirm,
                    CloseButtonText = Lang.Common_Cancel,
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = Content.XamlRoot,
                };
                var result = await dialog.ShowAsync();
                if (result is not ContentDialogResult.Primary)
                {
                    return;
                }
                option = dialog.MainWindowCloseOption.Value;
                AppConfig.CloseWindowOption = option;
            }
            if (option is MainWindowCloseOption.Hide)
            {
                Hide();
            }
            if (option is MainWindowCloseOption.Exit)
            {
                App.Current.Exit();
            }
        }
        catch { }
    }



    private void OnAccentColorChanged(object _, AccentColorChangedMessage __)
    {
        FrameworkElement ele = (FrameworkElement)Content;
        ele.RequestedTheme = ele.ActualTheme switch
        {
            ElementTheme.Light => ElementTheme.Dark,
            ElementTheme.Dark => ElementTheme.Light,
            _ => ElementTheme.Default,
        };
        ele.RequestedTheme = ElementTheme.Default;
    }



    private void Content_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key is Windows.System.VirtualKey.Escape)
        {
            Hide();
        }
    }



    public override void Hide()
    {
        base.Hide();
        WeakReferenceMessenger.Default.Send(new MainWindowStateChangedMessage { Hide = true, CurrentTime = DateTimeOffset.Now });
        GC.Collect();
    }



    private DateTimeOffset _lastActivatedTime = DateTimeOffset.Now;


    protected override nint WindowSubclassProc(HWND hWnd, uint uMsg, nint wParam, nint lParam, nuint uIdSubclass, nint dwRefData)
    {
        if (uMsg == (uint)User32.WindowMessage.WM_ACTIVATE || uMsg == (uint)User32.WindowMessage.WM_POINTERACTIVATE)
        {
            // 窗口激活
            if (wParam is 0x1 or 0x2)
            {
                // WA_ACTIVE or WA_CLICKACTIVE
                var now = DateTimeOffset.Now;
                WeakReferenceMessenger.Default.Send(new MainWindowStateChangedMessage
                {
                    Activate = true,
                    CurrentTime = now,
                    LastActivatedTime = _lastActivatedTime,
                });
                _lastActivatedTime = now;
            }
        }
        else if (uMsg == (uint)User32.WindowMessage.WM_SYSCOMMAND)
        {
            if (wParam == 0xF030)
            {
                // SC_MAXIMIZE
                // 防止双击标题栏使窗口最大化，WinAppSDK 某个版本的 Bug
                return IntPtr.Zero;
            }
        }
        else if (uMsg == (uint)User32.WindowMessage.WM_WTSSESSION_CHANGE)
        {
            if (wParam == 0x7)
            {
                // WTS_SESSION_LOCK
                // 锁屏，暂停视频背景
                WeakReferenceMessenger.Default.Send(new MainWindowStateChangedMessage { SessionLock = true, CurrentTime = DateTimeOffset.Now });
            }
            else if (wParam == 0x8)
            {
                // WTS_SESSION_UNLOCK 
            }
        }
        else if (uMsg == (uint)User32.WindowMessage.WM_DEVICECHANGE)
        {
            // 存储设备插入/拔出
            if (wParam == 0x8000)
            {
                // DBT_DEVICEARRIVAL
                User32.DEV_BROADCAST_HDR dev = Marshal.PtrToStructure<User32.DEV_BROADCAST_HDR>(lParam);
                if (dev.dbch_devicetype is User32.DBT_DEVTYPE.DBT_DEVTYP_VOLUME)
                {
                    WeakReferenceMessenger.Default.Send(new RemovableStorageDeviceChangedMessage());
                }
            }
            else if (wParam == 0x8004)
            {
                // DBT_DEVICEREMOVECOMPLETE
                User32.DEV_BROADCAST_HDR dev = Marshal.PtrToStructure<User32.DEV_BROADCAST_HDR>(lParam);
                if (dev.dbch_devicetype is User32.DBT_DEVTYPE.DBT_DEVTYP_VOLUME)
                {
                    WeakReferenceMessenger.Default.Send(new RemovableStorageDeviceChangedMessage());
                }
            }
        }
        else if (uMsg == (uint)User32.WindowMessage.WM_HOTKEY)
        {
            if (wParam == 44444)
            {
                if (!RunningGameService.OpenOverlayWindow())
                {
                    this.Show();
                }
            }
            else if (wParam == 44445)
            {
                // 截图
                ScreenCaptureService.Capture();
            }
        }
        return base.WindowSubclassProc(hWnd, uMsg, wParam, lParam, uIdSubclass, dwRefData);
    }



    [LibraryImport("wtsapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSRegisterSessionNotification(IntPtr hWnd, int dwFlags);


}
