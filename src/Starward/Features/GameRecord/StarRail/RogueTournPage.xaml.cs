using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.StarRail.RogueTourn;
using Starward.Helpers;
using Starward.Language;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.StarRail;

public sealed partial class RogueTournPage : PageBase
{

    private readonly ILogger<RogueTournPage> _logger = AppConfig.GetLogger<RogueTournPage>();

    private readonly GameRecordStarRailService _gameRecordService = AppConfig.GetService<GameRecordStarRailService>();


    public RogueTournPage()
    {
        this.InitializeComponent();
    }


    private GameRecordRole? _gameRole;


    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        if (e.Parameter is GameRecordRole role)
        {
            _gameRole = role;
        }
    }


    protected override async void OnLoaded()
    {
        await Task.Delay(16);
        await LoadAsync();
    }


    protected override void OnUnloaded()
    {
        BasicInfo = null;
        CurrentWeekDetail = null;
        EntryList = new();
        SelectedEntry = null;
    }


    [ObservableProperty]
    private RogueTournBasicInfo? basicInfo;


    [ObservableProperty]
    private RogueTournDetail? currentWeekDetail;


    [ObservableProperty]
    private List<RogueTournRecordEntry> entryList = new();


    [ObservableProperty]
    private RogueTournRecordEntry? selectedEntry;


    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadAsync(true);
    }


    private async Task LoadAsync(bool forceUpdate = false)
    {
        try
        {
            if (_gameRole is null)
            {
                Image_Emoji.Visibility = Visibility.Visible;
                return;
            }
            BasicInfo = null;
            CurrentWeekDetail = null;
            EntryList = new();
            SelectedEntry = null;
            RogueTournInfo info = await _gameRecordService.GetRogueTournInfoAsync(_gameRole, forceUpdate);
            BasicInfo = info.BasicInfo;
            CurrentWeekDetail = info.CurrentWeekDetail;
            EntryList = BuildEntryList(info);
            if (EntryList.Count > 0)
            {
                Image_Emoji.Visibility = Visibility.Collapsed;
                ListView_Records.SelectedIndex = 0;
            }
            else
            {
                Image_Emoji.Visibility = BasicInfo is null ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        catch (miHoYoApiException ex)
        {
            _logger.LogError(ex, "Get divergent universe data ({gameBiz}, {uid}).", _gameRole?.GameBiz, _gameRole?.Uid);
            Image_Emoji.Visibility = Visibility.Visible;
            InAppToast.MainWindow?.Warning(Lang.Common_AccountError, ex.Message);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Get divergent universe data ({gameBiz}, {uid}).", _gameRole?.GameBiz, _gameRole?.Uid);
            Image_Emoji.Visibility = Visibility.Visible;
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get divergent universe data ({gameBiz}, {uid}).", _gameRole?.GameBiz, _gameRole?.Uid);
            Image_Emoji.Visibility = Visibility.Visible;
            InAppToast.MainWindow?.Error(ex);
        }
    }


    private static List<RogueTournRecordEntry> BuildEntryList(RogueTournInfo info)
    {
        List<RogueTournRecordEntry> list = new();
        foreach (RogueTournRecord record in info.NormalDetail?.Records ?? [])
        {
            list.Add(new RogueTournRecordEntry(Lang.RogueTournPage_NormalCalculation, null, record));
        }
        string currentWeekTitle = $"{Lang.RogueTournPage_WeeklyCalculation} · {Lang.RogueTournPage_CurrentWeek}";
        if (info.CurrentWeekDetail is { } currentWeek)
        {
            foreach (RogueTournRecord record in currentWeek.Records ?? [])
            {
                list.Add(new RogueTournRecordEntry(currentWeekTitle, currentWeek.WeeklyName, record, currentWeek.WeeklyBuffDesc));
            }
        }
        string lastWeekTitle = $"{Lang.RogueTournPage_WeeklyCalculation} · {Lang.RogueTournPage_LastWeek}";
        if (info.LastWeekDetail is { } lastWeek)
        {
            foreach (RogueTournRecord record in lastWeek.Records ?? [])
            {
                list.Add(new RogueTournRecordEntry(lastWeekTitle, lastWeek.WeeklyName, record, lastWeek.WeeklyBuffDesc));
            }
        }
        return list;
    }


    private void ListView_Records_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.FirstOrDefault() is RogueTournRecordEntry entry)
        {
            SelectedEntry = entry;
        }
    }

}
