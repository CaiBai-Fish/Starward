namespace Starward.Features.GameSelector;

/// <summary>
/// 渠道来源类型。
/// 占位实现：非 HoYoPlay 渠道的游戏清单为内置硬编码，接口仅用于校验版本。
/// </summary>
public enum LauncherProvider
{
    HoYoPlay = 0,
    HypergryphCN = 1,
    HypergryphGlobal = 2,
    ManjuuCN = 3,
    YostarEN = 4,
    ElementaCN = 5,
    JimiGlobal = 6,
    NexonKR = 7,
    KuroGames = 8,
}
