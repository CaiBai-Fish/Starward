using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Starward.Core.HoYoPlay;


namespace Starward.Features.GameSelector;

public class GameInfoModel : ObservableObject
{
    public GameInfo GameInfo { get; set; }

    public bool IsPinned { get; set => SetProperty(ref field, value); }

    public bool EnableReservation => GameInfo.DisplayStatus is "LAUNCHER_GAME_DISPLAY_STATUS_RESERVATION_ENABLED";


    /// <summary>
    /// 占位：蓝色星原的 Logo 是横版白字，显示尺寸需要比其他游戏小一些。
    /// </summary>
    private bool IsCompactLogo => GameInfo.GameBiz.Value is "azurpromilia_cn" or "azurpromilia_jp" or "azurpromilia_global" or "azurpromilia_kr" or "silverpalace_cn" or "silverpalace_global" or "arknights_global" or "endfield_global" or "kirara_cn" or "kirara_global";


    public double LogoWidth => IsCompactLogo ? 100 : 120;


    /// <summary>
    /// 悬停遮罩中显示的 Logo 尺寸；横版 logo 需要更宽的显示区域。
    /// </summary>
    public double HoverLogoWidth => IsCompactLogo ? 104 : 40;


    public double HoverLogoHeight => IsCompactLogo ? 56 : 40;


    public Stretch LogoStretch => IsCompactLogo ? Stretch.Uniform : Stretch.UniformToFill;


    /// <summary>
    /// 蓝色星原缩小 Logo 后，使用铺满卡片的半透明黑底，避免黑底只剩一半。
    /// </summary>
    public bool ShowLogoBackdrop => IsCompactLogo;


    public Brush LogoBackgroundBrush => IsCompactLogo
        ? new SolidColorBrush(Microsoft.UI.Colors.Transparent)
        : new SolidColorBrush(Windows.UI.Color.FromArgb(0x40, 0x00, 0x00, 0x00));


    public GameInfoModel(GameInfo gameInfo)
    {
        GameInfo = gameInfo;
    }
}
