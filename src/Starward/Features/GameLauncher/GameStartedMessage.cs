using System.Diagnostics;

namespace Starward.Features.GameLauncher;

public class GameStartedMessage
{

    /// <summary>
    /// 被启动的游戏进程，用于在游戏退出后恢复启动器窗口。
    /// </summary>
    public Process? Process { get; set; }

}
