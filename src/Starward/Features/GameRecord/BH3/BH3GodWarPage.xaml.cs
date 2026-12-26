using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.BH3;
using Starward.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.BH3;

public sealed partial class BH3GodWarPage : PageBase
{

    private readonly ILogger<BH3GodWarPage> _logger = AppConfig.GetLogger<BH3GodWarPage>();

    private readonly GameRecordBH3Service _service = AppConfig.GetService<GameRecordBH3Service>();

    private GameRecordRole? gameRole;


    public BH3GodWarPage()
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

    public BH3GodWarSummary Summary { get; set => SetProperty(ref field, value); } = new();

    public List<BH3GodWarRecordView>? Records { get; set => SetProperty(ref field, value); }

    public List<BH3GodWarTranscriptView>? Transcripts { get; set => SetProperty(ref field, value); }

    public List<BH3GodWarCollectionView>? Collections { get; set => SetProperty(ref field, value); }

    public Visibility RecordsEmptyVisibility { get; set => SetProperty(ref field, value); } = Visibility.Collapsed;


    protected override async void OnLoaded()
    {
        await Task.Delay(16);
        LoadFromCache();
    }


    protected override void OnUnloaded()
    {
        Records = null;
        Transcripts = null;
        Collections = null;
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
            await _service.RefreshBH3GodWarInfoAsync(gameRole);
            LoadFromCache();
        }
        catch (miHoYoApiException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            GameRecordPage.HandleMiHoYoApiException(ex, gameRole);
        }
        catch (HttpRequestException ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            ShowRefreshError(ex.Message);
            _logger.LogError(ex, "Get BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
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
            BH3GodWarInfo? info = _service.GetBH3GodWarInfo(gameRole);
            Summary = info?.Summary ?? new();
            List<BH3GodWarRecordView> records = info is null ? [] : (info.Records ?? []).Select(BH3RecordViewHelper.GodWarRecordView).ToList();
            List<BH3GodWarTranscriptView> transcripts = info is null ? [] : (info.AvatarTranscript ?? []).Select(BH3RecordViewHelper.GodWarTranscriptView).ToList();
            List<BH3GodWarCollectionView> collections = info is null ? [] : (info.Collections ?? []).Select(BH3RecordViewHelper.GodWarCollectionView).ToList();
            Records = records;
            Transcripts = transcripts;
            Collections = collections;
            RecordsEmptyVisibility = records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load cached BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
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
        Records = null;
        Transcripts = null;
        Collections = null;
        RecordsEmptyVisibility = Visibility.Collapsed;
        HasError = true;
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? Lang.GameRecordPage_LoadFailed : message;
    }

}
