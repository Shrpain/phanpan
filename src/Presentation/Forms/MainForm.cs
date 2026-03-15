using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using PanbotWin.Application.Interfaces;
using PanbotWin.Application.Services;
using PanbotWin.Application.UseCases;
using PanbotWin.Domain.Entities;
using PanbotWin.Domain.Interfaces;
using PanbotWin.Infrastructure.Logging;
using PanbotWin.Presentation.Helpers;
using System.IO;
using System.Linq;
// using System.Text.Json; // Removed: not supported in .NET Framework 4.8
using PanbotWin.Presentation.Forms;


namespace PanbotWin.Presentation.Forms
{
    /// <summary>
    /// Form chính của ứng dụng PanbotWin.
    /// Sử dụng ServiceLocator để quản lý dependencies.
    /// </summary>
    public partial class MainForm : Form
    {
        // ── Services (qua ServiceLocator) ────────────────────────────────────────
        private readonly ILogger _logger;
        private readonly IAuthenticationService _authService;
        private readonly IPredictionService _predictionService;

        // ── Use Cases ────────────────────────────────────────────────────────────
        private readonly LoginUseCase _loginUseCase;
        private readonly AnalyzeGameHistoryUseCase _analyzeHistoryUseCase;

        // ── Browser ──────────────────────────────────────────────────────────────
        private WebView2 _webView;

        /// <summary>
        /// Script inject một lần khi document được tạo — capture console.log/error/warn/info
        /// và gửi về C# qua window.chrome.webview.postMessage.
        /// </summary>
        private const string ConsoleInterceptScript = @"
(function() {
    if (window._panbotConsoleHooked) return;
    window._panbotConsoleHooked = true;

    var _orig = { log: console.log, error: console.error, warn: console.warn, info: console.info };

    function fmt(args) {
        var out = [];
        for (var i = 0; i < args.length; i++) {
            var a = args[i];
            try { out.push(typeof a === 'object' ? JSON.stringify(a) : String(a)); }
            catch (e) { out.push(String(a)); }
        }
        return out.join(' ');
    }

    function post(type, status, msg) {
        try { window.chrome.webview.postMessage({ type: type, status: status, message: msg }); }
        catch(e) {}
    }

    // ── Lấy thông tin người dùng sau khi đăng nhập ────────────────────────────
    async function fetchUserInfoWithRetry() {
        if (window._panbotUserInfoGot) return true;
        var maxAttempts = 8;

        function getToken() {
            var keys = ['hitsession_id','token','access_token','auth_token','user_token','sessionId'];
            for (var k of keys) {
                var v = localStorage.getItem(k);
                if (v && v.length > 5) return { key: k, value: v };
            }
            return null;
        }

        for (var i = 1; i <= maxAttempts; i++) {
            if (window._panbotUserInfoGot) return true;

            var tokenObj = getToken();
            var headers  = { 'Content-Type': 'application/json' };
            if (tokenObj) {
                headers['X-TOKEN'] = tokenObj.value;
                headers['Authorization'] = 'Bearer ' + tokenObj.value;
            }

            var endpoints = [
                'https://bodergatez.dsrcgoms.net/lobby/info.aspx',
                '/lobby/info.aspx'
            ];

            for (var ep of endpoints) {
                try {
                    var res = await fetch(ep, { headers: headers });
                    if (res.ok) {
                        var data = await res.json();
                        if (data && (data.nickname || data.displayName)) {
                            window._panbotUserInfoGot = true;
                            var info = {
                                nickname: data.nickname || data.displayName,
                                money: data.money || 0,
                                displayName: data.displayName || data.nickname
                            };
                            _orig.log.call(console, '%c✓ [PANBOT] Lấy thông tin thành công!', 'color:#4fc068;font-weight:bold;');
                            post('auto-login-status', 'user-info', JSON.stringify(info));
                            
                            // Sau khi lấy info thành công -> Lấy danh sách game
                            setTimeout(fetchGameList, 1000);
                            return true;
                        }
                    }
                } catch(e) {}
            }
            if (i < maxAttempts) await new Promise(r => setTimeout(r, 2000));
        }
        return false;
    }

    async function fetchGameList() {
        if (!window._panbotUserInfoGot) return;
        _orig.log.call(console, '[PANBOT] Bắt đầu trích xuất danh sách game thực tế từ API Jackpot...');
        
        try {
            var gids = '100,101,10110,9,199,202,206';
            var url = 'https://jakpotgwab.geightdors.net/glms/v1/jp?platform_id=g8&gid=' + gids;
            var res = await fetch(url);
            
            if (res.ok) {
                var json = await res.json();
                if (json && json.data && json.data[0] && json.data[0].vg_jackpots) {
                    var games = json.data[0].vg_jackpots.map(g => ({ name: g.gn, gid: g.gid.toString() }));
                    _orig.log.call(console, '%c✓ [PANBOT] Lấy danh sách game thực tế thành công! (' + games.length + ' game)', 'color:#4fc068;font-weight:bold;');
                    post('game-list', 'REAL_DATA', JSON.stringify(games));
                    return;
                } else {
                    _orig.warn.call(console, '[PANBOT] Lấy danh sách game thất bại: Cấu trúc dữ liệu API thay đổi.');
                }
            } else {
                _orig.warn.call(console, '[PANBOT] Lấy danh sách game thất bại: HTTP ' + res.status);
            }
        } catch(e) {
            _orig.warn.call(console, '[PANBOT] Lấy danh sách game thất bại vì lỗi kết nối: ' + e.message);
        }

        _orig.log.call(console, '[PANBOT] Đang sử dụng danh sách game dự phòng (Fallback)...');
        var fallback = ['Tài Xỉu', 'Tài Xỉu MD5', 'Xóc Đĩa', 'Bầu Cua Mini', 'Mini Poker'];
        post('game-list', 'FALLBACK', JSON.stringify(fallback.map(g => ({ name: g, gid: '' }))));
    }

    // ── Hook console + detect onLoginCardSuccess ──────────────────────────────
    function hook(level) {
        console[level] = function() {
            _orig[level].apply(console, arguments);
            try {
                var msg = fmt(arguments);
                window.chrome.webview.postMessage({ type: 'console', level: level, message: msg });

                if (msg.indexOf('onLoginCardSuccess') !== -1 && !window._panbotUserInfoGot && !window._panbotUserFetching) {
                    window._panbotUserFetching = true;
                    _orig.log.call(console, '%c★ [PANBOT] Đăng nhập thành công, đang lấy thông tin...', 'color:#00ffcc;font-weight:bold;');
                    fetchUserInfoWithRetry();
                }
            } catch(e) {}
        };
    }

    ['log','error','warn','info'].forEach(hook);
})();";

        // ── Constructor ──────────────────────────────────────────────────────────
        public MainForm()
        {
            InitializeComponent();

            // Khởi tạo ServiceLocator và đăng ký dependencies
            var locator = BuildServiceLocator();

            _logger           = locator.GetService<ILogger>();
            _authService      = locator.GetService<IAuthenticationService>();
            _predictionService = locator.GetService<IPredictionService>();

            _loginUseCase      = new LoginUseCase(_authService, _logger);
            _analyzeHistoryUseCase = new AnalyzeGameHistoryUseCase(_predictionService, _logger);

            _logger.LogInfo("Ứng dụng PanbotWin khởi động");

            lstHistory.Items.Add("• Ứng dụng đã khởi động");
            StartStatusBarClock();

            // Khởi tạo trình duyệt async
            _ = SetupBrowserAsync();

            // Khởi tạo Game Menu mapping & event
            cboGames.SelectedIndexChanged += CboGames_SelectedIndexChanged;
            cboStrategy.SelectedIndexChanged += (s, e) => {
                string txt = cboStrategy.Text;
                if (txt.Contains("4")) _maxHandAttempts = 4;
                else if (txt.Contains("6")) _maxHandAttempts = 6;
                else _maxHandAttempts = 3;
                AddHistory($"Đã đổi chiến thuật: {_maxHandAttempts} Tay", HistoryItemType.Info);
            };
            _ = StartRealtimeHistoryLoop();
        }

        private readonly Dictionary<string, string> _gameGidMap = new Dictionary<string, string>
        {
            { "Tài Xỉu", "vgmn_100" },
            { "Tài Xỉu MD5", "vgmn_101" },
            { "Xóc Đĩa", "vgmn_102" },
            { "Bầu Cua Mini", "mini_baucua" },
            { "Mini Poker", "minipoker" }
        };

        // Cache lịch sử: Key = GID, Value = List các kết quả (Cũ nhất -> Mới nhất)
        private readonly Dictionary<string, List<string>> _historyCache = new Dictionary<string, List<string>>();

        private string CurrentGid => _gameGidMap.TryGetValue(cboGames.Text, out var gid) ? gid : "vgmn_100";

        // ── Interaction Records ──────────────────────────────────────────────────
        private class AccuracyRecord
        {
            public bool IsWin { get; set; }
            public List<int> GlobalIndices { get; set; } = new List<int>();
            public List<string> PredictionIds { get; set; } = new List<string>();
        }
        private readonly List<AccuracyRecord> _accuracyRecords = new List<AccuracyRecord>();
        private readonly Dictionary<int, string> _gamePredictionMap = new Dictionary<int, string>();
        private readonly ToolTip _toolTip = new ToolTip { AutoPopDelay = 10000, InitialDelay = 100, ReshowDelay = 100, ShowAlways = true };
        private string _lastAnalyzedHand = ""; 
        private int _globalGameCounter = 0; 
        private HashSet<int> _highlightedGlobalIndices = new HashSet<int>();
        private List<int> _currentHandIndices = new List<int>();
        private List<string> _currentHandPredictionIds = new List<string>();
        private PredictionResult _lastPrediction = null;
        private int _currentHandAttempts = 0; // Tracks multi-step strategy
        private int _maxHandAttempts = 3; // Default

        // ── Dependency Injection ─────────────────────────────────────────────────

        /// <summary>
        /// Xây dựng ServiceLocator và đăng ký tất cả dependencies.
        /// </summary>
        private static IServiceLocator BuildServiceLocator()
        {
            var locator = new ServiceLocator();

            // Infrastructure
            locator.RegisterSingleton<ILogger, FileLogger>();

            // Application services
            locator.RegisterSingleton<IAuthenticationService, AuthenticationService>();
            locator.RegisterSingleton<IPredictionService, PredictionService>();

            return locator;
        }

        // ── Browser Setup ────────────────────────────────────────────────────────

        private async Task SetupBrowserAsync()
        {
            try
            {
                _webView            = new WebView2 { Dock = DockStyle.Fill };
                await _webView.EnsureCoreWebView2Async();

                _webView.CoreWebView2.IsMuted                         = true;
                _webView.CoreWebView2.Settings.IsWebMessageEnabled    = true;

                // Inject console capture script ngay khi document được tạo
                await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(ConsoleInterceptScript);

                // Nhận message từ JavaScript
                _webView.CoreWebView2.WebMessageReceived   += OnWebMessageReceived;
                _webView.CoreWebView2.NavigationCompleted  += OnNavigationCompleted;

                // Khi trang bắt đầu navigate → báo cho script dừng loop
                _webView.CoreWebView2.NavigationStarting += (s, e) =>
                {
                    BeginInvoke(new Action(async () =>
                    {
                        try
                        {
                            if (_webView?.CoreWebView2 != null)
                                await _webView.CoreWebView2.ExecuteScriptAsync("window._panbotStopped = true;");
                        }
                        catch { /* ignore nếu WebView đang navigate */ }
                    }));
                };

                BeginInvoke(new Action(() =>
                {
                    pnlBrowser.Controls.Clear();
                    pnlBrowser.Controls.Add(_webView);
                    UpdateStatus("Trình duyệt sẵn sàng", AppColors.AccentGreen);
                    _logger.LogInfo("WebView2 khởi tạo thành công");
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi khởi tạo WebView2", ex);
                BeginInvoke(new Action(() =>
                {
                    UpdateStatus("Lỗi khởi tạo trình duyệt: " + ex.Message, AppColors.AccentRed);
                    pnlBrowser.Controls.Clear();
                    pnlBrowser.Controls.Add(new Label
                    {
                        Text      = "⚠ Không thể khởi tạo WebView2\n" + ex.Message,
                        Dock      = DockStyle.Fill,
                        ForeColor = AppColors.AccentRed,
                        BackColor = AppColors.ConsoleBg,
                        Font      = new Font("Segoe UI", 10F),
                        TextAlign = ContentAlignment.MiddleCenter
                    });
                }));
            }
        }

        // ── WebMessage Handlers ──────────────────────────────────────────────────

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var json = e.WebMessageAsJson;
                if (string.IsNullOrEmpty(json)) return;

                var ser     = new JavaScriptSerializer();
                var payload = ser.Deserialize<Dictionary<string, object>>(json);
                if (payload == null || !payload.TryGetValue("type", out var typeObj)) return;

                var type = typeObj?.ToString();

                switch (type)
                {
                    case "console":
                        HandleConsoleMessage(payload);
                        break;

                    case "auto-login-status":
                    case "user-info":
                        HandleAutoLoginStatus(payload);
                        break;

                    case "game-list":
                        HandleGameListMessage(payload);
                        break;

                    case "game-history":
                        HandleGameHistoryMessage(payload);
                        break;

                    default:
                        _logger.LogDebug($"WebMessage không xác định: type='{type}'");
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi xử lý WebMessage", ex);
            }
        }

        private void HandleConsoleMessage(Dictionary<string, object> payload)
        {
            var level = GetStr(payload, "level", "log");
            var msg   = GetStr(payload, "message", "");

            var histType = LevelToHistoryType(level);
            BeginInvoke(new Action(() =>
            {
                AddHistory("[JS " + level.ToUpper() + "] " + msg, histType);
                AppendConsole(msg, level);
            }));
        }

        private void HandleAutoLoginStatus(Dictionary<string, object> payload)
        {
            var status = GetStr(payload, "status", "info");
            var msg    = GetStr(payload, "message", "");

            var histType = status switch
            {
                "success"         => HistoryItemType.Success,
                "error"           => HistoryItemType.Error,
                "timeout"         => HistoryItemType.Warning,
                "stopped"         => HistoryItemType.Warning,
                "user-info-error" => HistoryItemType.Warning,
                _                 => HistoryItemType.Info
            };

            BeginInvoke(new Action(() =>
            {
                if (status != "user-info")  // user-info chỉ cập nhật account card, không cần dòng history
                    AddHistory("[ĐĂNG NHẬP " + status.ToUpper() + "] " + msg, histType);

                AppendConsole("[LOGIN] " + msg, status == "error" ? "error"
                                               : status == "stopped" ? "warn" : "log");

                if (status == "success") OnLoginSuccess();
            }));

            if ((status == "user-info" || status == "account-info") && !string.IsNullOrEmpty(msg))
            {
                try
                {
                    var ser  = new JavaScriptSerializer();
                    var info = ser.Deserialize<Dictionary<string, object>>(msg);
                    if (info != null)
                    {
                        BeginInvoke(new Action(() =>
                        {
                            UpdateAccountDisplay(info);
                            AddHistory(
                                "★ Đã lấy thông tin: " +
                                GetStr(info, "nickname", GetStr(info, "displayName", "?")) +
                                " — " + FormatMoney(GetStr(info, "money", "0")) + " VND",
                                HistoryItemType.Success);
                        }));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError("Lỗi parse thông tin tài khoản", ex);
                }
            }
        }

        private void HandleGameListMessage(Dictionary<string, object> payload)
        {
            var status = GetStr(payload, "status", "");
            var json = GetStr(payload, "message", "[]");
            
            BeginInvoke(new Action(() =>
            {
                try
                {
                    var ser = new JavaScriptSerializer();
                    var list = ser.Deserialize<List<Dictionary<string, string>>>(json);
                    
                    if (list != null && list.Count > 0)
                    {
                        cboGames.Items.Clear();
                        _gameGidMap.Clear();
                        
                        foreach (var g in list)
                        {
                            string name = g.ContainsKey("name") ? g["name"] : "Unknown";
                            string gid = g.ContainsKey("gid") ? g["gid"] : "";
                            
                            cboGames.Items.Add(name);
                            if (!string.IsNullOrEmpty(gid)) _gameGidMap[name] = gid;
                        }
                        
                        if (cboGames.Items.Count > 0) cboGames.SelectedIndex = 0;
                        
                        AppendConsole($"Đã cập nhật {list.Count} game thực tế {(status == "REAL_DATA" ? "" : "(fallback)")}", "info");
                        AddHistory("Cập nhật danh sách game thành công", HistoryItemType.Success);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError("Lỗi xử lý danh sách game", ex);
                }
            }));
        }

        private void HandleGameHistoryMessage(Dictionary<string, object> payload)
        {
            var msg = GetStr(payload, "message", "");
            
            _logger.LogDebug($"Nhận game-history: {msg.Length} chars");

            if (string.IsNullOrEmpty(msg) || msg.Contains("\"error\""))
            {
                BeginInvoke(new Action(() => {
                    AppendConsole($"Lấy lịch sử game thất bại: {msg}", "warn");
                }));
                return;
            }

            try
            {
                var ser = new JavaScriptSerializer();
                var json = ser.Deserialize<Dictionary<string, object>>(msg);
                
                // Parse Jackpot API structure: { data: [ { vg_jackpots: [...] } ] }
                if (json != null && json.ContainsKey("data"))
                {
                    var dataArr = json["data"] as System.Collections.IEnumerable;
                    if (dataArr != null)
                    {
                        foreach (var dataObj in dataArr)
                        {
                            var dataDict = dataObj as Dictionary<string, object>;
                            if (dataDict != null && dataDict.ContainsKey("vg_jackpots"))
                            {
                                var jackpots = dataDict["vg_jackpots"] as System.Collections.IEnumerable;
                                if (jackpots != null)
                                {
                                    bool foundMatch = false;
                                    foreach (var j in jackpots)
                                    {
                                        var jDict = j as Dictionary<string, object>;
                                        if (jDict != null)
                                        {
                                            var foundGid = GetStr(jDict, "gid", "");
                                            if (foundGid == CurrentGid)
                                            {
                                                foundMatch = true;
                                                if (jDict.ContainsKey("lRs"))
                                                {
                                                    bool hasChanges = RenderGameResults(jDict["lRs"] as System.Collections.IEnumerable);
                                                    if (hasChanges)
                                                    {
                                                        BeginInvoke(new Action(() => {
                                                            AppendConsole($"Dữ liệu mới cho [{cboGames.Text}] (GID: {foundGid})", "info");
                                                        }));
                                                        // 4. Gọi AI Dự đoán
                                                        _ = TriggerPredictionAsync(foundGid, _historyCache[foundGid]);
                                                    }
                                                    return;
                                                }
                                            }
                                        }
                                    }

                                    if (!foundMatch)
                                    {
                                        // Giảm spam log warning khi polling nhanh
                                        _logger.LogWarning($"Không tìm thấy dữ liệu cho GID: {CurrentGid} trong phản hồi API của Jackpot.");
                                    }
                                }
                            }
                        }
                    }
                }
                
                // Fallback for old history structure
                if (json != null && json.ContainsKey("lRs"))
                {
                    bool hasChanges = RenderGameResults(json["lRs"] as System.Collections.IEnumerable);
                    if (hasChanges)
                    {
                        BeginInvoke(new Action(() => {
                            AppendConsole($"Dữ liệu mới cho [{cboGames.Text}]", "info");
                        }));
                        _ = TriggerPredictionAsync(CurrentGid, _historyCache[CurrentGid]);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi parse lịch sử game", ex);
            }
        }


        private void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess && _webView?.CoreWebView2 != null)
            {
                BeginInvoke(new Action(() =>
                {
                    fakeAddress.Text = _webView.Source?.ToString() ?? "";
                    UpdateStatus("Tải trang hoàn tất: " + fakeAddress.Text, AppColors.AccentGreen);
                }));
            }
            else if (!e.IsSuccess)
            {
                BeginInvoke(new Action(() =>
                    UpdateStatus("Lỗi tải trang (code: " + e.WebErrorStatus + ")", AppColors.AccentRed)));
            }
        }

        // ── Button Handlers ──────────────────────────────────────────────────────

        private void CboGames_SelectedIndexChanged(object sender, EventArgs e)
        {
            var gameName = cboGames.Text;
            AddHistory("Đã chọn game: " + gameName, HistoryItemType.Info);
            pnlGameResults.Controls.Clear();
            _ = FetchGameHistoryAsync(CurrentGid);
        }

        private async Task StartRealtimeHistoryLoop()
        {
            _logger.LogInfo("Khởi động Realtime History Loop");
            while (!IsDisposed)
            {
                try
                {
                    if (!string.IsNullOrEmpty(CurrentGid))
                    {
                        await FetchGameHistoryAsync(CurrentGid);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug("Lỗi loop history: " + ex.Message);
                }
                await Task.Delay(500); // Polling mỗi 500ms
            }
        }

        private async Task FetchGameHistoryAsync(string gid)
        {
            if (_webView?.CoreWebView2 == null) return;

            try
            {
                // Script lấy Jackpot (bao gồm danh sách game và lRs)
                string script = @"
(async function() {
    try {
        var gidParam = '" + gid + @"';
        var url = 'https://jakpotgwab.geightdors.net/glms/v1/jp?platform_id=g8&gid=' + gidParam;
        
        var res = await fetch(url);
        if (!res.ok) {
            window.chrome.webview.postMessage({ type: 'game-history', message: JSON.stringify({ error: 'HTTP ' + res.status }) });
            return;
        }
        
        var data = await res.json();
        window.chrome.webview.postMessage({ type: 'game-history', message: JSON.stringify(data) });
    } catch(e) {
        window.chrome.webview.postMessage({ type: 'game-history', message: JSON.stringify({ error: e.message }) });
    }
})();";
                await _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi FetchGameHistoryAsync", ex);
            }
        }

        private bool RenderGameResults(System.Collections.IEnumerable list = null)
        {
            string gid = CurrentGid;
            if (!_historyCache.ContainsKey(gid)) _historyCache[gid] = new List<string>();
            var cache = _historyCache[gid];

            if (list != null)
            {
                // 1. Trích xuất dữ liệu thô từ API
                var incoming = new List<string>();
                foreach (var item in list)
                {
                    if (item is int sum) incoming.Add(sum.ToString());
                    else if (item is Dictionary<string, object> d) incoming.Add(GetStr(d, "rs", ""));
                    else incoming.Add(item.ToString());
                }

                // 2. Gộp vào Cache
                if (cache.Count == 0)
                {
                    cache.AddRange(incoming);
                }
                else
                {
                    int maxOverlap = 0;
                    int maxCheck = Math.Min(cache.Count, incoming.Count);
                    for (int len = 1; len <= maxCheck; len++)
                    {
                        bool match = true;
                        for (int i = 0; i < len; i++)
                        {
                            if (cache[cache.Count - len + i] != incoming[i])
                            {
                                match = false;
                                break;
                            }
                        }
                        if (match) maxOverlap = len;
                    }

                    if (maxOverlap < incoming.Count)
                    {
                        var newParts = incoming.GetRange(maxOverlap, incoming.Count - maxOverlap);
                        
                        // Theo dõi chỉ số toàn cục và ánh xạ Prediction ID
                        for (int i = 0; i < newParts.Count; i++)
                        {
                            int globalIdx = _globalGameCounter + i;
                            _currentHandIndices.Add(globalIdx);
                            if (_lastPrediction != null)
                            {
                                _gamePredictionMap[globalIdx] = _lastPrediction.PredictionId;
                            }
                        }
                        _globalGameCounter += newParts.Count;

                        // Kiểm chứng dự đoán trước đó
                        if (_lastPrediction != null)
                        {
                            _currentHandPredictionIds.Add(_lastPrediction.PredictionId);
                            
                            var latestNewResult = newParts.Last();
                            bool isTai = int.TryParse(latestNewResult, out int s) ? s >= 11 : (latestNewResult.Contains("Tài") || latestNewResult == "1");
                            string actual = isTai ? "TAI" : "XIU";
                            bool isCorrect = _lastPrediction.Status == actual;
                            
                            if (isCorrect)
                            {
                                _accuracyRecords.Add(new AccuracyRecord { 
                                    IsWin = true, 
                                    GlobalIndices = new List<int>(_currentHandIndices),
                                    PredictionIds = new List<string>(_currentHandPredictionIds)
                                });
                                _currentHandIndices.Clear();
                                _currentHandPredictionIds.Clear();
                                _currentHandAttempts = 0;
                                AddHistory($"Tay thắng! ID: {_lastPrediction.PredictionId}", HistoryItemType.Success);
                            }
                            else
                            {
                                _currentHandAttempts++;
                                if (_currentHandAttempts >= _maxHandAttempts)
                                {
                                    _accuracyRecords.Add(new AccuracyRecord { 
                                        IsWin = false, 
                                        GlobalIndices = new List<int>(_currentHandIndices),
                                        PredictionIds = new List<string>(_currentHandPredictionIds)
                                    });
                                    _currentHandIndices.Clear();
                                    _currentHandPredictionIds.Clear();
                                    _currentHandAttempts = 0;
                                    AddHistory($"Tay thua ({_maxHandAttempts}/{_maxHandAttempts})!", HistoryItemType.Error);
                                }
                            }

                            if (_accuracyRecords.Count > 15)
                            {
                                var first = _accuracyRecords[0];
                                foreach(var idx in first.GlobalIndices) _gamePredictionMap.Remove(idx);
                                _accuracyRecords.RemoveAt(0);
                            }
                            BeginInvoke(new Action(UpdateAccuracyHistoryUI));
                        }

                        cache.AddRange(newParts);
                    }
                    else return false;
                }
            }

            if (cache.Count > 180) cache.RemoveRange(0, cache.Count - 180);

            // 3. Hiển thị lên lưới
            pnlGameResults.SuspendLayout();
            int totalSlots = 180;
            if (pnlGameResults.Controls.Count != totalSlots)
            {
                pnlGameResults.Controls.Clear();
                for (int i = 0; i < totalSlots; i++)
                {
                    var badge = new Panel { Size = new Size(18, 18), BackColor = Color.Transparent, Name = "b_" + i, Margin = new Padding(0) };
                    var lbl = new Label { 
                        Text = "", 
                        ForeColor = Color.White, 
                        Font = new Font("Segoe UI", 5.5F, FontStyle.Bold), 
                        Dock = DockStyle.Fill, 
                        TextAlign = ContentAlignment.MiddleCenter,
                        BackColor = Color.Transparent,
                        Enabled = false 
                    };
                    badge.Controls.Add(lbl);
                    badge.Paint += Badge_Paint; 
                    badge.Click += Badge_Click;
                    lbl.Click += (s, e) => Badge_Click(badge, e); // Pass through
                    MakeCircle(badge);
                    pnlGameResults.Controls.Add(badge);
                }
            }

            // Đồng bộ dữ liệu lên Badge
            foreach (Control c in pnlGameResults.Controls)
            {
                if (c is Panel badge && badge.Name.StartsWith("b_"))
                {
                    int i = int.Parse(badge.Name.Substring(2));
                    var lbl = badge.Controls[0] as Label;
                    int col = i / 6, row = i % 6;
                    int badgeSize = 18, spacing = 2, startX = 5, startY = 5;
                    badge.Location = new Point(startX + col * (badgeSize + spacing), startY + row * (badgeSize + spacing));

                    if (i < cache.Count)
                    {
                        string res = cache[i];
                        lbl.Text = res.Length > 2 ? res.Substring(0, 1) : res;
                        bool isTai = int.TryParse(res, out int s) ? s >= 11 : (res.Contains("Tài") || res == "1");
                        
                        int absIdx = _globalGameCounter - cache.Count + i;
                        bool highlight = _highlightedGlobalIndices.Contains(absIdx);
                        badge.Tag = highlight;

                        string predId = _gamePredictionMap.ContainsKey(absIdx) ? _gamePredictionMap[absIdx] : "N/A";
                        badge.Tag = new BadgeInfo { Highlight = highlight, PredictionId = predId };

                        if (highlight)
                        {
                            badge.BorderStyle = BorderStyle.FixedSingle;
                            badge.Region = null; 
                            badge.Padding = new Padding(1);
                        }
                        else
                        {
                            badge.BorderStyle = BorderStyle.None;
                            MakeCircle(badge);
                        }
                        
                        badge.BackColor = isTai ? Color.FromArgb(220, 50, 60) : Color.FromArgb(50, 120, 220);
                        badge.Visible = true;
                        badge.Invalidate();
                    }
                    else badge.Visible = false;
                }
            }

            pnlGameResults.ResumeLayout(true);
            return true;
        }

        private class BadgeInfo { public bool Highlight; public string PredictionId; }

        private void Badge_Click(object sender, EventArgs e)
        {
            if (sender is Panel p && p.Tag is BadgeInfo info)
            {
                lblAiHistoryTitle.Text = $"Lịch sử đoán: [{info.PredictionId}]";
                lblAiHistoryTitle.ForeColor = Color.Yellow;
            }
        }

        private async Task TriggerPredictionAsync(string gid, List<string> history)
        {
            if (history == null || history.Count < 3) return;
            
            // Freshness Check: Compare last 3 sessions
            var currentHand = string.Join(",", history.Skip(Math.Max(0, history.Count - 3)));
            if (currentHand == _lastAnalyzedHand) return; 

            _lastAnalyzedHand = currentHand;
            try
            {
                var result = await _analyzeHistoryUseCase.ExecuteAsync(history, cboGames.Text);
                BeginInvoke(new Action(() => UpdatePredictionDisplay(result)));
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi TriggerPredictionAsync", ex);
            }
        }

        private void UpdatePredictionDisplay(PredictionResult result)
        {
            if (result == null) return;
            _lastPrediction = result;

            if (result.Status == "WAIT")
            {
                lblAiPrediction.Text = "—";
                lblAiPrediction.ForeColor = Color.DarkGray;
                lblAiPrediction.BackColor = Color.FromArgb(30, 33, 44);
                rtbAiStatus.Text = result.Reason;
                lblAiId.Text = "ID: —";
                return;
            }

            // Bind ID
            lblAiId.Text = "ID: " + result.PredictionId;

            // Update main box (Force Upper to avoid any confusion)
            bool isTaiResult = result.Status.ToUpperInvariant() == "TAI";
            lblAiPrediction.Text = isTaiResult ? "TÀI" : "XỈU";
            lblAiPrediction.ForeColor = Color.White;
            lblAiPrediction.BackColor = isTaiResult ? Color.FromArgb(220, 50, 60) : Color.FromArgb(50, 120, 220);

            // Update Status logs
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"[LẦN ĐOÁN THỨ {_currentHandAttempts + 1}/{_maxHandAttempts}]");
            sb.AppendLine($"[ĐỘ TIN CẬY: {result.Confidence:P0}]");
            sb.AppendLine(result.AnalysisLogs);
            rtbAiStatus.Text = sb.ToString();

            // Update JSON tab
            UpdateJsonDisplay(result);

            _logger.LogInfo($"AI Prediction UI Sync: {result.PredictionId} -> {(isTaiResult ? "TAI" : "XIU")}");
        }

        private void Badge_Paint(object sender, PaintEventArgs e)
        {
            if (sender is Panel p && p.Tag is BadgeInfo info && info.Highlight)
            {
                ControlPaint.DrawBorder(e.Graphics, p.ClientRectangle, Color.Lime, ButtonBorderStyle.Solid);
            }
        }

        private void UpdateAccuracyHistoryUI()
        {
            if (flpAiHistory == null) return;
            
            flpAiHistory.SuspendLayout();
            flpAiHistory.Controls.Clear();
            int index = 1;
            foreach (var record in _accuracyRecords)
            {
                var dot = new Panel
                {
                    Size = new Size(16, 16), // Slightly larger for number
                    BackColor = record.IsWin ? Color.LimeGreen : Color.Crimson,
                    Margin = new Padding(2, 4, 2, 0),
                    Cursor = Cursors.Hand,
                    Tag = record
                };
                
                var lbl = new Label
                {
                    Text = index.ToString(),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 6F, FontStyle.Bold),
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Enabled = false // Mouse pass-through
                };
                dot.Controls.Add(lbl);
                
                // ID display now handled by click
                dot.Click += HistoryGem_Click;
                lbl.Click += (s, e) => HistoryGem_Click(dot, e);
                MakeCircle(dot);
                flpAiHistory.Controls.Add(dot);
                index++;
            }
            flpAiHistory.ResumeLayout(true);
        }

        private void HistoryGem_Click(object sender, EventArgs e)
        {
            if (sender is Panel gem && gem.Tag is AccuracyRecord record)
            {
                // Update Label
                string ids = string.Join(", ", record.PredictionIds);
                lblAiHistoryTitle.Text = $"Lịch sử đoán: [{ids}]";
                lblAiHistoryTitle.ForeColor = record.IsWin ? Color.Lime : Color.Red;

                // Toggle highlight
                if (_highlightedGlobalIndices.Count > 0 && _highlightedGlobalIndices.SetEquals(record.GlobalIndices))
                {
                    _highlightedGlobalIndices.Clear();
                }
                else
                {
                    _highlightedGlobalIndices.Clear();
                    foreach (var idx in record.GlobalIndices) _highlightedGlobalIndices.Add(idx);
                }

                // Refresh grid to show squares
                RenderGameResults(null); 
            }
        }

        private void MakeCircle(Control c)
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                path.AddEllipse(0, 0, c.Width, c.Height);
                c.Region = new Region(path);
            }
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            if (_webView?.CoreWebView2 == null)
            {
                ShowError("Trình duyệt chưa sẵn sàng. Vui lòng chờ.");
                return;
            }

            var credentials = new UserCredentials
            {
                Username = txtUser.Text.Trim(),
                Password = txtPass.Text,
                Captcha  = txtCaptcha.Text.Trim()
            };

            // Validate locally trước khi gọi script
            var localResult = _loginUseCase.Execute(credentials);
            if (!localResult.Success)
            {
                AddHistory("Validation: " + localResult.ErrorMessage, HistoryItemType.Warning);
                // Vẫn chạy auto-login (script tự xử lý captcha)
            }

            _ = RunAutoLoginScriptAsync(credentials.Username, credentials.Password);
        }


        private void BtnGo_Click(object sender, EventArgs e)
        {
            var url = fakeAddress.Text.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                ShowError("Vui lòng nhập URL");
                return;
            }

            if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                url = "https://" + url;

            if (_webView?.CoreWebView2 == null)
            {
                ShowError("Trình duyệt chưa sẵn sàng");
                return;
            }

            try
            {
                _webView.CoreWebView2.Navigate(url);
                fakeAddress.Text = url;
                AddHistory("Đã mở: " + url, HistoryItemType.Info);
                UpdateStatus("Đang tải: " + url, AppColors.AccentYellow);
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi điều hướng browser", ex);
                ShowError("Lỗi: " + ex.Message);
            }
        }

        // API Explorer feature removed (no longer used)


        // ── Auto Login Script ────────────────────────────────────────────────────

        /// <summary>
        /// Chạy auto-login script an toàn: credentials được truyền qua biến JS
        /// thay vì nhúng thẳng vào chuỗi script (tránh JS injection).
        /// </summary>
        private async Task RunAutoLoginScriptAsync(string user, string pass)
        {
            AddHistory("Đang chạy auto login cho: " + user, HistoryItemType.Info);
            UpdateStatus("Đang đăng nhập...", AppColors.AccentYellow);

            try
            {
                // Bước 1: Đặt credentials vào biến JS tách biệt (an toàn)
                var escapedUser = EscapeJsString(user);
                var escapedPass = EscapeJsString(pass);
                await _webView.CoreWebView2.ExecuteScriptAsync(
                    $"window._panbotUser = '{escapedUser}'; window._panbotPass = '{escapedPass}';");

                // Bước 2: Script đọc từ biến — không nhúng user/pass vào code
                const string autoLoginScript = @"
(function() {
    window._panbotStopped = false;

    var user = window._panbotUser || '';
    var pass = window._panbotPass || '';

    function post(type, status, msg) {
        if (arguments.length === 2) { msg = status; status = 'info'; }
        try { window.chrome.webview.postMessage({ type: type, status: status, message: msg }); }
        catch(e) {}
    }

    // ─── Lấy user info trực tiếp từ CC nodes ─────────────────────────────────
    async function fetchUserInfoFromGame() {
        if (window._panbotUserInfoGot) return true;
        
        // Paths đã xác nhận từ browser (có typo 'Footder' và 'Yser' là từ game)
        var NICK_PATH   = 'Canvas/MainUIParent/NewLobby/Footder/footerBar/Normal/lbNameUser';
        var MONEY_PATH  = 'Canvas/MainUIParent/NewLobby/Footder/footerBar/Normal/lbMoneyYser';

        for (var attempt = 1; attempt <= 10; attempt++) {
            if (window._panbotUserInfoGot) return true;
            try {
                var nickNode  = cc.find(NICK_PATH);
                var moneyNode = cc.find(MONEY_PATH);

                if (nickNode && moneyNode) {
                    window._panbotUserInfoGot = true;
                    var nickname = nickNode.getComponent(cc.Label).string;
                    var money    = moneyNode.getComponent(cc.Label).string;

                    console.log('%c✓ [PANBOT] Lấy thông tin thành công!', 'color:#4fc068;font-weight:bold;');
                    post('auto-login-status', 'user-info', JSON.stringify({
                        nickname    : nickname,
                        displayName : nickname,
                        money       : money
                    }));
                    
                    // Sau khi lấy info thành công -> Lấy danh sách game
                    setTimeout(fetchGameList, 1000);
                    return true;
                }
            } catch(e) {}
            await new Promise(r => setTimeout(r, 1500));
        }

        if (window._panbotUserInfoGot) return true;
        var lsUser = localStorage.getItem('KEY_USER_NAME') || '';
        if (lsUser) {
            window._panbotUserInfoGot = true;
            post('auto-login-status', 'user-info', JSON.stringify({ nickname: lsUser, displayName: lsUser, money: '?' }));
            setTimeout(fetchGameList, 1000);
            return true;
        }

        post('auto-login-status', 'user-info-error', 'Không lấy được thông tin user');
        return false;
    }

    async function fetchGameList() {
        console.log('[PANBOT] Bắt đầu trích xuất danh sách game thực tế từ API Jackpot...');
        try {
            var gids = '100,101,10110,9,199,202,206';
            var url = 'https://jakpotgwab.geightdors.net/glms/v1/jp?platform_id=g8&gid=' + gids;
            var res = await fetch(url);
            if (res.ok) {
                var json = await res.json();
                if (json && json.data && json.data[0] && json.data[0].vg_jackpots) {
                    var games = json.data[0].vg_jackpots.map(g => ({ name: g.gn, gid: g.gid.toString() }));
                    console.log('%c✓ [PANBOT] Lấy danh sách game thực tế thành công! (' + games.length + ' game)', 'color:#4fc068;font-weight:bold;');
                    post('game-list', 'REAL_DATA', JSON.stringify(games));
                    return;
                } else {
                    console.warn('[PANBOT] Lấy danh sách game thất bại: Cấu trúc dữ liệu API thay đổi.');
                }
            } else {
                console.warn('[PANBOT] Lấy danh sách game thất bại: HTTP ' + res.status);
            }
        } catch(e) {
            console.warn('[PANBOT] Lấy danh sách game thất bại vì lỗi kết nối: ' + e.message);
        }
        console.log('[PANBOT] Đang sử dụng danh sách game dự phòng (Fallback)...');
        var fallback = ['Tài Xỉu', 'Tài Xỉu MD5', 'Xóc Đĩa', 'Bầu Cua Mini', 'Mini Poker'];
        post('game-list', 'FALLBACK', JSON.stringify(fallback.map(g => ({ name: g, gid: '' }))));
    }

    console.log('%c--- HITCLUB AUTO LOGIN v8.0 ---', 'color:#ff00ff;font-weight:bold;font-size:14px;');
    post('info', 'Bắt đầu auto login: ' + user);

    var hitclubFullAuto = async function() {
        if (!window.Tesseract) {
            console.log('... Đang tải Tesseract.js...');
            var s = document.createElement('script');
            s.src = 'https://cdn.jsdelivr.net/npm/tesseract.js@5/dist/tesseract.min.js';
            document.head.appendChild(s);
            await new Promise(function(r) { s.onload = r; });
            console.log('... Tesseract OK.');
        }

        // ── Kiểm tra LoadingNode còn tồn tại không ─────────────────────────────
        function getLoadingNode() { try { return cc.find('Canvas/LoadingNode'); } catch(e) { return null; } }
        function getPopup()   { try { return cc.find('Canvas/LoadingNode/PopupDangNhap');         } catch(e) { return null; } }
        function getErrText() {
            try {
                var n = cc.find('Canvas/LoadingNode/PopupMessageUtil/ig_bg_thong_bao/textMessage');
                return n && n.parent.active ? n.getComponent(cc.Label).string : null;
            } catch(e) { return null; }
        }
        function getMsgUtil() { try { return cc.find('Canvas/LoadingNode/PopupMessageUtil'); } catch(e) { return null; } }

        var syncFill = function(sel, val, idx, lbl) {
            var ok = false;
            try {
                var el = document.querySelector(sel);
                if (el) {
                    el.value = val;
                    ['input','change','blur'].forEach(function(ev) {
                        el.dispatchEvent(new Event(ev, { bubbles: true }));
                    });
                    ok = true;
                }
            } catch(e) {}
            try {
                var ni  = cc.find('Canvas/LoadingNode/PopupDangNhap/popup/NodeInfo');
                var ebs = ni && ni.getComponentsInChildren(cc.EditBox);
                if (ebs && ebs[idx]) { ebs[idx].string = val; ok = true; }
            } catch(e) {}
            if (ok) console.log('✓ Điền: ' + lbl);
            else    console.error('✗ Lỗi điền: ' + lbl);
            return ok;
        };

        var attempt = 0;
        while (true) {
            if (window._panbotStopped) {
                console.log('%c⏹ Dừng do trang navigate.', 'color:orange;');
                post('stopped', 'Trang đã chuyển hướng');
                return;
            }

            // ── Nếu LoadingNode không còn → game đã load → ĐÃ ĐĂNG NHẬP ───────
            var loadingNode = getLoadingNode();
            if (!loadingNode) {
                console.log('%c★ LoadingNode = null → Game đã load → Đăng nhập thành công!',
                    'color:lime;font-weight:bold;font-size:14px;');
                post('success', 'Đăng nhập thành công (game loaded)!');
                await new Promise(function(r) { setTimeout(r, 1000); });
                await fetchUserInfoFromGame();
                return;
            }

            attempt++;
            console.log('>>> LẦN THỬ ' + attempt + ' <<<');

            var popup = getPopup();
            if (!popup || !popup.active) {
                try {
                    loadingNode.getComponent('LoadingScene').onClickDangNhap();
                } catch(e) {
                    // LoadingNode mất giữa chừng = đăng nhập thành công rồi
                    console.log('%c★ onClickDangNhap crash → Game đã load!', 'color:lime;font-weight:bold;');
                    post('success', 'Đăng nhập thành công!');
                    await new Promise(function(r) { setTimeout(r, 1000); });
                    await fetchUserInfoFromGame();
                    return;
                }
                for (var i = 0; i < 30; i++) {
                    if (window._panbotStopped) { post('stopped', 'Dừng khi chờ popup'); return; }
                    if (!getLoadingNode()) {
                        console.log('%c★ LoadingNode biến mất trong lúc chờ popup → Đăng nhập thành công!', 'color:lime;font-weight:bold;');
                        post('success', 'Đăng nhập thành công!');
                        await new Promise(function(r) { setTimeout(r, 1000); });
                        await fetchUserInfoFromGame();
                        return;
                    }
                    if (getPopup() && getPopup().active) break;
                    await new Promise(function(r) { setTimeout(r, 100); });
                }
                popup = getPopup();
            }

            if (!popup || !popup.active) {
                console.log('Không thấy popup, chờ 2s...');
                await new Promise(function(r) { setTimeout(r, 2000); });
                continue;
            }

            var imgNode = null, lbMessage = null;
            try {
                imgNode   = cc.find('Canvas/LoadingNode/PopupDangNhap/popup/NodeInfo/NodeVerifyWithCaptcha/imgCaptcha');
                lbMessage = cc.find('Canvas/LoadingNode/PopupDangNhap/popup/NodeInfo/NodeVerifyWithCaptcha/lbMessage');
            } catch(e) {}

            if (!imgNode || !imgNode.active) {
                console.log('Không thấy captcha, chờ 2s...');
                await new Promise(function(r) { setTimeout(r, 2000); });
                continue;
            }

            var instruction = '';
            try { instruction = lbMessage.getComponent(cc.Label).string; } catch(e) {}
            if (!instruction) {
                await new Promise(function(r) { setTimeout(r, 2000); });
                try { instruction = lbMessage.getComponent(cc.Label).string; } catch(e) {}
            }
            if (!instruction) {
                try { popup.getComponent('PopupDangNhap').requestNewCaptcha(); } catch(e) {}
                await new Promise(function(r) { setTimeout(r, 5000); });
                continue;
            }
            console.log('CAPTCHA yêu cầu: ' + instruction);

            var solve = async function() {
                try {
                    var rt  = new cc.RenderTexture();
                    rt.initWithSize(imgNode.width, imgNode.height);
                    var cn  = new cc.Node();
                    cn.parent   = imgNode.parent;
                    cn.position = imgNode.position;
                    var cam = cn.addComponent(cc.Camera);
                    cam.backgroundColor = cc.Color.TRANSPARENT;
                    cam.clearFlags      = cc.Camera.ClearFlags.COLOR;
                    cam.targetTexture   = rt;
                    await new Promise(function(r) { cc.director.once(cc.Director.EVENT_AFTER_UPDATE, r); });
                    cam.render(imgNode);
                    var px  = rt.readPixels();
                    cn.destroy();

                    var cvs = document.createElement('canvas');
                    cvs.width = imgNode.width; cvs.height = imgNode.height;
                    var ctx = cvs.getContext('2d');
                    var id  = ctx.createImageData(cvs.width, cvs.height);
                    var instrLower = instruction.toLowerCase();
                    var ft = instrLower.indexOf('đỏ') > -1 || instrLower.indexOf('do') > -1 ? 'RED'
                           : instrLower.indexOf('xanh') > -1 ? 'GREEN' : 'BLACK';
                    for (var pi = 0; pi < px.length; pi += 4) {
                        var r = px[pi], g = px[pi+1], b = px[pi+2];
                        var match = ft === 'RED'   ? (r > 120 && r > g * 1.3 && r > b * 1.3)
                                  : ft === 'GREEN' ? (g > 90  && g > r * 1.1 && g > b * 1.1)
                                  :                  (r < 110 && g < 110 && b < 110);
                        var row  = Math.floor((pi/4) / cvs.width);
                        var tidx = ((cvs.height - 1 - row) * cvs.width + ((pi/4) % cvs.width)) * 4;
                        var v    = match ? 0 : 255;
                        id.data[tidx] = v; id.data[tidx+1] = v;
                        id.data[tidx+2] = v; id.data[tidx+3] = 255;
                    }
                    ctx.putImageData(id, 0, 0);
                    var sc = document.createElement('canvas');
                    sc.width = cvs.width * 3; sc.height = cvs.height * 3;
                    var sctx = sc.getContext('2d');
                    sctx.imageSmoothingEnabled = false;
                    sctx.drawImage(cvs, 0, 0, sc.width, sc.height);
                    var ocr = await Tesseract.recognize(sc.toDataURL(), 'eng');
                    return ocr.data.text.trim().toUpperCase().replace(/[^A-Z0-9]/g, '');
                } catch(e) { console.error('Lỗi OCR: ' + e.message); return ''; }
            };

            var code = await solve();
            if (!code || code.length < 2) {
                console.log('OCR yếu, đổi mã...');
                try { popup.getComponent('PopupDangNhap').requestNewCaptcha(); } catch(e) {}
                await new Promise(function(r) { setTimeout(r, 6000); });
                continue;
            }
            console.log('CAPTCHA: ' + code);

            await new Promise(function(r) { setTimeout(r, 600); });
            if (!syncFill('#EditBoxId_1', user, 0, 'username') ||
                !syncFill('#EditBoxId_2', pass, 1, 'password') ||
                !syncFill('#EditBoxId_3', code, 2, 'captcha')) continue;

            console.log('Nhấn ĐĂNG NHẬP...');
            try { popup.getComponent('PopupDangNhap').btnOK(); } catch(e) { continue; }

            var res = await new Promise(function(resolve) {
                var ticks = 0;
                var timer = setInterval(function() {
                    if (window._panbotStopped) { clearInterval(timer); resolve({ s: 'STOP' }); return; }
                    // LoadingNode biến mất = đăng nhập thành công!
                    if (!getLoadingNode()) { clearInterval(timer); resolve({ s: 'OK' }); return; }
                    var err    = getErrText();
                    var isOpen = getPopup() ? getPopup().active : false;
                    if (err)      { clearInterval(timer); resolve({ s: 'ERR', m: err }); }
                    else if (!isOpen) { clearInterval(timer); resolve({ s: 'OK' }); }
                    else if (++ticks > 150) { clearInterval(timer); resolve({ s: 'TIME' }); }
                }, 100);
            });

            if (res.s === 'STOP') { post('stopped', 'Dừng khi chờ kết quả'); return; }
            else if (res.s === 'OK') {
                console.log('%c✓ ĐĂNG NHẬP THÀNH CÔNG!', 'color:lime;font-weight:bold;font-size:16px;');
                post('success', 'Đăng nhập thành công!');
                await new Promise(function(r) { setTimeout(r, 1500); });
                await fetchUserInfoFromGame();
                return;
            } else if (res.s === 'ERR') {
                console.log('Lỗi game: ' + res.m);
                post('error', res.m);
                var mp = getMsgUtil();
                if (mp) { try { mp.active = false; } catch(e) {} }
                await new Promise(function(r) { setTimeout(r, 6000); });
            } else {
                console.log('Timeout, thử lại...');
                await new Promise(function(r) { setTimeout(r, 3000); });
            }
        }
    };

    hitclubFullAuto().catch(function(e) {
        console.error('[PANBOT] Lỗi không mong đợi: ' + e.message + (e.stack ? '\n' + e.stack : ''));
        post('error', e.message);
    });
})();";

                await _webView.CoreWebView2.ExecuteScriptAsync(autoLoginScript);
                AddHistory("Auto login đã khởi chạy cho: " + user, HistoryItemType.Success);
                SwitchTab(0); // Hiện console tab
            }
            catch (Exception ex)
            {
                _logger.LogError("Lỗi chạy auto login script", ex);
                AddHistory("Lỗi auto login: " + ex.Message, HistoryItemType.Error);
                UpdateStatus("Lỗi đăng nhập", AppColors.AccentRed);
            }
        }

        // ── UI Update Helpers ────────────────────────────────────────────────────

        private void OnLoginSuccess()
        {
            lblLoginHeader.Text      = "✓ ĐÃ ĐĂNG NHẬP";
            lblLoginHeader.ForeColor = AppColors.AccentGreen;
            pnlStatusDot.BackColor   = AppColors.StatusOnline;
            lblStatusText.Text       = "Đã đăng nhập";
            lblStatusText.ForeColor  = AppColors.AccentGreen;
            btnLogin.Enabled         = false;
            UpdateStatus("Đăng nhập thành công!", AppColors.AccentGreen);
        }

        private void UpdateAccountDisplay(Dictionary<string, object> info)
        {
            var name   = GetStr(info, "displayName", null) ?? GetStr(info, "nickname", "N/A");
            var wallet = GetStr(info, "wallet", null)      ?? GetStr(info, "money", "0");
            var token  = GetStr(info, "token", "(chưa có)");

            lblDisplayName.Text = "👤  " + name;
            lblWallet.Text      = "💰  " + FormatMoney(wallet) + " VND";
            lblToken.Text       = "🔑  " + (token.Length > 20 ? token.Substring(0, 20) + "..." : token);

            lblDisplayName.ForeColor = AppColors.AccentGreen;
            lblWallet.ForeColor      = AppColors.AccentGreen;

            AddHistory($"Thông tin: {name} — {FormatMoney(wallet)} VND", HistoryItemType.Success);
        }

        

        private void UpdateJsonDisplay(PredictionResult result)
        {
            var ser = new JavaScriptSerializer();
            var obj = new
            {
                status        = result.Status,
                prediction_id = result.PredictionId,
                confidence    = result.Confidence,
                created_at    = result.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                reason        = result.Reason
            };
            rtbJson.Text = ser.Serialize(obj);
        }

        private void AddHistory(string message, HistoryItemType type)
        {
            // Lọc dữ liệu rác từ game/JS không cần thiết
            if (message.Contains("Create unpacker") || 
                message.Contains("atlas") || 
                message.Contains("texture") || 
                message.Contains("clearTracks")) return;

            var ts     = DateTime.Now.ToString("HH:mm:ss");
            var prefix = type switch
            {
                HistoryItemType.Success => "✓",
                HistoryItemType.Warning => "⚠",
                HistoryItemType.Error   => "✗",
                _                       => "•"
            };

            // Giới hạn 10 dòng nghiêm ngặt
            while (lstHistory.Items.Count >= 10)
            {
                lstHistory.Items.RemoveAt(0);
            }

            lstHistory.Items.Add($"{prefix} {ts}  {message}");
            lstHistory.TopIndex = lstHistory.Items.Count - 1;
        }

        private void LstHistory_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            e.DrawBackground();
            
            string text = lstHistory.Items[e.Index].ToString();
            Color textColor = AppColors.TextPrimary;

            if (text.StartsWith("✓")) textColor = Color.FromArgb(106, 217, 178); // Green
            else if (text.StartsWith("⚠")) textColor = Color.FromArgb(255, 198, 109); // Yellow
            else if (text.StartsWith("✗")) textColor = Color.FromArgb(220, 50, 60); // Red

            using (var brush = new SolidBrush(textColor))
            {
                e.Graphics.DrawString(text, e.Font, brush, e.Bounds);
            }

            e.DrawFocusRectangle();
        }

        private void AppendConsole(string message, string level)
        {
            if (rtbConsole == null) return;

            // Lọc dữ liệu rác từ WebView2/Game Engine
            if (message.Contains("Create unpacker") || 
                message.Contains("atlas") || 
                message.Contains("texture") || 
                message.Contains("clearTracks") ||
                message.Contains("JS LOG")) return;

            // Giới hạn nghiêm ngặt 10 dòng
            if (rtbConsole.Lines.Length >= 10)
            {
                var newLines = rtbConsole.Lines.Skip(rtbConsole.Lines.Length - 9).ToArray();
                rtbConsole.Lines = newLines;
            }

            Color color = level?.ToLowerInvariant() switch
            {
                "error"   => AppColors.ConsoleError,
                "warn"    => AppColors.ConsoleWarn,
                "warning" => AppColors.ConsoleWarn,
                "info"    => AppColors.ConsoleInfo,
                _         => AppColors.ConsoleLog
            };

            rtbConsole.SelectionStart  = rtbConsole.TextLength;
            rtbConsole.SelectionLength = 0;
            rtbConsole.SelectionColor  = color;
            rtbConsole.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            rtbConsole.ScrollToCaret();
        }

        private void UpdateStatus(string message, Color color)
        {
            if (lblStatusBarLeft == null) return;
            lblStatusBarLeft.Text      = message;
            lblStatusBarLeft.ForeColor = color;
        }

        // ── Status Bar Clock ─────────────────────────────────────────────────────

        private void StartStatusBarClock()
        {
            var timer = new Timer { Interval = 30_000 };
            timer.Tick += (s, e) =>
            {
                if (lblStatusBarRight != null)
                    lblStatusBarRight.Text = DateTime.Now.ToString("yyyy-MM-dd  HH:mm");
            };
            timer.Start();
        }

        // ── Utility ──────────────────────────────────────────────────────────────

        private static string GetStr(Dictionary<string, object> dict, string key, string defaultVal)
        {
            return dict.TryGetValue(key, out var v) ? v?.ToString() ?? defaultVal : defaultVal;
        }

        private static HistoryItemType LevelToHistoryType(string level)
        {
            return level?.ToLowerInvariant() switch
            {
                "error" => HistoryItemType.Error,
                "warn"  => HistoryItemType.Warning,
                _       => HistoryItemType.Info
            };
        }

        /// <summary>
        /// Escape chuỗi để an toàn khi dùng trong JS string literal đơn nháy.
        /// </summary>
        private static string EscapeJsString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\")
                    .Replace("'", "\\'")
                    .Replace("\r", "\\r")
                    .Replace("\n", "\\n")
                    .Replace("\"", "\\\"");
        }

        private static string FormatMoney(string value)
        {
            if (long.TryParse(value, out long amount))
                return amount.ToString("N0");
            return value;
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // ── Form Close ───────────────────────────────────────────────────────────

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _logger.LogInfo("Ứng dụng PanbotWin đang đóng");
            _webView?.Dispose();
            base.OnFormClosing(e);
        }
    }
}
