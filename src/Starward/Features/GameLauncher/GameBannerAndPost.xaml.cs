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
using Starward.Core.SilverPalace;
using Starward.Core.WutheringWaves;
using Starward.Core.Yostar;
using Starward.Features.ViewHost;
using Starward.GameInstall;
using Starward.GameInstall.SilverPalace;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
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
            else if (ManjuuGameConstants.IsManjuuGame(CurrentGameId.GameBiz.Value))
            {
                content = await GetManjuuContentAsync();
            }
            else if (YostarGameConstants.IsYostarGame(CurrentGameId.GameBiz.Value))
            {
                content = await GetYostarContentAsync();
            }
            else if (SilverPalaceGame.IsSilverPalace(CurrentGameId.GameBiz.Value))
            {
                await UpdateSilverPalaceContentAsync();
                return;
            }
            else if (CurrentGameId.GameBiz.Value is "azurpromilia_kr")
            {
                // Nexon 韩服仅支持本地识别与启动，不请求其他渠道的公告接口。
                ShowBannerAndPost = false;
                return;
            }
            else if (WutheringWavesGame.IsWutheringWaves(CurrentGameId.GameBiz))
            {
                content = await GetWutheringWavesContentAsync();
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
    /// 《白银之城》国服启动器模板：先用磁盘缓存立即渲染轮播与公告，再请求接口刷新。
    /// </summary>
    private async Task UpdateSilverPalaceContentAsync()
    {
        bool hasCached = false;
        try
        {
            string? cachedManifest = SilverPalaceContentClient.TryReadCachedManifestJson(CurrentGameId.GameBiz.Value);
            if (cachedManifest is not null && AppConfig.EnableBannerAndPost)
            {
                GameContent? cached = BuildSilverPalaceContent(cachedManifest);
                if (cached is not null)
                {
                    Banners = cached.Banners;
                    PostGroups = GamePostGroup.FromGameContent(cached);
                    ShowBannerAndPost = true;
                    hasCached = ShowBannerAndPost;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Load cached Silver Palace content.");
        }
        if (!AppConfig.EnableBannerAndPost)
        {
            ShowBannerAndPost = false;
            return;
        }
        try
        {
            using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
            {
                Timeout = TimeSpan.FromMinutes(2),
            };
            var client = new SilverPalaceContentClient(http, CurrentGameId.GameBiz.Value);
            string manifestJson = await client.GetTemplateManifestJsonAsync(CancellationToken.None);
            GameContent? content = BuildSilverPalaceContent(manifestJson);
            if (content is not null)
            {
                Banners = content.Banners;
                PostGroups = GamePostGroup.FromGameContent(content);
                ShowBannerAndPost = true;
            }
            else if (!hasCached)
            {
                ShowBannerAndPost = false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get game launcher content ({CurrentGameId})", CurrentGameId);
            if (!hasCached)
            {
                ShowBannerAndPost = false;
            }
        }
    }


    /// <summary>
    /// 把《白银之城》国服启动器模板 manifest 转换为 Starward 的轮播与资讯模型（按当前时间与 zh_CN 过滤）。
    /// </summary>
    private GameContent? BuildSilverPalaceContent(string manifestJson)
    {
        using JsonDocument doc = JsonDocument.Parse(manifestJson);
        if (!doc.RootElement.TryGetProperty("modules", out JsonElement modules))
        {
            return null;
        }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        List<GameBanner> banners = [];
        if (modules.TryGetProperty("carousel", out JsonElement carousel) && carousel.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in carousel.EnumerateArray()
                .Where(x => IsSilverPalaceModuleActive(x, now))
                .OrderBy(x => GetSilverPalaceSort(x)))
            {
                if (!TryGetSilverPalaceZh(item, out JsonElement lang))
                {
                    continue;
                }
                if (!lang.TryGetProperty("image", out JsonElement image)
                    || !image.TryGetProperty("cdn", out JsonElement cdn)
                    || cdn.GetString() is not string url || string.IsNullOrWhiteSpace(url))
                {
                    continue;
                }
                banners.Add(new GameBanner
                {
                    Id = item.TryGetProperty("slotId", out JsonElement slot) ? slot.ToString() : url,
                    Image = new GameImage
                    {
                        Url = url,
                        Link = image.TryGetProperty("link", out JsonElement link) ? link.GetString() ?? "" : "",
                    },
                });
            }
        }
        List<GamePost> posts = [];
        AddSilverPalacePosts(modules, "announcements", GamePostType.POST_TYPE_ANNOUNCE, now, posts);
        AddSilverPalacePosts(modules, "active", GamePostType.POST_TYPE_ACTIVITY, now, posts);
        AddSilverPalacePosts(modules, "info", GamePostType.POST_TYPE_INFO, now, posts);
        return new GameContent
        {
            GameId = CurrentGameId,
            Language = "zh-Hans",
            Banners = banners,
            Posts = posts,
            SocialMediaList = [],
        };
    }


    private static bool TryGetSilverPalaceZh(JsonElement item, out JsonElement lang)
    {
        lang = default;
        if (!item.TryGetProperty("langs", out JsonElement langs) || langs.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }
        if (langs.TryGetProperty("zh_CN", out lang) && lang.ValueKind is JsonValueKind.Object)
        {
            return true;
        }
        return langs.TryGetProperty("en_US", out lang) && lang.ValueKind is JsonValueKind.Object;
    }


    private static bool IsSilverPalaceModuleActive(JsonElement item, long now)
    {
        if (item.TryGetProperty("startTime", out JsonElement start) && start.TryGetInt64(out long startTime) && startTime > now)
        {
            return false;
        }
        if (item.TryGetProperty("endTime", out JsonElement end) && end.TryGetInt64(out long endTime) && endTime <= now)
        {
            return false;
        }
        return true;
    }


    private static long GetSilverPalaceSort(JsonElement item)
    {
        return item.TryGetProperty("sort", out JsonElement sort) && sort.TryGetInt64(out long value) ? value : 0;
    }


    private static void AddSilverPalacePosts(JsonElement modules, string moduleName, string postType, long now, List<GamePost> posts)
    {
        if (!modules.TryGetProperty(moduleName, out JsonElement array) || array.ValueKind is not JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement item in array.EnumerateArray()
            .Where(x => IsSilverPalaceModuleActive(x, now))
            .OrderBy(x => GetSilverPalaceSort(x)))
        {
            if (!TryGetSilverPalaceZh(item, out JsonElement lang))
            {
                continue;
            }
            string title = lang.TryGetProperty("content", out JsonElement content) ? content.GetString() ?? "" : "";
            string link = lang.TryGetProperty("link", out JsonElement linkElement) ? linkElement.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }
            string date = "";
            if (item.TryGetProperty("startTime", out JsonElement start) && start.TryGetInt64(out long startTime))
            {
                try { date = DateTimeOffset.FromUnixTimeMilliseconds(startTime).LocalDateTime.ToString("MM/dd"); } catch { }
            }
            posts.Add(new GamePost
            {
                Id = item.TryGetProperty("slotId", out JsonElement slot) ? slot.ToString() : link,
                Type = postType,
                Title = title,
                Link = link,
                Date = date,
            });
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
        ManjuuGameProfile profile = ManjuuGameConstants.GetGameProfile(CurrentGameId.GameBiz.Value);
        ManjuuLauncherContent launcherContent = await _manjuuLauncherClient.GetContentAsync(profile);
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
        YostarGameProfile profile = YostarGameConstants.GetProfile(CurrentGameId.GameBiz.Value);
        YostarOperationsResource resource = await _yostarGameClient.GetOperationsResourceAsync(profile);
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


    /// <summary>
    /// 《鸣潮》官方启动器公告与轮播：guidance 下的公告/活动/资讯分组与 slideshow。
    /// </summary>
    private async Task<GameContent?> GetWutheringWavesContentAsync()
    {
        using HttpClient http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromSeconds(30),
        };
        WutheringWavesInformation? information = await WutheringWavesContentClient.GetInformationAsync(http, CurrentGameId.GameBiz, CancellationToken.None);
        if (information is null)
        {
            return null;
        }
        List<GameBanner> banners = [];
        foreach (WutheringWavesSlide slide in information.Slideshow.Take(20))
        {
            string image = slide.Url?.Trim() ?? "";
            if (!WutheringWavesContentClient.IsAllowedImageUrl(image))
            {
                continue;
            }
            string link = slide.JumpUrl?.Trim() ?? "";
            banners.Add(new GameBanner
            {
                Id = banners.Count.ToString(),
                Image = new GameImage
                {
                    Url = image,
                    Link = WutheringWavesContentClient.IsAllowedLink(link) ? link : "",
                },
            });
        }
        List<GamePost> posts = [];
        if (information.Guidance is WutheringWavesGuidance guidance)
        {
            (string? Group, string Type)[] groups =
            [
                (nameof(guidance.Notice), GamePostType.POST_TYPE_ANNOUNCE),
                (nameof(guidance.Activity), GamePostType.POST_TYPE_ACTIVITY),
                (nameof(guidance.News), GamePostType.POST_TYPE_INFO),
            ];
            foreach ((string? groupName, string type) in groups)
            {
                WutheringWavesGuidanceGroup? group = groupName switch
                {
                    nameof(guidance.Notice) => guidance.Notice,
                    nameof(guidance.Activity) => guidance.Activity,
                    nameof(guidance.News) => guidance.News,
                    _ => null,
                };
                if (group is null || group.FunctionSwitch != 1)
                {
                    continue;
                }
                foreach (WutheringWavesGuidanceItem item in group.Contents.Take(32))
                {
                    string title = item.Content?.Trim() ?? "";
                    string link = item.JumpUrl?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(title) || !WutheringWavesContentClient.IsAllowedLink(link))
                    {
                        continue;
                    }
                    posts.Add(new GamePost
                    {
                        Id = $"kuro-{posts.Count}",
                        Type = type,
                        Title = title,
                        Link = link,
                        Date = item.Time?.Trim() ?? "",
                    });
                }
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
