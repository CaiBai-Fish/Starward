using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Starward.Features.GameLauncher;
using Starward.Features.ViewHost;
using Starward.GameInstall;
using Starward.Helpers;
using System;
using System.Globalization;
using Windows.System;


namespace Starward.Features.Setting;

public sealed partial class GeneralSetting : PageBase
{

    private readonly ILogger<GeneralSetting> _logger = AppConfig.GetLogger<GeneralSetting>();

    private readonly HoYoPlayService _hoYoPlayService = AppConfig.GetService<HoYoPlayService>();


    public GeneralSetting()
    {
        this.InitializeComponent();
    }



    protected override void OnLoaded()
    {
        InitializeLanguageSelector();
        InitializeCloseWindowOption();
        InitializeStartupSettings();
        InitializeGameStartAction();
        InitializeNvidiaOverlayGallery();
    }




    #region 语言



    private bool _languageInitialized;


    /// <summary>
    /// 语言
    /// </summary>
    private void InitializeLanguageSelector()
    {
        try
        {
            var lang = AppConfig.Language;
            ComboBox_Language.Items.Clear();
            ComboBox_Language.Items.Add(new ComboBoxItem
            {
                Content = Lang.ResourceManager.GetString(nameof(Lang.SettingPage_FollowSystem), CultureInfo.InstalledUICulture),
                Tag = "",
            });
            ComboBox_Language.SelectedIndex = 0;
            foreach (var (Title, LangCode) in Localization.LanguageList)
            {
                var box = new ComboBoxItem
                {
                    Content = Title,
                    Tag = LangCode,
                };
                ComboBox_Language.Items.Add(box);
                if (LangCode == lang)
                {
                    ComboBox_Language.SelectedItem = box;
                }
            }
        }
        finally
        {
            _languageInitialized = true;
        }
    }



    /// <summary>
    /// 语言切换
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void ComboBox_Language_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (ComboBox_Language.SelectedItem is ComboBoxItem item)
            {
                if (_languageInitialized)
                {
                    var lang = item.Tag as string;
                    _logger.LogInformation("Language change to {lang}", lang);
                    AppConfig.SetLanguage(lang);
                    _hoYoPlayService.ResetUILanguage();
                    this.Bindings.Update();
                    WeakReferenceMessenger.Default.Send(new LanguageChangedMessage());
                    AppConfig.SaveConfiguration();
                }
            }
        }
        catch (CultureNotFoundException)
        {
            AppConfig.SetLanguage(null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change Language");
        }
    }



    #endregion



    #region 关闭窗口选项



    private bool _closeWindowOptionInitialized;



    /// <summary>
    /// 初始化关闭窗口选项
    /// </summary>
    private void InitializeCloseWindowOption()
    {
        try
        {
            var option = AppConfig.CloseWindowOption;
            if (option is MainWindowCloseOption.Hide)
            {
                RadioButton_CloseWindowOption_Hide.IsChecked = true;
            }
            else if (option is MainWindowCloseOption.Exit)
            {
                RadioButton_CloseWindowOption_Exit.IsChecked = true;
            }
            _closeWindowOptionInitialized = true;
        }
        catch { }
    }



    /// <summary>
    /// 关闭窗口选项切换
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void RadioButton_CloseWindowOption_Checked(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_closeWindowOptionInitialized)
            {
                if (sender is FrameworkElement fe)
                {
                    AppConfig.CloseWindowOption = fe.Tag switch
                    {
                        MainWindowCloseOption option => option,
                        _ => 0,
                    };
                }
            }
        }
        catch { }
    }



    #endregion



    #region 启动设置



    public string Text_StartWithWindows => Lang.ResourceManager.GetString("SettingPage_StartWithWindows") ?? "开机自启";

    public string Text_SilentStart => Lang.ResourceManager.GetString("SettingPage_SilentStart") ?? "静默启动";

    public string Text_SilentStartDescription => Lang.ResourceManager.GetString("SettingPage_SilentStartDescription") ?? "开机自启时隐藏主窗口，仅显示托盘图标";

    public string Text_GameStartAction => Lang.ResourceManager.GetString("SettingPage_GameStartAction") ?? "游戏启动后";

    public string Text_HideAndRestoreOnExit => Lang.ResourceManager.GetString("ExperienceSettingPage_MinimizeToTrayAndRestoreOnExit") ?? "最小化到托盘，游戏关闭后自动打开";


    private bool _startupSettingsInitialized;


    private void InitializeStartupSettings()
    {
        try
        {
            ToggleSwitch_StartWithWindows.IsOn = AppConfig.StartWithWindows;
            ToggleSwitch_SilentStart.IsOn = AppConfig.SilentStart;
            UpdateSilentStartVisibility(AppConfig.StartWithWindows);
        }
        catch { }
        finally
        {
            _startupSettingsInitialized = true;
        }
    }


    /// <summary>
    /// 静默启动仅在启用开机自启后显示。
    /// </summary>
    private void UpdateSilentStartVisibility(bool visible)
    {
        StackPanel_SilentStart.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }


    private void ToggleSwitch_StartWithWindows_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_startupSettingsInitialized)
            {
                return;
            }
            bool enabled = ToggleSwitch_StartWithWindows.IsOn;
            AppConfig.StartWithWindows = enabled;
            StartupHelper.SetEnabled(enabled);
            if (!enabled && AppConfig.SilentStart)
            {
                AppConfig.SilentStart = false;
                ToggleSwitch_SilentStart.IsOn = false;
            }
            UpdateSilentStartVisibility(enabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change start with windows");
        }
    }


    private void ToggleSwitch_SilentStart_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_startupSettingsInitialized)
            {
                return;
            }
            AppConfig.SilentStart = ToggleSwitch_SilentStart.IsOn;
            StartupHelper.Refresh();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change silent start");
        }
    }


    public string Text_NvidiaOverlayGallery => Lang.ResourceManager.GetString("SettingPage_NvidiaOverlayGallery") ?? "NVIDIA Overlay 图库";

    public string Text_NvidiaOverlayGalleryDescription => Lang.ResourceManager.GetString("SettingPage_NvidiaOverlayGalleryDescription") ?? "将 NVIDIA Overlay 中当前游戏的截图与录屏加入图库";

    public string Text_EnableNvidiaOverlayGallery => Lang.ResourceManager.GetString("SettingPage_EnableNvidiaOverlayGallery") ?? "加入图库";


    private bool _nvidiaOverlayGalleryInitialized;


    private void InitializeNvidiaOverlayGallery()
    {
        try
        {
            ToggleSwitch_NvidiaOverlayGallery.IsOn = AppConfig.EnableNvidiaOverlayGallery;
        }
        catch { }
        finally
        {
            _nvidiaOverlayGalleryInitialized = true;
        }
    }


    private void ToggleSwitch_NvidiaOverlayGallery_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_nvidiaOverlayGalleryInitialized)
            {
                return;
            }
            AppConfig.EnableNvidiaOverlayGallery = ToggleSwitch_NvidiaOverlayGallery.IsOn;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change NVIDIA Overlay gallery");
        }
    }


    private bool _gameStartActionInitialized;


    private void InitializeGameStartAction()
    {
        try
        {
            ComboBox_GameStartAction.SelectedIndex = Math.Clamp((int)AppConfig.StartGameAction, 0, 3);
        }
        catch { }
        finally
        {
            _gameStartActionInitialized = true;
        }
    }


    private void ComboBox_GameStartAction_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (!_gameStartActionInitialized)
            {
                return;
            }
            AppConfig.StartGameAction = (StartGameAction)Math.Clamp(ComboBox_GameStartAction.SelectedIndex, 0, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change game start action");
        }
    }



    #endregion



    #region 系统视觉效果



    /// <summary>
    /// 透明/动画效果
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="args"></param>
    private async void Hyperlink_VisualEffects_Click(Microsoft.UI.Xaml.Documents.Hyperlink sender, Microsoft.UI.Xaml.Documents.HyperlinkClickEventArgs args)
    {
        await Launcher.LaunchUriAsync(new Uri("ms-settings:easeofaccess-visualeffects"));
    }



    #endregion



}
