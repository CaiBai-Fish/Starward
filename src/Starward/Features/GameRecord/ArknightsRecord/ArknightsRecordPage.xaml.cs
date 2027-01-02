using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.HoYoPlay;
using Starward.Features.Gacha.Endfield;
using Starward.Features.GameRecord.DailyNote;
using Starward.Features.GameRecord.EndfieldToolbox;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace Starward.Features.GameRecord.ArknightsRecord;

public sealed class ArknightsRecordItemView
{
    public string Title { get; set; } = "";

    public string Subtitle { get; set; } = "";

    public string Value { get; set; } = "";

    public bool HasProgress { get; set; }

    public double ProgressValue { get; set; }

    public double ProgressMaximum { get; set; } = 1;
}


public sealed partial class ArknightsRecordPage : Page
{
    private readonly ArknightsRecordService _service = AppConfig.GetService<ArknightsRecordService>();

    private readonly ArknightsDailyNoteService _dailyNoteService = AppConfig.GetService<ArknightsDailyNoteService>();

    public GameId? CurrentGameId { get; set; }

    public ObservableCollection<ArknightsAccount> Accounts { get; } = [];

    private bool _updatingAccounts;

    public ArknightsRecordPage()
    {
        InitializeComponent();
    }


    private Dictionary<string, List<ArknightsRecordItemView>> _sections = [];

    private List<ArknightsGarrisonMatchView> _garrisonMatches = [];


    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is GameId id)
        {
            CurrentGameId = id;
        }
        else if (e.Parameter is GameBiz biz)
        {
            CurrentGameId = GameId.FromGameBiz(biz);
        }
        _ = LoadFromCacheAsync();
    }


    private void PrepareView()
    {
        TextBlock_Error.Text = "";
        NavigationViewItem_EndfieldAccount.Visibility = Visibility.Collapsed;
        NavigationViewItem_EndfieldCrisis.Visibility = Visibility.Collapsed;
        NavigationViewItem_EndfieldWar.Visibility = Visibility.Collapsed;
        NavigationViewItem_EndfieldMonument.Visibility = Visibility.Collapsed;
        Frame_EndfieldContent.Visibility = Visibility.Collapsed;
        Grid_Garrison.Visibility = Visibility.Collapsed;
        ScrollViewer_Records.Visibility = Visibility.Visible;
        ListView_Records.ItemsSource = null;
        ContentControl_RecordDetail.Content = null;
        ContentControl_RecordDetail.Visibility = Visibility.Collapsed;
        Button_LoginArknights.Visibility = Visibility.Collapsed;
        Button_AccountList.Visibility = Visibility.Collapsed;
        foreach (NavigationViewItem item in NavigationView_Records.MenuItems.OfType<NavigationViewItem>())
        {
            if (item.Tag is string tag && tag is "garrison" or "rogue" or "activity" or "h5")
            {
                item.Visibility = Visibility.Visible;
            }
        }
    }


    private ArknightsAccount? LoadAccounts()
    {
        List<ArknightsAccount> accounts = _dailyNoteService.GetAccounts(out string currentUid);
        _updatingAccounts = true;
        Accounts.Clear();
        foreach (ArknightsAccount account in accounts)
        {
            Accounts.Add(account);
        }
        ArknightsAccount? selectedAccount = accounts.FirstOrDefault(x => x.Uid == currentUid) ?? accounts.FirstOrDefault();
        ListView_Accounts.SelectedItem = selectedAccount;
        _updatingAccounts = false;
        Button_LoginArknights.Visibility = selectedAccount is null ? Visibility.Visible : Visibility.Collapsed;
        Button_AccountList.Visibility = selectedAccount is null ? Visibility.Collapsed : Visibility.Visible;
        return selectedAccount;
    }


    private async Task LoadFromCacheAsync()
    {
        try
        {
            ProgressRing_Loading.IsActive = true;
            PrepareView();
            if (CurrentGameId?.GameBiz.Game is "endfield")
            {
                await RefreshRecordAsync();
                return;
            }
            ArknightsAccount? account = LoadAccounts();
            if (account is null)
            {
                _sections = [];
                TextBlock_RoleName.Text = "未登录";
                TextBlock_RoleInfo.Text = "明日方舟";
                Image_Avatar.Source = null;
                TextBlock_Error.Text = "请先登录明日方舟的鹰角账号。";
                return;
            }
            TextBlock_RoleName.Text = string.IsNullOrWhiteSpace(account.NickName) ? account.Uid : account.NickName;
            TextBlock_RoleInfo.Text = $"UID {account.Uid}";
            Image_Avatar.Source = null;
            ArknightsRecord? record = _service.GetCachedRecord(account.Uid);
            if (record is null)
            {
                _sections = [];
                TextBlock_Error.Text = "暂无本地缓存，请点击刷新获取战绩。";
                return;
            }
            ApplyArknightsRecord(record);
        }
        catch (Exception ex)
        {
            TextBlock_Error.Text = ex.Message;
        }
        finally
        {
            ProgressRing_Loading.IsActive = false;
        }
    }


    private async Task RefreshRecordAsync()
    {
        try
        {
            ProgressRing_Loading.IsActive = true;
            TextBlock_Error.Text = "";
            if (CurrentGameId?.GameBiz.Game is "endfield")
            {
                foreach (NavigationViewItem item in NavigationView_Records.MenuItems.OfType<NavigationViewItem>())
                {
                    if (item.Tag is string tag && tag is "garrison" or "rogue" or "activity" or "h5")
                    {
                        item.Visibility = Visibility.Collapsed;
                    }
                }
                Grid_Garrison.Visibility = Visibility.Collapsed;
                NavigationViewItem_EndfieldAccount.Visibility = Visibility.Visible;
                NavigationViewItem_EndfieldCrisis.Visibility = Visibility.Visible;
                NavigationViewItem_EndfieldWar.Visibility = Visibility.Visible;
                NavigationViewItem_EndfieldMonument.Visibility = Visibility.Visible;
                NavigationView_Records.SelectedItem = NavigationViewItem_EndfieldAccount;
                TextBlock_RoleName.Text = "森空岛工具箱";
                TextBlock_RoleInfo.Text = "终末地";
                Image_Avatar.Source = new BitmapImage(new Uri("ms-appx:///Assets/Image/icon_endfield.png"));
                ShowEndfieldAccount();
                return;
            }
            LoadAccounts();
            ArknightsRecord record = await _service.GetRecordAsync();
            ApplyArknightsRecord(record);
        }
        catch (Exception ex)
        {
            TextBlock_Error.Text = ex.Message;
        }
        finally
        {
            ProgressRing_Loading.IsActive = false;
        }
    }


    private void ApplyArknightsRecord(ArknightsRecord record)
    {
        TextBlock_RoleName.Text = record.RoleName;
        TextBlock_RoleInfo.Text = $"UID {record.Uid} · Lv.{record.Level}";
        if (!string.IsNullOrWhiteSpace(record.AvatarUrl))
        {
            try
            {
                Image_Avatar.Source = new BitmapImage(new Uri(record.AvatarUrl));
            }
            catch { }
        }
        _sections = new()
        {
            ["rogue"] = BuildRogues(record),
            ["activity"] = BuildActivityRecords(record),
        };
        ApplyGarrisonRecord(record);
        if (NavigationView_Records.SelectedItem is not NavigationViewItem selected || selected.Tag is "endfield_account" or "endfield_crisis" or "endfield_war" or "endfield_monument")
        {
            NavigationView_Records.SelectedItem = NavigationViewItem_Garrison;
        }
        ShowSection((NavigationView_Records.SelectedItem as NavigationViewItem)?.Tag as string ?? "garrison");
    }


    private void ShowSection(string key)
    {
        Frame_EndfieldContent.Visibility = Visibility.Collapsed;
        if (key == "garrison")
        {
            ScrollViewer_Records.Visibility = Visibility.Collapsed;
            Grid_Garrison.Visibility = Visibility.Visible;
            ShowGarrisonSection();
            return;
        }
        Grid_Garrison.Visibility = Visibility.Collapsed;
        ScrollViewer_Records.Visibility = Visibility.Visible;
        List<ArknightsRecordItemView> list = _sections.TryGetValue(key, out List<ArknightsRecordItemView>? value) ? value : [];
        ListView_Records.ItemsSource = list;
        ListView_Records.SelectedIndex = list.Count > 0 ? 0 : -1;
        ContentControl_RecordDetail.Content = list.FirstOrDefault();
        ContentControl_RecordDetail.Visibility = list.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }


    private void ListView_Records_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ContentControl_RecordDetail.Content = ListView_Records.SelectedItem;
        ContentControl_RecordDetail.Visibility = ListView_Records.SelectedItem is null ? Visibility.Collapsed : Visibility.Visible;
    }


    private void NavigationView_Records_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer?.Tag is not string key)
        {
            return;
        }
        if (key == "endfield_account")
        {
            ShowEndfieldAccount();
            return;
        }
        if (key is "endfield_crisis" or "endfield_war" or "endfield_monument")
        {
            ShowEndfieldRecord(key);
            return;
        }
        ShowSection(key);
    }


    private void ShowEndfieldRecord(string key)
    {
        ScrollViewer_Records.Visibility = Visibility.Collapsed;
        Grid_Garrison.Visibility = Visibility.Collapsed;
        Frame_EndfieldContent.Visibility = Visibility.Visible;
        Type pageType = key switch
        {
            "endfield_war" => typeof(WarEchoPage),
            "endfield_monument" => typeof(UmbralMonumentPage),
            _ => typeof(CrisisContractPage),
        };
        if (Frame_EndfieldContent.SourcePageType != pageType)
        {
            Frame_EndfieldContent.Navigate(pageType);
        }
    }


    private void ShowEndfieldAccount()
    {
        ScrollViewer_Records.Visibility = Visibility.Collapsed;
        Grid_Garrison.Visibility = Visibility.Collapsed;
        Frame_EndfieldContent.Visibility = Visibility.Visible;
        if (Frame_EndfieldContent.Content is not EndfieldAccountRecordPage)
        {
            Frame_EndfieldContent.Navigate(typeof(EndfieldAccountRecordPage));
        }
        if (Frame_EndfieldContent.Content is EndfieldAccountRecordPage page)
        {
            page.SetEmbedded(true);
        }
    }


    private async void Button_Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentGameId?.GameBiz.Game is "endfield")
        {
            switch (Frame_EndfieldContent.Content)
            {
                case EndfieldAccountRecordPage page:
                    await page.RefreshAsync();
                    break;
                case CrisisContractPage crisis:
                    await crisis.RefreshAsync();
                    break;
                case WarEchoPage war:
                    await war.RefreshAsync();
                    break;
                case UmbralMonumentPage monument:
                    await monument.RefreshAsync();
                    break;
            }
            return;
        }
        await RefreshRecordAsync();
    }


    private async void Button_LoginArknights_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            EndfieldLoginDialog dialog = new() { XamlRoot = this.XamlRoot };
            await dialog.ShowAsync();
            if (string.IsNullOrWhiteSpace(dialog.LoginToken))
            {
                return;
            }
            await HypergryphAccountSync.SyncFromLoginTokenAsync(dialog.LoginToken);
            await RefreshRecordAsync();
        }
        catch (Exception ex)
        {
            TextBlock_Error.Text = ex.Message;
        }
    }


    private void ListView_Accounts_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingAccounts || ListView_Accounts.SelectedItem is not ArknightsAccount account)
        {
            return;
        }
        _dailyNoteService.SetCurrentAccount(account.Uid);
        _ = LoadFromCacheAsync();
    }


    private void MenuFlyoutItem_CopyUid_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { Tag: string uid } && !string.IsNullOrWhiteSpace(uid))
        {
            DataPackage package = new();
            package.SetText(uid);
            Clipboard.SetContent(package);
        }
    }


    private static List<ArknightsRecordItemView> BuildActivityRecords(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsActivityRecord activity in record.Activities.OrderByDescending(x => x.StartTime))
        {
            string time = activity.StartTime == DateTimeOffset.MinValue
                ? ""
                : $"{activity.StartTime.ToLocalTime():yyyy-MM-dd} - {activity.EndTime.ToLocalTime():yyyy-MM-dd}";
            bool completed = activity.TotalStages > 0 && activity.ClearedStages >= activity.TotalStages;
            list.Add(new ArknightsRecordItemView
            {
                Title = activity.Name,
                Subtitle = string.IsNullOrWhiteSpace(time) ? "SideStory" : $"SideStory · {time}",
                Value = completed ? "已完成" : "进行中",
                HasProgress = activity.TotalStages > 0,
                ProgressValue = activity.ClearedStages,
                ProgressMaximum = Math.Max(1, activity.TotalStages),
            });
        }
        foreach (ArknightsSandboxRecord sandbox in record.Sandboxes)
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = sandbox.Name,
                Subtitle = $"生息演算 · 基地等级 {sandbox.BaseLv} · 击杀 {sandbox.EnemyKill}",
                Value = $"生存 {sandbox.MaxDay} 天",
                HasProgress = sandbox.SubQuestTotal > 0,
                ProgressValue = sandbox.SubQuestDone,
                ProgressMaximum = Math.Max(1, sandbox.SubQuestTotal),
            });
        }
        foreach (ArknightsTowerRecord tower in record.Towers.OrderByDescending(x => x.Best))
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = tower.Name,
                Subtitle = $"保全派驻 · {tower.SubName}",
                Value = $"最高进度 {tower.Best}",
            });
        }
        foreach (ArknightsCampaignRecord campaign in record.Campaigns.OrderByDescending(x => x.MaxKills))
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = campaign.Name,
                Subtitle = $"剿灭作战 · {campaign.ZoneName}",
                Value = $"最高剿灭 {campaign.MaxKills}",
                HasProgress = campaign.MaxKills > 0,
                ProgressValue = campaign.MaxKills,
                ProgressMaximum = 400,
            });
        }
        foreach (ArknightsBossRushRecord bossRush in record.BossRushes)
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = bossRush.Name,
                Subtitle = bossRush.Played ? $"引航者试炼 · {bossRush.StageName} · {bossRush.Difficulty}" : "引航者试炼 · 暂无记录",
                Value = bossRush.Played ? "已挑战" : "未挑战",
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无活动战绩" });
        }
        return list;
    }


    private void ApplyGarrisonRecord(ArknightsRecord record)
    {
        ArknightsGarrisonRecord? garrison = record.Garrison;
        if (garrison is null)
        {
            TextBlock_GarrisonSeason.Text = "卫戍协议";
            TextBlock_GarrisonVersion.Text = "";
            TextBlock_GarrisonRange.Text = "";
            ItemsRepeater_GarrisonStats.ItemsSource = null;
            ItemsRepeater_GarrisonTitles.ItemsSource = null;
            StackPanel_GarrisonTitles.Visibility = Visibility.Collapsed;
            _garrisonMatches = [];
            if (Grid_Garrison.Visibility == Visibility.Visible)
            {
                ShowGarrisonSection();
            }
            return;
        }
        TextBlock_GarrisonSeason.Text = string.IsNullOrWhiteSpace(garrison.SeasonName) ? "卫戍协议" : $"卫戍协议 · {garrison.SeasonName}";
        TextBlock_GarrisonVersion.Text = string.IsNullOrWhiteSpace(garrison.VersionId) ? "" : garrison.VersionId;
        TextBlock_GarrisonRange.Text = FormatGarrisonRange(garrison.StartTime, garrison.EndTime);
        ItemsRepeater_GarrisonStats.ItemsSource = ArknightsGarrisonViewFactory.BuildOverviewStats(garrison);
        List<ArknightsGarrisonTagView> titles = ArknightsGarrisonViewFactory.BuildTitleTags(garrison);
        ItemsRepeater_GarrisonTitles.ItemsSource = titles;
        StackPanel_GarrisonTitles.Visibility = titles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _garrisonMatches = garrison.Matches
            .OrderByDescending(x => x.GameEndTs > 0 ? x.GameEndTs : x.Timestamp)
            .Select(ArknightsGarrisonViewFactory.BuildMatchView)
            .ToList();
        if (Grid_Garrison.Visibility == Visibility.Visible)
        {
            ShowGarrisonSection();
        }
    }


    private static string FormatGarrisonRange(DateTimeOffset start, DateTimeOffset end)
    {
        if (start == DateTimeOffset.MinValue && end == DateTimeOffset.MinValue)
        {
            return "";
        }
        string startText = start == DateTimeOffset.MinValue ? "?" : start.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        string endText = end == DateTimeOffset.MinValue ? "?" : end.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        return $"{startText} - {endText}";
    }


    private void ShowGarrisonSection()
    {
        Frame_EndfieldContent.Visibility = Visibility.Collapsed;
        ListView_Garrison.ItemsSource = _garrisonMatches;
        if (_garrisonMatches.Count > 0)
        {
            ListView_Garrison.SelectedIndex = 0;
            ContentControl_GarrisonDetail.Content = ListView_Garrison.SelectedItem;
            ContentControl_GarrisonDetail.Visibility = Visibility.Visible;
        }
        else
        {
            ContentControl_GarrisonDetail.Content = null;
            ContentControl_GarrisonDetail.Visibility = Visibility.Collapsed;
        }
        TextBlock_GarrisonEmpty.Visibility = _garrisonMatches.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }


    private void ListView_Garrison_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListView_Garrison.SelectedItem is ArknightsGarrisonMatchView match)
        {
            ContentControl_GarrisonDetail.Content = match;
            ContentControl_GarrisonDetail.Visibility = Visibility.Visible;
        }
        else
        {
            ContentControl_GarrisonDetail.Content = null;
            ContentControl_GarrisonDetail.Visibility = Visibility.Collapsed;
        }
    }


    private static List<ArknightsRecordItemView> BuildActivities(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsActivityRecord activity in record.Activities.OrderByDescending(x => x.StartTime))
        {
            string time = activity.StartTime == DateTimeOffset.MinValue
                ? ""
                : $"{activity.StartTime.ToLocalTime():yyyy-MM-dd} - {activity.EndTime.ToLocalTime():yyyy-MM-dd}";
            bool completed = activity.TotalStages > 0 && activity.ClearedStages >= activity.TotalStages;
            list.Add(new ArknightsRecordItemView
            {
                Title = activity.Name,
                Subtitle = string.IsNullOrWhiteSpace(time) ? "SideStory" : time,
                Value = completed ? "已完成" : "进行中",
                HasProgress = activity.TotalStages > 0,
                ProgressValue = activity.ClearedStages,
                ProgressMaximum = Math.Max(1, activity.TotalStages),
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无 SideStory 记录" });
        }
        return list;
    }


    private static List<ArknightsRecordItemView> BuildRogues(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsRogueRecord rogue in record.Rogues)
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = rogue.Name,
                Subtitle = $"通关 {rogue.ClearTime} 次 · 等级 {rogue.BpLevel}",
                Value = $"奖章 {rogue.MedalCurrent}/{rogue.MedalTotal}",
                HasProgress = rogue.MedalTotal > 0,
                ProgressValue = rogue.MedalCurrent,
                ProgressMaximum = Math.Max(1, rogue.MedalTotal),
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无集成战略记录" });
        }
        return list;
    }


    private static List<ArknightsRecordItemView> BuildSandboxes(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsSandboxRecord sandbox in record.Sandboxes)
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = sandbox.Name,
                Subtitle = $"基地等级 {sandbox.BaseLv} · 击杀 {sandbox.EnemyKill}",
                Value = $"生存 {sandbox.MaxDay} 天",
                HasProgress = sandbox.SubQuestTotal > 0,
                ProgressValue = sandbox.SubQuestDone,
                ProgressMaximum = Math.Max(1, sandbox.SubQuestTotal),
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无生息演算记录" });
        }
        return list;
    }


    private static List<ArknightsRecordItemView> BuildTowers(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsTowerRecord tower in record.Towers.OrderByDescending(x => x.Best))
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = tower.Name,
                Subtitle = tower.SubName,
                Value = $"最高进度 {tower.Best}",
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无保全派驻记录" });
        }
        return list;
    }


    private static List<ArknightsRecordItemView> BuildCampaigns(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsCampaignRecord campaign in record.Campaigns.OrderByDescending(x => x.MaxKills))
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = campaign.Name,
                Subtitle = campaign.ZoneName,
                Value = $"最高剿灭 {campaign.MaxKills}",
                HasProgress = campaign.MaxKills > 0,
                ProgressValue = campaign.MaxKills,
                ProgressMaximum = 400,
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无剿灭作战记录" });
        }
        return list;
    }


    private static List<ArknightsRecordItemView> BuildBossRushes(ArknightsRecord record)
    {
        List<ArknightsRecordItemView> list = [];
        foreach (ArknightsBossRushRecord bossRush in record.BossRushes)
        {
            list.Add(new ArknightsRecordItemView
            {
                Title = bossRush.Name,
                Subtitle = bossRush.Played ? $"{bossRush.StageName} · {bossRush.Difficulty}" : "暂无记录",
                Value = bossRush.Played ? "已挑战" : "未挑战",
            });
        }
        if (list.Count == 0)
        {
            list.Add(new ArknightsRecordItemView { Title = "暂无引航者试炼记录" });
        }
        return list;
    }

}
