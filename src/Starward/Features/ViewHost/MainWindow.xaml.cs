using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core.HoYoPlay;
using Starward.Features.Background;
using Starward.Features.GameLauncher;
using Starward.Features.Overlay;
using Starward.Features.Screenshot;
using System;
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


    private CancellationTokenSource? _gameExitMonitorCts;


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
    private void MonitorGameExit(GameStartedMessage message)
    {
        if (message.Process is null && message.GameId is null)
        {
            return;
        }
        _gameExitMonitorCts?.Cancel();
        CancellationTokenSource cts = _gameExitMonitorCts = new CancellationTokenSource();
        GameId? gameId = message.GameId;
        Process? startedProcess = message.Process;
        _ = Task.Run(async () =>
        {
            try
            {
                // 宽限期：等待游戏进程出现（引导进程退出、正式进程拉起需要时间）
                bool detected = false;
                int missingTicks = 0;
                for (int i = 0; i < 60 && !cts.IsCancellationRequested; i++)
                {
                    if (await IsGameRunningAsync(gameId, startedProcess).ConfigureAwait(false))
                    {
                        detected = true;
                        break;
                    }
                    missingTicks++;
                    bool startedExited = false;
                    try
                    {
                        startedExited = startedProcess is not null && startedProcess.HasExited;
                    }
                    catch { }
                    if (startedExited && missingTicks >= 20)
                    {
                        // 启动进程已退出且长时间没有新进程，视为启动失败
                        break;
                    }
                    await Task.Delay(1000, cts.Token).ConfigureAwait(false);
                }
                if (!detected)
                {
                    _uiDispatcherQueue.TryEnqueue(RestoreAfterGameExit);
                    return;
                }
                // 跟踪：连续两次确认没有游戏进程后才恢复，避免进程重启的间隙误判
                while (!cts.IsCancellationRequested)
                {
                    await Task.Delay(1000, cts.Token).ConfigureAwait(false);
                    if (await IsGameRunningAsync(gameId, startedProcess).ConfigureAwait(false))
                    {
                        continue;
                    }
                    await Task.Delay(1500, cts.Token).ConfigureAwait(false);
                    if (await IsGameRunningAsync(gameId, startedProcess).ConfigureAwait(false))
                    {
                        continue;
                    }
                    break;
                }
                if (!cts.IsCancellationRequested)
                {
                    _uiDispatcherQueue.TryEnqueue(RestoreAfterGameExit);
                }
            }
            catch (OperationCanceledException) { }
            catch { }
        });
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
