using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Features.Gacha.Endfield;
using Starward.Features;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.EndfieldToolbox;

public sealed partial class UmbralMonumentPage : PageBase
{

    private readonly ILogger<UmbralMonumentPage> _logger = AppConfig.GetLogger<UmbralMonumentPage>();

    private readonly EndfieldRecordService _recordService = AppConfig.GetService<EndfieldRecordService>();

    private readonly EndfieldGachaService _gachaService = AppConfig.GetService<EndfieldGachaService>();

    private CancellationTokenSource? _cancellationTokenSource;

    private bool _initialized;

    private EndfieldGachaAccount? _account;

    private int _selectedIndex;

    private bool _showHard;


    public List<MonumentActivityView> Activities { get; set => SetProperty(ref field, value); } = [];


    public MonumentActivityView? SelectedActivity { get; set => SetProperty(ref field, value); }


    public ObservableCollection<MonumentStageView> Stages { get; } = [];


    public bool HasStageRecords { get; set => SetProperty(ref field, value); }


    public UmbralMonumentPage()
    {
        InitializeComponent();
    }


    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is EndfieldGachaAccount account)
        {
            _account = account;
        }
    }


    protected override void OnLoaded()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        ScrollViewer_Main.SizeChanged += Grid_Root_SizeChanged;
        UpdateLayoutWidth();
        _ = LoadFromCacheAsync();
    }


    protected override void OnUnloaded()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
    }


    public async Task RefreshAsync()
    {
        await LoadAsync();
    }


    private async Task LoadAsync()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = new CancellationTokenSource();
        CancellationToken cancellationToken = _cancellationTokenSource.Token;

        InfoBar_Message.IsOpen = false;
        ProgressRing_Loading.Visibility = Visibility.Visible;
        ProgressRing_Loading.IsActive = true;
        try
        {
            EndfieldGachaAccount? account = _account ?? _gachaService.GetAccounts().FirstOrDefault();
            if (account is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("请先在「森空岛工具箱」登录终末地账号，再查看影拓丰碑战绩。", InfoBarSeverity.Warning);
                return;
            }
            using JsonDocument document = await _recordService.GetUmbralMonumentAsync(account, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            Activities = EndfieldRecordParser.ParseUmbralMonument(document.RootElement);
            if (Activities.Count == 0)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("当前账号还没有影拓丰碑战绩。", InfoBarSeverity.Informational);
                return;
            }
            await EndfieldCharacterEquipmentLoader.ApplyAsync(_recordService, _logger, account,
                Activities.SelectMany(activity => activity.Stages).SelectMany(stage => stage.Chars), cancellationToken, false);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            ApplyActivities();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            ProgressRing_Loading.IsActive = false;
            ProgressRing_Loading.Visibility = Visibility.Collapsed;
        }
    }


    private void ApplyActivities()
    {
        Panel_Content.Visibility = Visibility.Visible;
        int index = Math.Clamp(_selectedIndex, 0, Math.Max(0, Activities.Count - 1));
        MonumentActivityView? activity = Activities.Count > 0 ? Activities[index] : null;
        SelectedActivity = activity;
        if (Activities.Count > 0)
        {
            ListView_Activities.SelectedIndex = index;
        }
        SelectActivity(activity);
    }


    private async Task LoadFromCacheAsync()
    {
        InfoBar_Message.IsOpen = false;
        try
        {
            EndfieldGachaAccount? account = _account ?? _gachaService.GetAccounts().FirstOrDefault();
            if (account is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("请先在「森空岛工具箱」登录终末地账号，再查看影拓丰碑战绩。", InfoBarSeverity.Warning);
                return;
            }
            using JsonDocument? document = _recordService.GetCachedUmbralMonument(account);
            if (document is null)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("暂无本地缓存，请点击刷新获取战绩。", InfoBarSeverity.Informational);
                return;
            }
            List<MonumentActivityView> activities = EndfieldRecordParser.ParseUmbralMonument(document.RootElement);
            if (activities.Count == 0)
            {
                Panel_Content.Visibility = Visibility.Collapsed;
                ShowMessage("当前账号还没有影拓丰碑战绩。", InfoBarSeverity.Informational);
                return;
            }
            await EndfieldCharacterEquipmentLoader.ApplyAsync(_recordService, _logger, account,
                activities.SelectMany(activity => activity.Stages).SelectMany(stage => stage.Chars), CancellationToken.None, fromCache: true);
            Activities = activities;
            ApplyActivities();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, InfoBarSeverity.Error);
        }
    }


    private void ListView_Activities_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListView_Activities.SelectedItem is MonumentActivityView activity)
        {
            SelectActivity(activity);
        }
    }


    private void SelectActivity(MonumentActivityView? activity)
    {
        int index = activity is null ? -1 : Activities.IndexOf(activity);
        if (index >= 0)
        {
            _selectedIndex = index;
        }
        SelectedActivity = activity;
        ToggleSwitch_ShowHard.Visibility = activity?.IsStageLadder == true
            ? Visibility.Collapsed
            : Visibility.Visible;
        RefreshStages();
    }


    private void ToggleSwitch_ShowHard_Toggled(object sender, RoutedEventArgs e)
    {
        _showHard = ToggleSwitch_ShowHard.IsOn;
        RefreshStages();
    }


    private void RefreshStages()
    {
        Stages.Clear();
        if (SelectedActivity is not null)
        {
            // 只显示有真实 bestRecord 的通关记录：未解锁、已解锁未挑战、
            // 以及通关高难度后被游戏自动标记为已通关的低难度关卡都不显示。
            IEnumerable<MonumentStageView> records = SelectedActivity.Stages
                .Where(stage => _showHard || !stage.IsHard)
                .Where(stage => stage.IsUnlocked && stage.HasRecord);
            if (SelectedActivity.IsStageLadder)
            {
                // 每个关卡组只保留难度最高的实际通关记录。
                records = records
                    .GroupBy(stage => stage.GroupIndex)
                    .Select(group => group.OrderByDescending(stage => stage.DifficultyLevel).First());
            }
            foreach (MonumentStageView stage in records)
            {
                Stages.Add(stage);
            }
        }
        HasStageRecords = Stages.Count > 0;
    }


    private void Grid_Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyLayoutWidth(e.NewSize.Width);
    }


    private void UpdateLayoutWidth()
    {
        if (ScrollViewer_Main.ActualWidth > 0)
        {
            ApplyLayoutWidth(ScrollViewer_Main.ActualWidth);
        }
    }


    private void ApplyLayoutWidth(double width)
    {
        double contentWidth = Math.Min(width, 1280);
        Panel_Layout.Width = contentWidth;
        Panel_Layout.Margin = new Thickness(Math.Max(0, (width - contentWidth) / 2), 0, 0, 0);
    }

    private async void Button_Refresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadAsync();
    }


    private async void Button_EnemyInfo_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: MonumentStageView stage })
        {
            return;
        }
        try
        {
            StackPanel panel = new() { Spacing = 12 };
            if (stage.HasEnemies)
            {
                panel.Children.Add(new ItemsControl
                {
                    ItemsSource = stage.Enemies,
                    ItemTemplate = (DataTemplate)Resources["MonumentEnemyDetailTemplate"],
                });
            }
            else
            {
                panel.Children.Add(new TextBlock { Text = "暂无敌人情报" });
            }
            ContentDialog dialog = new()
            {
                XamlRoot = XamlRoot,
                Title = "敌方情报",
                CloseButtonText = "关闭",
                DefaultButton = ContentDialogButton.Close,
                Content = new ScrollViewer { MaxHeight = 460, Content = panel },
            };
            await dialog.ShowAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Show enemy info");
        }
    }


    private async void Button_Feature_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: MonumentStageView stage })
        {
            return;
        }
        try
        {
            ContentDialog dialog = new()
            {
                XamlRoot = XamlRoot,
                Title = "机制特性",
                CloseButtonText = "关闭",
                DefaultButton = ContentDialogButton.Close,
                Content = new ScrollViewer
                {
                    MaxHeight = 460,
                    Content = new TextBlock
                    {
                        Text = stage.HasFeature ? stage.FeatureText : "暂无机制特性说明",
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 13,
                    },
                },
            };
            await dialog.ShowAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Show feature text");
        }
    }


    private void ShowMessage(string message, InfoBarSeverity severity)
    {
        InfoBar_Message.Severity = severity;
        InfoBar_Message.Message = message;
        InfoBar_Message.IsOpen = true;
    }

}
