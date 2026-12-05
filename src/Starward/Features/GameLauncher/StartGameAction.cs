namespace Starward.Features.GameLauncher;

public enum StartGameAction
{

    DoNothing = 0,

    Minimize = 1,

    Hide = 2,

    /// <summary>
    /// 启动游戏后最小化到托盘，游戏关闭后自动重新打开启动器。
    /// </summary>
    HideAndRestoreOnExit = 3,

}
