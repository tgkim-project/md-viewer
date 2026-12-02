using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using MdViewer.Localization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace MdViewer;

public partial class MainWindow : Window
{
    private const string AppHost = "app.mdviewer";
    private const string AppOrigin = "https://" + AppHost + "/";
    /// <summary>설정 창 열기 (Ctrl+,).</summary>
    public static readonly RoutedUICommand SettingsCommand = new("Settings", nameof(SettingsCommand), typeof(MainWindow));

    private static readonly string[] MarkdownExtensions = { ".md", ".markdown", ".mdown", ".mkd", ".mkdn", ".mdwn", ".txt" };

    private readonly AppSettings _settings = AppSettings.Load();
    private readonly Stack<string> _back = new();
    private readonly Stack<string> _forward = new();
    private readonly DispatcherTimer _reloadTimer;
    private readonly Dictionary<string, string> _hostRoots = new(); // 가상 호스트 → 드라이브/공유 루트

    private string? _pendingFile;
    private string? _pendingAnchor;
    private string? _currentFile;
    private FileSystemWatcher? _watcher;
    private bool _webReady;   // CoreWebView2 초기화 완료
    private bool _pageReady;  // index.html 의 app.js 가 'ready' 를 보냄

    public MainWindow(string? initialFile)
    {
        Loc.Instance.SetLanguage(_settings.Language);
        InitializeComponent();

        _pendingFile = initialFile;
        Width = _settings.WindowWidth;
        Height = _settings.WindowHeight;
        if (_settings.WindowMaximized) WindowState = WindowState.Maximized;

        _reloadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _reloadTimer.Tick += (_, _) => { _reloadTimer.Stop(); Reload(keepScroll: true); };

        TocMenuItem.IsChecked = _settings.TocVisible;
        UpdateThemeMenu();
        UpdateLanguageMenu();
        RefreshRecentMenu();
        StatusPath.Text = Loc.T("Status_Empty");
        Loc.Instance.LanguageChanged += (_, _) => OnLanguageChanged();

        Drop += Window_Drop;
        DragOver += Window_DragOver;
        Loaded += async (_, _) => await InitWebViewAsync();
        Closing += (_, _) => SaveWindowState();
    }

    // ===================================================================
    // WebView2 초기화
    // ===================================================================

    private async Task InitWebViewAsync()
    {
        try
        {
            string userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MdViewer", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            Web.DefaultBackgroundColor = IsDarkTheme() ? System.Drawing.Color.FromArgb(13, 17, 23) : System.Drawing.Color.White;
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            LoadingText.Text = Loc.T("WebView2_Missing_Short");
            if (MessageBox.Show(this, Loc.T("WebView2_Missing"), "MD Viewer", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                OpenExternal("https://developer.microsoft.com/microsoft-edge/webview2/");
            return;
        }
        catch (Exception ex)
        {
            LoadingText.Text = Loc.F("WebView2_InitFailed", ex.Message);
            return;
        }

        var core = Web.CoreWebView2;
        var s = core.Settings;
#if DEBUG
        s.AreDevToolsEnabled = true;
#else
        s.AreDevToolsEnabled = false;
#endif
        s.IsStatusBarEnabled = true;
        s.IsZoomControlEnabled = true;
        s.AreBrowserAcceleratorKeysEnabled = true; // Ctrl+F 찾기 등
        s.IsGeneralAutofillEnabled = false;
        s.IsPasswordAutosaveEnabled = false;

        ApplyTheme();

        core.AddWebResourceRequestedFilter(AppOrigin + "*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += Core_WebResourceRequested;
        core.WebMessageReceived += Core_WebMessageReceived;
        core.NavigationStarting += Core_NavigationStarting;
        core.NewWindowRequested += Core_NewWindowRequested;
        Web.ZoomFactorChanged += (_, _) => _settings.Zoom = Web.ZoomFactor;

        _webReady = true;
        Web.ZoomFactor = Math.Clamp(_settings.Zoom, 0.25, 5.0);
        core.Navigate(AppOrigin + "index.html");
    }

    /// <summary>
    /// 앱 내부 페이지(index.html, css, js)는 임베디드 리소스에서,
    /// 문서가 참조하는 로컬 파일(이미지 등)은 디스크에서 직접 제공한다.
    /// </summary>
    private void Core_WebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var uri = new Uri(e.Request.Uri);
        var env = Web.CoreWebView2.Environment;

        if (!string.Equals(uri.Host, AppHost, StringComparison.OrdinalIgnoreCase))
        {
            e.Response = ServeLocalFile(uri, env);
            return;
        }

        string name = uri.AbsolutePath.TrimStart('/');
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("web/" + name);

        if (stream == null)
        {
            e.Response = env.CreateWebResourceResponse(null, 404, "Not Found", "");
            return;
        }

        string mime = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "text/javascript; charset=utf-8",
            _ => "application/octet-stream",
        };

        var headers = new StringBuilder($"Content-Type: {mime}\r\nCache-Control: no-cache");
        if (name == "index.html")
        {
            // 문서 안의 스크립트·이벤트 핸들러 실행을 막는다. 이미지/미디어는 원격 주소도 허용.
            headers.Append("\r\nContent-Security-Policy: default-src 'none'; " +
                           $"script-src {AppOrigin}; style-src {AppOrigin} 'unsafe-inline'; " +
                           "img-src * data: blob:; media-src *; font-src * data:");
        }
        e.Response = env.CreateWebResourceResponse(stream, 200, "OK", headers.ToString());
    }

    private CoreWebView2WebResourceResponse ServeLocalFile(Uri uri, CoreWebView2Environment env)
    {
        string? path = LocalPathFromUri(uri);
        if (path == null || !File.Exists(path))
            return env.CreateWebResourceResponse(null, 404, "Not Found", "");

        try
        {
            var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return env.CreateWebResourceResponse(fs, 200, "OK",
                $"Content-Type: {MimeTypes.FromPath(path)}\r\nCache-Control: no-cache");
        }
        catch
        {
            return env.CreateWebResourceResponse(null, 403, "Forbidden", "");
        }
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var root = doc.RootElement;
        string? type = root.TryGetProperty("type", out var t) ? t.GetString() : null;

        switch (type)
        {
            case "ready":
                _pageReady = true;
                LoadingText.Visibility = Visibility.Collapsed;
                PostLanguage();
                PostToc();
                if (_pendingFile != null)
                {
                    string f = _pendingFile;
                    _pendingFile = null;
                    OpenFile(f, _pendingAnchor);
                }
                else if (_currentFile != null)
                {
                    Reload(keepScroll: false);
                }
                else
                {
                    ShowWelcome();
                }
                break;

            case "link":
                if (root.TryGetProperty("href", out var href) && href.GetString() is string h)
                    HandleLink(h);
                break;

            case "tocWidth":
                // 목차 너비를 끌어서 바꾼 뒤 손을 뗐을 때 한 번 온다.
                if (root.TryGetProperty("width", out var w) && w.TryGetDouble(out double width))
                {
                    _settings.TocWidth = Math.Clamp(width, 160, 2000);
                    _settings.Save();
                }
                break;

            case "copy":
                if (root.TryGetProperty("text", out var text) && text.GetString() is string tx)
                    Clipboard.SetText(tx);
                break;
        }
    }

    private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (e.Uri.StartsWith(AppOrigin, StringComparison.OrdinalIgnoreCase)) return;

        // 앱 페이지 밖으로의 이동(파일 끌어다 놓기, 링크 등)은 모두 가로채서 처리한다.
        e.Cancel = true;
        Dispatcher.BeginInvoke(() => HandleLink(e.Uri));
    }

    private void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        string uri = e.Uri;
        Dispatcher.BeginInvoke(() => HandleLink(uri));
    }

    private void Post(object message)
    {
        if (!_webReady || !_pageReady) return;
        Web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    }

    private void PostToc() => Post(new { type = "toc", visible = _settings.TocVisible, width = _settings.TocWidth });

    /// <summary>웹 페이지에서 쓰는 문구(목차 제목, 복사 버튼 등)를 현재 언어로 보낸다.</summary>
    private void PostLanguage() => Post(new
    {
        type = "lang",
        lang = Loc.Instance.IsKorean ? "ko" : "en",
        strings = new
        {
            toc = Loc.T("Web_Toc"),
            noHeadings = Loc.T("Web_NoHeadings"),
            copy = Loc.T("Web_Copy"),
            copied = Loc.T("Web_Copied"),
            tocResize = Loc.T("Web_TocResize"),
        },
    });

    // ===================================================================
    // 파일 열기 / 렌더링
    // ===================================================================

    public void OpenFile(string path, string? anchor = null, bool addHistory = true)
    {
        path = Path.GetFullPath(path);

        if (!_pageReady)
        {
            _pendingFile = path;
            _pendingAnchor = anchor;
            return;
        }

        if (!File.Exists(path))
        {
            MessageBox.Show(this, Loc.F("Err_FileNotFound", path), "MD Viewer", MessageBoxButton.OK, MessageBoxImage.Warning);
            _settings.RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
            RefreshRecentMenu();
            return;
        }

        bool sameFile = string.Equals(path, _currentFile, StringComparison.OrdinalIgnoreCase);
        if (addHistory && _currentFile != null && !sameFile)
        {
            _back.Push(_currentFile);
            _forward.Clear();
        }

        _currentFile = path;
        _settings.AddRecent(path);
        _settings.Save();
        RefreshRecentMenu();
        WatchFile(path);
        Render(keepScroll: false, anchor: anchor);
        CommandManager.InvalidateRequerySuggested();
    }

    private void Reload(bool keepScroll)
    {
        if (_currentFile == null) return;
        Render(keepScroll, anchor: null);
    }

    private void Render(bool keepScroll, string? anchor)
    {
        if (_currentFile == null) return;
        string path = _currentFile;
        string html;
        try
        {
            html = MarkdownRenderer.ToHtml(MarkdownRenderer.ReadText(path));
        }
        catch (Exception ex)
        {
            html = $"<div class=\"error-box\"><h2>{Escape(Loc.T("Err_ReadFile"))}</h2><p>{Escape(path)}</p><pre>{Escape(ex.Message)}</pre></div>";
        }

        // 문서 제목은 인쇄 머리글과 "PDF로 저장"의 기본 파일 이름이 된다 (확장자를 빼야 sample.md.pdf 가 되지 않는다).
        string title = Path.GetFileNameWithoutExtension(path);
        Post(new { type = "render", html, title, baseHref = BaseHrefFor(path), anchor, keepScroll });

        Title = $"{Path.GetFileName(path)} - MD Viewer";
        StatusPath.Text = path;
        UpdateStatusInfo();
    }

    private void UpdateStatusInfo()
    {
        if (_currentFile == null) return;
        try
        {
            var info = new FileInfo(_currentFile);
            StatusInfo.Text = Loc.F("Status_Info", FormatSize(info.Length), info.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
        }
        catch
        {
            StatusInfo.Text = "";
        }
    }

    private void ShowWelcome()
    {
        static string L(string key) => Escape(Loc.T(key));
        string html = $"""
            <div class="welcome">
              <h1>MD Viewer</h1>
              <p>{L("Welcome_Lead")}</p>
              <div class="drop">{Loc.T("Welcome_Drop")}</div>
              <table>
                <tr><td><kbd>Ctrl</kbd>+<kbd>O</kbd></td><td>{L("Welcome_Open")}</td></tr>
                <tr><td><kbd>F5</kbd></td><td>{L("Welcome_Reload")}</td></tr>
                <tr><td><kbd>Ctrl</kbd>+<kbd>B</kbd></td><td>{L("Welcome_Toc")}</td></tr>
                <tr><td><kbd>Ctrl</kbd>+<kbd>F</kbd></td><td>{L("Welcome_Find")}</td></tr>
                <tr><td><kbd>Ctrl</kbd>+<kbd>P</kbd></td><td>{L("Welcome_Print")}</td></tr>
                <tr><td><kbd>Alt</kbd>+<kbd>←</kbd> / <kbd>→</kbd></td><td>{L("Welcome_History")}</td></tr>
                <tr><td><kbd>Ctrl</kbd>+{L("Welcome_Wheel")}</td><td>{L("Welcome_Zoom")}</td></tr>
              </table>
            </div>
            """;
        Post(new { type = "render", html, title = "MD Viewer", baseHref = AppOrigin, anchor = (string?)null, keepScroll = false });
        Title = "MD Viewer";
    }

    /// <summary>
    /// 문서가 있는 드라이브(또는 UNC 공유)의 루트마다 가상 호스트 이름을 만들고, 문서 폴더를 가리키는 base href 를 만든다.
    /// 루트 기준 경로를 쓰므로 "../images/a.png" 같은 상위 폴더 참조도 동작한다.
    /// 해당 호스트로의 요청은 WebResourceRequested 에서 디스크 파일로 응답한다.
    /// </summary>
    private string BaseHrefFor(string filePath)
    {
        string dir = Path.GetDirectoryName(filePath)!;
        string root = Path.GetPathRoot(dir)!;
        string host = HostForRoot(root);

        if (_hostRoots.TryAdd(host, root))
            Web.CoreWebView2.AddWebResourceRequestedFilter($"https://{host}/*", CoreWebView2WebResourceContext.All);

        string rel = Path.GetRelativePath(root, dir);
        string escaped = rel == "." ? "" :
            string.Join('/', rel.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString)) + "/";
        return $"https://{host}/{escaped}";
    }

    private static string HostForRoot(string root)
    {
        byte[] hash = SHA1.HashData(Encoding.UTF8.GetBytes(root.ToUpperInvariant()));
        return "doc-" + Convert.ToHexString(hash, 0, 5).ToLowerInvariant() + ".mdviewer";
    }

    /// <summary>가상 호스트 URL 을 실제 로컬 경로로 되돌린다. 해당하지 않으면 null.</summary>
    private string? LocalPathFromUri(Uri uri)
    {
        if (uri.IsFile) return uri.LocalPath;
        if (!_hostRoots.TryGetValue(uri.Host.ToLowerInvariant(), out string? root)) return null;

        string rel = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')).Replace('/', Path.DirectorySeparatorChar);
        string full = Path.GetFullPath(Path.Combine(root, rel));
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    // ===================================================================
    // 링크 처리
    // ===================================================================

    private void HandleLink(string href)
    {
        if (!Uri.TryCreate(href, UriKind.Absolute, out var uri)) return;

        string? local = LocalPathFromUri(uri);
        if (local != null)
        {
            string? anchor = string.IsNullOrEmpty(uri.Fragment) ? null : uri.Fragment.TrimStart('#');

            if (File.Exists(local) && IsMarkdown(local))
            {
                OpenFile(local, anchor);
            }
            else if (Directory.Exists(local))
            {
                string? readme = new[] { "README.md", "readme.md", "index.md" }
                    .Select(n => Path.Combine(local, n)).FirstOrDefault(File.Exists);
                if (readme != null) OpenFile(readme);
                else OpenExternal(local);
            }
            else if (File.Exists(local))
            {
                if (MessageBox.Show(this, Loc.F("Link_OpenFile", local), "MD Viewer",
                        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    OpenExternal(local);
            }
            else
            {
                MessageBox.Show(this, Loc.F("Link_NotFound", local), "MD Viewer", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            return;
        }

        if (uri.Scheme is "http" or "https" or "mailto")
        {
            OpenExternal(uri.AbsoluteUri);
        }
        else if (MessageBox.Show(this, Loc.F("Link_OpenExternal", uri.AbsoluteUri), "MD Viewer",
                     MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            OpenExternal(uri.AbsoluteUri);
        }
    }

    private static bool IsMarkdown(string path) =>
        MarkdownExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private void OpenExternal(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Loc.F("Err_CannotOpen", target, ex.Message), "MD Viewer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ===================================================================
    // 파일 변경 감시
    // ===================================================================

    private void WatchFile(string path)
    {
        _watcher?.Dispose();
        _watcher = null;
        try
        {
            var w = new FileSystemWatcher(Path.GetDirectoryName(path)!, Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime,
            };
            FileSystemEventHandler onChange = (_, _) => Dispatcher.BeginInvoke(ScheduleReload);
            w.Changed += onChange;
            w.Created += onChange;
            w.Renamed += (_, e) =>
            {
                if (string.Equals(e.FullPath, path, StringComparison.OrdinalIgnoreCase))
                    Dispatcher.BeginInvoke(ScheduleReload);
            };
            w.EnableRaisingEvents = true;
            _watcher = w;
        }
        catch
        {
            // 네트워크 드라이브 등에서 감시가 실패해도 보기 기능은 유지한다.
        }
    }

    private void ScheduleReload()
    {
        if (!_settings.AutoReload) return;
        _reloadTimer.Stop();
        _reloadTimer.Start();
    }

    // ===================================================================
    // 명령 / 메뉴
    // ===================================================================

    private void Open_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = Loc.T("Dlg_OpenTitle"),
            Filter = Loc.T("Dlg_Filter"),
        };
        if (_currentFile != null) dlg.InitialDirectory = Path.GetDirectoryName(_currentFile);
        if (dlg.ShowDialog(this) == true) OpenFile(dlg.FileName);
    }

    private void Reload_Executed(object sender, ExecutedRoutedEventArgs e) => Reload(keepScroll: true);

    private void Back_CanExecute(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _back.Count > 0;
    private void Forward_CanExecute(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _forward.Count > 0;

    private void Back_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        if (_back.Count == 0) return;
        if (_currentFile != null) _forward.Push(_currentFile);
        OpenFile(_back.Pop(), addHistory: false);
    }

    private void Forward_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        if (_forward.Count == 0) return;
        if (_currentFile != null) _back.Push(_currentFile);
        OpenFile(_forward.Pop(), addHistory: false);
    }

    private void ToggleToc_Executed(object sender, ExecutedRoutedEventArgs e) => SetTocVisible(!_settings.TocVisible);

    private void TocMenuItem_Click(object sender, RoutedEventArgs e) => SetTocVisible(TocMenuItem.IsChecked);

    private void Settings_Executed(object sender, ExecutedRoutedEventArgs e) => new SettingsWindow(this).ShowDialog();

    // ===================================================================
    // 설정 변경 (메뉴와 설정 창이 함께 쓴다. 바꾸는 즉시 적용하고 저장한다)
    // ===================================================================

    internal AppSettings Settings => _settings;

    internal void SetTocVisible(bool visible)
    {
        _settings.TocVisible = visible;
        _settings.Save();
        TocMenuItem.IsChecked = visible;
        PostToc();
    }

    internal void SetTheme(AppTheme theme)
    {
        _settings.Theme = theme;
        _settings.Save();
        UpdateThemeMenu();
        ApplyTheme();
    }

    internal void SetLanguage(AppLanguage language)
    {
        _settings.Language = language;
        _settings.Save();
        UpdateLanguageMenu();
        Loc.Instance.SetLanguage(language);
    }

    internal void SetAutoReload(bool enabled)
    {
        _settings.AutoReload = enabled;
        _settings.Save();
        if (!enabled) _reloadTimer.Stop();
    }

    /// <summary>'연결 프로그램' 등록/해제. 결과를 owner 창 위에 알리고 성공 여부를 돌려준다.</summary>
    internal bool SetFileAssociation(bool register, Window owner)
    {
        try
        {
            if (register) FileAssociation.Register(); else FileAssociation.Unregister();
            MessageBox.Show(owner, Loc.T(register ? "Assoc_Done" : "Unassoc_Done"), "MD Viewer",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, Loc.F(register ? "Assoc_Failed" : "Unassoc_Failed", ex.Message), "MD Viewer",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private void Print_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        if (_webReady) Web.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
    }

    private void Close_Executed(object sender, ExecutedRoutedEventArgs e) => Close();

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_currentFile == null) return;
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_currentFile}\"") { UseShellExecute = true });
    }

    private void OpenInEditor_Click(object sender, RoutedEventArgs e)
    {
        if (_currentFile == null) return;
        try
        {
            // "edit" 동사가 등록되어 있으면 사용하고, 없으면 메모장으로 연다.
            Process.Start(new ProcessStartInfo(_currentFile) { UseShellExecute = true, Verb = "edit" });
        }
        catch
        {
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{_currentFile}\"") { UseShellExecute = true });
        }
    }

    private void RefreshRecentMenu()
    {
        RecentMenu.Items.Clear();
        if (_settings.RecentFiles.Count == 0)
        {
            RecentMenu.Items.Add(new MenuItem { Header = Loc.T("Menu_RecentNone"), IsEnabled = false });
            return;
        }

        int i = 1;
        foreach (string file in _settings.RecentFiles)
        {
            string f = file;
            var item = new MenuItem { Header = $"_{i % 10} {f.Replace("_", "__")}", ToolTip = f };
            item.Click += (_, _) => OpenFile(f);
            RecentMenu.Items.Add(item);
            i++;
        }
        RecentMenu.Items.Add(new Separator());
        var clear = new MenuItem { Header = Loc.T("Menu_RecentClear") };
        clear.Click += (_, _) => { _settings.RecentFiles.Clear(); _settings.Save(); RefreshRecentMenu(); };
        RecentMenu.Items.Add(clear);
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string tag } && Enum.TryParse(tag, out AppTheme mode)) SetTheme(mode);
        else UpdateThemeMenu();
    }

    private void UpdateThemeMenu()
    {
        ThemeSystem.IsChecked = _settings.Theme == AppTheme.System;
        ThemeLight.IsChecked = _settings.Theme == AppTheme.Light;
        ThemeDark.IsChecked = _settings.Theme == AppTheme.Dark;
    }

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string tag } && Enum.TryParse(tag, out AppLanguage lang)) SetLanguage(lang);
        else UpdateLanguageMenu();
    }

    private void UpdateLanguageMenu()
    {
        LangSystem.IsChecked = _settings.Language == AppLanguage.System;
        LangKorean.IsChecked = _settings.Language == AppLanguage.Korean;
        LangEnglish.IsChecked = _settings.Language == AppLanguage.English;
    }

    /// <summary>XAML 바인딩이 아닌 곳(코드로 만든 메뉴, 상태 표시줄, 웹 페이지)의 문구를 다시 만든다.</summary>
    private void OnLanguageChanged()
    {
        RefreshRecentMenu();
        if (_currentFile == null)
        {
            StatusPath.Text = Loc.T("Status_Empty");
            StatusInfo.Text = "";
        }
        else
        {
            UpdateStatusInfo();
        }

        PostLanguage();
        if (_pageReady && _currentFile == null) ShowWelcome();
    }

    private void ApplyTheme()
    {
        if (Web.CoreWebView2 == null) return;
        Web.CoreWebView2.Profile.PreferredColorScheme = _settings.Theme switch
        {
            AppTheme.Light => CoreWebView2PreferredColorScheme.Light,
            AppTheme.Dark => CoreWebView2PreferredColorScheme.Dark,
            _ => CoreWebView2PreferredColorScheme.Auto,
        };
    }

    private bool IsDarkTheme()
    {
        if (_settings.Theme != AppTheme.System) return _settings.Theme == AppTheme.Dark;
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => Web.ZoomFactor = Math.Min(Web.ZoomFactor + 0.1, 5.0);
    private void ZoomOut_Click(object sender, RoutedEventArgs e) => Web.ZoomFactor = Math.Max(Web.ZoomFactor - 0.1, 0.25);
    private void ZoomReset_Click(object sender, RoutedEventArgs e) => Web.ZoomFactor = 1.0;

    private async void Find_Click(object sender, RoutedEventArgs e)
    {
        if (!_webReady) return;
        Web.Focus();
        try
        {
            string selJson = await Web.CoreWebView2.ExecuteScriptAsync("window.getSelection().toString()");
            string term = JsonSerializer.Deserialize<string>(selJson) ?? "";
            var options = Web.CoreWebView2.Environment.CreateFindOptions();
            options.FindTerm = string.IsNullOrWhiteSpace(term) ? " " : term.Trim();
            options.SuppressDefaultFindDialog = false;
            options.ShouldHighlightAllMatches = true;
            await Web.CoreWebView2.Find.StartAsync(options);
        }
        catch
        {
            StatusInfo.Text = Loc.T("Status_FindHint");
        }
    }

    private void Associate_Click(object sender, RoutedEventArgs e) => SetFileAssociation(true, this);

    private void Unassociate_Click(object sender, RoutedEventArgs e) => SetFileAssociation(false, this);

    private void About_Click(object sender, RoutedEventArgs e)
    {
        string version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
        string runtime = _webReady ? Web.CoreWebView2.Environment.BrowserVersionString : "-";
        MessageBox.Show(this,
            Loc.F("About_Text", version, runtime) + "\n\nhttps://github.com/tgkim-project/md-viewer",
            Loc.T("About_Title"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ===================================================================
    // 끌어다 놓기 (메뉴·상태 표시줄 영역. 본문 영역은 WebView2 → NavigationStarting 으로 처리)
    // ===================================================================

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
            OpenFile(files[0]);
    }

    // ===================================================================

    private void SaveWindowState()
    {
        _settings.WindowMaximized = WindowState == WindowState.Maximized;
        if (WindowState == WindowState.Normal)
        {
            _settings.WindowWidth = Width;
            _settings.WindowHeight = Height;
        }
        else
        {
            _settings.WindowWidth = RestoreBounds.Width;
            _settings.WindowHeight = RestoreBounds.Height;
        }
        _settings.Save();
        _watcher?.Dispose();
    }

    private static string Escape(string s) => System.Net.WebUtility.HtmlEncode(s);

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / (1024.0 * 1024):0.#} MB",
    };
}
