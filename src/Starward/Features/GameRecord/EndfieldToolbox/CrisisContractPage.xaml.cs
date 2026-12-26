using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media.Imaging;
using Starward.Features.Gacha.Endfield;
using Starward.Features;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.EndfieldToolbox;

public sealed partial class CrisisContractPage : PageBase
{

    private readonly Microsoft.Extensions.Logging.ILogger<CrisisContractPage> _logger = AppConfig.GetLogger<CrisisContractPage>();

    private readonly EndfieldRecordService _recordService = AppConfig.GetService<EndfieldRecordService>();

    private readonly EndfieldGachaService _gachaService = AppConfig.GetService<EndfieldGachaService>();

    private CancellationTokenSource? _cancellationTokenSource;

    private bool _initialized;

    private EndfieldGachaAccount? _account;


    public CrisisContractView? Record { get; set => SetProperty(ref field, value); }

    public List<CrisisContractRecordView>? RecordList { get; set => SetProperty(ref field, value); }

    public CrisisContractRecordView? SelectedRecord { get; set => SetProperty(ref field, value); }


    public CrisisContractPage()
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
                ShowMessage("请先在「森空岛工具箱」登录终末地账号，再查看危机合约战绩。", InfoBarSeverity.Warning);
                return;
            }
            using JsonDocument document = await _recordService.GetCrisisContractAsync(account, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            CrisisContractView parsed = EndfieldRecordParser.ParseCrisisContract(document.RootElement);
            await ApplyCharacterEquipmentAsync(parsed, cancellationToken);
            ApplyRecord(parsed);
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


    private void ApplyRecord(CrisisContractView parsed)
    {
        Record = parsed;
        List<CrisisContractRecordView> records = parsed.Records.Count > 0
            ? parsed.Records.ToList()
            : parsed.BestRecord is not null ? [parsed.BestRecord] : [];
        RecordList = records;
        CrisisContractRecordView? selected = records.FirstOrDefault(x => x.IsBest) ?? records.FirstOrDefault();
        SelectedRecord = selected;
        ListView_Records.SelectedItem = selected;
        TextBlock_NoRecord.Visibility = records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ApplyBanner(parsed.BannerImage);
        Panel_Content.Visibility = Visibility.Visible;
        SelectTab(0);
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
                ShowMessage("请先在「森空岛工具箱」登录终末地账号，再查看危机合约战绩。", InfoBarSeverity.Warning);
                return;
            }
            using JsonDocument? document = _recordService.GetCachedCrisisContract(account);
            if (document is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("暂无本地缓存，请点击刷新获取战绩。", InfoBarSeverity.Informational);
                return;
            }
            CrisisContractView parsed = EndfieldRecordParser.ParseCrisisContract(document.RootElement);
            await ApplyCharacterEquipmentAsync(parsed, CancellationToken.None, fromCache: true);
            ApplyRecord(parsed);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, InfoBarSeverity.Error);
        }
    }


    private async Task ApplyCharacterEquipmentAsync(CrisisContractView view, CancellationToken cancellationToken, bool fromCache = false)
    {
        EndfieldGachaAccount? account = _account ?? _gachaService.GetAccounts().FirstOrDefault();
        if (account is null)
        {
            return;
        }
        List<EndfieldCharView> characters = view.Records
            .SelectMany(record => record.Chars)
            .Concat(view.BestRecord?.Chars ?? [])
            .ToList();
        await EndfieldCharacterEquipmentLoader.ApplyAsync(_recordService, _logger, account, characters, cancellationToken, fromCache);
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


    private void ListView_Records_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListView_Records.SelectedItem is CrisisContractRecordView record)
        {
            SelectedRecord = record;
            if (Record is not null && Panel_History.Visibility != Visibility.Visible)
            {
                SelectTab(0);
            }
        }
    }


    private void Tab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out int index))
        {
            SelectTab(index);
        }
    }


    private void SelectTab(int index)
    {
        Panel_History.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        Panel_Indicators.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        Panel_Overview.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

        Style selected = (Style)Application.Current.Resources["EndfieldTabButtonSelectedStyle"];
        Style normal = (Style)Application.Current.Resources["EndfieldTabButtonStyle"];
        Button_TabHistory.Style = index == 0 ? selected : normal;
        Button_TabIndicators.Style = index == 1 ? selected : normal;
        Button_TabOverview.Style = index == 2 ? selected : normal;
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

    private async void RecordCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CrisisContractRecordView record } || Record is null)
        {
            return;
        }
        CrisisRecordDetailDialog dialog = new() { XamlRoot = XamlRoot };
        await dialog.LoadAsync(record, _account, Record.Indicators);
        await dialog.ShowAsync();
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
