using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Starward.Core.HoYoPlay;
using Starward.Core.Hypergryph;
using Starward.Core.Manjuu;
using Starward.Core.Yostar;
using Starward.Features.ViewHost;
using Starward.GameInstall;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vanara.PInvoke;
using Windows.System;


namespace Starward.Features.GameLauncher;

[INotifyPropertyChanged]
public sealed partial class GameBannerAndPost : UserControl
{


    private Microsoft.UI.Dispatching.DispatcherQueueTimer _bannerTimer;


    private readonly ILogger<GameBannerAndPost> _logger = AppConfig.GetLogger<GameBannerAndPost>();


    private readonly HoYoPlayService _hoYoPlayService = AppConfig.GetService<HoYoPlayService>();


    private readonly GameNoticeService _gameNoticeService = AppConfig.GetService<GameNoticeService>();

    private readonly HypergryphLauncherClient _hypergryphLauncherClient = AppConfig.GetService<HypergryphLauncherClient>();

    private readonly ManjuuLauncherClient _manjuuLauncherClient = AppConfig.GetService<ManjuuLauncherClient>();

    private readonly YostarGameClient _yostarGameClient = AppConfig.GetService<YostarGameClient>();


    public GameId CurrentGameId { get; set; }



    public GameBannerAndPost()
    {
        this.InitializeComponent();
        this.Loaded += GameBannerAndPost_Loaded;
        this.Unloaded += GameBannerAndPost_Unloaded;
        _bannerTimer = DispatcherQueue.CreateTimer();
        _bannerTimer.Interval = TimeSpan.FromSeconds(5);
        _bannerTimer.IsRepeating = true;
        _bannerTimer.Tick += _bannerTimer_Tick;
    }






    private async void GameBannerAndPost_Loaded(object sender, RoutedEventArgs e)
    {
        WeakReferenceMessenger.Default.Register<MainWindowStateChangedMessage>(this, OnMainWindowStateChanged);
        WeakReferenceMessenger.Default.Register<GameNoticeWindowClosedMessage>(this, OnGameNoticeWindowClosed);
        WeakReferenceMessenger.Default.Register<GameAnnouncementSettingChangedMessage>(this, OnGameAnnouncementSettingChanged);
        await UpdateGameContentAsync();
        await UpdateGameNoticeAlertAsync();
    }


    private void GameBannerAndPost_Unloaded(object sender, RoutedEventArgs e)
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _bannerTimer.Stop();
        _bannerTimer.Tick -= _bannerTimer_Tick;
        Banners = null;
        PostGroups = null;
    }



    private void OnMainWindowStateChanged(object _, MainWindowStateChangedMessage message)
    {
        try
        {
            if (message.Activate)
            {
                _bannerTimer.Start();
            }
            else if (message.Hide || message.SessionLock)
            {
                _bannerTimer.Stop();
            }
        }
        catch { }
    }



    private async void OnGameNoticeWindowClosed(object _, GameNoticeWindowClosedMessage message)
    {
        User32.SetForegroundWindow(XamlRoot.GetWindowHandle());
        await UpdateGameNoticeAlertAsync();
    }



    private async void OnGameAnnouncementSettingChanged(object _, GameAnnouncementSettingChangedMessage message)
    {
        // 没有设置取消，网络不好时可能会造成状态异常，懒得写了
        if (AppConfig.EnableBannerAndPost)
        {
            ShowBannerAndPost = true;
            await UpdateGameContentAsync();
            if (AppConfig.DisableGameNoticeRedHot)
            {
                IsGameNoticesAlert = false;
            }
            else
            {
                await UpdateGameNoticeAlertAsync();
            }
        }
        else
        {
            ShowBannerAndPost = false;
        }
    }



    public List<GameBanner>? Banners { get; set => SetProperty(ref field, value); }





    public List<GamePostGroup>? PostGroups { get; set => SetProperty(ref field, value); }





    public bool IsGameNoticesAlert { get; set => SetProperty(ref field, value); }




    public bool ShowBannerAndPost
    {
        get => this.Opacity == 1;
        set
        {
            if (value && Banners?.Count > 0 && PostGroups?.Count > 0)
            {
                _bannerTimer.Start();
                this.Opacity = 1;
                this.IsHitTestVisible = true;
            }
            else
            {
                _bannerTimer.Stop();
                this.Opacity = 0;
                this.IsHitTestVisible = false;
            }
        }
    }




    private async Task UpdateGameContentAsync()
    {
        try
        {
            GameContent? content;
            if (CurrentGameId.GameBiz.Value is "arknights_cn" or "endfield_cn" or "endfield_global")
            {
                content = await GetHypergryphContentAsync();
            }
            else if (CurrentGameId.GameBiz.Value is "azurpromilia_cn")
            {
                content = await GetManjuuContentAsync();
            }
            else if (CurrentGameId.GameBiz.Value is "arknights_global")
            {
                content = await GetYostarContentAsync();
            }
            else
            {
                content = await _hoYoPlayService.GetGameContentAsync(CurrentGameId);
            }
            if (content is null || !AppConfig.EnableBannerAndPost)
            {
                ShowBannerAndPost = false;
                return;
            }
            Banners = content.Banners;
            PostGroups = GamePostGroup.FromGameContent(content);
            ShowBannerAndPost = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get game launcher content ({CurrentGameId})", CurrentGameId);
        }
    }


    /// <summary>
    /// 占位：鹰角游戏轮播与公告（官方接口匿名可能返回空，需要登录态）。
    /// </summary>
    private async Task<GameContent?> GetHypergryphContentAsync()
    {
        HypergryphGameProfile profile = HypergryphGameConstants.GetProfile(CurrentGameId.GameBiz.Value);
        HypergryphLauncherContent launcherContent = await _hypergryphLauncherClient.GetContentAsync(profile, "zh-cn");
        return new GameContent
        {
            GameId = CurrentGameId,
            Language = "zh-cn",
            Banners = launcherContent.Banners
                .Where(x => !string.IsNullOrWhiteSpace(x.Url))
                .Select(x => new GameBanner
                {
                    Id = x.Url,
                    Image = new GameImage { Url = x.Url, Link = x.JumpUrl },
                }).ToList(),
            Posts = launcherContent.AnnouncementTabs
                .SelectMany(tab => tab.Announcements
                    .Where(x => !string.IsNullOrWhiteSpace(x.Content))
                    .Select(x => new GamePost
                    {
                        Id = x.Content,
                        Type = tab.TabName,
                        Title = x.Content,
                        Link = x.JumpUrl,
                        Date = "",
                    }))
                .ToList(),
            SocialMediaList = [],
        };
    }


    /// <summary>
    /// 占位：蛮啾游戏轮播与公告（官方接口的 mediaContentMap["2"] 与 txtContentMap["1"]）。
    /// </summary>
    private async Task<GameContent?> GetManjuuContentAsync()
    {
        ManjuuLauncherContent launcherContent = await _manjuuLauncherClient.GetContentAsync(ManjuuGameConstants.ChinaAzurPromilia);
        List<GameBanner> banners = [];
        if (launcherContent.MediaContentMap.TryGetValue("2", out List<ManjuuMediaItem>? items))
        {
            foreach (ManjuuMediaItem item in items.OrderBy(x => x.Sort).Where(x => !string.IsNullOrWhiteSpace(x.Image)))
            {
                banners.Add(new GameBanner
                {
                    Id = item.Sort.ToString(),
                    Image = new GameImage { Url = item.Image!, Link = item.LinkUrl ?? "" },
                });
            }
        }
        List<GamePost> posts = [];
        if (launcherContent.TxtContentMap.TryGetValue("1", out List<ManjuuTextItem>? textItems))
        {
            foreach (ManjuuTextItem item in textItems.OrderBy(x => x.Sort).Where(x => !string.IsNullOrWhiteSpace(x.Title)))
            {
                posts.Add(new GamePost
                {
                    Id = item.Sort.ToString(),
                    Type = GamePostType.POST_TYPE_ANNOUNCE,
                    Title = item.Title!,
                    Link = item.LinkUrl ?? "",
                    Date = item.PublishDate ?? "",
                });
            }
        }
        return new GameContent
        {
            GameId = CurrentGameId,
            Language = "zh-Hans",
            Banners = banners,
            Posts = posts,
            SocialMediaList = [],
        };
    }


    /// <summary>
    /// 明日方舟国际服的运营资讯：轮播图与新闻分组（LATEST / event / contest）。
    /// </summary>
    private async Task<GameContent?> GetYostarContentAsync()
    {
        YostarOperationsResource resource = await _yostarGameClient.GetOperationsResourceAsync();
        List<GameBanner> banners = resource.Banners
            .Where(x => !string.IsNullOrWhiteSpace(x.BannerImage))
            .Select((x, index) => new GameBanner
            {
                Id = index.ToString(),
                Image = new GameImage { Url = x.BannerImage, Link = x.JumpUrl },
            })
            .ToList();
        List<GamePost> posts = [];
        foreach (YostarNewsGroup group in resource.NewsGroups)
        {
            foreach (YostarNewsItem item in group.Rows.Where(x => !string.IsNullOrWhiteSpace(x.Title)))
            {
                string date = "";
                if (item.PublishTime > 0)
                {
                    try
                    {
                        date = DateTimeOffset.FromUnixTimeMilliseconds(item.PublishTime).LocalDateTime.ToString("MM/dd");
                    }
                    catch { }
                }
                posts.Add(new GamePost
                {
                    Id = item.Link,
                    Type = string.IsNullOrWhiteSpace(group.TypeLabel) ? GamePostType.POST_TYPE_ANNOUNCE : group.TypeLabel,
                    Title = item.Title,
                    Link = item.Link,
                    Date = date,
                });
            }
        }
        return new GameContent
        {
            GameId = CurrentGameId,
            Language = "en",
            Banners = banners,
            Posts = posts,
            SocialMediaList = [],
        };
    }




    private async Task UpdateGameNoticeAlertAsync()
    {
        try
        {
            bool isHypergryph = CurrentGameId.GameBiz.Value is "arknights_cn" or "endfield_cn" or "endfield_global";
            if (GameFeatureConfig.FromGameId(CurrentGameId).InGameNoticesWindow || isHypergryph)
            {
                Button_InGameNotices.Visibility = Visibility.Visible;
            }
            else
            {
                Button_InGameNotices.Visibility = Visibility.Collapsed;
                return;
            }
            if (isHypergryph)
            {
                IsGameNoticesAlert = false;
            }
            else if (AppConfig.DisableGameNoticeRedHot)
            {
                IsGameNoticesAlert = false;
            }
            else
            {
                IsGameNoticesAlert = await _gameNoticeService.IsNoticeAlertAsync(CurrentGameId.GameBiz);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get game launcher content ({CurrentGameId})", CurrentGameId);
        }
    }




    private void _bannerTimer_Tick(Microsoft.UI.Dispatching.DispatcherQueueTimer sender, object args)
    {
        try
        {
            if (Banners?.Count > 0)
            {
                FlipView_Banner.SelectedIndex = (FlipView_Banner.SelectedIndex + 1) % Banners.Count;
            }
        }
        catch { }
    }



    private async void Image_Banner_Tapped(object sender, TappedRoutedEventArgs e)
    {
        try
        {
            if (sender is FrameworkElement fe && fe.DataContext is GameBanner banner)
            {
                await Launcher.LaunchUriAsync(new Uri(banner.Image.Link));
            }
        }
        catch { }
    }



    /// <summary>
    /// 隐藏 FilpView 中自动出现的翻页按键
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void FlipView_Banner_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var grid = VisualTreeHelper.GetChild(FlipView_Banner, 0);
            if (grid != null)
            {
                var count = VisualTreeHelper.GetChildrenCount(grid);
                if (count > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var child = VisualTreeHelper.GetChild(grid, i);
                        if (child is Button button)
                        {

                            button.IsHitTestVisible = false;
                            button.Opacity = 0;
                        }
                    }
                }
            }
        }
        catch { }
    }




    private void Grid_BannerContainer_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _bannerTimer.Stop();
        Border_PipsPager.Visibility = Visibility.Visible;
    }



    private void Grid_BannerContainer_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        _bannerTimer.Start();
        Border_PipsPager.Visibility = Visibility.Collapsed;
    }






    [RelayCommand]
    private void OpenGameNoticeWindow()
    {
        try
        {
            nint parentHandle = (nint)this.XamlRoot.ContentIslandEnvironment.AppWindowId.Value;
            if (CurrentGameId.GameBiz.Value is "arknights_cn" or "endfield_cn" or "endfield_global")
            {
                _logger.LogInformation("Open Hypergryph notice window ({biz}, parent={parent})", CurrentGameId.GameBiz.Value, parentHandle);
                new HypergryphGameNoticeWindow
                {
                    CurrentGameId = CurrentGameId,
                    ParentWindowHandle = parentHandle,
                }.Activate();
                return;
            }
            new GameNoticeWindow
            {
                CurrentGameBiz = CurrentGameId.GameBiz,
                ParentWindowHandle = parentHandle,
            }.Activate();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Open game notice window");
        }
    }





    public static string AddOne(int number)
    {
        return (number + 1).ToString();
    }




}
