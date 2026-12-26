using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Features.GameRecord.BH3;
using Starward.Features.GameRecord.Genshin;
using Starward.Features.GameRecord.StarRail;
using Starward.Features.GameRecord.ZZZ;
using Starward.Features.Passport;
using Starward.Features.ViewHost;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


namespace Starward.Features.GameRecord;

public sealed partial class GameRecordPage : PageBase
{

    private readonly ILogger<GameRecordPage> _logger = AppConfig.GetLogger<GameRecordPage>();

    private readonly GameRecordRoleService _gameRecordService = AppConfig.GetService<GameRecordRoleService>();


    public GameRecordPage()
    {
        this.InitializeComponent();
    }



    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        InitializeNavigationViewItemVisibility();
    }


    protected override async void OnLoaded()
    {
        if (AppConfig.HoyolabToolboxPaneOpen)
        {
            OpenNavigationViewPane();
        }
        else
        {
            CloseNavigationViewPane();
        }
        WeakReferenceMessenger.Default.Register<HypThirdPartyLoginMessage>(this, (r, m) =>
        {
            DispatcherQueue.TryEnqueue(() => _ = InitializeGameRoleAsync());
        });
        await Task.Delay(16);
        NavigateTo(typeof(BlankPage));
        await InitializeGameRoleAsync();
    }


    protected override void OnUnloaded()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        NavigationViewItem_BattleChronicle.Tapped -= NavigationViewItem_BattleChronicle_Tapped;
        CurrentRole = null;
        GameRoleList = null!;
        _battleChronicleWindow = null;
    }



    #region Navigate


    public Thickness NavigationViewItemContentMargin { get; set => SetProperty(ref field, value); } = new Thickness(-2, 0, 0, 0);


    // Close pane
    private void Grid_Avatar_1_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
    {
        CloseNavigationViewPane();
    }


    // Open pane
    private void Border_Avatar_2_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
    {
        OpenNavigationViewPane();
    }


    private void OpenNavigationViewPane()
    {
        NavigationViewItemContentMargin = new Thickness(-2, 0, 0, 0);
        NavigationView_Toolbox.IsPaneOpen = true;
        Grid_Avatar_1.Visibility = Visibility.Visible;
        Border_Avatar_2.Visibility = Visibility.Collapsed;
        AppConfig.HoyolabToolboxPaneOpen = true;
    }


    private void CloseNavigationViewPane()
    {
        NavigationViewItemContentMargin = new Thickness(2, 0, 0, 0);
        NavigationView_Toolbox.IsPaneOpen = false;
        Grid_Avatar_1.Visibility = Visibility.Collapsed;
        Border_Avatar_2.Visibility = Visibility.Visible;
        AppConfig.HoyolabToolboxPaneOpen = false;
    }


    private void InitializeNavigationViewItemVisibility()
    {
        if (CurrentGameBiz.Game is GameBiz.bh3)
        {
            NavigationViewItem_BattleChronicle.Visibility = Visibility.Visible;
            NavigationViewItem_BH3NewAbyss.Visibility = Visibility.Visible;
            NavigationViewItem_BH3BattleField.Visibility = Visibility.Visible;
            NavigationViewItem_BH3GodWar.Visibility = Visibility.Visible;
            // 崩坏3战绩图片
            Image_BattleChronicle.Source = new BitmapImage(new("ms-appx:///Assets/Image/4d94fbd5ff63c8b4344876ce21e04d10_2581928258151711511.png"));
        }
        else if (CurrentGameBiz.Game is GameBiz.hk4e)
        {
            NavigationViewItem_BattleChronicle.Visibility = Visibility.Visible;
            NavigationViewItem_TravelersDiary.Visibility = Visibility.Visible;
            NavigationViewItem_SpiralAbyss.Visibility = Visibility.Visible;
            NavigationViewItem_ImaginariumTheater.Visibility = Visibility.Visible;
            NavigationViewItem_StygianOnslaught.Visibility = Visibility.Visible;
            // 原神战绩图片
            Image_BattleChronicle.Source = new BitmapImage(new("ms-appx:///Assets/Image/ced4deac2162690105bbc8baad2b51a3_4109616186965788891.png"));
        }
        else if (CurrentGameBiz.Game is GameBiz.hkrpg)
        {
            NavigationViewItem_BattleChronicle.Visibility = Visibility.Visible;
            NavigationViewItem_TrailblazeMonthlyCalendar.Visibility = Visibility.Visible;
            NavigationViewItem_SimulatedUniverse.Visibility = Visibility.Visible;
            NavigationViewItem_RogueTourn.Visibility = Visibility.Visible;
            NavigationViewItem_GridFight.Visibility = Visibility.Visible;
            NavigationViewItem_ForgottenHall.Visibility = Visibility.Visible;
            NavigationViewItem_PureFiction.Visibility = Visibility.Visible;
            NavigationViewItem_ApocalypticShadow.Visibility = Visibility.Visible;
            NavigationViewItem_ChallengePeak.Visibility = Visibility.Visible;
            // 铁道战绩图片
            Image_BattleChronicle.Source = new BitmapImage(new("ms-appx:///Assets/Image/ade9545750299456a3fcbc8c3b63521d_2941971308029698042.png"));
        }
        else if (CurrentGameBiz.Game is GameBiz.nap)
        {
            NavigationViewItem_BattleChronicle.Visibility = Visibility.Visible;
            NavigationViewItem_InterKnotMonthlyReport.Visibility = Visibility.Visible;
            NavigationViewItem_ShiyuDefense.Visibility = Visibility.Visible;
            NavigationViewItem_DeadlyAssault.Visibility = Visibility.Visible;
            NavigationViewItem_DeduceV2.Visibility = Visibility.Visible;
            NavigationViewItem_ThresholdSimulation.Visibility = Visibility.Visible;
            NavigationViewItem_HoloBoss.Visibility = Visibility.Visible;
            NavigationViewItem_ClimbingTower.Visibility = Visibility.Visible;
            // 绝区零战绩图片
            Image_BattleChronicle.Source = new BitmapImage(new("ms-appx:///Assets/Image/bc8f0b7384b306c80f2a1fcca9f3d14b_8590605504999484795.png"));
        }
        else if (CurrentGameBiz.Game is GameBiz.hyg)
        {
            NavigationViewItem_PetitPlanetCard.Visibility = Visibility.Visible;
        }
    }


    private void NavigateTo(Type? page, object? parameter = null, bool force_navigate = false)
    {
        if (page is null)
        {
            return;
        }
        if (!force_navigate && frame.SourcePageType == page)
        {
            return;
        }
        frame.Navigate(page, parameter ?? CurrentRole);
    }


    private void NavigationView_Toolbox_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        try
        {
            var item = args.InvokedItemContainer as NavigationViewItem;
            if (item != null)
            {
                if (args.InvokedItemContainer?.IsSelected ?? false)
                {
                    return;
                }
                var type = item.Tag switch
                {
                    nameof(TravelersDiaryPage) => typeof(TravelersDiaryPage),
                    nameof(SpiralAbyssPage) => typeof(SpiralAbyssPage),
                    nameof(ImaginariumTheaterPage) => typeof(ImaginariumTheaterPage),
                    nameof(StygianOnslaughtPage) => typeof(StygianOnslaughtPage),
                    nameof(TrailblazeCalendarPage) => typeof(TrailblazeCalendarPage),
                    nameof(SimulatedUniversePage) => typeof(SimulatedUniversePage),
                    nameof(RogueTournPage) => typeof(RogueTournPage),
                    nameof(GridFightPage) => typeof(GridFightPage),
                    nameof(ForgottenHallPage) => typeof(ForgottenHallPage),
                    nameof(PureFictionPage) => typeof(PureFictionPage),
                    nameof(ApocalypticShadowPage) => typeof(ApocalypticShadowPage),
                    nameof(ChallengePeakPage) => typeof(ChallengePeakPage),
                    nameof(InterKnotMonthlyReportPage) => typeof(InterKnotMonthlyReportPage),
                    nameof(ShiyuDefensePage) => typeof(ShiyuDefensePage),
                    nameof(DeadlyAssaultPage) => typeof(DeadlyAssaultPage),
                    nameof(DeduceV2Page) => typeof(DeduceV2Page),
                    nameof(ThresholdSimulationPage) => typeof(ThresholdSimulationPage),
                    nameof(HoloBossPage) => typeof(HoloBossPage),
                    nameof(ClimbingTowerPage) => typeof(ClimbingTowerPage),
                    nameof(BH3NewAbyssPage) => typeof(BH3NewAbyssPage),
                    nameof(BH3BattleFieldPage) => typeof(BH3BattleFieldPage),
                    nameof(BH3GodWarPage) => typeof(BH3GodWarPage),
                    _ => null,
                };
                NavigateTo(type);
            }
        }
        catch { }
    }


    private void NavigationViewItem_BattleChronicle_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
    {
        ShowBattleChronicleWindow(GetBattleChronicleWebUrl(CurrentRole));
    }


    private void NavigationViewItem_PetitPlanetCard_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
    {
        ShowBattleChronicleWindow(GetBattleChronicleWebUrl(CurrentRole));
    }


    private BBSWebBridgeWindow? _battleChronicleWindow;


    private void ShowBattleChronicleWindow(string? webUrl)
    {
        // 窗口关闭后 AppWindow is null
        if (_battleChronicleWindow?.AppWindow is null)
        {
            _battleChronicleWindow = new BBSWebBridgeWindow
            {
                WebUrl = webUrl,
                CurrentRole = CurrentRole,
            };
        }
        else
        {
            _battleChronicleWindow.WebUrl = webUrl;
            if (_battleChronicleWindow.CurrentRole != CurrentRole)
            {
                _battleChronicleWindow.CurrentRole = CurrentRole;
            }
        }
        _battleChronicleWindow.Activate();
    }


    internal static string? GetBattleChronicleWebUrl(GameRecordRole? role)
    {
        GameBiz gameBiz = new(role?.GameBiz);
        return (gameBiz.IsGlobalServer(), gameBiz.Game) switch
        {
            (true, GameBiz.bh3) => "https://act.hoyolab.com/app/community-game-records-sea/bh3/m.html",
            (true, GameBiz.hk4e) => "https://act.hoyolab.com/app/community-game-records-sea/m.html?gid=2",
            (true, GameBiz.hkrpg) => "https://act.hoyolab.com/app/community-game-records-sea/m.html?gid=6",
            (true, GameBiz.nap) => "https://act.hoyolab.com/app/zzz-game-record/m.html?gid=8",
            (false, GameBiz.bh3) => "https://act.mihoyo.com/app/mihoyo-bh3-game-record/index.html?game_id=1",
            (false, GameBiz.hk4e) => "https://webstatic.mihoyo.com/app/community-game-records/?game_id=2",
            (false, GameBiz.hkrpg) => "https://webstatic.mihoyo.com/app/community-game-records/?game_id=6",
            (false, GameBiz.nap) => "https://act.mihoyo.com/app/mihoyo-zzz-game-record/m.html?game_id=8",
            (false, GameBiz.hyg) => "https://act.mihoyo.com/app/hyg-game-record/index.html?mhy_presentation_style=fullscreen&game_id=10",
            _ => null,
        };
    }


    #endregion




    #region Game Role Info



    public GameRecordRole? CurrentRole
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(AvatarUrl));
            }
        }
    }


    public List<GameRecordRole> GameRoleList { get; set => SetProperty(ref field, value); }


    public string AvatarUrl => !string.IsNullOrWhiteSpace(CurrentRole?.HeadIcon) ? CurrentRole.HeadIcon : $"ms-appx:///Assets/Image/icon_{(CurrentGameBiz.IsGlobalServer() ? "hoyolab" : "hyperion")}.png";


    private void LoadGameRoles(GameRecordRole? role = null)
    {
        try
        {
            if (role != null)
            {
                AppConfig.SetLastSelectGameRecordRole(CurrentGameBiz, role.Uid);
            }
            role ??= GameRecordRoleService.GetLastSelectGameRecordRoleOrTheFirstOne(CurrentGameBiz);
            var list = GameRecordRoleService.GetGameRoles(CurrentGameBiz);
            CurrentRole = role ?? list.FirstOrDefault();
            GameRoleList = list;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load game roles ({gameBiz}).", CurrentGameBiz);
        }
    }


    /// <summary>
    /// 进入页面时初始化游戏角色信息
    /// </summary>
    /// <returns></returns>
    private async Task InitializeGameRoleAsync()
    {
        try
        {
            LoadGameRoles();
            if (CurrentRole is null)
            {
                await AddGameRolesByPassportAsync();
            }
            else
            {
                await UpdateSelectedGameRoleAsync();
            }
            if (CurrentRole is not null)
            {
                await _gameRecordService.UpdateGameRoleHeadIconAsync(CurrentRole);
                LoadGameRoles();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize game role ({gameBiz}).", CurrentGameBiz);
        }
    }


    /// <summary>
    /// 没有游戏角色时，通过当前通行证账号获取游戏角色
    /// </summary>
    /// <returns></returns>
    private async Task AddGameRolesByPassportAsync()
    {
        var passport = MainView.Current.CurrentPassportUser;
        if (passport is null)
        {
            return;
        }
        try
        {
            await _gameRecordService.UpdateGameRolesByPassportAsync(passport);
            LoadGameRoles();
            if (CurrentRole is not null)
            {
                await UpdateSelectedGameRoleAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get game roles by passport ({aid}).", passport.Aid);
        }
    }


    /// <summary>
    /// 更新当前选中的游戏角色信息，失败时跳过
    /// </summary>
    /// <returns></returns>
    private async Task UpdateSelectedGameRoleAsync()
    {
        GameRecordRole? role = CurrentRole;
        if (role is null)
        {
            return;
        }
        try
        {
            await _gameRecordService.UpdateGameRoleAsync(role);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Update game role ({gameBiz}, {uid}).", role.GameBiz, role.Uid);
        }
        LoadGameRoles();
    }


    [RelayCommand]
    private async Task UpdateGameRolesCookieAsync()
    {
        try
        {
            if (GameRoleList is null)
            {
                return;
            }
            var aids = GameRoleList.Select(x => x.Aid).Distinct().ToList();
            await Parallel.ForEachAsync(aids, UnloadCancellationToken, async (aid, token) =>
            {
                try
                {
                    var passport = PassportService.GetPassportUserInfo(aid);
                    if (passport is null || passport.ErrorType is not PassportErrorType.Success)
                    {
                        return;
                    }
                    await _gameRecordService.UpdateGameRolesByPassportAsync(passport, token);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "UpdateGameRolesCookieAsync");
                }
            });
            LoadGameRoles();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UpdateGameRolesCookieAsync");
        }
    }


    [RelayCommand]
    private async Task LoginAsync()
    {
        try
        {
            var model = await MainView.Current.HypLoginAsync();
            if (model is not null)
            {
                var role = GameRecordRoleService.GetGameRoles(CurrentGameBiz).FirstOrDefault(x => x.Aid == model.Aid);
                LoadGameRoles(role);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Login failed: {ex}");
        }
    }


    private void ListView_GameRoles_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.FirstOrDefault() is GameRecordRole role)
        {
            CurrentRole = role;
            AppConfig.SetLastSelectGameRecordRole(CurrentGameBiz, role.Uid);
        }
    }


    private void MenuFlyoutItem_DeleteGameRole_Click(object sender, RoutedEventArgs e)
    {
        GameRecordRole? gameRole = null;
        try
        {
            if (sender is FrameworkElement { Tag: GameRecordRole role })
            {
                gameRole = role;
                GameRecordRoleService.DeleteGameRole(role);
                LoadGameRoles();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delete game role ({gameBiz}, {uid}).", gameRole?.GameBiz, gameRole?.Uid);
        }
    }


    #endregion


    /// <summary>
    /// 是否为需要用户完成账号验证的错误码。
    /// </summary>
    public static bool IsAccountErrorCode(int code) => code is 1034 or 5003 or 10035 or 10053;



    /// <summary>
    /// 是否为米游社临时风控（账号存在风险），通常等待 2-3 天自动解除，不需要用户验证。
    /// </summary>
    public static bool IsAccountRiskCode(int code) => code is 10041;



    /// <summary>
    /// 统一处理米游社账号类错误：风控提示等待，账号验证类错误提示验证，其他错误直接弹出提示。
    /// </summary>
    public static void HandleMiHoYoApiException(miHoYoApiException ex, GameRecordRole? role = null)
    {
        try
        {
            if (IsAccountRiskCode(ex.ReturnCode))
            {
                InAppToast.MainWindow?.Warning(Lang.Common_AccountError, "账号存在风险，暂时无法访问，请等待 2-3 天后重试。");
            }
            else if (IsAccountErrorCode(ex.ReturnCode))
            {
                InAppToast.MainWindow?.ShowWithButton(InfoBarSeverity.Warning, Lang.Common_AccountError, ex.Message, Lang.HoyolabToolboxPage_VerifyAccount, () =>
                {
                    if (role is null)
                    {
                        WeakReferenceMessenger.Default.Send(new GameRecordVerifyAccountMessage());
                    }
                    else
                    {
                        var window = new BBSWebBridgeWindow
                        {
                            WebUrl = GetBattleChronicleWebUrl(role),
                            CurrentRole = role,
                        };
                        window.Activate();
                    }
                });
            }
            else
            {
                InAppToast.MainWindow?.Warning(Lang.Common_AccountError, ex.Message);
            }
        }
        catch
        {
            // 提示失败不影响主流程
        }
    }



}
