using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.BH3.DailyNote;
using Starward.Core.GameRecord.Genshin.DailyNote;
using Starward.Core.GameRecord.StarRail.DailyNote;
using Starward.Core.GameRecord.ZZZ.DailyNote;
using Starward.Core.HoYoPlay;
using Starward.Features.GameRecord.BH3;
using Starward.Features.GameRecord.Genshin;
using Starward.Features.GameRecord.StarRail;
using Starward.Features.GameRecord.ZZZ;
using Starward.Features.Gacha.Endfield;
using System;
using System.Threading.Tasks;


namespace Starward.Features.GameRecord.DailyNote;

[INotifyPropertyChanged]
public sealed partial class DailyNoteButton : UserControl
{

    private readonly ILogger<DailyNoteButton> _logger = AppConfig.GetLogger<DailyNoteButton>();


    private readonly GameRecordBH3Service _gameRecordBH3Service = AppConfig.GetService<GameRecordBH3Service>();

    private readonly GameRecordGenshinService _gameRecordGenshinService = AppConfig.GetService<GameRecordGenshinService>();

    private readonly GameRecordStarRailService _gameRecordStarRailService = AppConfig.GetService<GameRecordStarRailService>();

    private readonly GameRecordZZZService _gameRecordZZZService = AppConfig.GetService<GameRecordZZZService>();

    private readonly GameRecordRoleService _gameRecordRoleService = AppConfig.GetService<GameRecordRoleService>();

    private readonly HypergryphDailyNoteService _hypergryphDailyNoteService = AppConfig.GetService<HypergryphDailyNoteService>();

    private string? _lastRefreshGameId;


    public DailyNoteButton()
    {
        this.InitializeComponent();
        this.Visibility = Visibility.Collapsed;
    }



    public GameId CurrentGameId
    {
        get; set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsBH3Enabled));
                OnPropertyChanged(nameof(IsGenshinEnabled));
                OnPropertyChanged(nameof(IsStarRailEnabled));
                OnPropertyChanged(nameof(IsZZZEnabled));
                OnPropertyChanged(nameof(IsArknightsEnabled));
                OnPropertyChanged(nameof(IsEndfieldEnabled));
                OnPropertyChanged(nameof(IsHoYoGame));
                if (value is not null && IsLoaded && value.ToString() != _lastRefreshGameId)
                {
                    _lastRefreshGameId = value.ToString();
                    RefreshDailyNoteCommand.Execute(false);
                }
            }
        }
    }



    public bool IsBH3Enabled => CurrentGameId?.GameBiz.Game is GameBiz.bh3;

    public bool IsGenshinEnabled => CurrentGameId?.GameBiz.Game is GameBiz.hk4e;

    public bool IsStarRailEnabled => CurrentGameId?.GameBiz.Game is GameBiz.hkrpg;

    public bool IsZZZEnabled => CurrentGameId?.GameBiz.Game is GameBiz.nap;

    public bool IsArknightsEnabled => CurrentGameId?.GameBiz.Game is "arknights";

    public bool IsEndfieldEnabled => CurrentGameId?.GameBiz.Game is "endfield";

    public bool IsHoYoGame => IsBH3Enabled || IsGenshinEnabled || IsStarRailEnabled || IsZZZEnabled;



    private GameRecordRole? GameRecordRole { get; set => SetProperty(ref field, value); }


    public BH3DailyNote BH3DailyNote { get; set => SetProperty(ref field, value); }

    public GenshinDailyNote GenshinDailyNote { get; set => SetProperty(ref field, value); }

    public StarRailDailyNote StarRailDailyNote { get; set => SetProperty(ref field, value); }

    public ZZZDailyNote ZZZDailyNote { get; set => SetProperty(ref field, value); }

    public HypergryphDailyNote? HypergryphDailyNote { get; set => SetProperty(ref field, value); }


    public string? ErrorMessage { get; set => SetProperty(ref field, value); }



    private void Button_DailyNote_Loaded(object sender, RoutedEventArgs e)
    {
        if (CurrentGameId is null)
        {
            return;
        }
        if (!IsArknightsEnabled && !IsEndfieldEnabled && !GameFeatureConfig.FromGameId(CurrentGameId).SupportDailyNote)
        {
            return;
        }
        _lastRefreshGameId = CurrentGameId.ToString();
        RefreshDailyNoteCommand.Execute(false);
    }



    private void Button_DailyNote_Unloaded(object sender, RoutedEventArgs e)
    {
        GameRecordRole = null;
        BH3DailyNote = null!;
        GenshinDailyNote = null!;
        StarRailDailyNote = null!;
        ZZZDailyNote = null!;
        HypergryphDailyNote = null;
    }



    [RelayCommand]
    private async Task RefreshDailyNoteAsync(bool? forceUpdate)
    {
        try
        {
            if (!forceUpdate.HasValue)
            {
                forceUpdate = true;
            }
            GameBiz gameBiz = CurrentGameId.GameBiz;
            if (IsArknightsEnabled || IsEndfieldEnabled)
            {
                this.Visibility = Visibility.Visible;
                ErrorMessage = null;
                HypergryphDailyNote = await _hypergryphDailyNoteService.GetDailyNoteAsync(gameBiz.Value, forceUpdate.Value);
                Button_LoginHypergryph.Visibility = Visibility.Collapsed;
                return;
            }
            GameRecordRole = GameRecordRoleService.GetLastSelectGameRecordRoleOrTheFirstOne(gameBiz);
            if (GameRecordRole is not null)
            {
                GameRecordRole role = GameRecordRole;
                this.Visibility = Visibility.Visible;
                ErrorMessage = null;
                await _gameRecordRoleService.UpdateGameRoleHeadIconAsync(role);
                GameRecordRole = null;
                GameRecordRole = role;
                if (IsBH3Enabled)
                {
                    BH3DailyNote = await GetDailyNoteWithRetryAsync(role, () => _gameRecordBH3Service.GetBH3DailyNoteAsync(role, forceUpdate.Value));
                }
                if (IsGenshinEnabled)
                {
                    GenshinDailyNote = await GetDailyNoteWithRetryAsync(role, () => _gameRecordGenshinService.GetGenshinDailyNoteAsync(role, forceUpdate.Value));
                }
                if (IsStarRailEnabled)
                {
                    StarRailDailyNote = await GetDailyNoteWithRetryAsync(role, () => _gameRecordStarRailService.GetStarRailDailyNoteAsync(role, forceUpdate.Value));
                }
                if (IsZZZEnabled)
                {
                    ZZZDailyNote = await GetDailyNoteWithRetryAsync(role, () => _gameRecordZZZService.GetZZZDailyNoteAsync(role, forceUpdate.Value));
                }
            }
        }
        catch (Exception ex)
        {
            if (ex is miHoYoApiException miHoYoEx)
            {
                if (GameRecordPage.IsAccountRiskCode(miHoYoEx.ReturnCode))
                {
                    ErrorMessage = "账号存在风险，请等待 2-3 天后重试。";
                    if (ShouldShowAccountErrorToast())
                    {
                        GameRecordPage.HandleMiHoYoApiException(miHoYoEx, GameRecordRole);
                    }
                }
                else
                {
                    ErrorMessage = $"Error Code: {ex.Message}";
                    if (GameRecordPage.IsAccountErrorCode(miHoYoEx.ReturnCode) && ShouldShowAccountErrorToast())
                    {
                        GameRecordPage.HandleMiHoYoApiException(miHoYoEx, GameRecordRole);
                    }
                }
            }
            else if (IsArknightsEnabled || IsEndfieldEnabled)
            {
                ErrorMessage = ex.Message;
                Button_LoginHypergryph.Visibility = Visibility.Visible;
            }
            _logger.LogError(ex, "Refresh daily note failed (Biz: {GameBiz}, Server: {GameServer}, Uid: {Uid})", CurrentGameId?.GameBiz, GameRecordRole?.Region, GameRecordRole?.Uid);
        }
    }





    /// <summary>
    /// 获取每日便笺，登录失效时通过关联的通行证账号刷新 Cookie 后重试
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="role"></param>
    /// <param name="getDailyNote"></param>
    /// <returns></returns>
    private async Task<T> GetDailyNoteWithRetryAsync<T>(GameRecordRole role, Func<Task<T>> getDailyNote)
    {
        try
        {
            return await getDailyNote();
        }
        catch (miHoYoApiException ex) when (ex.ReturnCode is -100 or 10001)
        {
            await _gameRecordRoleService.UpdateGameRoleAsync(role);
            return await getDailyNote();
        }
    }



    private static DateTime _lastAccountErrorToastTime;


    private async void Button_LoginHypergryph_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new HypergryphLoginDialog { XamlRoot = this.XamlRoot };
            await dialog.ShowAsync();
            if (string.IsNullOrWhiteSpace(dialog.LoginToken))
            {
                return;
            }
            ErrorMessage = "正在读取该鹰角账号的角色…";
            await _hypergryphDailyNoteService.AddAccountAsync(dialog.LoginToken);
            try
            {
                // 鹰角通行证对体力便笺与森空岛工具箱通用，登录一次就同步写入工具箱的终末地账号。
                await AppConfig.GetService<EndfieldGachaService>().AddAccountsFromLoginTokenAsync(dialog.LoginToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Sync Hypergryph account to Endfield toolbox failed.");
            }
            ErrorMessage = null;
            Button_LoginHypergryph.Visibility = Visibility.Collapsed;
            RefreshDailyNoteCommand.Execute(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _logger.LogError(ex, "Login Hypergryph account failed.");
        }
    }


    /// <summary>
    /// 账号异常提示节流，避免页面切换时反复弹出。
    /// </summary>
    private static bool ShouldShowAccountErrorToast()
    {
        DateTime now = DateTime.Now;
        if (now - _lastAccountErrorToastTime < TimeSpan.FromMinutes(2))
        {
            return false;
        }
        _lastAccountErrorToastTime = now;
        return true;
    }




    public static string ZZZMemberCardRemainingDaysToString(int remainingDays)
    {
        return string.Format(Lang.DailyNoteButton_0DaySRemaining, remainingDays);
    }





}
