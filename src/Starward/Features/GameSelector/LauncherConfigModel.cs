using CommunityToolkit.Mvvm.ComponentModel;
using Starward.Core;
using Starward.Core.HoYoPlay;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Features.GameSelector;

public partial class LauncherConfigModel : ObservableObject
{

    public string Id { get; set => SetProperty(ref field, value); }

    public int Channel { get; set => SetProperty(ref field, value); }

    public int SubChannel { get; set => SetProperty(ref field, value); }

    public ServerRegion Region { get; set => SetProperty(ref field, value); }

    public string Name { get; set => SetProperty(ref field, value); }

    public string Icon { get; set => SetProperty(ref field, value); }

    public string SmallIcon { get; set => SetProperty(ref field, value); }

    public bool CanLogin { get; set => SetProperty(ref field, value); }

    public bool IsBeta
    {
        get; set
        {
            SetProperty(ref field, value);
            if (value)
            {
                CanLogin = true;
            }
        }
    }


    /// <summary>
    /// 渠道来源类型（占位扩展：非 HoYoPlay 渠道使用内置游戏清单）。
    /// </summary>
    public LauncherProvider Provider { get; set => SetProperty(ref field, value); }


    [JsonIgnore]
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FeatureText))]
    public partial bool Editable { get; set; }

    [JsonIgnore]
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FeatureText))]
    public partial bool IsSelected { get; set; }

    [JsonIgnore]
    public string FeatureText => (CanLogin, IsBeta) switch
    {
        (_, true) => Lang.LauncherConfigSettingDialog_BetaServer,
        (true, false) => Lang.LauncherConfigSettingDialog_AuthLogin,
        (false, false) => "",
    };

    [JsonIgnore]
    public bool IsAddButton { get; set => SetProperty(ref field, value); }



    public LauncherConfigModel() { }


    public LauncherConfigModel(string id, int channel, int subChannel, ServerRegion region, string name, string icon, string smallIcon, bool canLogin, bool isBeta)
    {
        Id = id;
        Channel = channel;
        SubChannel = subChannel;
        Region = region;
        Name = name;
        SmallIcon = smallIcon;
        Icon = icon;
        CanLogin = canLogin;
        IsBeta = isBeta;
    }




    private static List<LauncherConfigModel> All => _all ?? GetAll();
    private static List<LauncherConfigModel>? _all;


    public LauncherConfig ToLauncherConfig()
    {
        return new LauncherConfig(Id, Channel, SubChannel, Region, IsBeta);
    }



    public static LauncherConfigModel? FromId(string? launcherId)
    {
        return All.FirstOrDefault(x => x.Id == launcherId);
    }


    public static List<LauncherConfigModel> GetAll()
    {
        _all = [.. GetDefault(), BiliGI, BiliHSR, BiliZZZ, .. LoadExtra()];
        return _all;
    }



    public static List<LauncherConfigModel> GetDefault()
    {
        if (CultureInfo.CurrentUICulture.Name is "zh-CN")
        {
            return [miHoYo, HoYoverse, HypergryphCN, HypergryphGlobal, ManjuuCN, JimiGlobal, YostarEN, ElementaCN, NexonKR, KuroGames];
        }
        else
        {
            return [HoYoverse, miHoYo, HypergryphCN, HypergryphGlobal, ManjuuCN, JimiGlobal, YostarEN, ElementaCN, NexonKR, KuroGames];
        }
    }



    public static List<LauncherConfigModel> GetEnabled()
    {
        List<LauncherConfigModel> list = new();
        try
        {
            string? enabled = AppConfig.EnabledLauncherIds;
            var all = GetAll();
            if (enabled is not null)
            {
                if (!string.IsNullOrWhiteSpace(enabled))
                {
                    foreach (var item in enabled.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (all.FirstOrDefault(x => x.Id == item) is LauncherConfigModel model && !list.Contains(model))
                        {
                            list.Add(model);
                        }
                    }
                }
                return list;
            }
        }
        catch { }
        return GetDefault();
    }


    public static List<LauncherConfigModel> GetEditable()
    {
        List<LauncherConfigModel> all = GetAll();
        string? enabled = AppConfig.EnabledLauncherIds;
        IEnumerable<string> enabledIds = enabled is null
            ? GetDefault().Select(x => x.Id)
            : string.IsNullOrWhiteSpace(enabled)
                ? []
                : enabled.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        HashSet<string> enabledSet = new(enabledIds, StringComparer.Ordinal);
        foreach (var item in all)
        {
            item.IsSelected = enabledSet.Contains(item.Id);
        }
        return all;
    }


    private static List<LauncherConfigModel> LoadExtra()
    {
        List<LauncherConfigModel>? list = null;
        try
        {
            string? json = AppConfig.ExtraLauncherConfigModel;
            if (!string.IsNullOrWhiteSpace(json))
            {
                list = JsonSerializer.Deserialize<List<LauncherConfigModel>>(json);
                if (list is not null)
                {
                    foreach (var item in list)
                    {
                        item.Editable = true;
                        if (!string.IsNullOrWhiteSpace(item.Icon))
                        {
                            item.Icon = Path.Join(AppConfig.UserDataFolder, "image", Path.GetFileName(item.Icon));
                        }
                        if (!string.IsNullOrWhiteSpace(item.SmallIcon))
                        {
                            item.SmallIcon = Path.Join(AppConfig.UserDataFolder, "image", Path.GetFileName(item.SmallIcon));
                        }
                    }
                }
            }
        }
        catch { }
        return list ?? [];
    }


    public static void SaveExtra(IEnumerable<LauncherConfigModel> models)
    {
        try
        {
            string json = JsonSerializer.Serialize(models);
            AppConfig.ExtraLauncherConfigModel = json;
        }
        catch { }
    }



    public static LauncherConfigModel miHoYo => new("jGHBHlcOq1", 1, 1, ServerRegion.miHoYo, "miHoYo", "ms-appx:///Assets/Image/icon_hyperion.png", "ms-appx:///Assets/Image/gameicon_hyperion.png", true, false);

    public static LauncherConfigModel HoYoverse => new("VYTpXlbWo8", 1, 0, ServerRegion.HoYoverse, "HoYoverse", "ms-appx:///Assets/Image/icon_hoyolab.png", "ms-appx:///Assets/Image/gameicon_hoyolab.png", true, false);

    public static LauncherConfigModel BiliGI => new("umfgRO5gh5", 14, 0, ServerRegion.miHoYo, "bilibili - 原神", "ms-appx:///Assets/Image/icon_bilibili.png", "ms-appx:///Assets/Image/gameicon_bilibili.png", false, false);

    public static LauncherConfigModel BiliHSR => new("6P5gHMNyK3", 14, 0, ServerRegion.miHoYo, "bilibili - 星穹铁道", "ms-appx:///Assets/Image/icon_bilibili.png", "ms-appx:///Assets/Image/gameicon_bilibili.png", false, false);

    public static LauncherConfigModel BiliZZZ => new("xV0f4r1GT0", 14, 0, ServerRegion.miHoYo, "bilibili - 绝区零", "ms-appx:///Assets/Image/icon_bilibili.png", "ms-appx:///Assets/Image/gameicon_bilibili.png", false, false);



    #region 第三方渠道（占位）

    public static LauncherConfigModel HypergryphCN => new("hypergryph-cn", 1, 1, ServerRegion.miHoYo, "鹰角网络", "ms-appx:///Assets/Image/icon_hypergryph.png", "ms-appx:///Assets/Image/icon_hypergryph.png", false, false)
    {
        Provider = LauncherProvider.HypergryphCN,
    };

    public static LauncherConfigModel HypergryphGlobal => new("hypergryph-global", 1, 0, ServerRegion.HoYoverse, "Gryphline", "ms-appx:///Assets/Image/icon_gryphline.png", "ms-appx:///Assets/Image/icon_gryphline.png", false, false)
    {
        Provider = LauncherProvider.HypergryphGlobal,
    };

    public static LauncherConfigModel ManjuuCN => new("manjuu-cn", 1, 1, ServerRegion.miHoYo, "蛮啾网络", "ms-appx:///Assets/Image/icon_manjuu.png", "ms-appx:///Assets/Image/icon_manjuu.png", false, false)
    {
        Provider = LauncherProvider.ManjuuCN,
    };

    public static LauncherConfigModel YostarEN => new("yostar-en", 1, 0, ServerRegion.HoYoverse, "Yostar", "ms-appx:///Assets/Image/icon_yostar.png", "ms-appx:///Assets/Image/icon_yostar.png", false, false)
    {
        Provider = LauncherProvider.YostarEN,
    };

    public static LauncherConfigModel ElementaCN => new("elementa-cn", 1, 1, ServerRegion.miHoYo, "Elementa", "ms-appx:///Assets/Image/icon_elementa.png", "ms-appx:///Assets/Image/icon_elementa.png", false, false)
    {
        Provider = LauncherProvider.ElementaCN,
    };

    public static LauncherConfigModel JimiGlobal => new("jimi-global", 1, 0, ServerRegion.HoYoverse, "JIMI", "ms-appx:///Assets/Image/icon_jimi.png", "ms-appx:///Assets/Image/icon_jimi.png", false, false)
    {
        Provider = LauncherProvider.JimiGlobal,
    };

    public static LauncherConfigModel NexonKR => new("nexon-kr", 1, 1, ServerRegion.miHoYo, "Nexon", "ms-appx:///Assets/Image/icon_nexon.png", "ms-appx:///Assets/Image/icon_nexon.png", false, false)
    {
        Provider = LauncherProvider.NexonKR,
    };

    public static LauncherConfigModel KuroGames => new("kuro-games", 1, 1, ServerRegion.miHoYo, "库洛游戏", "ms-appx:///Assets/Image/icon_kuro.png", "ms-appx:///Assets/Image/icon_kuro.png", false, false)
    {
        Provider = LauncherProvider.KuroGames,
    };


    /// <summary>
    /// 占位：第三方渠道的内置游戏清单。
    /// 官方接口不提供游戏列表，因此由渠道内置清单给出。
    /// </summary>
    public static List<GameInfo> GetBuiltInGames(LauncherProvider provider)
    {
        return provider switch
        {
            LauncherProvider.HypergryphCN =>
            [
                CreateGameInfo("arknights_cn", "明日方舟", "ms-appx:///Assets/Image/icon_arknights.png", "ms-appx:///Assets/Image/icon_arknights_logo.png", "ms-appx:///Assets/Image/background_arknights.jpg"),
                CreateGameInfo("endfield_cn", "明日方舟：终末地", "ms-appx:///Assets/Image/icon_endfield.png", "ms-appx:///Assets/Image/icon_endfield_logo.png", "ms-appx:///Assets/Image/background_endfield.jpg"),
            ],
            LauncherProvider.HypergryphGlobal =>
            [
                CreateGameInfo("endfield_global", "Arknights: Endfield", "ms-appx:///Assets/Image/icon_endfield.png", "ms-appx:///Assets/Image/icon_endfield_global_logo.png", "ms-appx:///Assets/Image/background_endfield.jpg"),
            ],
            LauncherProvider.ManjuuCN =>
            [
                CreateGameInfo("azurpromilia_cn", "蓝色星原：旅谣", "ms-appx:///Assets/Image/icon_azurpromilia.png", "ms-appx:///Assets/Image/icon_azurpromilia_logo.png", "ms-appx:///Assets/Image/background_azurpromilia.jpg"),
            ],
            LauncherProvider.YostarEN =>
            [
                CreateGameInfo("arknights_global", "Arknights (EN)", "ms-appx:///Assets/Image/icon_arknights.png", "ms-appx:///Assets/Image/icon_arknights_global_logo.png", "ms-appx:///Assets/Image/background_arknights.jpg"),
                CreateGameInfo("azurpromilia_jp", "Azur Promilia (JP)", "ms-appx:///Assets/Image/icon_azurpromilia.png", "ms-appx:///Assets/Image/icon_azurpromilia_jp_logo.png", "ms-appx:///Assets/Image/background_azurpromilia.jpg"),
            ],
            LauncherProvider.ElementaCN =>
            [
                CreateGameInfo("silverpalace_cn", "白银之城", "ms-appx:///Assets/Image/icon_silverpalace_app.png", "ms-appx:///Assets/Image/icon_silverpalace.png", "ms-appx:///Assets/Image/background_silverpalace.jpg"),
                CreateGameInfo("silverpalace_global", "Silver Palace (Global)", "ms-appx:///Assets/Image/icon_silverpalace_app.png", "ms-appx:///Assets/Image/icon_silverpalace_global_logo.png", "ms-appx:///Assets/Image/background_silverpalace.jpg"),
            ],
            LauncherProvider.JimiGlobal =>
            [
                CreateGameInfo("azurpromilia_global", "Azur Promilia (Global)", "ms-appx:///Assets/Image/icon_azurpromilia.png", "ms-appx:///Assets/Image/icon_azurpromilia_global_logo.png", "ms-appx:///Assets/Image/background_azurpromilia.jpg"),
            ],
            LauncherProvider.NexonKR =>
            [
                CreateGameInfo("azurpromilia_kr", "Azur Promilia (KR)", "ms-appx:///Assets/Image/icon_azurpromilia.png", "ms-appx:///Assets/Image/icon_azurpromilia_kr_logo.png", "ms-appx:///Assets/Image/background_azurpromilia.jpg"),
            ],
            LauncherProvider.KuroGames =>
            [
                CreateGameInfo("kirara_cn", "鸣潮", "ms-appx:///Assets/Image/icon_kirara.png", "ms-appx:///Assets/Image/icon_kirara_logo.png", "ms-appx:///Assets/Image/background_kirara.jpg"),
                CreateGameInfo("kirara_global", "Wuthering Waves (Global)", "ms-appx:///Assets/Image/icon_kirara.png", "ms-appx:///Assets/Image/icon_kirara_global_logo.png", "ms-appx:///Assets/Image/background_kirara.jpg"),
            ],
            _ => [],
        };
    }


    private static GameInfo CreateGameInfo(string id, string name, string iconUrl, string? logoUrl = null, string? backgroundUrl = null)
    {
        return new GameInfo
        {
            Id = id,
            GameBiz = id,
            DisplayStatus = "LAUNCHER_GAME_DISPLAY_STATUS_NORMAL",
            Display = new GameInfoDisplay
            {
                Language = "zh-cn",
                Name = name,
                Title = name,
                Icon = new GameImage { Url = iconUrl },
                Background = new GameImage { Url = backgroundUrl ?? iconUrl },
                Logo = new GameImage { Url = logoUrl ?? iconUrl },
                Thumbnail = new GameImage { Url = backgroundUrl ?? iconUrl },
                Shortcut = new GameImage { Url = iconUrl },
            },
            GameServerConfigs = [],
        };
    }

    #endregion










}
