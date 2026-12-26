using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.ZZZ.ClimbingTower;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.ZZZ;

public sealed partial class ClimbingTowerPage : PageBase
{

    private readonly ILogger<ClimbingTowerPage> _logger = AppConfig.GetLogger<ClimbingTowerPage>();

    private readonly GameRecordZZZService _service = AppConfig.GetService<GameRecordZZZService>();

    private GameRecordRole? gameRole;


    public ClimbingTowerPage()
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

    public List<ClimbingTowerSeasonView>? Seasons { get; set => SetProperty(ref field, value); }

    public ClimbingTowerSeasonView? SelectedSeason { get; set => SetProperty(ref field, value); }

    public Visibility EmptyVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;


    protected override async void OnLoaded()
    {
        await Task.Delay(16);
        LoadFromCache();
    }


    protected override void OnUnloaded()
    {
        Seasons = null;
        SelectedSeason = null;
    }


    private void ListView_Seasons_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListView listView && listView.SelectedItem is ClimbingTowerSeasonView season)
        {
            SelectedSeason = season;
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
            await _service.RefreshClimbingTowerInfoAsync(gameRole);
            LoadFromCache();
        }
        catch (miHoYoApiException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get ZZZ climbing tower info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            GameRecordPage.HandleMiHoYoApiException(ex, gameRole);
        }
        catch (HttpRequestException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get ZZZ climbing tower info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get ZZZ climbing tower info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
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
            ClimbingTowerInfo? info = _service.GetClimbingTowerInfo(gameRole);
            List<ClimbingTowerSeasonView> list = info is null ? [] : ZZZRecordViewHelper.ClimbingTowerSeasons(info);
            Seasons = list;
            if (list.Count > 0)
            {
                SelectedSeason = list[0];
                ListView_Seasons.SelectedIndex = 0;
            }
            EmptyVisibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load cached ZZZ climbing tower info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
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
        Seasons = null;
        SelectedSeason = null;
        EmptyVisibility = Visibility.Collapsed;
        HasError = true;
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? Lang.GameRecordPage_LoadFailed : message;
    }

}
