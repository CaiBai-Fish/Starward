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
        await LoadAsync();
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
            BH3GodWarInfo info = await _service.GetBH3GodWarInfoAsync(gameRole);
            Summary = info.Summary ?? new();
            var records = (info.Records ?? []).Select(BH3RecordViewHelper.GodWarRecordView).ToList();
            var transcripts = (info.AvatarTranscript ?? []).Select(BH3RecordViewHelper.GodWarTranscriptView).ToList();
            var collections = (info.Collections ?? []).Select(BH3RecordViewHelper.GodWarCollectionView).ToList();
            Records = records;
            Transcripts = transcripts;
            Collections = collections;
            RecordsEmptyVisibility = records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (miHoYoApiException ex)
        {
            _logger.LogError(ex, "Get BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
            GameRecordPage.HandleMiHoYoApiException(ex, gameRole);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Get BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
            InAppToast.MainWindow?.Warning(Lang.Common_NetworkError, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get BH3 god war report ({gameBiz}, {uid}).", gameRole.GameBiz, gameRole.Uid);
            ShowError(ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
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
