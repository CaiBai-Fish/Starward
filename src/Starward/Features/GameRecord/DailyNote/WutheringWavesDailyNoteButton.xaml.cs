using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Core.WutheringWaves;
using System;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;

namespace Starward.Features.GameRecord.DailyNote;


/// <summary>
/// 鸣潮体力按钮：右上角图标使用库街区卡片图标，点击后展示 429×265 深色圆角卡片。
/// 数据来自库街区 /gamer/widget/game3/refresh，联觉等级与特征码来自 /gamer/role/list。
/// </summary>
[INotifyPropertyChanged]
public sealed partial class WutheringWavesDailyNoteButton : UserControl
{
    private enum MessageActionKind
    {
        Login,
        Retry,
    }


    private readonly ILogger<WutheringWavesDailyNoteButton> _logger = AppConfig.GetLogger<WutheringWavesDailyNoteButton>();

    private readonly WutheringWavesDailyNoteService _service = AppConfig.GetService<WutheringWavesDailyNoteService>();

    private MessageActionKind _messageAction;

    private DateTime _lastRefreshTime;

    private bool _refreshing;


    public WutheringWavesDailyNoteButton()
    {
        this.InitializeComponent();
    }


    public GameId CurrentGameId
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                bool isWutheringWaves = value is not null && WutheringWavesGame.IsWutheringWaves(value.GameBiz);
                this.Visibility = isWutheringWaves ? Visibility.Visible : Visibility.Collapsed;
                if (!isWutheringWaves)
                {
                    Flyout_DailyNote.Hide();
                    Note = null;
                    ErrorMessage = "";
                    ShowMessage = false;
                    ShowLoading = false;
                    _lastRefreshTime = DateTime.MinValue;
                }
            }
        }
    }


    public WutheringWavesDailyNote? Note { get; set => SetProperty(ref field, value); }

    public bool IsLoading { get; set => SetProperty(ref field, value); }

    public bool ShowLoading { get; set => SetProperty(ref field, value); }

    public bool ShowMessage { get; set => SetProperty(ref field, value); }

    public string MessageTitle { get; set => SetProperty(ref field, value); } = "";

    public string ErrorMessage { get; set => SetProperty(ref field, value); } = "";

    public string MessageActionText { get; set => SetProperty(ref field, value); } = "";


    private async void Flyout_DailyNote_Opening(object? sender, object e)
    {
        if (_lastRefreshTime != DateTime.MinValue && DateTime.Now - _lastRefreshTime < TimeSpan.FromSeconds(3))
        {
            return;
        }
        await RefreshAsync();
    }


    private async Task RefreshAsync()
    {
        if (CurrentGameId is null || !WutheringWavesGame.IsWutheringWaves(CurrentGameId.GameBiz))
        {
            return;
        }
        if (_refreshing)
        {
            return;
        }
        _refreshing = true;
        try
        {
            bool hadNote = Note is not null;
            IsLoading = true;
            if (!hadNote)
            {
                ShowMessage = false;
                ShowLoading = true;
            }
            WutheringWavesAccount? account = _service.GetAccount();
            if (account is null)
            {
                Note = null;
                SetMessage("登录库街区账号", "使用网页版库街区登录后即可查询鸣潮体力、活跃度与电台进度。", "登录库街区", MessageActionKind.Login);
                return;
            }
            try
            {
                WutheringWavesDailyNote note = await _service.GetDailyNoteAsync(CurrentGameId.GameBiz.Value);
                Note = note;
                ErrorMessage = "";
                ShowMessage = false;
                ShowLoading = false;
                _lastRefreshTime = DateTime.Now;
            }
            catch (WutheringWavesApiException ex) when (ex.TokenExpired)
            {
                Note = null;
                SetMessage("库街区登录已失效", "登录状态有效期较短，请重新登录库街区。", "重新登录库街区", MessageActionKind.Login);
                _logger.LogWarning(ex, "Query Wuthering Waves daily note failed: token expired.");
            }
            catch (Exception ex)
            {
                Note = null;
                SetMessage("查询失败", ex.Message, "重试", MessageActionKind.Retry);
                _logger.LogError(ex, "Query Wuthering Waves daily note failed.");
            }
        }
        finally
        {
            IsLoading = false;
            ShowLoading = false;
            ShowMessage = Note is null;
            _refreshing = false;
        }
    }


    private void SetMessage(string title, string message, string actionText, MessageActionKind kind)
    {
        MessageTitle = title;
        ErrorMessage = message;
        MessageActionText = actionText;
        _messageAction = kind;
        ShowLoading = false;
        ShowMessage = true;
    }


    private async void Button_MessageAction_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_messageAction == MessageActionKind.Login)
            {
                await ShowLoginDialogAsync();
            }
            else
            {
                await RefreshAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Wuthering Waves daily note action failed.");
        }
    }


    private async Task ShowLoginDialogAsync()
    {
        Flyout_DailyNote.Hide();
        WutheringWavesLoginDialog dialog = new() { XamlRoot = this.XamlRoot };
        await dialog.ShowAsync();
        if (dialog.Success)
        {
            _lastRefreshTime = DateTime.MinValue;
            await RefreshAsync();
            Flyout_DailyNote.ShowAt(Button_DailyNote);
        }
    }


    private async void Button_CopyFeatureCode_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string code = Note?.FeatureCodeText ?? "";
            if (string.IsNullOrEmpty(code) || code == "--")
            {
                return;
            }
            DataPackage package = new();
            package.SetText(code);
            Clipboard.SetContent(package);
            FontIcon_Copy.Glyph = "\uE73E";
            await Task.Delay(1500);
            FontIcon_Copy.Glyph = "\uE8C8";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Copy Wuthering Waves feature code failed.");
        }
    }
}
