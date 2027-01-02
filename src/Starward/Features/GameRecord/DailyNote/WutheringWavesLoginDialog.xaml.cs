using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Starward.Core.WutheringWaves;
using System;
using System.Text.Json.Nodes;

namespace Starward.Features.GameRecord.DailyNote;

/// <summary>
/// 库街区登录窗口：在 WebView2 中完成网页版库街区登录（短信验证码），
/// 自动从页面 localStorage / Cookie / 请求头中读取 token，校验并保存，无需用户手动复制。
/// </summary>
public sealed partial class WutheringWavesLoginDialog : ContentDialog
{
    // 鸣潮社区页面；未登录时脚本会自动点击页面上的「立即登录」打开库街区登录框。
    private const string HomeUrl = "https://www.kurobbs.com/mc";

    private const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";

    private const string TokenCaptureScript = """
        (() => {
            if (window.__starwardKuroCaptureInstalled) return;
            window.__starwardKuroCaptureInstalled = true;
            let last = '';

            function send(token, uid) {
                if (!token || typeof token !== 'string' || token.length < 16) return;
                const key = token + '|' + (uid || '');
                if (key === last) return;
                last = key;
                try {
                    window.chrome.webview.postMessage({ action: 'kuroToken', token, userId: uid || '' });
                } catch (_) {}
            }

            function fromStorage() {
                try {
                    // 当前网页版库街区把 token 存在 localStorage 的 auth_token 中，userId 在 auth JSON 里；
                    // 同时兼容旧版本的 token / userId 键与 Cookie。
                    const token = localStorage.getItem('auth_token') || localStorage.getItem('token') || '';
                    let uid = '';
                    try {
                        const auth = JSON.parse(localStorage.getItem('auth') || '{}');
                        uid = auth.userId || auth.user_id || '';
                    } catch (_) {}
                    if (!uid) uid = localStorage.getItem('userId') || '';
                    if (token) send(token, uid);
                } catch (_) {}
                try {
                    const match = document.cookie.match(/(?:^|;\s*)(?:user_token|token)=([^;]+)/);
                    if (match && match[1]) send(decodeURIComponent(match[1]), '');
                } catch (_) {}
            }

            const originalFetch = window.fetch;
            if (originalFetch) {
                window.fetch = function(...args) {
                    try {
                        const input = args[0];
                        const init = args[1] || {};
                        const url = typeof input === 'string' ? input : (input && input.url) || '';
                        if (url.includes('api.kurobbs.com')) {
                            const headers = init.headers || (input && input.headers);
                            let token = '', uid = '';
                            if (headers) {
                                if (typeof headers.get === 'function') {
                                    token = headers.get('token') || headers.get('user_token') || '';
                                    uid = headers.get('uid') || '';
                                } else {
                                    token = headers.token || headers['user_token'] || headers.Token || '';
                                    uid = headers.uid || headers.Uid || '';
                                }
                            }
                            if (token) send(String(token), String(uid || ''));
                        }
                    } catch (_) {}
                    return originalFetch.apply(this, args);
                };
            }

            const originalSet = XMLHttpRequest.prototype.setRequestHeader;
            const originalOpen = XMLHttpRequest.prototype.open;
            XMLHttpRequest.prototype.open = function(method, url) {
                this.__starwardUrl = String(url || '');
                return originalOpen.apply(this, arguments);
            };
            XMLHttpRequest.prototype.setRequestHeader = function(name, value) {
                try {
                    if (this.__starwardUrl && this.__starwardUrl.includes('api.kurobbs.com')) {
                        const lower = String(name).toLowerCase();
                        if (lower === 'token' || lower === 'user_token') send(String(value), this.__starwardUid || '');
                        if (lower === 'uid') this.__starwardUid = String(value);
                    }
                } catch (_) {}
                return originalSet.apply(this, arguments);
            };

            let loginClicked = false;
            function openLoginIfNeeded() {
                if (loginClicked) return;
                try {
                    if (localStorage.getItem('auth_token')) return;
                    const button = document.querySelector('.personal-popover.un-login button.btn');
                    if (button) {
                        loginClicked = true;
                        button.click();
                    }
                } catch (_) {}
            }

            function handleHostMessage(event) {
                try {
                    const data = typeof event.data === 'string' ? JSON.parse(event.data) : event.data;
                    if (data && data.action === 'kuroAuthExpired') {
                        // 网页里残留的 auth_token 已失效：清掉本地登录态并重新打开登录框。
                        try {
                            localStorage.removeItem('auth_token');
                            localStorage.removeItem('auth');
                            localStorage.removeItem('token');
                        } catch (_) {}
                        last = '';
                        loginClicked = false;
                        openLoginIfNeeded();
                    }
                } catch (_) {}
            }

            try {
                window.chrome.webview.addEventListener('message', handleHostMessage);
            } catch (_) {}

            setInterval(() => {
                fromStorage();
                openLoginIfNeeded();
            }, 1200);
            fromStorage();
            openLoginIfNeeded();
        })();
        """;

    private readonly ILogger<WutheringWavesLoginDialog> _logger = AppConfig.GetLogger<WutheringWavesLoginDialog>();

    private readonly WutheringWavesDailyNoteService _service = AppConfig.GetService<WutheringWavesDailyNoteService>();

    private bool _initialized;

    private bool _closed;

    private bool _saving;

    private string? _lastTriedToken;


    public WutheringWavesLoginDialog()
    {
        // 库街区网页版为桌面布局设计，窗口需足够宽才能显示登录入口与正常排版。
        Resources["ContentDialogMaxWidth"] = 100000d;
        this.InitializeComponent();
    }


    /// <summary>
    /// 已在 WebView 中登录并通过 Token 校验、保存了鸣潮角色信息。
    /// </summary>
    public bool Success { get; private set; }


    private async void ContentDialog_Loaded(object sender, RoutedEventArgs e)
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        try
        {
            await WebView_Login.EnsureCoreWebView2Async();
            CoreWebView2 core = WebView_Login.CoreWebView2;
            core.Settings.UserAgent = BrowserUserAgent;
            core.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark;
            core.NavigationStarting += Core_NavigationStarting;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;
            core.ProcessFailed += Core_ProcessFailed;
            await core.AddScriptToExecuteOnDocumentCreatedAsync(TokenCaptureScript);
            core.Navigate(HomeUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initialize KuroBBS login WebView2 failed.");
            ShowError("登录页面初始化失败，请确认 WebView2 Runtime 可用后重试。");
        }
    }


    private void Core_NavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs args)
    {
        if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            args.Cancel = true;
        }
    }


    private void Core_NavigationCompleted(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs args)
    {
        _logger.LogInformation("KuroBBS login navigation completed: {Uri} {Status}", sender.Source, args.WebErrorStatus);
        ProgressRing_Loading.IsActive = false;
        if (args.IsSuccess || args.WebErrorStatus == CoreWebView2WebErrorStatus.ConnectionAborted)
        {
            // 登录页会先做一次跳转，被中断的中间导航（ConnectionAborted）不是错误；
            // 真正的失败会由后续导航或页面自身呈现。
            WebView_Login.Visibility = Visibility.Visible;
            if (InfoBar_Status.Severity == InfoBarSeverity.Error)
            {
                InfoBar_Status.Severity = InfoBarSeverity.Informational;
                InfoBar_Status.Message = "请在下方页面中完成短信验证码登录…";
            }
        }
        else
        {
            ShowError($"登录页面加载失败（{args.WebErrorStatus}）：{sender.Source}");
        }
    }


    private void Core_NewWindowRequested(CoreWebView2 sender, CoreWebView2NewWindowRequestedEventArgs args)
    {
        args.Handled = true;
        sender.Navigate(args.Uri);
    }


    private async void Core_WebMessageReceived(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        try
        {
            if (!Uri.TryCreate(args.Source, UriKind.Absolute, out Uri? source)
                || !(source.Host.Equals("kurobbs.com", StringComparison.OrdinalIgnoreCase)
                     || source.Host.EndsWith(".kurobbs.com", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }
            JsonNode? message = JsonNode.Parse(args.WebMessageAsJson);
            if (message?["action"]?.ToString() != "kuroToken")
            {
                return;
            }
            string token = message["token"]?.ToString()?.Trim() ?? "";
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = token[7..].Trim();
            }
            token = Uri.UnescapeDataString(token);
            if (string.IsNullOrWhiteSpace(token) || token.Length < 16 || _closed || _saving || token == _lastTriedToken)
            {
                return;
            }
            _lastTriedToken = token;
            _saving = true;
            InfoBar_Status.Severity = InfoBarSeverity.Informational;
            InfoBar_Status.Message = "已获取登录信息，正在验证并读取鸣潮角色…";
            try
            {
                await _service.AddAccountAsync(token);
                if (_closed)
                {
                    return;
                }
                Success = true;
                InfoBar_Status.Severity = InfoBarSeverity.Success;
                InfoBar_Status.Message = "登录成功。";
                DispatcherQueue.TryEnqueue(Hide);
            }
            catch (WutheringWavesApiException ex) when (ex.TokenExpired)
            {
                // 登录前 localStorage 中可能残留已失效的旧 Token：通知网页清掉本地登录态并重新打开登录框。
                _lastTriedToken = null;
                if (!_closed)
                {
                    InfoBar_Status.Severity = InfoBarSeverity.Informational;
                    InfoBar_Status.Message = "登录状态已失效，请在下方页面中重新登录…";
                    try
                    {
                        DispatcherQueue.TryEnqueue(() => sender.PostWebMessageAsJson("{\"action\":\"kuroAuthExpired\"}"));
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_closed)
                {
                    ShowError($"登录失败：{ex.Message}");
                }
                _logger.LogWarning(ex, "KuroBBS web login failed.");
            }
            finally
            {
                _saving = false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Read KuroBBS login result failed: {ErrorType}", ex.GetType().Name);
            ShowError("无法读取登录结果，请重试。");
        }
    }


    private void Core_ProcessFailed(CoreWebView2 sender, CoreWebView2ProcessFailedEventArgs args)
    {
        ShowError("登录页面进程异常退出，请关闭弹窗后重试。");
    }


    private void ShowError(string message)
    {
        ProgressRing_Loading.IsActive = false;
        InfoBar_Status.Severity = InfoBarSeverity.Error;
        InfoBar_Status.Message = message;
    }


    private void ContentDialog_Closed(ContentDialog sender, ContentDialogClosedEventArgs args)
    {
        _closed = true;
        if (WebView_Login.CoreWebView2 is not CoreWebView2 core)
        {
            return;
        }
        core.NavigationStarting -= Core_NavigationStarting;
        core.NavigationCompleted -= Core_NavigationCompleted;
        core.NewWindowRequested -= Core_NewWindowRequested;
        core.WebMessageReceived -= Core_WebMessageReceived;
        core.ProcessFailed -= Core_ProcessFailed;
        WebView_Login.Close();
    }
}
