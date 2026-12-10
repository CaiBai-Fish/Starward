using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Core;
using Starward.Features.Database;
using System;
using System.Threading.Tasks;


namespace Starward.Features.PlayTime;

[INotifyPropertyChanged]
public sealed partial class PlayTimeButton : UserControl
{


    public GameBiz CurrentGameBiz { get; set; }


    private readonly ILogger<PlayTimeButton> _logger = AppConfig.GetLogger<PlayTimeButton>();


    private DispatcherTimer? _playTimeRefreshTimer;



    public PlayTimeButton()
    {
        this.InitializeComponent();
    }



    public TimeSpan PlayTimeTotal { get; set => SetProperty(ref field, value); }



    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        InitializePlayTime();
        StartPlayTimeRefreshTimer();
    }



    private void UserControl_Unloaded(object sender, RoutedEventArgs e)
    {
        StopPlayTimeRefreshTimer();
    }



    /// <summary>
    /// 游戏时长由独立的记录进程在游戏退出后写入数据库，
    /// 主进程收不到通知，因此定时读取以刷新显示。
    /// </summary>
    private void StartPlayTimeRefreshTimer()
    {
        try
        {
            _playTimeRefreshTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _playTimeRefreshTimer.Tick -= PlayTimeRefreshTimer_Tick;
            _playTimeRefreshTimer.Tick += PlayTimeRefreshTimer_Tick;
            _playTimeRefreshTimer.Start();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Start play time refresh timer");
        }
    }



    private void StopPlayTimeRefreshTimer()
    {
        try
        {
            if (_playTimeRefreshTimer is { IsEnabled: true })
            {
                _playTimeRefreshTimer.Stop();
                _playTimeRefreshTimer.Tick -= PlayTimeRefreshTimer_Tick;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stop play time refresh timer");
        }
    }



    private void PlayTimeRefreshTimer_Tick(object? sender, object e)
    {
        InitializePlayTime();
    }



    private void InitializePlayTime()
    {
        try
        {
            GameBiz gameBiz = CurrentGameBiz.IsBilibili() ? $"{CurrentGameBiz.Game}_cn" : CurrentGameBiz;
            PlayTimeTotal = DatabaseService.GetValue<TimeSpan>($"playtime_total_{gameBiz}", out _);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize play time");
        }
    }



    public static string TimeSpanToString(TimeSpan timeSpan)
    {
        int totalMinutes = (int)Math.Round(timeSpan.TotalMinutes);
        int hours = totalMinutes / 60, minutes = totalMinutes % 60;
        return $"{hours}h {minutes}m";
    }


    [RelayCommand]
    private async Task OpenStatsDialogAsync()
    {
        await new PlayTimeStatsDialog
        {
            CurrentGameBiz = CurrentGameBiz,
            XamlRoot = this.XamlRoot,
        }.ShowAsync();
        InitializePlayTime();
    }


}
