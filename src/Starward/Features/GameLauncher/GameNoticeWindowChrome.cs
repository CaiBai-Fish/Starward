using Microsoft.UI;
using Microsoft.UI.Windowing;
using Starward.Features;
using Vanara.PInvoke;
using Windows.Graphics;
using Windows.System;

namespace Starward.Features.GameLauncher;

/// <summary>
/// 游戏公告窗口的统一外壳：标题栏、无边框、跟随父窗口、ESC 关闭。
/// 公告页面、注入脚本与 UA 仍由各窗口自行负责。
/// </summary>
internal static class GameNoticeWindowChrome
{

    /// <summary>
    /// 初始化公告窗口外壳（标题栏与无边框样式）。
    /// </summary>
    public static void Initialize(WindowBase window, string title)
    {
        try
        {
            window.Title = title;
            var appWindow = window.AppWindow;
            appWindow.TitleBar.ExtendsContentIntoTitleBar = true;
            appWindow.TitleBar.IconShowOptions = IconShowOptions.ShowIconAndSystemMenu;
            appWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            appWindow.TitleBar.SetDragRectangles([new RectInt32(0, 0, 0, 0)]);
            window.AdaptTitleBarButtonColorToActuallTheme();
            if (appWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsMaximizable = false;
                presenter.IsResizable = false;
                presenter.SetBorderAndTitleBar(false, false);
            }
            nint style = User32.GetWindowLong(window.WindowHandle, User32.WindowLongFlags.GWL_STYLE);
            style &= ~(nint)(User32.WindowStyles.WS_CAPTION | User32.WindowStyles.WS_SYSMENU | User32.WindowStyles.WS_THICKFRAME | User32.WindowStyles.WS_DLGFRAME);
            User32.SetWindowLong(window.WindowHandle, User32.WindowLongFlags.GWL_STYLE, style);
            User32.SetWindowPos(window.WindowHandle, nint.Zero, 0, 0, 0, 0, User32.SetWindowPosFlags.SWP_NOMOVE | User32.SetWindowPosFlags.SWP_NOSIZE | User32.SetWindowPosFlags.SWP_NOZORDER | User32.SetWindowPosFlags.SWP_FRAMECHANGED);
        }
        catch { }
    }



    /// <summary>
    /// 让公告窗口铺满父窗口的工作区并附着在父窗口上。
    /// </summary>
    /// <returns>父窗口是否存在。</returns>
    public static bool AttachToParent(WindowBase window, nint parentHandle)
    {
        try
        {
            AppWindow? appWindow = AppWindow.GetFromWindowId(new WindowId((ulong)parentHandle));
            if (appWindow is null)
            {
                return false;
            }
            var pos = appWindow.Position;
            var size = appWindow.Size;
            int edge = (int)(8 * window.UIScale);
            window.AppWindow.MoveAndResize(new RectInt32(pos.X + edge, pos.Y, size.Width - 2 * edge, size.Height - edge));
            User32.SetWindowLong(window.WindowHandle, User32.WindowLongFlags.GWL_HWNDPARENT, parentHandle);
            return true;
        }
        catch { }
        return false;
    }



    /// <summary>
    /// 是否为按下的 ESC 键消息。
    /// </summary>
    public static bool IsEscapeKey(uint message, nint wParam)
    {
        return message == (uint)User32.WindowMessage.WM_KEYDOWN && (VirtualKey)wParam == VirtualKey.Escape;
    }



}
