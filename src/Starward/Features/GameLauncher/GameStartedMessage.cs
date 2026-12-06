using Starward.Core.HoYoPlay;
using System.Diagnostics;

namespace Starward.Features.GameLauncher;

public class GameStartedMessage
{

    /// <summary>
    /// 被启动的游戏进程，用于在游戏退出后恢复启动器窗口。
    /// </summary>
    public Process? Process { get; set; }


    /// <summary>
    /// 启动的游戏，进程重启或换进程时按它重新查找游戏是否仍在运行。
    /// </summary>
    public GameId? GameId { get; set; }

}
