using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.BH3;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.BH3;

public sealed partial class BH3BattleFieldPage : PageBase
{

    private readonly ILogger<BH3BattleFieldPage> _logger = AppConfig.GetLogger<BH3BattleFieldPage>();

    private readonly GameRecordBH3Service _service = AppConfig.GetService<GameRecordBH3Service>();

    private GameRecordRole? gameRole;


    public BH3BattleFieldPage()
    {
        this.InitializeComponent();
    }


    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        if (e.Parameter is GameRecordRole role)
        {
            gameRole = role;
        }
    }


    public bool IsLoading { get; set => SetProperty(ref field, value); }

    public bool HasError { get; set => SetProperty(ref field, value); }

    public string ErrorMessage { get; set => SetProperty(ref field, value); } = "";

    public List<BH3BattleFieldReportView>? Reports { get; set => SetProperty(ref field, value); }

    public BH3BattleFieldReportView? SelectedReport { get; set => SetProperty(ref field, value); }

    public Visibility EmptyVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;


    protected override async void OnLoaded()
    {
        await Task.Delay(16);
        LoadFromCache();
    }


    protected override void OnUnloaded()
    {
        Reports = null;
        SelectedReport = null;
    }


    private void ListView_Reports_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListView listView && listView.SelectedItem is BH3BattleFieldReportView report)
        {
            SelectedReport = report;
        }
    }


    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (gameRole is null)
        {
            return;
        }
        IsLoading = true;
        HasError = false;
        ErrorMessage = "";
        try
        {
            await _service.RefreshBH3BattleFieldInfoAsync(gameRole);
            LoadFromCache();
        }
        catch (miHoYoApiException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get BH3 battle field report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            GameRecordPage.HandleMiHoYoApiException(ex, gameRole);
        }
        catch (HttpRequestException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get BH3 battle field report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get BH3 battle field report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
        }
        finally
        {
            IsLoading = false;
        }
    }


    private void LoadFromCache()
    {
        if (gameRole is null)
        {
            return;
        }
        try
        {
            BH3BattleFieldInfo? info = _service.GetBH3BattleFieldInfo(gameRole);
            List<BH3BattleFieldReportView> list = info is null ? [] : (info.Reports ?? []).Select(BH3RecordViewHelper.BattleFieldReportView).ToList();
            Reports = list;
            if (list.Count > 0)
            {
                SelectedReport = list[0];
                ListView_Reports.SelectedIndex = 0;
            }
            EmptyVisibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load cached Get BH3 battle field report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
        }
    }


    private void ShowRefreshError(string? message)
    {
        HasError = true;
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? Lang.GameRecordPage_LoadFailed : message;
    }


    private void ShowError(string? message)
    {
        Reports = null;
        SelectedReport = null;
        EmptyVisibility = Visibility.Collapsed;
        HasError = true;
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? Lang.GameRecordPage_LoadFailed : message;
    }

}
