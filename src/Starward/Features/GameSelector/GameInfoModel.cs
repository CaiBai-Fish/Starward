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
    private bool IsCompactLogo => GameInfo.GameBiz.Value is "azurpromilia_cn" or "silverpalace_cn";


    public double LogoWidth => IsCompactLogo ? 100 : 120;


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
