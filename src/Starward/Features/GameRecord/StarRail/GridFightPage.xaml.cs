using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.StarRail.GridFight;
using Starward.Helpers;
using Starward.Language;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.StarRail;

public sealed partial class GridFightPage : PageBase
{

    private readonly ILogger<GridFightPage> _logger = AppConfig.GetLogger<GridFightPage>();

    private readonly GameRecordStarRailService _gameRecordService = AppConfig.GetService<GameRecordStarRailService>();


    public GridFightPage()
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
        Brief = null;
        ArchiveList = new();
        SelectedEntry = null;
        DamageList = new();
    }


    [ObservableProperty]
    private GridFightBrief? brief;


    [ObservableProperty]
    private List<GridFightArchiveEntry> archiveList = new();


    [ObservableProperty]
    private GridFightArchiveEntry? selectedEntry;


    [ObservableProperty]
    private List<GridFightDamageView> damageList = new();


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
            Brief = null;
            ArchiveList = new();
            SelectedEntry = null;
            DamageList = new();
            GridFightInfo info = await _gameRecordService.GetGridFightInfoAsync(_gameRole, forceUpdate);
            Brief = info.Brief;
            ArchiveList = (info.Archives ?? []).Select(x => new GridFightArchiveEntry(x)).ToList();
            if (ArchiveList.Count > 0)
            {
                Image_Emoji.Visibility = Visibility.Collapsed;
                ListView_Archives.SelectedIndex = 0;
            }
            else
            {
                Image_Emoji.Visibility = Brief is null ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        catch (miHoYoApiException ex)
        {
            _logger.LogError(ex, "Get currency wars data ({gameBiz}, {uid}).", _gameRole?.GameBiz, _gameRole?.Uid);
            Image_Emoji.Visibility = Visibility.Visible;
            InAppToast.MainWindow?.Warning(Lang.Common_AccountError, ex.Message);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Get currency wars data ({gameBiz}, {uid}).", _gameRole?.GameBiz, _gameRole?.Uid);
            Image_Emoji.Visibility = Visibility.Visible;
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get currency wars data ({gameBiz}, {uid}).", _gameRole?.GameBiz, _gameRole?.Uid);
            Image_Emoji.Visibility = Visibility.Visible;
            InAppToast.MainWindow?.Error(ex);
        }
    }


    private void ListView_Archives_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.FirstOrDefault() is GridFightArchiveEntry entry)
        {
            SelectedEntry = entry;
            DamageList = BuildDamageList(entry.Archive);
        }
    }


    private static List<GridFightDamageView> BuildDamageList(GridFightArchive archive)
    {
        GridFightLineup lineup = archive.Lineup;
        Dictionary<string, (string Icon, string Name)> entities = new();
        void Add(string? id, string icon, string name)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                entities[id] = (icon, name);
            }
        }
        foreach (GridFightRole role in lineup.FrontRoles)
        {
            Add(role.RoleId, role.Icon, role.Name);
            Add(role.AvatarId, role.Icon, role.Name);
        }
        foreach (GridFightRole role in lineup.BackRoles)
        {
            Add(role.RoleId, role.Icon, role.Name);
            Add(role.AvatarId, role.Icon, role.Name);
        }
        foreach (GridFightTrait trait in lineup.TraitList)
        {
            Add(trait.TraitId, trait.Icon, trait.TraitName);
        }
        foreach (GridFightAugment augment in lineup.AugmentList)
        {
            Add(augment.AugmentId, augment.Icon, augment.Name);
        }
        foreach (GridFightPortal portal in lineup.PortalList)
        {
            Add(portal.PortalId, portal.Icon, portal.Name);
        }
        foreach (GridFightSpotLight spotLight in lineup.SpotLightList)
        {
            Add(spotLight.SpotLightId, spotLight.Icon, spotLight.Name);
        }

        List<GridFightDamage> damages = (lineup.DamageList ?? [])
            .Where(x => x.Damage > 0)
            .OrderByDescending(x => x.Damage)
            .Take(5)
            .ToList();
        if (damages.Count == 0)
        {
            return new();
        }
        double max = damages[0].Damage;
        List<GridFightDamageView> list = new(damages.Count);
        foreach (GridFightDamage damage in damages)
        {
            entities.TryGetValue(damage.Id ?? "", out (string Icon, string Name) entity);
            list.Add(new GridFightDamageView
            {
                Icon = entity.Icon ?? "",
                Name = string.IsNullOrWhiteSpace(entity.Name) ? damage.DamageType : entity.Name,
                Damage = damage.Damage,
                DamageText = FormatDamage(damage.Damage),
                Percent = max > 0 ? damage.Damage / max * 100 : 0,
            });
        }
        return list;
    }


    private static string FormatDamage(double value)
    {
        if (value >= 100_000_000)
        {
            return $"{value / 100_000_000:0.0}亿";
        }
        if (value >= 10_000)
        {
            return $"{value / 10_000:0.0}万";
        }
        return value.ToString("0");
    }

}
