using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Nova
{
    internal static class Program
    {
        public const string Version = "1.8.4";
        public const string SiteUrl = "https://goluaryan543-del.github.io/searchdesk/nova/";

        [STAThread]
        private static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly WebView2 _chrome = new WebView2();   // the new design (UI)
        private readonly WebView2 _content = new WebView2();  // the web page, drawn over the design's frame
        private readonly WebView2 _side = new WebView2();     // a sidebar app (real site, no iframe)
        private TaskCompletionSource<bool> _sideNav;
        private bool _blockAds = true;
        private bool _blockTrackers = true;
        private int _adTotal;
        private int _trackerTotal;
        private readonly Dictionary<string, int[]> _adSites = new Dictionary<string, int[]>();
        private readonly Dictionary<string, int> _adEntities = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _adEntityDomain = new Dictionary<string, string>();
        private DateTime _adLastPost = DateTime.MinValue;
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private static readonly IntPtr HTCAPTION = (IntPtr)2;
        private bool _isMax;
        private Rectangle _restoreBounds;

        private const string CleanUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0";
        private string _shownUrl = "";
        private bool _ready;
        private Rectangle _frameRect;
        private bool _pageShown;
        private bool _overlayOn;
        private bool _shotPainted;
        private TaskCompletionSource<bool> _shotReadyTcs;
        private int _shotGen;
        private string _sideUrl = "";
        private bool _menuOpen;
        private bool _full;
        private string _aiAccount = "";
        private string _aiToken = "";
        private string _aiModel = "@cf/zai-org/glm-4.7-flash";

        // Chrome/Opera jaisa taskbar behaviour: taskbar icon pe click karne se window
        // minimize hoti hai (agar active hai) aur dobara click karne se wapas khulti hai.
        // Borderless form me WS_MINIMIZEBOX na hone se Windows ye nahi karta — isliye add karte hain.
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style |= 0x00020000; // WS_MINIMIZEBOX
                cp.Style |= 0x00080000; // WS_SYSMENU
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_SYSCOMMAND = 0x0112;
            const int SC_MINIMIZE = 0xF020;
            const int SC_RESTORE = 0xF120;
            int cmd = m.Msg == WM_SYSCOMMAND ? (m.WParam.ToInt32() & 0xFFF0) : 0;
            if (cmd == SC_MINIMIZE && WindowState == FormWindowState.Normal)
            {
                // pehla taskbar click: minimize
                base.WndProc(ref m);
                return;
            }
            if (cmd == SC_RESTORE && WindowState == FormWindowState.Minimized)
            {
                base.WndProc(ref m);
                return;
            }
            base.WndProc(ref m);
        }

        public MainForm()
        {
            Text = "Nova " + Program.Version;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 860);
            MinimumSize = new Size(820, 560);
            BackColor = Color.White;

            _chrome.Dock = DockStyle.Fill;
            _content.Visible = false;
            _side.Visible = false;
            Controls.Add(_chrome);
            Controls.Add(_content);
            Controls.Add(_side);

            Load += async (sender, args) => await InitAsync();
        }

        private async Task InitAsync()
        {
            try
            {
                string dataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Nova", "WebView2");
                Directory.CreateDirectory(dataDir);
                var env = await CoreWebView2Environment.CreateAsync(
                    null, dataDir,
                    new CoreWebView2EnvironmentOptions("--disable-blink-features=AutomationControlled"));

                await _chrome.EnsureCoreWebView2Async(env);
                var cs = _chrome.CoreWebView2.Settings;
                cs.IsStatusBarEnabled = false;
                cs.AreDefaultContextMenusEnabled = false;
                // The design is the browser chrome: lock its zoom at 100% so the top
                // bars can never grow or shrink (Ctrl+wheel / trackpad pinch / zoom keys).
                cs.IsZoomControlEnabled = false;
                cs.IsPinchZoomEnabled = false;
                _chrome.ZoomFactor = 1.0;
                _chrome.ZoomFactorChanged += (s, e) =>
                {
                    try
                    {
                        if (Math.Abs(_chrome.ZoomFactor - 1.0) > 0.001) _chrome.ZoomFactor = 1.0;
                    }
                    catch { }
                };
                _chrome.CoreWebView2.WebMessageReceived += OnChromeMessage;
                _chrome.CoreWebView2.Navigate(Program.SiteUrl);

                await _content.EnsureCoreWebView2Async(env);
                var ps = _content.CoreWebView2.Settings;
                ps.UserAgent = CleanUserAgent;
                ps.IsStatusBarEnabled = false;
                // Must stay true: WebView2 only raises ContextMenuRequested when the default
                // context menu is allowed. Our handler sets e.Handled = true, so the browser
                // menu never shows — only our own Chrome-style menu does.
                ps.AreDefaultContextMenusEnabled = true;
                _content.CoreWebView2.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
                _content.CoreWebView2.WebResourceRequested += OnWebResourceRequested;
                _content.CoreWebView2.PermissionRequested += (s, e) =>
                {
                    try
                    {
                        if (e.PermissionKind == CoreWebView2PermissionKind.Geolocation && _blockTrackers)
                        {
                            // Asli location kabhi nahi: site ko shehar-level fallback location do.
                            e.State = CoreWebView2PermissionState.Allow;
                            e.Handled = true;
                            ApplyGeoOverride();
                        }
                    }
                    catch { }
                };
                _content.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    try { _content.CoreWebView2.Navigate(e.Uri); } catch { }
                };
                _content.CoreWebView2.SourceChanged += (s, e) => SendUrl();
                _content.CoreWebView2.ContextMenuRequested += (s, e) =>
                {
                    // Right-click on the page: show our own Chrome-style menu in the design
                    // (the page is frozen into a picture, the menu sits on top of it).
                    try
                    {
                        e.Handled = true;
                        var loc = e.Location;
                        bool cb = false, cf = false;
                        try { cb = _content.CoreWebView2.CanGoBack; cf = _content.CoreWebView2.CanGoForward; } catch { }
                        _menuOpen = true;
                        SetOverlay(true);
                        PostChrome(new { type = "pageMenu", relX = loc.X, relY = loc.Y, canBack = cb, canFwd = cf, url = _content.CoreWebView2.Source ?? "" });
                    }
                    catch { }
                };
                _content.CoreWebView2.DocumentTitleChanged += (s, e) =>
                {
                    try
                    {
                        string u = _content.CoreWebView2.Source ?? "";
                        string t = _content.CoreWebView2.DocumentTitle ?? "";
                        if (string.IsNullOrWhiteSpace(u) || string.IsNullOrWhiteSpace(t)) return;
                        LoadHistory();
                        var first = _history.Count > 0 ? _history[0] : null;
                        if (first != null && first.Url == u && first.Title != t) { first.Title = t; SaveHistory(); PostChrome(new { type = "historyChanged" }); }
                    }
                    catch { }
                };
                _content.CoreWebView2.NavigationCompleted += (s, e) =>
                {
                    SendUrl();
                    ApplyAdCosmetic();
                    if (_blockTrackers) ApplyGeoOverride();
                    ApplyPageLook();
                    try
                    {
                        if (e.IsSuccess && _content.CoreWebView2 != null)
                            AddHistory(_content.CoreWebView2.Source ?? "", _content.CoreWebView2.DocumentTitle ?? "");
                    }
                    catch { }
                };
                _content.CoreWebView2.DownloadStarting += (s, e) =>
                {
                    // A Chrome Web Store install inside the page arrives as a .crx download;
                    // WebView2 reports "Download interrupted" for it, so cancel it and fetch
                    // the package ourselves. Other downloads go straight to the Downloads folder.
                    try
                    {
                        string du = e.DownloadOperation != null ? (e.DownloadOperation.Uri ?? "") : "";
                        string dmime = "";
                        try { dmime = e.DownloadOperation != null ? (e.DownloadOperation.MimeType ?? "") : ""; } catch { }
                        string dfile = e.ResultFilePath ?? "";
                        bool isCrx = du.IndexOf("update2/crx", StringComparison.OrdinalIgnoreCase) >= 0
                            || du.IndexOf(".crx", StringComparison.OrdinalIgnoreCase) >= 0
                            || dmime.IndexOf("chrome-extension", StringComparison.OrdinalIgnoreCase) >= 0
                            || dfile.EndsWith(".crx", StringComparison.OrdinalIgnoreCase);
                        if (isCrx)
                        {
                            e.Cancel = true;
                            e.Handled = true;   // hides the WebView2 "Download error: Download canceled" toast
                            string did = CrxIdFromUrl(du);
                            if (did.Length == 0) did = CrxIdFromUrl(dfile);
                            if (did.Length == 0) { try { did = CrxIdFromUrl(_content.CoreWebView2.Source ?? ""); } catch { } }
                            PostChrome(new { type = "toast", text = "Extension download shuru…" });
                            _ = DownloadCrxAsync(did, "");
                        }
                        else
                        {
                            LoadSettings();
                            string dir = DownloadsDir();
                            string name = Path.GetFileName(dfile);
                            if (string.IsNullOrWhiteSpace(name)) name = "download";
                            string target = Path.Combine(dir, name);
                            if (_settings.AskSave)
                            {
                                using (var sf = new SaveFileDialog())
                                {
                                    sf.Title = "Save file as";
                                    sf.FileName = name;
                                    sf.InitialDirectory = dir;
                                    if (sf.ShowDialog() != DialogResult.OK)
                                    {
                                        e.Cancel = true;
                                        e.Handled = true;
                                        return;
                                    }
                                    target = sf.FileName;
                                    name = Path.GetFileName(target);
                                }
                            }
                            e.ResultFilePath = target;
                            e.Handled = true;
                            if (e.DownloadOperation != null) TrackDownload(e.DownloadOperation, name, target);
                        }
                    }
                    catch { }
                };

                await _side.EnsureCoreWebView2Async(env);
                var ss = _side.CoreWebView2.Settings;
                ss.UserAgent = CleanUserAgent;
                ss.IsStatusBarEnabled = false;
                ss.AreDefaultContextMenusEnabled = false;
                _side.CoreWebView2.NavigationCompleted += (s, e) =>
                {
                    try { _sideNav?.TrySetResult(true); } catch { }
                };
                _side.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    try { _side.CoreWebView2.Navigate(e.Uri); } catch { }
                };
                _side.CoreWebView2.DownloadStarting += (s, e) =>
                {
                    // Fallback: the CRX is fetched by the browser's own network stack.
                    try
                    {
                        string du = e.DownloadOperation != null ? (e.DownloadOperation.Uri ?? "") : "";
                        string dfile = e.ResultFilePath ?? "";
                        string name = Path.GetFileName(dfile);
                        if (string.IsNullOrWhiteSpace(name) || !name.EndsWith(".crx", StringComparison.OrdinalIgnoreCase)) name = "extension-" + (CrxIdFromUrl(du).Length > 0 ? CrxIdFromUrl(du) : "nova") + ".crx";
                        string target = Path.Combine(DownloadsDir(), name);
                        e.ResultFilePath = target;
                        e.Handled = true;
                        var op = e.DownloadOperation;
                        if (op != null)
                        {
                            string cid = CrxIdFromUrl(du);
                            op.StateChanged += (s2, e2) =>
                            {
                                try
                                {
                                    if (op.State == CoreWebView2DownloadState.Completed)
                                        PostChrome(new { type = "crxResult", ok = true, id = cid, path = target, err = "", name = Path.GetFileNameWithoutExtension(target) });
                                    else if (op.State == CoreWebView2DownloadState.Interrupted)
                                        PostChrome(new { type = "crxResult", ok = false, id = cid, path = "", err = "Browser download failed (" + op.InterruptReason + ")", name = "" });
                                }
                                catch { }
                            };
                        }
                    }
                    catch { }
                };

                try
                {
                    string extRoot = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nova", "ext");
                    Directory.CreateDirectory(extRoot);
                    _chrome.CoreWebView2.SetVirtualHostNameToFolderMapping("nova-ext", extRoot, CoreWebView2HostResourceAccessKind.Allow);
                    _side.CoreWebView2.SetVirtualHostNameToFolderMapping("nova-ext", extRoot, CoreWebView2HostResourceAccessKind.Allow);
                }
                catch { }
                LoadAiConfig();
                ApplyAdBlock();
                _ready = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nova start error: " + ex.Message, "Nova");
            }
        }

        // Real browsing history (sidebar > History). Har page navigation yahan record hoti hai.
        private sealed class HistEntry
        {
            public string Url { get; set; } = "";
            public string Title { get; set; } = "";
            public long Time { get; set; }
        }

        private readonly List<HistEntry> _history = new List<HistEntry>();
        private bool _histLoaded;

        private string HistoryPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nova", "history.json");
            }
        }

        private void LoadHistory()
        {
            if (_histLoaded) return;
            _histLoaded = true;
            try
            {
                if (!File.Exists(HistoryPath)) return;
                var list = JsonSerializer.Deserialize<List<HistEntry>>(File.ReadAllText(HistoryPath));
                if (list != null) _history.AddRange(list);
            }
            catch { }
        }

        private void SaveHistory()
        {
            try
            {
                string dir = Path.GetDirectoryName(HistoryPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(HistoryPath, JsonSerializer.Serialize(_history));
            }
            catch { }
        }

        private void AddHistory(string url, string title)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(url)) return;
                string u = url.Trim();
                if (!(u.StartsWith("http://") || u.StartsWith("https://"))) return;
                // Hash hatao - wahi page dobara khulne par naya entry na bane
                int hash = u.IndexOf('#');
                if (hash > 0) u = u.Substring(0, hash);
                string host = "";
                try { host = new Uri(u).Host; } catch { }
                // Junk / redirect URLs skip karo
                if (host.Length == 0) return;
                string low = u.ToLowerInvariant();
                if (low.Contains("google.com/url?") || low.Contains("duckduckgo.com/l/?") || low.Contains("/interstitial") || low.Contains("consent.google.")) return;
                if (low.Contains("accounts.google.com/signin") || low.Contains("accounts.google.com/servicelogin")) return;
                string t = (title ?? "").Trim();
                if (t.Length == 0 || t == u || t.StartsWith("http://") || t.StartsWith("https://")) t = host.Replace("www.", "");
                LoadHistory();
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                // Wahi URL 10 minute ke andar dobara aaya -> naya entry nahi, sirf time/title update
                for (int i = 0; i < _history.Count && i < 40; i++)
                {
                    var h = _history[i];
                    if (h.Url == u)
                    {
                        if (now - h.Time < 600000) { h.Time = now; if (t.Length > 0) h.Title = t; SaveHistory(); PostChrome(new { type = "historyChanged" }); return; }
                        break;
                    }
                }
                _history.Insert(0, new HistEntry { Url = u, Title = t, Time = now });
                if (_history.Count > 600) _history.RemoveRange(600, _history.Count - 600);
                SaveHistory();
                PostChrome(new { type = "historyChanged" });
            }
            catch { }
        }

        private string WallpaperPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nova", "wallpaper.txt");
            }
        }

        private void PostWallpaper()
        {
            try
            {
                string p = "";
                try { if (File.Exists(WallpaperPath)) p = File.ReadAllText(WallpaperPath).Trim(); } catch { }
                if (p.Length == 0 || !File.Exists(p)) { PostChrome(new { type = "wallpaper", data = (string)null, kind = "", name = "" }); return; }
                var fi = new FileInfo(p);
                if (fi.Length > 60L * 1024 * 1024) { PostChrome(new { type = "wallpaper", data = (string)null, kind = "", name = "" }); return; }
                string ext = Path.GetExtension(p).ToLowerInvariant();
                string mime = ext == ".png" ? "image/png" : ext == ".gif" ? "image/gif" : ext == ".webp" ? "image/webp" : ext == ".bmp" ? "image/bmp"
                    : ext == ".mp4" ? "video/mp4" : ext == ".webm" ? "video/webm" : ext == ".mov" ? "video/quicktime" : "image/jpeg";
                string kind = mime.StartsWith("video") ? "video" : "image";
                string data = "data:" + mime + ";base64," + Convert.ToBase64String(File.ReadAllBytes(p));
                PostChrome(new { type = "wallpaper", data, kind, name = Path.GetFileName(p) });
            }
            catch { }
        }

        // Cloudflare WARP (1.1.1.1) VPN - Windows par warp-cli.exe se connect/disconnect hota hai.
        private static string FindWarpCli()
        {
            try
            {
                string[] cands = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Cloudflare", "Cloudflare WARP", "warp-cli.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Cloudflare", "Cloudflare WARP", "warp-cli.exe"),
                };
                foreach (var c in cands) { try { if (File.Exists(c)) return c; } catch { } }
                string path = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (var dir in path.Split(';'))
                {
                    try { string p = Path.Combine(dir.Trim(), "warp-cli.exe"); if (File.Exists(p)) return p; } catch { }
                }
            }
            catch { }
            return "";
        }

        private static string RunProc(string exe, string args, int timeoutMs)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo(exe, args)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using (var p = System.Diagnostics.Process.Start(psi))
                {
                    if (p == null) return "";
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } }
                    return ((o ?? "") + "\n" + (e ?? "")).Trim();
                }
            }
            catch (Exception ex) { return "ERR: " + ex.Message; }
        }

        private string WarpState()
        {
            string cli = FindWarpCli();
            if (cli.Length == 0) return "missing";
            string o = RunProc(cli, "status", 8000).ToLowerInvariant();
            if (o.Contains("disconnected")) return "disconnected";
            if (o.Contains("connecting")) return "connecting";
            if (o.Contains("connected")) return "connected";
            return "unknown";
        }

        private void PostVpn()
        {
            LoadSettings();
            PostChrome(new
            {
                type = "vpn",
                on = _settings.VpnOn,
                place = _settings.VpnPlace,
                places = GeoPlaces.Select(p => new { name = p.City }).ToList(),
                warp = WarpState(),
            });
        }

        // WARP ko on/off karo (background me, UI block na ho)
        private void WarpConnect(bool on)
        {
            _ = Task.Run(() =>
            {
                try
                {
                    string cli = FindWarpCli();
                    if (cli.Length == 0) { PostVpn(); return; }
                    if (on)
                    {
                        string r = RunProc(cli, "--accept-tos connect", 20000);
                        if (r.IndexOf("registration", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf("not registered", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            RunProc(cli, "--accept-tos registration new", 25000);
                            RunProc(cli, "--accept-tos connect", 20000);
                        }
                        else if (r.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            RunProc(cli, "connect", 20000);
                        }
                    }
                    else
                    {
                        RunProc(cli, "--accept-tos disconnect", 15000);
                    }
                }
                catch { }
                try { System.Threading.Thread.Sleep(900); } catch { }
                PostVpn();
            });
        }

        private void PostHistory()
        {
            LoadHistory();
            // Design lowercase keys padhta hai (url/title/time) - isliye project karke bhejo
            // (HistEntry ki properties PascalCase hain, warna design me list khali dikhti thi).
            PostChrome(new
            {
                type = "history",
                items = _history.Select(h => new { url = h.Url, title = h.Title, time = h.Time }).ToList(),
            });
        }

        // Real downloads (Chrome-style popup). Progress WebView2 ke DownloadOperation se aata hai.
        private sealed class DlEntry
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string Path { get; set; } = "";
            public string State { get; set; } = "downloading";
            public long Received { get; set; }
            public long Total { get; set; }
            public long Time { get; set; }
        }

        private readonly List<DlEntry> _downloads = new List<DlEntry>();
        private int _dlNextId = 1;
        private DateTime _dlLastPost = DateTime.MinValue;

        private void PostDownloads()
        {
            try
            {
                PostChrome(new
                {
                    type = "downloads",
                    items = _downloads.Select(d => new { id = d.Id, name = d.Name, state = d.State, received = d.Received, total = d.Total, path = d.Path, time = d.Time }).ToList(),
                });
            }
            catch { }
        }

        private void PostDownloadsThrottled()
        {
            try
            {
                var now = DateTime.UtcNow;
                if ((now - _dlLastPost).TotalMilliseconds < 200) return;
                _dlLastPost = now;
                PostDownloads();
            }
            catch { }
        }

        private static long U64(ulong? v) { try { return v.HasValue ? (long)v.Value : 0L; } catch { return 0L; } }

        private void TrackDownload(CoreWebView2DownloadOperation op, string name, string path)
        {
            try
            {
                var ent = new DlEntry
                {
                    Id = _dlNextId++,
                    Name = name,
                    Path = path,
                    State = "downloading",
                    Time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                try { ent.Total = U64(op.TotalBytesToReceive); ent.Received = op.BytesReceived; } catch { }
                _downloads.Insert(0, ent);
                if (_downloads.Count > 40) _downloads.RemoveRange(40, _downloads.Count - 40);
                PostDownloads();
                op.BytesReceivedChanged += (s, e) =>
                {
                    try { ent.Received = op.BytesReceived; long tt = U64(op.TotalBytesToReceive); if (tt > 0) ent.Total = tt; PostDownloadsThrottled(); } catch { }
                };
                op.StateChanged += (s, e) =>
                {
                    try
                    {
                        if (op.State == CoreWebView2DownloadState.Completed)
                        {
                            ent.State = "done";
                            long tt = U64(op.TotalBytesToReceive);
                            if (tt > 0) ent.Total = tt;
                            ent.Received = ent.Total > 0 ? ent.Total : ent.Received;
                            try
                            {
                                LoadSettings();
                                if (_settings.AutoOpen && File.Exists(path))
                                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
                            }
                            catch { }
                        }
                        else if (op.State == CoreWebView2DownloadState.Interrupted) ent.State = "failed";
                        PostDownloads();
                    }
                    catch { }
                };
            }
            catch { }
        }

        private void SendUrl()
        {
            try
            {
                if (!_ready || _chrome.CoreWebView2 == null) return;
                var cw = _content.CoreWebView2;
                string url = cw.Source ?? "";
                bool cb = false, cf = false;
                try { cb = cw.CanGoBack; cf = cw.CanGoForward; } catch { }
                _chrome.CoreWebView2.PostWebMessageAsJson(
                    JsonSerializer.Serialize(new { type = "url", value = url, canBack = cb, canFwd = cf }));
            }
            catch { }
        }

        private void OnChromeMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string raw;
            try { raw = e.TryGetWebMessageAsString(); } catch { return; }
            if (string.IsNullOrEmpty(raw)) return;
            try
            {
                using (var doc = JsonDocument.Parse(raw))
                {
                    var root = doc.RootElement;
                    string type = root.TryGetProperty("type", out var tEl) ? (tEl.GetString() ?? "") : "";
                    switch (type)
                    {
                        case "rect":
                            _frameRect = new Rectangle(
                                root.GetProperty("x").GetInt32(),
                                root.GetProperty("y").GetInt32(),
                                root.GetProperty("w").GetInt32(),
                                root.GetProperty("h").GetInt32());
                            ApplyFrame();
                            break;
                        case "popup":
                            // Old protocol, unused now.
                            break;
                        case "overlay":
                            bool on = root.TryGetProperty("on", out var onEl) && onEl.ValueKind == JsonValueKind.True;
                            SetOverlay(on);
                            break;
                        case "crawlSearch":
                            _ = CrawlSearchAsync(
                                root.TryGetProperty("id", out var csId) ? (csId.GetString() ?? "") : "",
                                root.TryGetProperty("q", out var csQ) ? (csQ.GetString() ?? "") : "",
                                root.TryGetProperty("kind", out var csK) ? (csK.GetString() ?? "web") : "web",
                                root.TryGetProperty("page", out var csP) && csP.ValueKind == JsonValueKind.Number ? csP.GetInt32() : 1);
                            break;
                        case "extPopup":
                            string exUrl = root.TryGetProperty("url", out var exEl) ? (exEl.GetString() ?? "") : "";
                            ShowSideApp(exUrl,
                                root.TryGetProperty("x", out var exx) ? exx.GetInt32() : 0,
                                root.TryGetProperty("y", out var exy) ? exy.GetInt32() : 0,
                                root.TryGetProperty("w", out var exw) ? exw.GetInt32() : 0,
                                root.TryGetProperty("h", out var exh) ? exh.GetInt32() : 0);
                            break;
                        case "openDownloadsFolder":
                            try
                            {
                                string dd = DownloadsDir();
                                Directory.CreateDirectory(dd);
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + dd + "\"") { UseShellExecute = true });
                            }
                            catch { }
                            break;
                        case "diskSpace":
                            try
                            {
                                string dd = DownloadsDir();
                                Directory.CreateDirectory(dd);
                                var di = new DriveInfo(Path.GetPathRoot(dd));
                                long used = 0;
                                try { foreach (var f in Directory.GetFiles(dd)) { try { used += new FileInfo(f).Length; } catch { } } } catch { }
                                PostChrome(new { type = "diskSpace", free = di.AvailableFreeSpace, total = di.TotalSize, used, drive = di.Name.TrimEnd('\\'), dir = dd });
                            }
                            catch { }
                            break;
                        case "getVpn":
                            PostVpn();
                            break;
                        case "installWarp":
                            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://1.1.1.1/") { UseShellExecute = true }); } catch { }
                            break;
                        case "setVpn":
                            {
                                bool von = root.TryGetProperty("on", out var vonEl) && vonEl.ValueKind == JsonValueKind.True;
                                int vi = root.TryGetProperty("place", out var viEl) && viEl.ValueKind == JsonValueKind.Number ? viEl.GetInt32() : -2;
                                LoadSettings();
                                _settings.VpnOn = von;
                                if (vi >= -1 && vi < GeoPlaces.Length) _settings.VpnPlace = vi;
                                SaveSettings();
                                if (von)
                                {
                                    int idx = _settings.VpnPlace;
                                    if (idx < 0 || idx >= GeoPlaces.Length)
                                    {
                                        idx = new Random(Guid.NewGuid().GetHashCode()).Next(GeoPlaces.Length);
                                        _settings.VpnPlace = idx;
                                        SaveSettings();
                                    }
                                    var pl = GeoPlaces[idx];
                                    _geoLat = pl.Lat;
                                    _geoLng = pl.Lng;
                                    _geoTz = pl.Tz;
                                    _geoPicked = true;
                                    ApplyAdBlock();
                                    ApplyGeoOverride();
                                }
                                else
                                {
                                    _geoPicked = false;
                                    ApplyAdBlock();
                                }
                                WarpConnect(von);
                                PostVpn();
                            }
                            break;
                        case "getSettings":
                            {
                                LoadSettings();
                                PostChrome(new { type = "settings", dlDir = _settings.DlDir, askSave = _settings.AskSave, autoOpen = _settings.AutoOpen, lucid = _settings.Lucid, lucidLevel = _settings.LucidLevel, forceDark = _settings.ForceDark, earlyBird = _settings.EarlyBird });
                            }
                            break;
                        case "setSetting":
                            {
                                string k = root.TryGetProperty("key", out var kEl) ? (kEl.GetString() ?? "") : "";
                                bool bv = root.TryGetProperty("value", out var vEl) && vEl.ValueKind == JsonValueKind.True;
                                int iv = root.TryGetProperty("value", out var ivEl) && ivEl.ValueKind == JsonValueKind.Number ? ivEl.GetInt32() : 0;
                                LoadSettings();
                                if (k == "askSave") _settings.AskSave = bv;
                                else if (k == "autoOpen") _settings.AutoOpen = bv;
                                else if (k == "lucid") _settings.Lucid = bv;
                                else if (k == "lucidLevel") _settings.LucidLevel = iv < 1 ? 1 : (iv > 5 ? 5 : iv);
                                else if (k == "forceDark") _settings.ForceDark = bv;
                                else if (k == "earlyBird") _settings.EarlyBird = bv;
                                SaveSettings();
                                ApplyPageLook();
                            }
                            break;
                        case "pickDownloadFolder":
                            try
                            {
                                using (var fbd = new FolderBrowserDialog())
                                {
                                    fbd.Description = "Choose where downloads are saved";
                                    LoadSettings();
                                    try { fbd.SelectedPath = DownloadsDir(); } catch { }
                                    if (fbd.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                                    {
                                        _settings.DlDir = fbd.SelectedPath;
                                        SaveSettings();
                                        PostChrome(new { type = "settings", dlDir = _settings.DlDir, askSave = _settings.AskSave, autoOpen = _settings.AutoOpen, lucid = _settings.Lucid, lucidLevel = _settings.LucidLevel, forceDark = _settings.ForceDark, earlyBird = _settings.EarlyBird });
                                        try
                                        {
                                            var di = new DriveInfo(Path.GetPathRoot(fbd.SelectedPath));
                                            long used = 0;
                                            try { foreach (var f in Directory.GetFiles(fbd.SelectedPath)) { try { used += new FileInfo(f).Length; } catch { } } } catch { }
                                            PostChrome(new { type = "diskSpace", free = di.AvailableFreeSpace, total = di.TotalSize, used, drive = di.Name.TrimEnd('\\'), dir = fbd.SelectedPath });
                                        }
                                        catch { }
                                    }
                                }
                            }
                            catch { }
                            break;
                        case "openDefaultApps":
                            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true }); } catch { }
                            break;
                        case "getWallpaper":
                            PostWallpaper();
                            break;
                        case "pickWallpaper":
                            try
                            {
                                using (var wdlg = new OpenFileDialog())
                                {
                                    wdlg.Title = "Choose a wallpaper";
                                    wdlg.Filter = "Images and videos|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.bmp;*.mp4;*.webm;*.mov|Images|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.bmp|Videos|*.mp4;*.webm;*.mov|All files|*.*";
                                    wdlg.CheckFileExists = true;
                                    if (wdlg.ShowDialog() == DialogResult.OK)
                                    {
                                        try { Directory.CreateDirectory(Path.GetDirectoryName(WallpaperPath)); File.WriteAllText(WallpaperPath, wdlg.FileName); } catch { }
                                        PostWallpaper();
                                    }
                                }
                            }
                            catch { }
                            break;
                        case "clearWallpaper":
                            try { if (File.Exists(WallpaperPath)) File.Delete(WallpaperPath); } catch { }
                            PostChrome(new { type = "wallpaper", data = (string)null, kind = "", name = "" });
                            break;
                        case "getDownloads":
                            PostDownloads();
                            break;
                        case "clearDownloads":
                            _downloads.Clear();
                            PostDownloads();
                            break;
                        case "openDownload":
                            {
                                string dp = root.TryGetProperty("path", out var dpEl) ? (dpEl.GetString() ?? "") : "";
                                if (dp.Length > 0 && File.Exists(dp)) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dp) { UseShellExecute = true }); } catch { } }
                            }
                            break;
                        case "showDownload":
                            {
                                string dp = root.TryGetProperty("path", out var dpEl) ? (dpEl.GetString() ?? "") : "";
                                if (dp.Length > 0) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "/select,\"" + dp + "\"") { UseShellExecute = true }); } catch { } }
                            }
                            break;
                        case "getHistory":
                            PostHistory();
                            break;
                        case "clearHistory":
                            {
                                long since = root.TryGetProperty("since", out var sinceEl) && sinceEl.ValueKind == JsonValueKind.Number ? sinceEl.GetInt64() : 0;
                                LoadHistory();
                                if (since > 0) _history.RemoveAll(h => h.Time >= since);
                                else _history.Clear();
                                SaveHistory();
                                PostHistory();
                            }
                            break;
                        case "deleteHistory":
                            {
                                string du = root.TryGetProperty("url", out var duEl) ? (duEl.GetString() ?? "") : "";
                                long dt = root.TryGetProperty("time", out var dtEl) && dtEl.ValueKind == JsonValueKind.Number ? dtEl.GetInt64() : 0;
                                LoadHistory();
                                _history.RemoveAll(h => h.Url == du && (dt == 0 || h.Time == dt));
                                SaveHistory();
                                PostHistory();
                            }
                            break;
                        case "pageMenuClose":
                            if (_menuOpen)
                            {
                                _menuOpen = false;
                                SetOverlay(false);
                            }
                            break;
                        case "pageMenuAction":
                            string act = root.TryGetProperty("action", out var actEl) ? (actEl.GetString() ?? "") : "";
                            _menuOpen = false;
                            SetOverlay(false);
                            RunMenuAction(act);
                            break;
                        case "aiConfig":
                            if (root.TryGetProperty("account", out var aiAcc) && aiAcc.ValueKind == JsonValueKind.String) _aiAccount = (aiAcc.GetString() ?? "").Trim();
                            if (root.TryGetProperty("token", out var aiTok) && aiTok.ValueKind == JsonValueKind.String) _aiToken = (aiTok.GetString() ?? "").Trim();
                            if (root.TryGetProperty("model", out var aiMod) && aiMod.ValueKind == JsonValueKind.String && (aiMod.GetString() ?? "").Length > 0) _aiModel = aiMod.GetString();
                            if (root.TryGetProperty("save", out var aiSave) && aiSave.ValueKind == JsonValueKind.True) SaveAiConfig();
                            PostChrome(new { type = "aiConfig", ok = true, hasKey = _aiToken.Length > 0 && _aiAccount.Length > 0, account = _aiAccount, model = _aiModel, tokenSet = _aiToken.Length > 0 });
                            break;
                        case "aiTest":
                            _ = AiTestAsync(root.TryGetProperty("id", out var tstEl) ? (tstEl.GetString() ?? "") : "");
                            break;
                        case "aiAsk":
                            {
                                string askId = root.TryGetProperty("id", out var askEl) ? (askEl.GetString() ?? "") : "";
                                string msgsJson = root.TryGetProperty("messages", out var msgsEl) ? msgsEl.GetRawText() : "[]";
                                string toolsJson = root.TryGetProperty("tools", out var toolsEl) ? toolsEl.GetRawText() : "[]";
                                _ = AiAskAsync(askId, msgsJson, toolsJson);
                            }
                            break;
                        case "aiTool":
                            {
                                string toolId = root.TryGetProperty("id", out var tidEl) ? (tidEl.GetString() ?? "") : "";
                                string toolName = root.TryGetProperty("name", out var tnEl) ? (tnEl.GetString() ?? "") : "";
                                string toolArgs = root.TryGetProperty("args", out var taEl) ? taEl.GetRawText() : "{}";
                                _ = AiToolAsync(toolId, toolName, toolArgs);
                            }
                            break;
                        case "downloadCrx":
                            string crxId = root.TryGetProperty("id", out var idEl) ? (idEl.GetString() ?? "") : "";
                            string crxUrl = root.TryGetProperty("url", out var crxEl) ? (crxEl.GetString() ?? "") : "";
                            if (crxId.Length > 0 || crxUrl.Length > 0) _ = DownloadCrxAsync(crxId, crxUrl);
                            break;
                        case "scanMedia":
                            _ = ScanMediaAsync();
                            break;
                        case "downloadMedia":
                            string mUrl = root.TryGetProperty("url", out var mEl) ? (mEl.GetString() ?? "") : "";
                            string mName = root.TryGetProperty("name", out var nEl) ? (nEl.GetString() ?? "") : "";
                            if (mUrl.Length > 0) _ = DownloadMediaAsync(mUrl, mName);
                            break;
                        case "sideApp":
                            string sUrl = root.TryGetProperty("url", out var sEl) ? (sEl.GetString() ?? "") : "";
                            ShowSideApp(sUrl,
                                root.TryGetProperty("x", out var sx) ? sx.GetInt32() : 0,
                                root.TryGetProperty("y", out var sy) ? sy.GetInt32() : 0,
                                root.TryGetProperty("w", out var sw) ? sw.GetInt32() : 0,
                                root.TryGetProperty("h", out var sh) ? sh.GetInt32() : 0);
                            break;
                        case "sideReload":
                            if (_side.Visible && _side.CoreWebView2 != null) { try { _side.CoreWebView2.Reload(); } catch { } }
                            break;
                        case "navigate":
                            string url = root.TryGetProperty("url", out var uEl) ? (uEl.GetString() ?? "") : "";
                            if (url.Length > 0) ShowPage(url);
                            break;
                        case "show":
                            string url2 = root.TryGetProperty("url", out var u2) && u2.ValueKind == JsonValueKind.String ? (u2.GetString() ?? "") : "";
                            if (url2.Length > 0) ShowPage(url2);
                            else
                            {
                                _pageShown = true;
                                ApplyFrame();
                            }
                            break;
                        case "blockTrackers":
                            _blockTrackers = root.TryGetProperty("on", out var btOn) && btOn.ValueKind == JsonValueKind.True;
                            ApplyAdBlock();
                            if (_blockTrackers) ApplyGeoOverride();
                            break;
                        case "getProtections":
                            PostProtections();
                            break;
                        case "zoom":
                            double zv2 = root.TryGetProperty("value", out var zvEl) && zvEl.ValueKind == JsonValueKind.Number ? zvEl.GetDouble() : 1.0;
                            zv2 = Math.Max(0.25, Math.Min(5.0, zv2));
                            try { _content.ZoomFactor = zv2; } catch { }
                            PostChrome(new { type = "zoom", value = zv2 });
                            break;
                        case "shotReady":
                            _shotPainted = true;
                            try { _shotReadyTcs?.TrySetResult(true); } catch { }
                            ApplyFrame();
                            break;
                        case "clipboardRead":
                            try
                            {
                                string clip = Clipboard.ContainsText() ? Clipboard.GetText() : "";
                                PostChrome(new { type = "clipboardText", text = clip });
                            }
                            catch { }
                            break;
                        case "blockAds":
                            _blockAds = root.TryGetProperty("on", out var baOn) && baOn.ValueKind == JsonValueKind.True;
                            ApplyAdBlock();
                            if (_blockAds) ApplyAdCosmetic();
                            break;
                        case "hide":
                            _pageShown = false;
                            _shownUrl = "";
                            ApplyFrame();
                            break;
                        case "min":
                            WindowState = FormWindowState.Minimized;
                            break;
                        case "max":
                            ToggleMax();
                            break;
                        case "close":
                            Close();
                            break;
                        case "back":
                            if (_content.CoreWebView2 != null && _content.CoreWebView2.CanGoBack) _content.CoreWebView2.GoBack();
                            break;
                        case "forward":
                            if (_content.CoreWebView2 != null && _content.CoreWebView2.CanGoForward) _content.CoreWebView2.GoForward();
                            break;
                        case "reload":
                            if (_content.CoreWebView2 != null) _content.CoreWebView2.Reload();
                            break;
                        case "dragstart":
                            ReleaseCapture();
                            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero);
                            break;
                    }
                }
            }
            catch { }
        }

        private void ApplyFrame()
        {
            // The page webview shows while a real page tab is active and no overlay is
            // covering it. While an overlay is open the page is frozen into a picture
            // and the webview hides, so the popup sits on top without moving the page.
            bool frozen = _overlayOn && _shotPainted;
            bool show = _pageShown && !frozen && _frameRect.Width > 1 && _frameRect.Height > 1;
            if (!show)
            {
                if (_content.Visible) _content.Visible = false;
                return;
            }
            _content.Bounds = _frameRect;
            if (!_content.Visible)
            {
                _content.Visible = true;
                _content.BringToFront();
            }
        }

        // An overlay (sidebar, popup, panel, snapshot tool) is opening over the page:
        // take a picture of the live page, hand it to the design, hide the real webview.
        // The page never moves or resizes; the overlay is drawn over the frozen picture.
        private async void SetOverlay(bool on)
        {
            // Pehle se frozen hai aur phir 'on' aaya (design ka sync dobara bhejta hai, ya
            // doosra popup khulta hai): kuch mat badlo — warna page webview ek pal ke liye
            // wapas dikh kar "hilta" hai.
            if (on && _overlayOn && _shotPainted) return;
            if (!on && !_overlayOn && !_shotPainted) return;
            _overlayOn = on;
            int gen = ++_shotGen;
            try
            {
                if (!on)
                {
                    _shotPainted = false;
                    ApplyFrame();
                    if (_chrome.CoreWebView2 != null)
                        _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "pageShot", data = (string)null }));
                    return;
                }
                _shotPainted = false;
                if (_content.Visible && _content.CoreWebView2 != null)
                {
                    using (var ms = new MemoryStream())
                    {
                        await _content.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
                        if (gen != _shotGen) return;
                        string data = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
                        var tcs = new TaskCompletionSource<bool>();
                        _shotReadyTcs = tcs;
                        _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "pageShot", data }));
                        // Page webview tab tak dikhta rahe jab tak design ka picture paint na ho jaye —
                        // isliye popup khulte waqt screen ek pal ke liye bhi khali nahi hoti.
                        await Task.WhenAny(tcs.Task, Task.Delay(700));
                    }
                }
                if (gen == _shotGen && _overlayOn)
                {
                    _shotPainted = true;
                    _content.Visible = false;
                }
            }
            catch { }
        }

        // The real Downloads folder (it can be redirected, e.g. to OneDrive).
        // Settings (downloads folder, ask-save, auto-open, lucid, force dark) - settings.json me save
        private sealed class NvSettings
        {
            public string DlDir { get; set; } = "";
            public bool AskSave { get; set; }
            public bool AutoOpen { get; set; }
            public bool Lucid { get; set; }
            public int LucidLevel { get; set; } = 5;
            public bool ForceDark { get; set; }
            public bool EarlyBird { get; set; }
            public bool VpnOn { get; set; }
            public int VpnPlace { get; set; } = -1;
        }

        private NvSettings _settings = new NvSettings();
        private bool _settingsLoaded;

        private string SettingsPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nova", "settings.json");
            }
        }

        private void LoadSettings()
        {
            if (_settingsLoaded) return;
            _settingsLoaded = true;
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var st = JsonSerializer.Deserialize<NvSettings>(File.ReadAllText(SettingsPath));
                    if (st != null) _settings = st;
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(_settings));
            }
            catch { }
        }

        // Lucid mode + force dark: page par halka CSS filter
        private async void ApplyPageLook()
        {
            try
            {
                if (_content.CoreWebView2 == null) return;
                LoadSettings();
                var parts = new List<string>();
                if (_settings.ForceDark) parts.Add("invert(1) hue-rotate(180deg)");
                if (_settings.Lucid) parts.Add("contrast(" + (1.0 + 0.03 * Math.Max(1, _settings.LucidLevel)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ") saturate(" + (1.0 + 0.08 * Math.Max(1, _settings.LucidLevel)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ")");
                string filter = parts.Count > 0 ? string.Join(" ", parts) : "none";
                string js = "(function(){try{document.documentElement.style.filter=" + JsonSerializer.Serialize(filter) + ";}catch(e){}})()";
                await _content.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }

        private string DownloadsDir()
        {
            try
            {
                LoadSettings();
                string cd = (_settings.DlDir ?? "").Trim();
                if (cd.Length > 0)
                {
                    Directory.CreateDirectory(cd);
                    return cd;
                }
            }
            catch { }
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders"))
                {
                    string v = key != null ? key.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") as string : null;
                    if (!string.IsNullOrEmpty(v))
                    {
                        string p = Environment.ExpandEnvironmentVariables(v);
                        if (p.Length > 0)
                        {
                            Directory.CreateDirectory(p);
                            return p;
                        }
                    }
                }
            }
            catch { }
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(d);
            return d;
        }

        // The extension name lives in manifest.json inside the CRX (a zip after a small header).
        private static string CrxName(byte[] bytes)
        {
            try
            {
                int idx = -1;
                int limit = Math.Min(bytes.Length - 4, 8192);
                for (int i = 0; i < limit; i++)
                {
                    if (bytes[i] == 0x50 && bytes[i + 1] == 0x4B && bytes[i + 2] == 0x03 && bytes[i + 3] == 0x04) { idx = i; break; }
                }
                if (idx < 0) return "";
                using (var ms = new MemoryStream(bytes, idx, bytes.Length - idx))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    var entry = zip.GetEntry("manifest.json");
                    if (entry == null) return "";
                    using (var sr = new StreamReader(entry.Open()))
                    {
                        string json = sr.ReadToEnd();
                        var m = Regex.Match(json, "\"name\"\\s*:\\s*\"([^\"]+)\"");
                        if (m.Success)
                        {
                            string nm = m.Groups[1].Value;
                            if (nm.StartsWith("__MSG_")) return "";
                            return nm.Length > 40 ? nm.Substring(0, 40) : nm;
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        private static string CrxIdFromUrl(string url)
        {
            try
            {
                var m = Regex.Match(url ?? "", "([a-p]{32})");
                if (m.Success) return m.Value;
            }
            catch { }
            return "";
        }

        private sealed class ExtInfo
        {
            public string Name = "";
            public string Version = "";
            public string Desc = "";
            public string Icon = "";
            public string Popup = "";
            public List<string> Perms = new List<string>();
        }

        // "__MSG_extName__" -> the real name from _locales/<lang>/messages.json
        private static string ResolveMsg(string dir, string token)
        {
            try
            {
                string key = token.Replace("__MSG_", "").Replace("__", "");
                string[] langs = { "en", "en_US", "en_GB" };
                string json = "";
                foreach (var l in langs)
                {
                    string f = Path.Combine(dir, "_locales", l, "messages.json");
                    if (File.Exists(f)) { json = File.ReadAllText(f); break; }
                }
                if (json.Length == 0)
                {
                    string loc = Path.Combine(dir, "_locales");
                    if (Directory.Exists(loc))
                    {
                        foreach (var d2 in Directory.GetDirectories(loc))
                        {
                            string f = Path.Combine(d2, "messages.json");
                            if (File.Exists(f)) { json = File.ReadAllText(f); break; }
                        }
                    }
                }
                if (json.Length == 0) return "";
                var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\\{[^}]*\"message\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.IgnoreCase);
                if (m.Success) return Regex.Unescape(m.Groups[1].Value);
            }
            catch { }
            return "";
        }

        // Unpack a downloaded CRX (zip after a small header) so we can show its real
        // icon, name, version and popup page.
        private ExtInfo ExtractCrx(string crxPath, string id)
        {
            var info = new ExtInfo();
            byte[] bytes = File.ReadAllBytes(crxPath);
            int idx = -1;
            int limit = Math.Min(bytes.Length - 4, 8192);
            for (int i = 0; i < limit; i++)
            {
                if (bytes[i] == 0x50 && bytes[i + 1] == 0x4B && bytes[i + 2] == 0x03 && bytes[i + 3] == 0x04) { idx = i; break; }
            }
            if (idx < 0) return info;
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nova", "ext");
            string dir = Path.Combine(root, string.IsNullOrEmpty(id) ? "unknown" : id);
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            Directory.CreateDirectory(dir);
            string manifest = "";
            using (var ms = new MemoryStream(bytes, idx, bytes.Length - idx))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                foreach (var e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name)) continue;
                    string rel = e.FullName.Replace('\\', '/').TrimStart('/');
                    if (rel.Contains("..")) continue;
                    string full = Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar));
                    string fd = Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(fd)) Directory.CreateDirectory(fd);
                    try { e.ExtractToFile(full, true); } catch { }
                }
                var man = zip.GetEntry("manifest.json");
                if (man != null)
                {
                    using (var sr = new StreamReader(man.Open())) manifest = sr.ReadToEnd();
                }
            }
            if (manifest.Length == 0) return info;
            Func<string, string> grab = (key) =>
            {
                var m = Regex.Match(manifest, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"");
                return m.Success ? m.Groups[1].Value : "";
            };
            info.Name = grab("name");
            if (info.Name.StartsWith("__MSG_")) info.Name = ResolveMsg(dir, info.Name);
            info.Version = grab("version");
            info.Desc = grab("description");
            if (info.Desc.StartsWith("__MSG_")) info.Desc = ResolveMsg(dir, info.Desc);
            info.Popup = grab("default_popup");
            // permissions: the "permissions" array
            var pm = Regex.Match(manifest, "\"permissions\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (pm.Success)
            {
                foreach (Match p in Regex.Matches(pm.Groups[1].Value, "\"([^\"]+)\""))
                    info.Perms.Add(p.Groups[1].Value);
            }
            // biggest icon -> data URL
            try
            {
                var im = Regex.Match(manifest, "\"icons\"\\s*:\\s*\\{([^}]*)\\}");
                string iconRel = "";
                int best = 0;
                if (im.Success)
                {
                    foreach (Match p in Regex.Matches(im.Groups[1].Value, "\"(\\d+)\"\\s*:\\s*\"([^\"]+)\""))
                    {
                        int sz = int.Parse(p.Groups[1].Value);
                        if (sz >= best) { best = sz; iconRel = p.Groups[2].Value; }
                    }
                }
                if (iconRel.Length > 0)
                {
                    string ip = Path.Combine(dir, iconRel.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(ip))
                    {
                        string mime = ip.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ? "image/svg+xml" : "image/png";
                        info.Icon = "data:" + mime + ";base64," + Convert.ToBase64String(File.ReadAllBytes(ip));
                    }
                }
            }
            catch { }
            return info;
        }

        // Chrome Web Store extension download. The old "response=redirect" endpoint now
        // mostly answers 204/HTML, so ask the update service for XML (response=update_2)
        // and fetch the package from the codebase URL it returns.
        private async Task DownloadCrxAsync(string id, string url)
        {
            bool ok = false;
            string path = "";
            string err = "";
            string crxName = "";
            ExtInfo exInfo = null;
            try
            {
                if (id.Length == 0) id = CrxIdFromUrl(url);
                try
                {
                    if (_chrome.CoreWebView2 != null)
                        _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "crxStart", id }));
                }
                catch { }
                string dir = DownloadsDir();
                using (var http = new HttpClient())
                {
                    // Extensions can be big (AdBlock is ~85 MB): no short timeout, stream to disk.
                    http.Timeout = TimeSpan.FromMinutes(10);
                    http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
                    http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
                    string fileUrl = "";
                    string noupdate = "";
                    // 1) update service XML: response=update_2 answers with the real codebase URL
                    if (id.Length > 0)
                    {
                        try
                        {
                            string xmlUrl = "https://clients2.google.com/service/update2/crx?response=update_2&prodversion=131.0.0.0&acceptformat=crx3&x=id%3D" + id + "%26uc";
                            string xml = await http.GetStringAsync(xmlUrl);
                            var m = Regex.Match(xml ?? "", "codebase=\"([^\"]+)\"");
                            if (m.Success) fileUrl = m.Groups[1].Value.Replace("&amp;", "&");
                            else if ((xml ?? "").IndexOf("noupdate", StringComparison.OrdinalIgnoreCase) >= 0) noupdate = "noupdate";
                        }
                        catch { }
                    }
                    // 2) fallback: the old redirect endpoint, which answers with a link page
                    if (fileUrl.Length == 0 && id.Length > 0)
                    {
                        try
                        {
                            string redUrl = "https://clients2.google.com/service/update2/crx?response=redirect&prodversion=131.0.0.0&acceptformat=crx3&x=id%3D" + id + "%26uc";
                            string page = await http.GetStringAsync(redUrl);
                            var m = Regex.Match(page ?? "", "href=\"([^\"]+)\"");
                            if (m.Success) fileUrl = m.Groups[1].Value.Replace("&amp;", "&");
                        }
                        catch { }
                    }
                    if (fileUrl.Length == 0 && url.Length > 0) fileUrl = url;
                    if (fileUrl.Length > 0)
                    {
                        try
                        {
                            using (var res = await http.GetAsync(fileUrl, HttpCompletionOption.ResponseHeadersRead))
                            {
                            if (!res.IsSuccessStatusCode)
                            {
                                err = "Store " + (int)res.StatusCode;
                            }
                            else
                            {
                                long total = res.Content.Headers.ContentLength ?? -1;
                                string tmp = Path.Combine(dir, "extension-" + (id.Length > 0 ? id : "nova") + ".crx.part");
                                long got = 0;
                                var lastTick = DateTime.UtcNow;
                                using (var fs = File.Create(tmp))
                                using (var stream = await res.Content.ReadAsStreamAsync())
                                {
                                    byte[] buf = new byte[65536];
                                    int n;
                                    while ((n = await stream.ReadAsync(buf, 0, buf.Length)) > 0)
                                    {
                                        fs.Write(buf, 0, n);
                                        got += n;
                                        if ((DateTime.UtcNow - lastTick).TotalMilliseconds > 400)
                                        {
                                            lastTick = DateTime.UtcNow;
                                            int pct = total > 0 ? (int)(got * 100 / total) : 0;
                                            try
                                            {
                                                if (_chrome.CoreWebView2 != null)
                                                    _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "crxProgress", id, pct, got, total }));
                                            }
                                            catch { }
                                        }
                                    }
                                }
                                if (got > 1000)
                                {
                                    string nm = got <= 40L * 1024 * 1024 ? CrxName(File.ReadAllBytes(tmp)) : "";
                                    string safe = string.Concat(nm.Split(Path.GetInvalidFileNameChars()));
                                    if (string.IsNullOrWhiteSpace(safe)) safe = "extension-" + (id.Length > 0 ? id : "nova");
                                    path = Path.Combine(dir, safe + ".crx");
                                    if (File.Exists(path)) File.Delete(path);
                                    File.Move(tmp, path);
                                    crxName = nm.Length > 0 ? nm : safe;
                                    ok = true;
                                    // unpack it so the real icon, name, version and popup can be shown
                                    try { exInfo = ExtractCrx(path, id); } catch { }
                                }
                                else
                                {
                                    try { File.Delete(tmp); } catch { }
                                    err = "The store returned an empty file";
                                }
                            }
                            }
                        }
                        catch (Exception hex)
                        {
                            err = hex.Message;
                        }
                        if (!ok && fileUrl.Length > 0)
                        {
                            // HttpClient could not get it: let the browser's own stack try.
                            try
                            {
                                if (_side.CoreWebView2 != null)
                                {
                                    _side.CoreWebView2.Navigate(fileUrl);
                                    return; // the side DownloadStarting handler posts crxResult
                                }
                            }
                            catch { }
                        }
                    }
                    else err = noupdate == "noupdate"
                        ? "Ye extension store se seedha download nahi hota (sirf Chrome me install hota hai)"
                        : "This extension is not available from the store";
                }
            }
            catch (Exception ex) { err = ex.Message; }
            try
            {
                if (_chrome.CoreWebView2 != null)
                    _chrome.CoreWebView2.PostWebMessageAsJson(
                        JsonSerializer.Serialize(new
                        {
                            type = "crxResult", ok, id, path, err,
                            name = (exInfo != null && exInfo.Name.Length > 0) ? exInfo.Name : crxName,
                            version = exInfo != null ? exInfo.Version : "",
                            desc = exInfo != null ? exInfo.Desc : "",
                            icon = exInfo != null ? exInfo.Icon : "",
                            popup = exInfo != null ? exInfo.Popup : "",
                            perms = exInfo != null ? exInfo.Perms : new List<string>(),
                        }));
            }
            catch { }
        }

        // Sidebar apps: a real WebView2 laid over the sidebar panel, so the app (WhatsApp
        // Web, Instagram, YouTube...) runs as the real site instead of a blocked iframe.
        private void ShowSideApp(string url, int x, int y, int w, int h)
        {
            try
            {
                if (url.Length == 0 || w < 8 || h < 8)
                {
                    _side.Visible = false;
                    _sideUrl = "";
                    return;
                }
                if (_side.CoreWebView2 == null) return;
                if (_sideUrl != url)
                {
                    _sideUrl = url;
                    _side.CoreWebView2.Navigate(url);
                }
                _side.Bounds = new Rectangle(x, y, w, h);
                if (!_side.Visible) _side.Visible = true;
                _side.BringToFront();
            }
            catch { }
        }

        private const string MediaScanScript = @"(function(){
  var out = [], seen = {};
  function add(u, kind, name){
    if(!u) return;
    if(u.indexOf('data:') === 0) return;
    if(seen[u]) return;
    seen[u] = 1;
    out.push({ url: u, kind: kind, name: name || '' });
  }
  function kindOf(u){
    return /\.(mp3|wav|m4a|aac|ogg|oga|flac|opus)(\?|$)/i.test(u) ? 'audio' : 'video';
  }
  document.querySelectorAll('video').forEach(function(v){
    add(v.currentSrc || v.src, 'video', v.getAttribute('title') || '');
    v.querySelectorAll('source').forEach(function(s){ add(s.src, 'video', ''); });
  });
  document.querySelectorAll('audio').forEach(function(a){
    add(a.currentSrc || a.src, 'audio', a.getAttribute('title') || '');
    a.querySelectorAll('source').forEach(function(s){ add(s.src, 'audio', ''); });
  });
  try {
    performance.getEntriesByType('resource').forEach(function(e){
      var u = e.name;
      if (/\.(mp4|webm|m3u8|mpd|mov|mkv|ts|mp3|wav|m4a|aac|ogg|flac|opus)(\?|$)/i.test(u)) add(u, kindOf(u), '');
    });
  } catch (e) {}
  return JSON.stringify(out.slice(0, 40));
})()";

        private async Task ScanMediaAsync()
        {
            string json = "[]";
            try
            {
                if (_content.CoreWebView2 != null)
                {
                    string r = await _content.CoreWebView2.ExecuteScriptAsync(MediaScanScript);
                    string inner = JsonSerializer.Deserialize<string>(r);
                    if (!string.IsNullOrEmpty(inner) && inner.TrimStart().StartsWith("[")) json = inner;
                }
            }
            catch { }
            try
            {
                if (_chrome.CoreWebView2 != null)
                    _chrome.CoreWebView2.PostWebMessageAsJson("{\"type\":\"mediaList\",\"items\":" + json + "}");
            }
            catch { }
        }

        private async Task DownloadMediaAsync(string url, string name)
        {
            bool ok = false;
            string path = "";
            string saved = "";
            string err = "";
            try
            {
                string dir = DownloadsDir();
                string clean = name;
                try { clean = Path.GetFileName(clean); } catch { }
                if (string.IsNullOrWhiteSpace(clean)) clean = "media";
                clean = string.Concat(clean.Split(Path.GetInvalidFileNameChars()));
                if (clean.Length == 0) clean = "media";
                saved = clean;

                byte[] bytes = null;
                if (url.StartsWith("blob:") || url.StartsWith("data:"))
                {
                    // Blob URLs only exist inside the page: let the page read it back.
                    bytes = await FetchInPageAsync(url);
                }
                else
                {
                    try
                    {
                        using (var http = new HttpClient())
                        {
                            http.Timeout = TimeSpan.FromSeconds(180);
                            http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", CleanUserAgent);
                            http.DefaultRequestHeaders.TryAddWithoutValidation("Referer", _content.CoreWebView2 != null ? (_content.CoreWebView2.Source ?? "") : "");
                            bytes = await http.GetByteArrayAsync(url);
                        }
                    }
                    catch { bytes = null; }
                    // Video URLs (googlevideo, CDNs) often refuse a bare request; let the page
                    // fetch it with its own cookies and origin as a second try.
                    if (bytes == null || bytes.Length < 1000) bytes = await FetchInPageAsync(url);
                }
                if (bytes != null && bytes.Length > 0)
                {
                    path = Path.Combine(dir, saved);
                    File.WriteAllBytes(path, bytes);
                    ok = true;
                }
            }
            catch (Exception ex) { err = ex.Message; }
            try
            {
                if (_chrome.CoreWebView2 != null)
                    _chrome.CoreWebView2.PostWebMessageAsJson(
                        JsonSerializer.Serialize(new { type = "mediaSaved", ok, name = saved, path, err }));
            }
            catch { }
        }

        // Read a media URL through the page itself (cookies, referer, blob URLs).
        private async Task<byte[]> FetchInPageAsync(string url)
        {
            try
            {
                if (_content.CoreWebView2 == null) return null;
                string js = "(function(){return fetch(" + JsonSerializer.Serialize(url) + ").then(function(r){if(!r.ok)return '';return r.blob()}).then(function(b){if(!b)return '';return new Promise(function(res){var fr=new FileReader();fr.onload=function(){res(String(fr.result))};fr.onerror=function(){res('')};fr.readAsDataURL(b)})}).catch(function(){return ''})})()";
                string r = await _content.CoreWebView2.ExecuteScriptAsync(js);
                string data = JsonSerializer.Deserialize<string>(r) ?? "";
                int comma = data.IndexOf(',');
                if (comma <= 0) return null;
                return Convert.FromBase64String(data.Substring(comma + 1));
            }
            catch { return null; }
        }

        // Actions behind the page context menu (Chrome-style).
        private void RunMenuAction(string act)
        {
            try
            {
                switch (act)
                {
                    case "back":
                        if (_content.CoreWebView2 != null && _content.CoreWebView2.CanGoBack) _content.CoreWebView2.GoBack();
                        break;
                    case "forward":
                        if (_content.CoreWebView2 != null && _content.CoreWebView2.CanGoForward) _content.CoreWebView2.GoForward();
                        break;
                    case "reload":
                        if (_content.CoreWebView2 != null) _content.CoreWebView2.Reload();
                        break;
                    case "fullscreen":
                        ToggleFullscreen();
                        break;
                    case "saveAs":
                        _ = SavePageHtmlAsync();
                        break;
                    case "savePdf":
                        _ = SavePagePdfAsync();
                        break;
                    case "print":
                        try { _content.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.System); }
                        catch { PostChrome(new { type = "toast", text = "Print is not available in this WebView2 version" }); }
                        break;
                    case "translate":
                        {
                            string u = "";
                            try { u = _content.CoreWebView2.Source ?? ""; } catch { }
                            if (u.Length > 0) ShowPage("https://translate.google.com/translate?sl=auto&tl=en&u=" + Uri.EscapeDataString(u));
                            break;
                        }
                    case "source":
                        _ = ShowPageSourceAsync();
                        break;
                    case "inspect":
                        try { _content.CoreWebView2.OpenDevToolsWindow(); }
                        catch { PostChrome(new { type = "toast", text = "DevTools is not available" }); }
                        break;
                    case "cast":
                        PostChrome(new { type = "toast", text = "Cast is not available in Nova yet" });
                        break;
                }
            }
            catch { }
        }

        private void ToggleFullscreen()
        {
            try
            {
                if (!_full)
                {
                    _restoreBounds = Bounds;
                    FormBorderStyle = FormBorderStyle.None;
                    Bounds = Screen.FromControl(this).Bounds;
                    _full = true;
                }
                else
                {
                    Bounds = _restoreBounds;
                    _full = false;
                }
            }
            catch { }
        }

        private async Task SavePageHtmlAsync()
        {
            try
            {
                string html = await _content.CoreWebView2.ExecuteScriptAsync("document.documentElement.outerHTML");
                html = JsonSerializer.Deserialize<string>(html) ?? "";
                string url = _content.CoreWebView2.Source ?? "page";
                string name = "page-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".html";
                string path = Path.Combine(DownloadsDir(), name);
                File.WriteAllText(path, "<!doctype html>\n<!-- saved from " + url + " -->\n" + html, System.Text.Encoding.UTF8);
                PostChrome(new { type = "toast", text = "Saved: " + name });
            }
            catch { }
        }

        private async Task SavePagePdfAsync()
        {
            try
            {
                string name = "page-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".pdf";
                string path = Path.Combine(DownloadsDir(), name);
                bool done = await _content.CoreWebView2.PrintToPdfAsync(path, null);
                PostChrome(new { type = "toast", text = done ? "Saved: " + name : "PDF save failed" });
            }
            catch { PostChrome(new { type = "toast", text = "PDF save failed" }); }
        }

        private async Task ShowPageSourceAsync()
        {
            try
            {
                string html = await _content.CoreWebView2.ExecuteScriptAsync("document.documentElement.outerHTML");
                html = JsonSerializer.Deserialize<string>(html) ?? "";
                string tmp = Path.Combine(Path.GetTempPath(), "nova-source.html");
                File.WriteAllText(tmp, "<pre style=\"white-space:pre-wrap;word-break:break-word;font:13px/1.5 Consolas,monospace\">" + System.Net.WebUtility.HtmlEncode(html) + "</pre>", System.Text.Encoding.UTF8);
                ShowPage(new Uri(tmp).AbsoluteUri);
            }
            catch { }
        }

        private void PostChrome(object o)
        {
            try { if (_chrome.CoreWebView2 != null) _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(o)); }
            catch { }
        }

        private static string Trunc(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= n ? s : s.Substring(0, n) + "…";
        }

        private string AiConfigPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nova", "ai.json");
            }
        }

        private const string DefaultAiModel = "@cf/zai-org/glm-4.7-flash";

        private static bool IsDeadModel(string model)
        {
            if (string.IsNullOrWhiteSpace(model)) return true;
            string m = model.Trim().ToLowerInvariant();
            return m == "@cf/meta/llama-3.1-8b-instruct"
                || m == "@cf/meta/llama-3.1-8b-instruct-fp8"
                || m == "@cf/meta/llama-3.2-1b-instruct"
                || m == "@cf/qwen/qwq-32b"
                || m == "@cf/qwen/qwen3-30b-a3b-fp8"
                || m == "@cf/meta-llama/llama-2-7b-chat-hf-lora";
        }

        private void LoadAiConfig()
        {
            try
            {
                if (!File.Exists(AiConfigPath)) return;
                using (var doc = JsonDocument.Parse(File.ReadAllText(AiConfigPath)))
                {
                    var r = doc.RootElement;
                    if (r.TryGetProperty("account", out var a) && a.ValueKind == JsonValueKind.String) _aiAccount = a.GetString() ?? "";
                    if (r.TryGetProperty("token", out var t) && t.ValueKind == JsonValueKind.String) _aiToken = t.GetString() ?? "";
                    if (r.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String && (m.GetString() ?? "").Length > 0) _aiModel = m.GetString();
                }
                // Models Cloudflare has retired (they answer HTTP 410): move to the new default.
                if (IsDeadModel(_aiModel))
                {
                    _aiModel = DefaultAiModel;
                    SaveAiConfig();
                }
            }
            catch { }
        }

        private void SaveAiConfig()
        {
            try
            {
                string dir = Path.GetDirectoryName(AiConfigPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(AiConfigPath, JsonSerializer.Serialize(new { account = _aiAccount, token = _aiToken, model = _aiModel }));
            }
            catch { }
        }

        // Small round-trip to check the saved Account ID + token before chatting.
        private async Task AiTestAsync(string id)
        {
            try
            {
                if (_aiAccount.Length == 0 || _aiToken.Length == 0)
                {
                    PostChrome(new { type = "aiTest", id, ok = false, err = "Account ID ya API token set nahi hai." });
                    return;
                }
                string url = "https://api.cloudflare.com/client/v4/accounts/" + _aiAccount + "/ai/v1/chat/completions";
                string body = "{\"model\":" + JsonSerializer.Serialize(_aiModel) + ",\"messages\":[{\"role\":\"user\",\"content\":\"hi\"}],\"max_tokens\":5}";
                using (var http = new HttpClient())
                {
                    http.Timeout = TimeSpan.FromSeconds(45);
                    using (var req = new HttpRequestMessage(HttpMethod.Post, url))
                    {
                        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + _aiToken);
                        req.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
                        using (var res = await http.SendAsync(req))
                        {
                            string text = await res.Content.ReadAsStringAsync();
                            if (!res.IsSuccessStatusCode)
                            {
                                int sc = (int)res.StatusCode;
                                string hint = sc == 401 || sc == 403
                                    ? "401 — token galat ya Workers AI permission nahi (API token me permission: Account > Workers AI > Edit)."
                                    : (sc == 404 ? "404 — Account ID galat hai."
                                    : (sc == 410 ? "410 — ye model band ho gaya hai, settings me @cf/zai-org/glm-4.7-flash daalo."
                                    : "Cloudflare " + sc + ": " + Trunc(text, 200)));
                                PostChrome(new { type = "aiTest", id, ok = false, err = hint });
                                return;
                            }
                            PostChrome(new { type = "aiTest", id, ok = true, err = "", model = _aiModel });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                PostChrome(new { type = "aiTest", id, ok = false, err = ex.Message });
            }
        }

        // Cloudflare Workers AI, OpenAI-compatible chat completions endpoint.
        private async Task AiAskAsync(string id, string messagesJson, string toolsJson)
        {
            try
            {
                if (_aiAccount.Length == 0 || _aiToken.Length == 0)
                {
                    PostChrome(new { type = "aiAnswer", id, ok = false, err = "Cloudflare account ID aur API token Crawl AI ki settings me daalna hoga." });
                    return;
                }
                string url = "https://api.cloudflare.com/client/v4/accounts/" + _aiAccount + "/ai/v1/chat/completions";
                string body = "{\"model\":" + JsonSerializer.Serialize(_aiModel) + ",\"messages\":" + messagesJson
                    + (toolsJson.Length > 2 ? ",\"tools\":" + toolsJson : "") + "}";
                using (var http = new HttpClient())
                {
                    http.Timeout = TimeSpan.FromSeconds(90);
                    using (var req = new HttpRequestMessage(HttpMethod.Post, url))
                    {
                        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + _aiToken);
                        req.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
                        using (var res = await http.SendAsync(req))
                        {
                            string text = await res.Content.ReadAsStringAsync();
                            if (!res.IsSuccessStatusCode)
                            {
                                int sc = (int)res.StatusCode;
                                string hint = sc == 401 || sc == 403
                                    ? "Token galat hai ya usme Workers AI permission nahi hai. Cloudflare me API token banao: permission = Account > Workers AI > Edit (ya Read), aur wahi Account ID daalo jiska token hai."
                                    : (sc == 404 ? "Account ID galat lag raha hai (404)."
                                    : (sc == 410 ? "Ye model Cloudflare ne band kar diya hai (410). Settings me model badlo: @cf/zai-org/glm-4.7-flash"
                                    : "Cloudflare " + sc + ": " + Trunc(text, 200)));
                                PostChrome(new { type = "aiAnswer", id, ok = false, err = hint });
                                return;
                            }
                            using (var doc = JsonDocument.Parse(text))
                            {
                                var msg = doc.RootElement.GetProperty("choices")[0].GetProperty("message");
                                string content = msg.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String ? (c.GetString() ?? "") : "";
                                string tc = "[]";
                                if (msg.TryGetProperty("tool_calls", out var tcEl) && tcEl.ValueKind == JsonValueKind.Array) tc = tcEl.GetRawText();
                                _chrome.CoreWebView2.PostWebMessageAsJson(
                                    "{\"type\":\"aiAnswer\",\"id\":" + JsonSerializer.Serialize(id) + ",\"ok\":true,\"content\":" + JsonSerializer.Serialize(content) + ",\"toolCalls\":" + tc + "}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                PostChrome(new { type = "aiAnswer", id, ok = false, err = ex.Message });
            }
        }

        // Crawl Search: DuckDuckGo results ke page se uski branding hata kar apna logo aur naam.
        private const string CrawlBrandJs = """
(function(){
  if (window.__nvCrawlBrand) return 'skip';
  window.__nvCrawlBrand = 1;
  var LOGO = 'data:image/svg+xml;utf8,' + encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><rect width="24" height="24" rx="6" fill="#0ea5e9"/><path d="M5 14c2.2-4.6 4.4-4.6 6.6 0s4.4 4.6 6.6 0" fill="none" stroke="#fff" stroke-width="2.2" stroke-linecap="round"/></svg>');
  var css = [
    '[data-testid="logo_homepage_link"]','[data-testid="logo"]','[data-testid="duckduckgo-logo"]','.logo','.logo-wrap','#logo','#logo_homepage','.header__logo','.site-wrapper--header .logo',
    'a[aria-label*="DuckDuckGo" i]','img[alt*="DuckDuckGo" i]','[class*="logo" i]','[id*="logo" i]',
    '[data-testid="set-as-default"]','[data-testid="duckbar"] a[href*="duckduckgo.com"]'
  ].join(',') + '{display:none !important;}';
  var st = document.createElement('style');
  st.textContent = css;
  (document.head || document.documentElement).appendChild(st);
  function brand(){
    if (!document.body || document.getElementById('nv-crawl-brand')) return;
    var d = document.createElement('div');
    d.id = 'nv-crawl-brand';
    d.innerHTML = '<img src="' + LOGO + '" width="22" height="22" alt=""><span>Crawl Search</span>';
    d.style.cssText = 'position:fixed;left:14px;top:10px;z-index:2147483647;display:inline-flex;align-items:center;gap:8px;padding:5px 10px;border-radius:10px;background:#fff;box-shadow:0 2px 10px rgba(0,0,0,.14);font:600 17px/1 "Segoe UI",system-ui,sans-serif;color:#0f172a;pointer-events:none';
    document.body.appendChild(d);
  }
  function scrub(){
    try { document.title = document.title.replace(/DuckDuckGo/gi, 'Crawl Search'); } catch(e){}
    try {
      var l = document.querySelector('link[rel~="icon"]');
      if (l && l.href.indexOf('data:image') !== 0) { l.href = LOGO; }
    } catch(e){}
    brand();
  }
  scrub();
  // DuckDuckGo ka page baad me bhi render hota hai: har change pe dobara hatao
  try { new MutationObserver(scrub).observe(document.documentElement, { childList: true, subtree: true }); } catch(e){}
  setInterval(scrub, 1500);
  return 'ok';
})()
""";

        // Ad blocker: CDP se ad/tracker requests block + cosmetic CSS se ad boxes hide.
        private static readonly string[] AdPatterns = new[]
        {
            "*doubleclick.net*", "*googlesyndication.com*", "*googleadservices.com*", "*adservice.google.com*",
            "*pagead2.googlesyndication.com*", "*ads.youtube.com*", "*youtube.com/pagead*", "*youtube.com/api/stats/ads*",
            "*youtube.com/get_midroll_info*", "*ads.google.com*",
            "*adnxs.com*", "*adnxs-simple.com*", "*taboola.com*", "*outbrain.com*", "*criteo.com*", "*criteo.net*", "*pubmatic.com*",
            "*mgid.com*", "*zemanta.com*", "*smaato.net*", "*adcolony.com*", "*unityads.unity3d.com*",
            "*rubiconproject.com*", "*amazon-adsystem.com*",
            "*adsafeprotected.com*", "*moatads.com*", "*adsrvr.org*", "*advertising.com*", "*adform.net*",
            "*bat.bing.com*", "*ads.bing.com*", "*bing.com/ads*", "*ads.yahoo.com*",
            "*adroll.com*", "*smartadserver.com*", "*yieldmo.com*", "*casalemedia.com*", "*openx.net*",
            "*33across.com*", "*sharethrough.com*", "*teads.tv*", "*spotxchange.com*", "*2mdn.net*",
            "*ad-delivery.net*", "*adsterra*", "*propellerads*", "*popads.net*", "*revcontent.com*",
            "*adpushup.com*", "*ezoic.net*", "*mediavine.com*", "*sovrn.com*", "*lijit.com*", "*gumgum.com*",
            "*triplelift.com*", "*indexww.com*", "*districtm.io*", "*doubleverify.com*", "*iasds01.com*",
        };

        private static readonly string[] TrackerPatterns = new[]
        {
            "*google-analytics.com*", "*googletagmanager.com*", "*scorecardresearch.com*", "*quantserve.com*",
            "*clarity.ms*", "*hotjar.com*", "*mixpanel.com*", "*segment.io*", "*segment.com*", "*amplitude.com*",
            "*facebook.com/tr*", "*facebook.net/tr*", "*fbevents.js*", "*analytics.twitter.com*", "*t.co/i*", "*branch.io*",
            "*fullstory.com*", "*mouseflow.com*", "*crazyegg.com*", "*newrelic.com*", "*nr-data.net*",
            "*sentry.io*", "*bugsnag.com*", "*datadoghq.com*", "*adobedtm.com*", "*demdex.net*",
            "*omtrdc.net*", "*krxd.net*", "*bluekai.com*", "*exelator.com*", "*mathtag.com*", "*rlcdn.com*",
            "*crwdcntrl.net*", "*pippio.com*", "*contextweb.com*", "*agkn.com*", "*liadm.com*",
            "*mc.yandex.ru*", "*statcounter.com*", "*histats.com*", "*getclicky.com*", "*cloudflareinsights.com*",
        };

        // Location spoof: asli GPS kabhi nahi. Har launch pe kisi DOOSRE desh ka random
        // shehar chuna jaata hai (India kabhi nahi, kyunki user wahin se chala raha hai).
        private static readonly (string City, double Lat, double Lng, string Tz)[] GeoPlaces = new[]
        {
            ("New York, USA", 40.7128, -74.0060, "America/New_York"),
            ("London, UK", 51.5074, -0.1278, "Europe/London"),
            ("Tokyo, Japan", 35.6762, 139.6503, "Asia/Tokyo"),
            ("Sydney, Australia", -33.8688, 151.2093, "Australia/Sydney"),
            ("Berlin, Germany", 52.5200, 13.4050, "Europe/Berlin"),
            ("Paris, France", 48.8566, 2.3522, "Europe/Paris"),
            ("Toronto, Canada", 43.6532, -79.3832, "America/Toronto"),
            ("Sao Paulo, Brazil", -23.5505, -46.6333, "America/Sao_Paulo"),
            ("Moscow, Russia", 55.7558, 37.6173, "Europe/Moscow"),
            ("Singapore", 1.3521, 103.8198, "Asia/Singapore"),
            ("Seoul, South Korea", 37.5665, 126.9780, "Asia/Seoul"),
            ("Mexico City, Mexico", 19.4326, -99.1332, "America/Mexico_City"),
            ("Cape Town, South Africa", -33.9249, 18.4241, "Africa/Johannesburg"),
            ("Amsterdam, Netherlands", 52.3676, 4.9041, "Europe/Amsterdam"),
            ("Madrid, Spain", 40.4168, -3.7038, "Europe/Madrid"),
            ("Rome, Italy", 41.9028, 12.4964, "Europe/Rome"),
            ("Istanbul, Turkey", 41.0082, 28.9784, "Europe/Istanbul"),
            ("Dubai, UAE", 25.2048, 55.2708, "Asia/Dubai"),
            ("Bangkok, Thailand", 13.7563, 100.5018, "Asia/Bangkok"),
            ("Jakarta, Indonesia", -6.2088, 106.8456, "Asia/Jakarta"),
            ("Warsaw, Poland", 52.2297, 21.0122, "Europe/Warsaw"),
            ("Stockholm, Sweden", 59.3293, 18.0686, "Europe/Stockholm"),
            ("Buenos Aires, Argentina", -34.6037, -58.3816, "America/Argentina/Buenos_Aires"),
            ("Auckland, New Zealand", -36.8485, 174.7633, "Pacific/Auckland"),
            ("Cairo, Egypt", 30.0444, 31.2357, "Africa/Cairo"),
            ("Lagos, Nigeria", 6.5244, 3.3792, "Africa/Lagos"),
            ("Santiago, Chile", -33.4489, -70.6693, "America/Santiago"),
            ("Kuala Lumpur, Malaysia", 3.1390, 101.6869, "Asia/Kuala_Lumpur"),
            ("Lisbon, Portugal", 38.7223, -9.1393, "Europe/Lisbon"),
            ("Athens, Greece", 37.9838, 23.7275, "Europe/Athens"),
        };

        private double _geoLat = 40.7128;
        private double _geoLng = -74.0060;
        private string _geoTz = "America/New_York";
        private bool _geoPicked;

        private void PickGeo()
        {
            if (_geoPicked) return;
            _geoPicked = true;
            try
            {
                var p = GeoPlaces[new Random(Guid.NewGuid().GetHashCode()).Next(GeoPlaces.Length)];
                _geoLat = p.Lat;
                _geoLng = p.Lng;
                _geoTz = p.Tz;
            }
            catch { }
        }

        private const string GeoOverrideJsTemplate = """
(function(){
  if (window.__nvGeo) return 'skip';
  window.__nvGeo = 1;
  var c = { latitude: __LAT__, longitude: __LNG__, accuracy: 5000, altitude: null, altitudeAccuracy: null, heading: null, speed: null };
  function pos(){ return { coords: c, timestamp: Date.now() }; }
  try {
    if (navigator.geolocation) {
      navigator.geolocation.getCurrentPosition = function(ok){ setTimeout(function(){ try { ok(pos()); } catch(e){} }, 40); };
      navigator.geolocation.watchPosition = function(ok){ setTimeout(function(){ try { ok(pos()); } catch(e){} }, 40); return 1; };
      navigator.geolocation.clearWatch = function(){};
    }
  } catch(e){}
  return 'ok';
})()
""";

        private string GeoOverrideJs()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return GeoOverrideJsTemplate
                .Replace("__LAT__", _geoLat.ToString(ci))
                .Replace("__LNG__", _geoLng.ToString(ci));
        }

        private const string AdCosmeticJs = """
(function(){
  if (window.__nvAdBlock) return 'skip';
  window.__nvAdBlock = 1;
  var css = [
    '.adsbygoogle', 'ins.adsbygoogle', '[id^="google_ads"]', '[id*="google_ads_iframe"]', '[data-ad]', '[data-ad-slot]',
    'iframe[src*="doubleclick"]', 'iframe[src*="googlesyndication"]', 'iframe[src*="adservice"]', 'iframe[src*="amazon-adsystem"]',
    'div[data-text-ad]', '[aria-label="Ads"]', '[aria-label="Advertisement"]',
    '[class*="ad-banner"]', '[id*="ad-banner"]', '[class*="ad-slot"]', '[id*="ad-slot"]', '[class*="advert"]', '[id*="advert"]',
    '[class*="sponsored"]', '[data-testid*="ad-"]', '[class*="ad-container"]', '[id*="ad-container"]',
    'div[class*="adsbygoogle"]', '.ytp-ad-module', '.video-ads', '#player-ads', '#masthead-ad'
  ].join(',') + '{display:none !important;}';
  var st = document.createElement('style');
  st.id = 'nv-adblock-style';
  st.textContent = css;
  (document.head || document.documentElement).appendChild(st);
  function sweep(){
    try {
      document.querySelectorAll('iframe[src*="doubleclick"],iframe[src*="googlesyndication"],iframe[src*="adservice"],ins.adsbygoogle').forEach(function(e){ e.remove(); });
    } catch(e){}
  }
  sweep();
  try { new MutationObserver(sweep).observe(document.documentElement, { childList: true, subtree: true }); } catch(e){}
  return 'ok';
})()
""";

        private static bool MatchesAny(string url, string[] patterns)
        {
            if (string.IsNullOrEmpty(url)) return false;
            foreach (var pat in patterns)
            {
                // saare '*' hata kar substring se match karo (pehle sirf kinare ka '*' hat ta tha,
                // isliye "*facebook.com*tr*" jaisa pattern kabhi match nahi karta tha)
                string core = pat.Replace("*", "");
                if (core.Length > 0 && url.IndexOf(core, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private static bool IsAdUrl(string url) { return MatchesAny(url, AdPatterns); }

        private static bool IsTrackerUrl(string url) { return MatchesAny(url, TrackerPatterns); }

        // WebView2 ka apna request hook: yahi asli blocking karta hai.
        // (CDP ka Network.setBlockedURLs WebView2 me chup-chaap kuch nahi karta — isliye ye raasta.)
        private void OnWebResourceRequested(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            try
            {
                string url = e.Request.Uri ?? "";
                bool isTracker = IsTrackerUrl(url);
                bool isAd = !isTracker && IsAdUrl(url);
                if (!isAd && !isTracker) return;
                if (isTracker && !_blockTrackers) return;
                if (isAd && !_blockAds) return;
                string docUrl = _content.CoreWebView2 != null ? (_content.CoreWebView2.Source ?? "") : "";
                try { if (e.Request.Headers.Contains("Referer")) docUrl = e.Request.Headers.GetHeader("Referer"); } catch { }
                CountBlocked(isTracker, url, docUrl);
                e.Response = _content.CoreWebView2.Environment.CreateWebResourceResponse(null, 403, "Blocked", "");
            }
            catch { }
        }

        // Kis company ka tracker/ad hai (DuckDuckGo ke Summary jaisa) — domain se pata karte hain.
        private static readonly (string Key, string Name)[] CompanyMap = new[]
        {
            ("doubleclick.net", "Google"), ("googlesyndication.com", "Google"), ("googleadservices.com", "Google"),
            ("adservice.google.com", "Google"), ("google-analytics.com", "Google"), ("googletagmanager.com", "Google"),
            ("ads.google.com", "Google"), ("ads.youtube.com", "Google"), ("youtube.com/pagead", "Google"),
            ("youtube.com/api/stats/ads", "Google"), ("youtube.com/get_midroll_info", "Google"), ("2mdn.net", "Google"),
            ("clarity.ms", "Microsoft"), ("bat.bing.com", "Microsoft"), ("ads.bing.com", "Microsoft"), ("bing.com/ads", "Microsoft"),
            ("cloudflareinsights.com", "Cloudflare"),
            ("hotjar.com", "Hotjar"), ("mixpanel.com", "Mixpanel"), ("segment.io", "Twilio Segment"), ("segment.com", "Twilio Segment"),
            ("amplitude.com", "Amplitude"), ("facebook.com/tr", "Meta"), ("facebook.net/tr", "Meta"), ("fbevents.js", "Meta"),
            ("analytics.twitter.com", "X (Twitter)"), ("t.co/i", "X (Twitter)"), ("branch.io", "Branch"),
            ("fullstory.com", "FullStory"), ("mouseflow.com", "Mouseflow"), ("crazyegg.com", "Crazy Egg"),
            ("newrelic.com", "New Relic"), ("nr-data.net", "New Relic"), ("sentry.io", "Sentry"), ("bugsnag.com", "Bugsnag"),
            ("datadoghq.com", "Datadog"), ("adobedtm.com", "Adobe"), ("demdex.net", "Adobe"), ("omtrdc.net", "Adobe"),
            ("krxd.net", "Salesforce"), ("bluekai.com", "Oracle"), ("moatads.com", "Oracle"), ("exelator.com", "Exelate"),
            ("mathtag.com", "MediaMath"), ("rlcdn.com", "LiveRamp"), ("pippio.com", "LiveRamp"), ("crwdcntrl.net", "Lotame"),
            ("contextweb.com", "PulsePoint"), ("agkn.com", "Neustar"), ("liadm.com", "LiveIntent"),
            ("criteo.com", "Criteo"), ("criteo.net", "Criteo"), ("taboola.com", "Taboola"), ("outbrain.com", "Outbrain"),
            ("pubmatic.com", "PubMatic"), ("rubiconproject.com", "Magnite"), ("amazon-adsystem.com", "Amazon"),
            ("adnxs.com", "Xandr"), ("adnxs-simple.com", "Xandr"), ("scorecardresearch.com", "Comscore"),
            ("quantserve.com", "Quantcast"), ("adsrvr.org", "The Trade Desk"), ("adform.net", "Adform"),
            ("smartadserver.com", "Equativ"), ("casalemedia.com", "Index Exchange"), ("indexww.com", "Index Exchange"),
            ("openx.net", "OpenX"), ("33across.com", "33Across"), ("sharethrough.com", "Sharethrough"), ("teads.tv", "Teads"),
            ("spotxchange.com", "SpotX"), ("adroll.com", "AdRoll"), ("yieldmo.com", "Yieldmo"),
            ("adsafeprotected.com", "IAS"), ("iasds01.com", "IAS"), ("doubleverify.com", "DoubleVerify"),
            ("adsterra", "Adsterra"), ("propellerads", "PropellerAds"), ("popads.net", "PopAds"), ("revcontent.com", "Revcontent"),
            ("adpushup.com", "AdPushup"), ("ezoic.net", "Ezoic"), ("mediavine.com", "Mediavine"), ("sovrn.com", "Sovrn"),
            ("lijit.com", "Sovrn"), ("gumgum.com", "GumGum"), ("triplelift.com", "TripleLift"), ("districtm.io", "District M"),
            ("mgid.com", "MGID"), ("zemanta.com", "Zemanta"), ("smaato.net", "Smaato"), ("adcolony.com", "AdColony"),
            ("unityads.unity3d.com", "Unity Ads"), ("mc.yandex.ru", "Yandex"), ("statcounter.com", "StatCounter"),
            ("histats.com", "Histats"), ("getclicky.com", "Clicky"), ("ads.yahoo.com", "Yahoo"),
        };

        // Company ka asli (jaana-pehchaana) domain — favicon isi se laate hain.
        // Blocked request ka host (jaise googletagmanager.com) favicon service pe
        // icon nahi deta, isliye company ka main domain use karte hain.
        private static readonly Dictionary<string, string> CompanyDomains = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Google"] = "google.com", ["Microsoft"] = "microsoft.com", ["Cloudflare"] = "cloudflare.com",
            ["Hotjar"] = "hotjar.com", ["Mixpanel"] = "mixpanel.com", ["Twilio Segment"] = "segment.com",
            ["Amplitude"] = "amplitude.com", ["Meta"] = "facebook.com", ["X (Twitter)"] = "x.com", ["Branch"] = "branch.io",
            ["FullStory"] = "fullstory.com", ["Mouseflow"] = "mouseflow.com", ["Crazy Egg"] = "crazyegg.com",
            ["New Relic"] = "newrelic.com", ["Sentry"] = "sentry.io", ["Bugsnag"] = "bugsnag.com", ["Datadog"] = "datadoghq.com",
            ["Adobe"] = "adobe.com", ["Salesforce"] = "salesforce.com", ["Oracle"] = "oracle.com", ["Exelate"] = "exelate.com",
            ["MediaMath"] = "mediamath.com", ["LiveRamp"] = "liveramp.com", ["Lotame"] = "lotame.com",
            ["PulsePoint"] = "pulsepoint.com", ["Neustar"] = "neustar.biz", ["LiveIntent"] = "liveintent.com",
            ["Criteo"] = "criteo.com", ["Taboola"] = "taboola.com", ["Outbrain"] = "outbrain.com", ["PubMatic"] = "pubmatic.com",
            ["Magnite"] = "magnite.com", ["Amazon"] = "amazon.com", ["Xandr"] = "xandr.com", ["Comscore"] = "comscore.com",
            ["Quantcast"] = "quantcast.com", ["The Trade Desk"] = "thetradedesk.com", ["Adform"] = "adform.com",
            ["Equativ"] = "equativ.com", ["Index Exchange"] = "indexexchange.com", ["OpenX"] = "openx.com",
            ["33Across"] = "33across.com", ["Sharethrough"] = "sharethrough.com", ["Teads"] = "teads.com", ["SpotX"] = "spotx.tv",
            ["AdRoll"] = "adroll.com", ["Yieldmo"] = "yieldmo.com", ["IAS"] = "integralads.com", ["DoubleVerify"] = "doubleverify.com",
            ["Adsterra"] = "adsterra.com", ["PropellerAds"] = "propellerads.com", ["PopAds"] = "popads.net",
            ["Revcontent"] = "revcontent.com", ["AdPushup"] = "adpushup.com", ["Ezoic"] = "ezoic.com",
            ["Mediavine"] = "mediavine.com", ["Sovrn"] = "sovrn.com", ["GumGum"] = "gumgum.com", ["TripleLift"] = "triplelift.com",
            ["District M"] = "districtm.io", ["MGID"] = "mgid.com", ["Zemanta"] = "zemanta.com", ["Smaato"] = "smaato.com",
            ["AdColony"] = "adcolony.com", ["Unity Ads"] = "unity.com", ["Yandex"] = "yandex.com",
            ["StatCounter"] = "statcounter.com", ["Histats"] = "histats.com", ["Clicky"] = "clicky.com", ["Yahoo"] = "yahoo.com",
        };

        private static string CompanyOf(string url)
        {
            foreach (var kv in CompanyMap)
            {
                if (url.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0) return kv.Name;
            }
            try { string h = new Uri(url).Host; return h.StartsWith("www.") ? h.Substring(4) : h; } catch { return "Other"; }
        }

        private void CountBlocked(bool isTracker, string url, string docUrl)
        {
            string host = "";
            try { host = new Uri(docUrl).Host; } catch { }
            if (host.Length == 0) { try { host = new Uri(url).Host; } catch { } }
            if (host.StartsWith("www.")) host = host.Substring(4);
            if (isTracker) _trackerTotal++; else _adTotal++;
            if (host.Length > 0)
            {
                int[] c;
                if (!_adSites.TryGetValue(host, out c)) { c = new int[2]; _adSites[host] = c; }
                if (isTracker) c[1]++; else c[0]++;
            }
            string company = CompanyOf(url);
            int ec;
            _adEntities.TryGetValue(company, out ec);
            _adEntities[company] = ec + 1;
            // company ke favicon ke liye uske blocked request ka domain yaad rakho
            try
            {
                string reqHost = new Uri(url).Host;
                if (reqHost.StartsWith("www.")) reqHost = reqHost.Substring(4);
                if (reqHost.Length > 0 && !_adEntityDomain.ContainsKey(company)) _adEntityDomain[company] = reqHost;
            }
            catch { }
            ScheduleProtectionsPost();
        }

        private bool _adPostPending;
        private void ScheduleProtectionsPost()
        {
            if ((DateTime.UtcNow - _adLastPost).TotalMilliseconds > 600)
            {
                _adLastPost = DateTime.UtcNow;
                PostProtections();
                return;
            }
            if (_adPostPending) return;
            _adPostPending = true;
            // aakhri blocked request ke baad bhi count UI tak pahunche
            Task.Delay(700).ContinueWith(_ =>
            {
                _adPostPending = false;
                try { _chrome.BeginInvoke(new Action(() => { _adLastPost = DateTime.UtcNow; PostProtections(); })); } catch { }
            });
        }

        private void PostProtections()
        {
            try
            {
                if (_chrome.CoreWebView2 == null) return;
                var sites = _adSites.OrderByDescending(k => k.Value[0] + k.Value[1]).Take(10)
                    .Select(k => new { host = k.Key, ads = k.Value[0], trackers = k.Value[1], count = k.Value[0] + k.Value[1] }).ToList();
                var entities = _adEntities.OrderByDescending(k => k.Value).Take(10)
                    .Select(k => new
                    {
                        name = k.Key,
                        count = k.Value,
                        domain = CompanyDomains.TryGetValue(k.Key, out var cd) && cd.Length > 0
                            ? cd
                            : (_adEntityDomain.TryGetValue(k.Key, out var d) ? d : ""),
                    }).ToList();
                _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
                {
                    type = "protections",
                    total = _adTotal + _trackerTotal,
                    ads = _adTotal,
                    trackers = _trackerTotal,
                    sites,
                    entities,
                    on = _blockAds,
                    onTrackers = _blockTrackers,
                }));
            }
            catch { }
        }

        private async void ApplyAdBlock()
        {
            try
            {
                if (_content.CoreWebView2 == null) return;
                if (_blockTrackers)
                {
                    PickGeo();
                    var ci = System.Globalization.CultureInfo.InvariantCulture;
                    string geo = "{\"latitude\":" + _geoLat.ToString(ci) + ",\"longitude\":" + _geoLng.ToString(ci) + ",\"accuracy\":5000}";
                    await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.setGeolocationOverride", geo);
                    try { await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.setTimezoneOverride", "{\"timezoneId\":\"" + _geoTz + "\"}"); } catch { }
                }
                else
                {
                    try { await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.clearGeolocationOverride", "{}"); } catch { }
                    try { await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.setTimezoneOverride", "{\"timezoneId\":\"\"}"); } catch { }
                }
            }
            catch { }
        }

        private async void ApplyGeoOverride()
        {
            try
            {
                if (_content.CoreWebView2 == null || !_blockTrackers) return;
                PickGeo();
                await _content.CoreWebView2.ExecuteScriptAsync(GeoOverrideJs());
            }
            catch { }
        }

        private async void ApplyAdCosmetic()
        {
            try
            {
                if (_content.CoreWebView2 == null || !_blockAds) return;
                await _content.CoreWebView2.ExecuteScriptAsync(AdCosmeticJs);
            }
            catch { }
        }

        // Crawl Search: DuckDuckGo/Bing se results background me laao (web / images / videos / news
        // + page number), design unhe apne page pe dikhata hai.
        // Bing ke page 2, 3... sirf asli browser session (cookies) me aate hain; plain HTTP pe
        // Bing hamesha page 1 deta hai. Isliye page > 1 ke liye chhupa hua side webview use karte hain.
        private async Task<string> FetchViaSideAsync(string url)
        {
            try
            {
                if (_side.CoreWebView2 == null || _side.Visible) return "";
                var tcs = new TaskCompletionSource<bool>();
                _sideNav = tcs;
                _side.CoreWebView2.Navigate(url);
                await Task.WhenAny(tcs.Task, Task.Delay(15000));
                await Task.Delay(900);
                string r = await _side.CoreWebView2.ExecuteScriptAsync("document.documentElement.outerHTML");
                return JsonSerializer.Deserialize<string>(r) ?? "";
            }
            catch { return ""; }
        }

        private static string AttrOf(string tag, string name)
        {
            var m = Regex.Match(tag ?? "", name + "=\"([^\"]*)\"");
            return m.Success ? System.Net.WebUtility.HtmlDecode(m.Groups[1].Value) : "";
        }

        private static string JsonStr(string json, string key)
        {
            var m = Regex.Match(json ?? "", "\"" + key + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (!m.Success) return "";
            try { return Regex.Unescape(m.Groups[1].Value); } catch { return m.Groups[1].Value; }
        }

        private async Task CrawlSearchAsync(string id, string q, string kind, int page)
        {
            var items = new List<object>();
            string err = "";
            int first = 1 + Math.Max(0, page - 1) * 10;
            try
            {
                using (var http = new HttpClient())
                {
                    http.Timeout = TimeSpan.FromSeconds(25);
                    http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
                    http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
                    http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
                    string enc = Uri.EscapeDataString(q);

                    if (kind == "images")
                    {
                        string imgUrl = "https://www.bing.com/images/search?q=" + enc + "&first=" + first;
                        string html = page > 1 ? await FetchViaSideAsync(imgUrl) : await http.GetStringAsync(imgUrl);
                        if (string.IsNullOrEmpty(html)) html = await http.GetStringAsync(imgUrl);
                        foreach (Match m in Regex.Matches(html, "class=\"iusc\"[^>]*m=\"([^\"]+)\""))
                        {
                            if (items.Count >= 30) break;
                            string j = System.Net.WebUtility.HtmlDecode(m.Groups[1].Value);
                            string murl = JsonStr(j, "murl"), turl = JsonStr(j, "turl"), purl = JsonStr(j, "purl"), t = JsonStr(j, "t");
                            if (murl.Length == 0) continue;
                            items.Add(new { title = t, url = murl, thumb = turl, page = purl, snippet = "" });
                        }
                    }
                    else if (kind == "videos")
                    {
                        string vidUrl = "https://www.bing.com/videos/search?q=" + enc + "&first=" + first;
                        string html = page > 1 ? await FetchViaSideAsync(vidUrl) : await http.GetStringAsync(vidUrl);
                        if (string.IsNullOrEmpty(html)) html = await http.GetStringAsync(vidUrl);
                        foreach (Match m in Regex.Matches(html, "<a[^>]*class=\"mc_vtvc_link\"[^>]*>", RegexOptions.Singleline))
                        {
                            if (items.Count >= 20) break;
                            string tag = m.Value;
                            string aria = AttrOf(tag, "aria-label");
                            string href = AttrOf(tag, "href");
                            string block = html.Substring(m.Index, Math.Min(2500, html.Length - m.Index));
                            string ourl = AttrOf(block, "ourl");
                            if (ourl.Length == 0)
                            {
                                var cu = Regex.Match(href, "churl=([^&]+)");
                                if (cu.Success) { try { ourl = Uri.UnescapeDataString(cu.Groups[1].Value); } catch { } }
                            }
                            string thumb = AttrOf(block, "data-src-hq");
                            if (thumb.Length == 0) thumb = AttrOf(block, "src");
                            string title = aria;
                            int fi = title.IndexOf(" from ", StringComparison.OrdinalIgnoreCase);
                            if (fi > 0) title = title.Substring(0, fi);
                            if (title.Length == 0 || ourl.Length == 0) continue;
                            items.Add(new { title, url = ourl, thumb, page = ourl, snippet = "" });
                        }
                    }
                    else if (kind == "news")
                    {
                        string newsUrl = "https://www.bing.com/news/search?q=" + enc + "&first=" + first;
                        string html = page > 1 ? await FetchViaSideAsync(newsUrl) : await http.GetStringAsync(newsUrl);
                        if (string.IsNullOrEmpty(html)) html = await http.GetStringAsync(newsUrl);
                        foreach (Match m in Regex.Matches(html, "<div class=\"news-card[^\"]*\"[^>]*>", RegexOptions.Singleline))
                        {
                            if (items.Count >= 20) break;
                            string tag = m.Value;
                            string url = AttrOf(tag, "url");
                            if (url.Length == 0) url = AttrOf(tag, "data-url");
                            string title = AttrOf(tag, "data-title");
                            if (title.Length == 0) title = AttrOf(tag, "title");
                            string author = AttrOf(tag, "data-author");
                            string block = html.Substring(m.Index, Math.Min(4000, html.Length - m.Index));
                            string thumb = AttrOf(block, "data-src-hq");
                            var sm = Regex.Match(block, "class=\"snippet[^\"]*\"[^>]*>([\\s\\S]*?)</div>");
                            string snip = sm.Success ? DecodeHtml(Regex.Replace(sm.Groups[1].Value, "<[^>]+>", "")) : "";
                            if (url.Length == 0 || title.Length == 0) continue;
                            items.Add(new { title = DecodeHtml(title), url, thumb, page = url, snippet = (author.Length > 0 ? author + " · " : "") + snip });
                        }
                    }
                    else
                    {
                        // web: DuckDuckGo pehle (sirf page 1), challenge aaye to Bing
                        if (page <= 1) try
                        {
                            string ddg = await http.GetStringAsync("https://html.duckduckgo.com/html/?q=" + enc);
                            var re = new Regex("<a[^>]*class=\"result__a\"[^>]*href=\"([^\"]+)\"[^>]*>([\\s\\S]*?)</a>[\\s\\S]*?(?:class=\"result__snippet\"[^>]*>([\\s\\S]*?)</a>)?");
                            foreach (Match m in re.Matches(ddg))
                            {
                                if (items.Count >= 12) break;
                                string url = DecodeHtml(m.Groups[1].Value);
                                var u = Regex.Match(url, "[?&]uddg=([^&]+)");
                                if (u.Success) { try { url = Uri.UnescapeDataString(u.Groups[1].Value); } catch { } }
                                if (url.StartsWith("//")) url = "https:" + url;
                                string title = DecodeHtml(Regex.Replace(m.Groups[2].Value, "<[^>]+>", ""));
                                string snip = DecodeHtml(Regex.Replace(m.Groups[3].Value ?? "", "<[^>]+>", ""));
                                if (title.Length == 0 || url.Length == 0) continue;
                                items.Add(new { title, url, snippet = snip, thumb = "", page = url });
                            }
                        }
                        catch { }
                        if (items.Count == 0)
                        {
                            string webUrl = "https://www.bing.com/search?q=" + enc + "&first=" + first + "&setlang=en";
                            string bing = page > 1 ? await FetchViaSideAsync(webUrl) : await http.GetStringAsync(webUrl);
                            if (string.IsNullOrEmpty(bing)) bing = await http.GetStringAsync(webUrl);
                            foreach (Match b in Regex.Matches(bing, "<li class=\"b_algo\".*?</li>", RegexOptions.Singleline))
                            {
                                if (items.Count >= 12) break;
                                string blk = b.Value;
                                var hm = Regex.Match(blk, "<h2[^>]*>\\s*<a[^>]*href=\"([^\"]+)\"[^>]*>([\\s\\S]*?)</a>", RegexOptions.Singleline);
                                if (!hm.Success) continue;
                                string url = DecodeHtml(hm.Groups[1].Value);
                                var um = Regex.Match(url, "[?&]u=a1([^&]+)");
                                if (um.Success)
                                {
                                    try
                                    {
                                        string bs = um.Groups[1].Value.Replace('-', '+').Replace('_', '/');
                                        while (bs.Length % 4 != 0) bs += "=";
                                        url = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(bs));
                                    }
                                    catch { }
                                }
                                string title = DecodeHtml(Regex.Replace(hm.Groups[2].Value, "<[^>]+>", ""));
                                var sm = Regex.Match(blk, "<p[^>]*>([\\s\\S]*?)</p>", RegexOptions.Singleline);
                                string snip = sm.Success ? DecodeHtml(Regex.Replace(sm.Groups[1].Value, "<[^>]+>", "")) : "";
                                if (title.Length == 0 || url.Length == 0) continue;
                                items.Add(new { title, url, snippet = snip, thumb = "", page = url });
                            }
                        }
                    }
                }
                if (items.Count == 0) err = "Koi result nahi mila.";
            }
            catch (Exception ex) { err = ex.Message; }
            try
            {
                if (_chrome.CoreWebView2 != null)
                    _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "crawlResults", id, q, kind, page, items, err }));
            }
            catch { }
        }

        private static string DecodeHtml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return System.Net.WebUtility.HtmlDecode(s).Trim();
        }

        private async void BrandCrawlSearch()
        {
            try
            {
                if (_content.CoreWebView2 == null) return;
                string u = _content.CoreWebView2.Source ?? "";
                if (u.IndexOf("duckduckgo.com", StringComparison.OrdinalIgnoreCase) < 0
                    && u.IndexOf("duck.ai", StringComparison.OrdinalIgnoreCase) < 0) return;
                await _content.CoreWebView2.ExecuteScriptAsync(CrawlBrandJs);
            }
            catch { }
        }

        // Page tools the AI can call: the page lives in this webview, so only the host can act.
        private const string ElementMapJs = @"(function(){
  var sel='a[href],button,input:not([type=hidden]),select,textarea,[role=button],[role=link],[role=tab],[role=menuitem],[onclick],[contenteditable=true]';
  var els=[].slice.call(document.querySelectorAll(sel));
  var out=[], n=0, seen={};
  els.forEach(function(e){
    if(e.offsetParent===null) return;
    var r=e.getBoundingClientRect();
    if(r.width<4||r.height<4) return;
    if(r.bottom< -window.innerHeight || r.top>window.innerHeight*4) return;
    var t=(e.innerText||e.value||e.getAttribute('aria-label')||e.getAttribute('placeholder')||e.getAttribute('title')||'').replace(/\s+/g,' ').trim().slice(0,80);
    var key=e.tagName+'|'+t+'|'+Math.round(r.top/8);
    if(seen[key]) return;
    seen[key]=1;
    n++;
    e.setAttribute('data-nv-id', n);
    out.push({id:n, tag:e.tagName.toLowerCase(), type:(e.getAttribute('type')||''), text:t});
  });
  var txt=(document.body?document.body.innerText:'').replace(/\n{3,}/g,'\n\n').slice(0,6000);
  return JSON.stringify({title:document.title,url:location.href,text:txt,elements:out.slice(0,60)});
})()";

        // ARIA-tree snapshot with refs (Playwright-MCP style): a compact role/name tree where
        // every interactive node carries a stable [ref=eN]. Refs survive same-document
        // updates and die on navigation, exactly like the tools that popularised this.
        private const string AriaSnapshotJs = """
(function(){
  function vis(el){
    if(!el||!el.isConnected) return false;
    var s=getComputedStyle(el);
    if(s.display==='none'||s.visibility==='hidden'||Number(s.opacity)===0) return false;
    var r=el.getBoundingClientRect();
    return r.width>1&&r.height>1;
  }
  function roleOf(el){
    var r=(el.getAttribute('role')||'').toLowerCase();
    if(r) return r;
    var tag=el.tagName.toLowerCase();
    if(tag==='a') return el.getAttribute('href')?'link':'';
    if(tag==='button') return 'button';
    if(tag==='input'){
      var t=(el.getAttribute('type')||'text').toLowerCase();
      if(t==='checkbox') return 'checkbox';
      if(t==='radio') return 'radio';
      if(t==='submit'||t==='button'||t==='reset') return 'button';
      if(t==='search') return 'searchbox';
      return 'textbox';
    }
    if(tag==='textarea') return 'textbox';
    if(tag==='select') return 'combobox';
    if(/^h[1-6]$/.test(tag)) return 'heading';
    if(tag==='img') return 'img';
    if(tag==='nav') return 'navigation';
    if(tag==='main') return 'main';
    if(tag==='form') return 'form';
    if(tag==='li') return 'listitem';
    if(tag==='summary') return 'button';
    return '';
  }
  function nameOf(el){
    var n=el.getAttribute('aria-label')||el.getAttribute('placeholder')||el.getAttribute('title')||'';
    if(!n){
      if(el.tagName==='INPUT'||el.tagName==='TEXTAREA'||el.tagName==='SELECT') n='';
      else n=(el.innerText||el.textContent||'');
    }
    return n.replace(/\s+/g,' ').trim().slice(0,80);
  }
  var seq=window.__nvRefSeq||0;
  function refOf(el){
    var r=el.getAttribute('data-nv-ref');
    if(!r){ seq++; r='e'+seq; el.setAttribute('data-nv-ref', r); }
    return r;
  }
  // topmost overlay: while a popup is open only its own elements get refs
  var all=[].slice.call(document.querySelectorAll('body *'));
  var overlay=null, oz=-1;
  for(var i=0;i<all.length;i++){
    var e=all[i]; if(!vis(e)) continue;
    var st=getComputedStyle(e);
    if(st.position!=='fixed'&&st.position!=='sticky') continue;
    var rr=e.getBoundingClientRect();
    if(rr.width*rr.height < window.innerWidth*window.innerHeight*0.15) continue;
    var z=parseInt(st.zIndex,10); if(isNaN(z)) z=0;
    if(z>=oz){ oz=z; overlay=e; }
  }
  var lines=[], n=0;
  for(var i=0;i<all.length&&lines.length<70;i++){
    var el=all[i];
    if(!vis(el)) continue;
    var role=roleOf(el);
    if(!role) continue;
    if(el.children.length>0 && role!=='button' && role!=='link' && role!=='heading' && role!=='combobox' && role!=='textbox') continue;
    var r=el.getBoundingClientRect();
    if(r.bottom<-window.innerHeight||r.top>window.innerHeight*4) continue;
    var inOverlay = overlay ? (overlay===el || overlay.contains(el)) : true;
    if(overlay && !inOverlay) continue;
    var nm=nameOf(el);
    var ref=refOf(el);
    var extra='';
    if(role==='textbox'||role==='searchbox'||role==='combobox'){ var v=(el.value||''); if(v) extra+=' value="'+String(v).slice(0,40)+'"'; }
    if(role==='checkbox'||role==='radio'){ extra+= el.checked ? ' checked' : ''; }
    lines.push('['+ref+'] '+role+(nm?' "'+nm+'"':'')+extra);
  }
  window.__nvRefSeq=seq;
  var body=(document.body?document.body.innerText:'').replace(/\n{3,}/g,'\n\n').slice(0,1800);
  return JSON.stringify({
    title:document.title,
    url:location.href,
    popup: overlay ? ((overlay.getAttribute('role')||'overlay')) : '',
    tree: lines.join('\n'),
    count: lines.length,
    text: body
  });
})()
""";

        private static readonly Regex RiskyText = new Regex(
            "\\b(pay|payment|buy|purchase|order now|place order|checkout|book now|confirm booking|complete booking|reserve|delete|remove|confirm|submit|send|post|logout|sign out|unsubscribe|cancel order|cancel booking)\\b",
            RegexOptions.IgnoreCase);

        private async Task<JsonElement?> JsJson(string js)
        {
            string r = await _content.CoreWebView2.ExecuteScriptAsync(js);
            string inner = JsonSerializer.Deserialize<string>(r) ?? "{}";
            try { using (var d = JsonDocument.Parse(inner)) return d.RootElement.Clone(); }
            catch { return null; }
        }

        private async Task<JsonElement?> FindTarget(JsonElement args, bool needInput)
        {
            string js = "(function(a){var el=null;if(a.ref){el=document.querySelector('[data-nv-ref=\"'+a.ref+'\"]')}" +
                "if(!el&&a.id){el=document.querySelector('[data-nv-id=\"'+a.id+'\"]')||document.querySelector('[data-nv-ref=\"e'+a.id+'\"]')}" +
                "if(!el&&a.selector){try{el=document.querySelector(a.selector)}catch(e){}}" +
                "if(!el&&a.text){var t=String(a.text).toLowerCase();var all=document.querySelectorAll('a,button,[role=button],[role=link],input,select,textarea,summary,li,div,span');" +
                "for(var i=0;i<all.length;i++){var e=all[i];var tx=(e.innerText||e.value||e.getAttribute('aria-label')||e.getAttribute('placeholder')||'').replace(/\\s+/g,' ').trim().toLowerCase();" +
                "if(tx&&tx.indexOf(t)>=0&&e.offsetParent!==null){el=e;break}}}" +
                (needInput ? "if(!el){var ins=document.querySelectorAll('input:not([type=hidden]),textarea,[contenteditable=true]');for(var j=0;j<ins.length;j++){if(ins[j].offsetParent!==null){el=ins[j];break}}}" : "") +
                "if(!el)return JSON.stringify({found:false});" +
                "el.scrollIntoView({block:'center'});var r=el.getBoundingClientRect();" +
                "return JSON.stringify({found:true,x:Math.round(r.left+r.width/2),y:Math.round(r.top+r.height/2),label:(el.innerText||el.value||el.getAttribute('aria-label')||'').replace(/\\s+/g,' ').trim().slice(0,80),tag:el.tagName.toLowerCase(),type:(el.getAttribute('type')||''),readonly:el.readOnly===true,password:(el.getAttribute('type')||'')==='password'})})(" + (args.GetRawText()) + ")";
            return await JsJson(js);
        }

        private async Task PageState(JsonElement? target)
        {
            try
            {
                var st = await JsJson("(function(){return JSON.stringify({url:location.href,title:document.title,y:Math.round(window.scrollY),len:(document.body?document.body.innerText.length:0)})})()");
                if (st != null) { using (var d = JsonDocument.Parse(st.Value.GetRawText())) { } }
            }
            catch { }
        }

        // Popup / overlay detection and dismissal (cookie banners, modals, newsletter popups).
        // Heuristics: ARIA dialog roles, fixed high-z overlays, consent/modal class markers,
        // then a dismiss-button dictionary (close > reject > later > skip; accept is last).
        private const string PopupJs = """
(function(a){
  function vis(el){ if(!el||!el.isConnected) return false; var s=getComputedStyle(el); if(s.display==='none'||s.visibility==='hidden'||Number(s.opacity)===0) return false; var r=el.getBoundingClientRect(); return r.width>1&&r.height>1; }
  function txt(el){ return (el.innerText||el.textContent||'').replace(/\s+/g,' ').trim(); }
  function sig(el){ var t=txt(el).toLowerCase(); var x=[el.getAttribute('aria-label'),el.getAttribute('title'),el.id,typeof el.className==='string'?el.className:''].filter(Boolean).join(' ').toLowerCase(); return t+' '+x; }
  function z(el){ var zz=parseInt(getComputedStyle(el).zIndex,10); return isNaN(zz)?0:zz; }
  var all=[].slice.call(document.querySelectorAll('body *'));
  var overlays=[];
  for(var i=0;i<all.length;i++){
    var el=all[i]; if(!vis(el)) continue;
    var st=getComputedStyle(el); var r=el.getBoundingClientRect();
    var dlg=el.matches('[role=dialog],[role=alertdialog],[aria-modal=true],dialog[open]');
    var fixed=(st.position==='fixed'||st.position==='sticky');
    var big=r.width*r.height>window.innerWidth*window.innerHeight*0.2;
    var named=/cookie|consent|gdpr|modal|popup|overlay|dialog|banner|newsletter|subscribe/i.test(sig(el));
    if(dlg||(fixed&&(big||named))||(named&&big)) overlays.push(el);
  }
  overlays=overlays.filter(function(e){ return !overlays.some(function(o){ return o!==e && o.contains(e); }); });
  overlays.sort(function(p,q){ var dz=z(q)-z(p); if(dz) return dz; return (p.compareDocumentPosition(q)&4)?-1:1; });
  var top=overlays[0];
  if(!top) return JSON.stringify({found:false});
  function kind(el){ var sg=sig(el); if(/cookie|consent|gdpr/i.test(sg)) return 'consent'; if(/newsletter|subscribe/i.test(sg)) return 'newsletter'; return 'dialog'; }
  function score(b){
    var t=(txt(b)+' '+[b.getAttribute('aria-label'),b.getAttribute('title'),b.id,typeof b.className==='string'?b.className:''].filter(Boolean).join(' ')).toLowerCase().trim();
    var s=0;
    if(/^(×|✕|✖|✗|x|close|kapat|schließen|fermer|cerrar|chiudi)$/.test(t)) s+=10;
    if(/\b(close|dismiss|kapat|schließen|fermer|cerrar|chiudi)\b/.test(t)) s+=8;
    if(/\b(reject all|decline all|deny all|only necessary|only essential|necessary cookies|do not sell|continue without accepting|reject|decline|no thanks|not now|later|skip)\b/.test(t)) s+=6;
    if(/\b(accept|allow all|agree|got it|i understand)\b/.test(t)) s-=4;
    return s;
  }
  var btns=[].slice.call(top.querySelectorAll('button,[role=button],a,[onclick],[aria-label]')).filter(vis);
  btns.sort(function(p,q){ return score(q)-score(p); });
  var pick=btns.length?btns[0]:null;
  var info={found:true, kind:kind(top), label:txt(top).slice(0,80), buttons:btns.slice(0,5).map(function(b){ return (txt(b).slice(0,40)||b.getAttribute('aria-label')||b.getAttribute('title')||''); })};
  if(a && a.list) return JSON.stringify(info);
  if(a && a.hide){ top.style.display='none'; info.closed=true; info.via='hidden'; return JSON.stringify(info); }
  if(pick && score(pick)>0){ var r=pick.getBoundingClientRect(); info.x=Math.round(r.left+r.width/2); info.y=Math.round(r.top+r.height/2); info.via=(txt(pick).slice(0,40)||pick.getAttribute('aria-label')||'button'); return JSON.stringify(info); }
  info.x=Math.round(window.innerWidth/2); info.y=Math.round(window.innerHeight/2);
  return JSON.stringify(info);
})()
""";

        private async Task AiToolAsync(string id, string name, string argsJson)
        {
            bool ok = true;
            string data = "";
            try
            {
                string a = argsJson ?? "{}";
                JsonElement args;
                using (var d = JsonDocument.Parse(a)) args = d.RootElement.Clone();
                bool force = args.TryGetProperty("force", out var fEl) && fEl.ValueKind == JsonValueKind.True;

                switch (name)
                {
                    case "read_page":
                        {
                            var j = await JsJson(AriaSnapshotJs);
                            data = j != null ? j.Value.GetRawText() : "{}";
                            break;
                        }
                    case "page_state":
                        {
                            var j = await JsJson("(function(){return JSON.stringify({url:location.href,title:document.title,y:Math.round(window.scrollY)})})()");
                            data = j != null ? j.Value.GetRawText() : "{}";
                            break;
                        }
                    case "click":
                    case "hover":
                        {
                            var t = await FindTarget(args, false);
                            if (t == null || !t.Value.TryGetProperty("found", out var found) || found.ValueKind != JsonValueKind.True)
                            {
                                ok = false; data = "{\"ok\":false,\"err\":\"element not found — read_page se naya element id lo\"}";
                                break;
                            }
                            string label = t.Value.TryGetProperty("label", out var lb) ? (lb.GetString() ?? "") : "";
                            if (name == "click" && !force && RiskyText.IsMatch(label))
                            {
                                data = "{\"ok\":false,\"needsConfirm\":true,\"label\":" + JsonSerializer.Serialize(label) + "}";
                                break;
                            }
                            int x = t.Value.GetProperty("x").GetInt32();
                            int y = t.Value.GetProperty("y").GetInt32();
                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseMoved\",\"x\":" + x + ",\"y\":" + y + "}");
                            if (name == "click")
                            {
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mousePressed\",\"x\":" + x + ",\"y\":" + y + ",\"button\":\"left\",\"clickCount\":1}");
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseReleased\",\"x\":" + x + ",\"y\":" + y + ",\"button\":\"left\",\"clickCount\":1}");
                                await Task.Delay(700);
                            }
                            var st = await JsJson("(function(){return JSON.stringify({url:location.href,title:document.title})})()");
                            data = "{\"ok\":true,\"label\":" + JsonSerializer.Serialize(label) + ",\"after\":" + (st != null ? st.Value.GetRawText() : "{}") + "}";
                            break;
                        }
                    case "type":
                        {
                            var t = await FindTarget(args, true);
                            if (t == null || !t.Value.TryGetProperty("found", out var found) || found.ValueKind != JsonValueKind.True)
                            {
                                ok = false; data = "{\"ok\":false,\"err\":\"input not found\"}";
                                break;
                            }
                            if (t.Value.TryGetProperty("password", out var pw) && pw.ValueKind == JsonValueKind.True && !force)
                            {
                                data = "{\"ok\":false,\"needsConfirm\":true,\"label\":\"password field\"}";
                                break;
                            }
                            int x = t.Value.GetProperty("x").GetInt32();
                            int y = t.Value.GetProperty("y").GetInt32();
                            string txt = args.TryGetProperty("text", out var txEl) ? (txEl.GetString() ?? "") : "";
                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mousePressed\",\"x\":" + x + ",\"y\":" + y + ",\"button\":\"left\",\"clickCount\":1}");
                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseReleased\",\"x\":" + x + ",\"y\":" + y + ",\"button\":\"left\",\"clickCount\":1}");
                            await _content.CoreWebView2.ExecuteScriptAsync("document.activeElement && document.activeElement.select && document.activeElement.select()");
                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.insertText", "{\"text\":" + JsonSerializer.Serialize(txt) + "}");
                            if (args.TryGetProperty("submit", out var sub) && sub.ValueKind == JsonValueKind.True)
                            {
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyDown\",\"key\":\"Enter\",\"code\":\"Enter\",\"windowsVirtualKeyCode\":13}");
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyUp\",\"key\":\"Enter\",\"code\":\"Enter\",\"windowsVirtualKeyCode\":13}");
                                await Task.Delay(900);
                            }
                            data = "{\"ok\":true}";
                            break;
                        }
                    case "press":
                        {
                            string key = args.TryGetProperty("key", out var kEl) ? (kEl.GetString() ?? "Enter") : "Enter";
                            int vk = key == "Enter" ? 13 : (key == "Escape" ? 27 : (key == "Tab" ? 9 : 0));
                            string code = key == "Enter" ? "Enter" : (key == "Escape" ? "Escape" : (key == "Tab" ? "Tab" : key));
                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyDown\",\"key\":" + JsonSerializer.Serialize(key) + ",\"code\":" + JsonSerializer.Serialize(code) + ",\"windowsVirtualKeyCode\":" + vk + "}");
                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyUp\",\"key\":" + JsonSerializer.Serialize(key) + ",\"code\":" + JsonSerializer.Serialize(code) + ",\"windowsVirtualKeyCode\":" + vk + "}");
                            await Task.Delay(400);
                            data = "{\"ok\":true}";
                            break;
                        }
                    case "select_option":
                        {
                            string js = "(function(a){var el=null;if(a.id){el=document.querySelector('[data-nv-id=\"'+a.id+'\"]')}if(!el&&a.selector){try{el=document.querySelector(a.selector)}catch(e){}}if(!el||el.tagName!=='SELECT')return JSON.stringify({ok:false,err:'select not found'});" +
                                "var v=String(a.value||a.text||'').toLowerCase();var opt=null;for(var i=0;i<el.options.length;i++){var o=el.options[i];if(o.value.toLowerCase()===v||o.text.toLowerCase().indexOf(v)>=0){opt=o;break}}" +
                                "if(!opt)return JSON.stringify({ok:false,err:'option not found'});el.value=opt.value;el.dispatchEvent(new Event('input',{bubbles:true}));el.dispatchEvent(new Event('change',{bubbles:true}));return JSON.stringify({ok:true,value:opt.value,text:opt.text})})(" + args.GetRawText() + ")";
                            var j = await JsJson(js);
                            data = j != null ? j.Value.GetRawText() : "{}";
                            if (data.IndexOf("\"ok\":true") < 0) ok = false;
                            break;
                        }
                    case "find_popups":
                        {
                            var j = await JsJson(PopupJs.Replace("a && a.list", "a && a.list").Replace("})()", "})()"));
                            data = j != null ? j.Value.GetRawText() : "{\"found\":false}";
                            break;
                        }
                    case "close_popup":
                        {
                            string pj = PopupJs;
                            var j = await JsJson(pj);
                            string raw = j != null ? j.Value.GetRawText() : "{\"found\":false}";
                            bool found = false, hasXY = false;
                            int px = 0, py = 0;
                            try
                            {
                                using (var d = JsonDocument.Parse(raw))
                                {
                                    found = d.RootElement.TryGetProperty("found", out var f) && f.ValueKind == JsonValueKind.True;
                                    if (d.RootElement.TryGetProperty("x", out var xe) && d.RootElement.TryGetProperty("y", out var ye)) { hasXY = true; px = xe.GetInt32(); py = ye.GetInt32(); }
                                }
                            }
                            catch { }
                            if (!found) { data = "{\"ok\":true,\"found\":false,\"note\":\"koi popup nahi mila\"}"; break; }
                            if (hasXY)
                            {
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseMoved\",\"x\":" + px + ",\"y\":" + py + "}");
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mousePressed\",\"x\":" + px + ",\"y\":" + py + ",\"button\":\"left\",\"clickCount\":1}");
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseReleased\",\"x\":" + px + ",\"y\":" + py + ",\"button\":\"left\",\"clickCount\":1}");
                                await Task.Delay(500);
                            }
                            // verify: still there? press Escape, then as a last resort hide the node
                            var chk = await JsJson(pj);
                            bool still = chk != null && chk.Value.TryGetProperty("found", out var f2) && f2.ValueKind == JsonValueKind.True;
                            if (still)
                            {
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyDown\",\"key\":\"Escape\",\"code\":\"Escape\",\"windowsVirtualKeyCode\":27}");
                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyUp\",\"key\":\"Escape\",\"code\":\"Escape\",\"windowsVirtualKeyCode\":27}");
                                await Task.Delay(500);
                                chk = await JsJson(pj);
                                still = chk != null && chk.Value.TryGetProperty("found", out var f3) && f3.ValueKind == JsonValueKind.True;
                            }
                            if (still)
                            {
                                var hid = await JsJson(pj.Replace("(function(a){", "(function(a){a=a||{};a.hide=true;"));
                                raw = hid != null ? hid.Value.GetRawText() : raw;
                            }
                            data = raw;
                            break;
                        }
                    case "extract_links":
                        {
                            var j = await JsJson("(function(){var out=[],seen={};var as=document.querySelectorAll('a[href]');for(var i=0;i<as.length&&out.length<60;i++){var a=as[i];if(a.offsetParent===null)continue;var h=a.href;if(!h||seen[h]||h.indexOf('javascript:')===0)continue;seen[h]=1;var t=(a.innerText||a.getAttribute('aria-label')||'').replace(/\\s+/g,' ').trim().slice(0,80);out.push({text:t,url:h})}return JSON.stringify({count:out.length,links:out})})()");
                            data = j != null ? j.Value.GetRawText() : "{}";
                            break;
                        }
                    case "scroll":
                        {
                            int dy = args.TryGetProperty("dy", out var dyEl) && dyEl.ValueKind == JsonValueKind.Number ? dyEl.GetInt32() : 600;
                            var j = await JsJson("(function(d){window.scrollBy(0,d);return JSON.stringify({ok:true,y:Math.round(window.scrollY)})})(" + dy + ")");
                            data = j != null ? j.Value.GetRawText() : "{}";
                            break;
                        }
                    case "wait_for":
                        {
                            string sel = args.TryGetProperty("selector", out var sEl) ? (sEl.GetString() ?? "") : "";
                            string txt = args.TryGetProperty("text", out var tEl) ? (tEl.GetString() ?? "") : "";
                            int ms = args.TryGetProperty("ms", out var mEl) && mEl.ValueKind == JsonValueKind.Number ? Math.Min(mEl.GetInt32(), 15000) : 8000;
                            bool found = false;
                            var sw = System.Diagnostics.Stopwatch.StartNew();
                            while (sw.ElapsedMilliseconds < ms)
                            {
                                string js = "(function(a){if(a.selector){try{if(document.querySelector(a.selector))return '1'}catch(e){}}if(a.text){var t=a.text.toLowerCase();var b=document.body?document.body.innerText.toLowerCase():'';if(b.indexOf(t)>=0)return '1'}return '0'})(" + args.GetRawText() + ")";
                                string r = await _content.CoreWebView2.ExecuteScriptAsync(js);
                                if (r != null && r.Contains("1")) { found = true; break; }
                                await Task.Delay(400);
                            }
                            data = "{\"found\":" + (found ? "true" : "false") + ",\"ms\":" + sw.ElapsedMilliseconds + "}";
                            if (!found) ok = false;
                            break;
                        }
                    case "screenshot":
                        {
                            using (var ms = new MemoryStream())
                            {
                                await _content.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
                                byte[] png = ms.ToArray();
                                string saved = "";
                                try
                                {
                                    string dir = DownloadsDir();
                                    saved = Path.Combine(dir, "nova-screenshot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
                                    File.WriteAllBytes(saved, png);
                                }
                                catch { }
                                data = "{\"ok\":true,\"saved\":" + JsonSerializer.Serialize(saved) + ",\"image\":\"data:image/png;base64," + Convert.ToBase64String(png) + "\"}";
                            }
                            break;
                        }
                    case "navigate":
                        {
                            string u = args.TryGetProperty("url", out var uu) ? (uu.GetString() ?? "") : "";
                            if (u.Length == 0) { ok = false; data = "{\"ok\":false,\"err\":\"url missing\"}"; break; }
                            if (!u.StartsWith("http")) u = "https://" + u;
                            ShowPage(u);
                            await Task.Delay(1400);
                            var st = await JsJson("(function(){return JSON.stringify({url:location.href,title:document.title})})()");
                            data = "{\"ok\":true,\"after\":" + (st != null ? st.Value.GetRawText() : "{}") + "}";
                            break;
                        }
                    case "back":
                        if (_content.CoreWebView2.CanGoBack) { _content.CoreWebView2.GoBack(); await Task.Delay(900); data = "{\"ok\":true}"; }
                        else { ok = false; data = "{\"ok\":false,\"err\":\"no back history\"}"; }
                        break;
                    case "forward":
                        if (_content.CoreWebView2.CanGoForward) { _content.CoreWebView2.GoForward(); await Task.Delay(900); data = "{\"ok\":true}"; }
                        else { ok = false; data = "{\"ok\":false,\"err\":\"no forward history\"}"; }
                        break;
                    case "reload":
                        _content.CoreWebView2.Reload();
                        await Task.Delay(1400);
                        data = "{\"ok\":true}";
                        break;
                    case "get_text":
                        {
                            int limit = args.TryGetProperty("limit", out var limEl) && limEl.ValueKind == JsonValueKind.Number ? Math.Min(Math.Max(limEl.GetInt32(), 500), 12000) : 6000;
                            var j = await JsJson("(function(n){var b=document.body?document.body.innerText:'';b=b.replace(/\\n{3,}/g,'\\n\\n').trim();return JSON.stringify({len:b.length,text:b.slice(0,n)})})(" + limit + ")");
                            data = j != null ? j.Value.GetRawText() : "{}";
                            break;
                        }
                    case "find_text":
                        {
                            string ft = args.TryGetProperty("text", out var ftEl) ? (ftEl.GetString() ?? "") : "";
                            if (ft.Length == 0) { ok = false; data = "{\"ok\":false,\"err\":\"text missing\"}"; break; }
                            var j = await JsJson("(function(t){t=String(t).toLowerCase();var w=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);var n=null;var count=0;var hit=null;while((n=w.nextNode())){var v=(n.nodeValue||'').toLowerCase();if(v.indexOf(t)>=0){count++;if(!hit){var el=n.parentElement;if(el&&el.offsetParent!==null){hit=el;el.scrollIntoView({block:'center'});}}}}return JSON.stringify({found:count>0,count:count})})(" + JsonSerializer.Serialize(ft) + ")");
                            data = j != null ? j.Value.GetRawText() : "{}";
                            if (j != null && j.Value.TryGetProperty("found", out var ff) && ff.ValueKind == JsonValueKind.False) ok = false;
                            break;
                        }
                    case "scroll_to":
                        {
                            var j = await JsJson("(function(a){var el=null;if(a.ref){el=document.querySelector('[data-nv-ref=\"'+a.ref+'\"]')}if(!el&&a.text){var t=String(a.text).toLowerCase();var all=document.querySelectorAll('a,button,h1,h2,h3,h4,div,span,li,td,th,p');for(var i=0;i<all.length;i++){var e=all[i];var tx=(e.innerText||'').replace(/\\s+/g,' ').trim().toLowerCase();if(tx&&tx.indexOf(t)>=0&&e.offsetParent!==null){el=e;break}}}if(!el)return JSON.stringify({ok:false,err:'not found'});el.scrollIntoView({block:'center'});var r=el.getBoundingClientRect();return JSON.stringify({ok:true,y:Math.round(window.scrollY),top:Math.round(r.top)})})(" + args.GetRawText() + ")");
                            data = j != null ? j.Value.GetRawText() : "{}";
                            break;
                        }
                    case "wait":
                        {
                            int wms = args.TryGetProperty("ms", out var wEl) && wEl.ValueKind == JsonValueKind.Number ? Math.Min(Math.Max(wEl.GetInt32(), 100), 10000) : 1500;
                            await Task.Delay(wms);
                            data = "{\"ok\":true,\"ms\":" + wms + "}";
                            break;
                        }
                    case "fill_form":
                        {
                            // Ek call me kai fields: [{ref:"e3",text:"..."}, ...]
                            var results = new List<string>();
                            if (args.TryGetProperty("fields", out var fieldsEl) && fieldsEl.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var f in fieldsEl.EnumerateArray())
                                {
                                    try
                                    {
                                        string fref = f.TryGetProperty("ref", out var frEl) ? (frEl.GetString() ?? "") : "";
                                        string ftext = f.TryGetProperty("text", out var ftx) ? (ftx.GetString() ?? "") : "";
                                        bool fsubmit = f.TryGetProperty("submit", out var fsub) && fsub.ValueKind == JsonValueKind.True;
                                        if (fref.Length == 0) { results.Add("{\"ref\":\"\",\"ok\":false,\"err\":\"ref missing\"}"); continue; }
                                        using (var doc2 = JsonDocument.Parse("{\"ref\":" + JsonSerializer.Serialize(fref) + "}"))
                                        {
                                            var t = await FindTarget(doc2.RootElement, true);
                                            if (t == null || !t.Value.TryGetProperty("found", out var ffound) || ffound.ValueKind != JsonValueKind.True)
                                            {
                                                results.Add("{\"ref\":" + JsonSerializer.Serialize(fref) + ",\"ok\":false,\"err\":\"not found\"}");
                                                continue;
                                            }
                                            if (t.Value.TryGetProperty("password", out var fpw) && fpw.ValueKind == JsonValueKind.True && !force)
                                            {
                                                results.Add("{\"ref\":" + JsonSerializer.Serialize(fref) + ",\"ok\":false,\"needsConfirm\":true,\"label\":\"password field\"}");
                                                continue;
                                            }
                                            int fx = t.Value.GetProperty("x").GetInt32();
                                            int fy = t.Value.GetProperty("y").GetInt32();
                                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mousePressed\",\"x\":" + fx + ",\"y\":" + fy + ",\"button\":\"left\",\"clickCount\":1}");
                                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseReleased\",\"x\":" + fx + ",\"y\":" + fy + ",\"button\":\"left\",\"clickCount\":1}");
                                            await _content.CoreWebView2.ExecuteScriptAsync("document.activeElement && document.activeElement.select && document.activeElement.select()");
                                            await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.insertText", "{\"text\":" + JsonSerializer.Serialize(ftext) + "}");
                                            if (fsubmit)
                                            {
                                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyDown\",\"key\":\"Enter\",\"code\":\"Enter\",\"windowsVirtualKeyCode\":13}");
                                                await _content.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", "{\"type\":\"keyUp\",\"key\":\"Enter\",\"code\":\"Enter\",\"windowsVirtualKeyCode\":13}");
                                                await Task.Delay(900);
                                            }
                                            results.Add("{\"ref\":" + JsonSerializer.Serialize(fref) + ",\"ok\":true}");
                                            await Task.Delay(120);
                                        }
                                    }
                                    catch (Exception fex) { results.Add("{\"ok\":false,\"err\":" + JsonSerializer.Serialize(fex.Message) + "}"); }
                                }
                            }
                            data = "{\"ok\":true,\"results\":[" + string.Join(",", results) + "]}";
                            break;
                        }
                    default:
                        ok = false;
                        data = "{\"ok\":false,\"err\":\"unknown tool\"}";
                        break;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                data = JsonSerializer.Serialize(new { ok = false, err = ex.Message });
            }
            PostChrome(new { type = "aiToolResult", id, name, ok, data });
        }

        private void ToggleMax()
        {
            if (!_isMax)
            {
                _restoreBounds = Bounds;
                Bounds = Screen.FromControl(this).WorkingArea;
                _isMax = true;
            }
            else
            {
                Bounds = _restoreBounds;
                _isMax = false;
            }
        }

        private void ShowPage(string url)
        {
            _pageShown = true;
            string cur = "";
            try { cur = _content.CoreWebView2 != null ? (_content.CoreWebView2.Source ?? "") : ""; } catch { }
            // The design echoes the page url back after every navigation (it learns it from
            // the url message). Navigating to the url the webview is already on reloads the
            // page and wipes the back/forward history, so only navigate when it really differs.
            bool same = string.Equals(cur, url, StringComparison.OrdinalIgnoreCase)
                || string.Equals(cur.TrimEnd('/'), url.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
            if (!same && _shownUrl != url)
            {
                _shownUrl = url;
                try { _content.CoreWebView2.Navigate(url); } catch { }
            }
            ApplyFrame();
        }
    }
}
