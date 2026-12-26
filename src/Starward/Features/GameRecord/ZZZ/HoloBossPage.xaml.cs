using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.ZZZ.HoloBoss;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.ZZZ;

public sealed partial class HoloBossPage : PageBase
{

    private readonly ILogger<HoloBossPage> _logger = AppConfig.GetLogger<HoloBossPage>();

    private readonly GameRecordZZZService _service = AppConfig.GetService<GameRecordZZZService>();

    private GameRecordRole? gameRole;


    public HoloBossPage()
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

    public List<HoloBossPeriodView>? Periods { get; set => SetProperty(ref field, value); }

    public HoloBossPeriodView? SelectedPeriod { get; set => SetProperty(ref field, value); }

    public Visibility EmptyVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;


    protected override async void OnLoaded()
    {
        await Task.Delay(16);
        await LoadAsync();
    }


    protected override void OnUnloaded()
    {
        Periods = null;
        SelectedPeriod = null;
    }


    private void ListView_Periods_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListView listView && listView.SelectedItem is HoloBossPeriodView period)
        {
            SelectedPeriod = period;
        }
    }


    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadAsync();
    }


    private async Task LoadAsync()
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
            var list = new List<HoloBossPeriodView>();
            miHoYoApiException? lastApiError = null;
            for (int i = 0; i < 2; i++)
            {
                int scheduleType = i + 1;
                try
                {
                    HoloBossInfo info = await _service.GetHoloBossInfoAsync(gameRole, scheduleType);
                    string title = scheduleType == 1 ? Lang.GameRecordPage_CurrentPeriod : Lang.GameRecordPage_PreviousPeriod;
                    list.Add(ZZZRecordViewHelper.HoloBossPeriodView(info, title));
                }
                catch (miHoYoApiException ex)
                {
                    lastApiError = ex;
                    _logger.LogError(ex, "Get ZZZ holo boss info ({gameBiz}, {uid}, {scheduleType}).", gameRole.GameBiz, gameRole.Uid, scheduleType);
                }
            }
            if (list.Count == 0 && lastApiError is not null)
            {
                throw lastApiError;
            }
            Periods = list;
            if (list.Count > 0)
            {
                SelectedPeriod = list[0];
                ListView_Periods.SelectedIndex = 0;
            }
            EmptyVisibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (miHoYoApiException ex)
        {
            _logger.LogError(ex, "Get ZZZ holo boss info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
            GameRecordPage.HandleMiHoYoApiException(ex, gameRole);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Get ZZZ holo boss info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get ZZZ holo boss info ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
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
