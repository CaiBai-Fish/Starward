using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media.Imaging;
using Starward.Features.Gacha.Endfield;
using Starward.Features;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.EndfieldToolbox;

public sealed partial class WarEchoPage : PageBase
{

    private readonly ILogger<WarEchoPage> _logger = AppConfig.GetLogger<WarEchoPage>();

    private readonly EndfieldRecordService _recordService = AppConfig.GetService<EndfieldRecordService>();

    private readonly EndfieldGachaService _gachaService = AppConfig.GetService<EndfieldGachaService>();

    private CancellationTokenSource? _cancellationTokenSource;

    private bool _initialized;

    private EndfieldGachaAccount? _account;

    private int _selectedWeekIndex;

    private double _bannerAspectRatio = 1074d / 168d;


    public WarEchoView? Record { get; set => SetProperty(ref field, value); }


    public WarEchoWeekView? SelectedWeek { get; set => SetProperty(ref field, value); }


    public WarEchoPage()
    {
        InitializeComponent();
    }


    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is EndfieldGachaAccount account)
        {
            _account = account;
        }
    }


    protected override void OnLoaded()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        ScrollViewer_Main.SizeChanged += Grid_Root_SizeChanged;
        UpdateLayoutWidth();
        _ = LoadFromCacheAsync();
    }


    protected override void OnUnloaded()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
    }


    public async Task RefreshAsync()
    {
        await LoadAsync();
    }


    private async Task LoadAsync()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = new CancellationTokenSource();
        CancellationToken cancellationToken = _cancellationTokenSource.Token;

        InfoBar_Message.IsOpen = false;
        ProgressRing_Loading.Visibility = Visibility.Visible;
        ProgressRing_Loading.IsActive = true;
        try
        {
            EndfieldGachaAccount? account = _account ?? _gachaService.GetAccounts().FirstOrDefault();
            if (account is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("请先在「森空岛工具箱」登录终末地账号，再查看战争回响战绩。", InfoBarSeverity.Warning);
                return;
            }
            using JsonDocument document = await _recordService.GetWarEchoesAsync(account, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            Record = EndfieldRecordParser.ParseWarEchoes(document.RootElement).FirstOrDefault();
            if (Record is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("当前赛季还没有战争回响数据。", InfoBarSeverity.Informational);
                return;
            }
            await EndfieldCharacterEquipmentLoader.ApplyAsync(_recordService, _logger, account,
                Record.Weeks.SelectMany(week => week.Dungeons).SelectMany(dungeon => dungeon.Chars), cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            ApplyBanner(Record.HeaderImage);
            Panel_Content.Visibility = Visibility.Visible;
            int currentWeek = Record.Weeks.FindIndex(x => x.IsCurrent);
            int index = currentWeek >= 0 ? currentWeek : Math.Clamp(_selectedWeekIndex, 0, Math.Max(0, Record.Weeks.Count - 1));
            if (Record.Weeks.Count > 0)
            {
                ListView_Weeks.SelectedIndex = index;
            }
            SelectedWeek = Record.Weeks.ElementAtOrDefault(index);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            ProgressRing_Loading.IsActive = false;
            ProgressRing_Loading.Visibility = Visibility.Collapsed;
        }
    }


    private async Task LoadFromCacheAsync()
    {
        InfoBar_Message.IsOpen = false;
        try
        {
            EndfieldGachaAccount? account = _account ?? _gachaService.GetAccounts().FirstOrDefault();
            if (account is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("请先在「森空岛工具箱」登录终末地账号，再查看战争回响战绩。", InfoBarSeverity.Warning);
                return;
            }
            using JsonDocument? document = _recordService.GetCachedWarEchoes(account);
            if (document is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("暂无本地缓存，请点击刷新获取战绩。", InfoBarSeverity.Informational);
                return;
            }
            WarEchoView? record = EndfieldRecordParser.ParseWarEchoes(document.RootElement).FirstOrDefault();
            if (record is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("当前赛季还没有战争回响数据。", InfoBarSeverity.Informational);
                return;
            }
            await EndfieldCharacterEquipmentLoader.ApplyAsync(_recordService, _logger, account,
                record.Weeks.SelectMany(week => week.Dungeons).SelectMany(dungeon => dungeon.Chars), CancellationToken.None, fromCache: true);
            Record = record;
            ApplyBanner(Record.HeaderImage);
            Panel_Content.Visibility = Visibility.Visible;
            int currentWeek = Record.Weeks.FindIndex(x => x.IsCurrent);
            int index = currentWeek >= 0 ? currentWeek : Math.Clamp(_selectedWeekIndex, 0, Math.Max(0, Record.Weeks.Count - 1));
            if (Record.Weeks.Count > 0)
            {
                ListView_Weeks.SelectedIndex = index;
            }
            SelectedWeek = Record.Weeks.ElementAtOrDefault(index);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, InfoBarSeverity.Error);
        }
    }


    private void ApplyBanner(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            Image_Banner.Source = null;
            return;
        }
        try
        {
            Image_Banner.Source = new BitmapImage(new Uri(url));
        }
        catch (UriFormatException)
        {
            Image_Banner.Source = null;
        }
    }


    private void Image_Banner_ImageOpened(object sender, RoutedEventArgs e)
    {
        if (Image_Banner.Source is BitmapImage bitmap && bitmap.PixelWidth > 0 && bitmap.PixelHeight > 0)
        {
            _bannerAspectRatio = (double)bitmap.PixelWidth / bitmap.PixelHeight;
            UpdateBannerHeight(Border_Banner.ActualWidth);
        }
    }


    private void Border_Banner_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateBannerHeight(e.NewSize.Width);
    }


    private void UpdateBannerHeight(double width)
    {
        if (width <= 0 || _bannerAspectRatio <= 0)
        {
            return;
        }
        Thickness border = Border_Banner.BorderThickness;
        double imageWidth = Math.Max(1, width - border.Left - border.Right);
        double height = imageWidth / _bannerAspectRatio + border.Top + border.Bottom;
        height = Math.Clamp(height, 96, 260);
        if (Math.Abs(Border_Banner.Height - height) > 0.5)
        {
            Border_Banner.Height = height;
        }
    }


    private void ListView_Weeks_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Record is not null && ListView_Weeks.SelectedItem is WarEchoWeekView week)
        {
            _selectedWeekIndex = Record.Weeks.IndexOf(week);
            SelectedWeek = week;
        }
    }


    private void Grid_Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyLayoutWidth(e.NewSize.Width);
    }


    private void UpdateLayoutWidth()
    {
        if (ScrollViewer_Main.ActualWidth > 0)
        {
            ApplyLayoutWidth(ScrollViewer_Main.ActualWidth);
        }
    }


    private void ApplyLayoutWidth(double width)
    {
        double contentWidth = Math.Min(width, 1280);
        Panel_Layout.Width = contentWidth;
        Panel_Layout.Margin = new Thickness(Math.Max(0, (width - contentWidth) / 2), 0, 0, 0);
    }

    private async void Button_Refresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadAsync();
    }


    private void ShowMessage(string message, InfoBarSeverity severity)
    {
        InfoBar_Message.Severity = severity;
        InfoBar_Message.Message = message;
        InfoBar_Message.IsOpen = true;
    }

}
