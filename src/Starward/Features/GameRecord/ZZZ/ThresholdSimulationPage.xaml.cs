using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.ZZZ.ThresholdSimulation;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.ZZZ;

public sealed partial class ThresholdSimulationPage : PageBase
{

    private readonly ILogger<ThresholdSimulationPage> _logger = AppConfig.GetLogger<ThresholdSimulationPage>();

    private readonly GameRecordZZZService _service = AppConfig.GetService<GameRecordZZZService>();

    private GameRecordRole? gameRole;


    public ThresholdSimulationPage()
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

    public List<ThresholdPeriodView>? Periods { get; set => SetProperty(ref field, value); }

    public ThresholdPeriodView? SelectedPeriod { get; set => SetProperty(ref field, value); }

    public Visibility EmptyVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;


    protected override async void OnLoaded()
    {
        await Task.Delay(16);
        LoadFromCache();
    }


    protected override void OnUnloaded()
    {
        Periods = null;
        SelectedPeriod = null;
    }


    private void ListView_Periods_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListView listView && listView.SelectedItem is ThresholdPeriodView period)
        {
            SelectedPeriod = period;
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
            await _service.RefreshThresholdSimulationDetailInfoAsync(gameRole, 1);
            await _service.RefreshThresholdSimulationDetailInfoAsync(gameRole, 2);
            LoadFromCache();
        }
        catch (miHoYoApiException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get ZZZ threshold simulation detail ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            GameRecordPage.HandleMiHoYoApiException(ex, gameRole);
        }
        catch (HttpRequestException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get ZZZ threshold simulation detail ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get ZZZ threshold simulation detail ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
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
            var list = new List<ThresholdPeriodView>();
            for (int i = 0; i < 2; i++)
            {
                int scheduleType = i + 1;
                ThresholdSimulationDetailInfo? detail = _service.GetThresholdSimulationDetailInfo(gameRole, scheduleType);
                if (detail is not null)
                {
                    string title = scheduleType == 1 ? Lang.GameRecordPage_CurrentPeriod : Lang.GameRecordPage_PreviousPeriod;
                    list.Add(ZZZRecordViewHelper.ThresholdPeriodView(detail, title));
                }
            }
            Periods = list;
            if (list.Count > 0)
            {
                SelectedPeriod = list[0];
                ListView_Periods.SelectedIndex = 0;
            }
            EmptyVisibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load cached ZZZ threshold simulation detail ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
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
        Periods = null;
        SelectedPeriod = null;
        EmptyVisibility = Visibility.Collapsed;
        HasError = true;
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? Lang.GameRecordPage_LoadFailed : message;
    }

}
