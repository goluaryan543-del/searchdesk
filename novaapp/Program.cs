using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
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
        public const string Version = "1.0.10";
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
        private int _shotGen;
        private string _sideUrl = "";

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
                ps.AreDefaultContextMenusEnabled = false;
                _content.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    try { _content.CoreWebView2.Navigate(e.Uri); } catch { }
                };
                _content.CoreWebView2.SourceChanged += (s, e) => SendUrl();
                _content.CoreWebView2.NavigationCompleted += (s, e) => SendUrl();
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
                            string did = CrxIdFromUrl(du);
                            if (did.Length == 0) did = CrxIdFromUrl(dfile);
                            _ = DownloadCrxAsync(did, "");
                        }
                        else
                        {
                            string dir = DownloadsDir();
                            string name = Path.GetFileName(dfile);
                            if (string.IsNullOrWhiteSpace(name)) name = "download";
                            e.ResultFilePath = Path.Combine(dir, name);
                            e.Handled = true;
                        }
                    }
                    catch { }
                };

                await _side.EnsureCoreWebView2Async(env);
                var ss = _side.CoreWebView2.Settings;
                ss.UserAgent = CleanUserAgent;
                ss.IsStatusBarEnabled = false;
                ss.AreDefaultContextMenusEnabled = false;
                _side.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    try { _side.CoreWebView2.Navigate(e.Uri); } catch { }
                };

                _ready = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nova start error: " + ex.Message, "Nova");
            }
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
            bool show = _pageShown && !_overlayOn && _frameRect.Width > 1 && _frameRect.Height > 1;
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
            _overlayOn = on;
            int gen = ++_shotGen;
            try
            {
                if (!on)
                {
                    ApplyFrame();
                    if (_chrome.CoreWebView2 != null)
                        _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "pageShot", data = (string)null }));
                    return;
                }
                if (_content.Visible && _content.CoreWebView2 != null)
                {
                    using (var ms = new MemoryStream())
                    {
                        await _content.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
                        if (gen != _shotGen) return;
                        string data = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
                        _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "pageShot", data }));
                        await Task.Delay(30);
                    }
                }
                if (gen == _shotGen && _overlayOn) _content.Visible = false;
            }
            catch { }
        }

        // The real Downloads folder (it can be redirected, e.g. to OneDrive).
        private static string DownloadsDir()
        {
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

        // Chrome Web Store extension download. The old "response=redirect" endpoint now
        // mostly answers 204/HTML, so ask the update service for XML (response=update_2)
        // and fetch the package from the codebase URL it returns.
        private async Task DownloadCrxAsync(string id, string url)
        {
            bool ok = false;
            string path = "";
            string err = "";
            string crxName = "";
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
                    http.Timeout = TimeSpan.FromSeconds(90);
                    http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
                    http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
                    string fileUrl = "";
                    // 1) update service XML: response=update_2 answers with the real codebase URL
                    if (id.Length > 0)
                    {
                        try
                        {
                            string xmlUrl = "https://clients2.google.com/service/update2/crx?response=update_2&prodversion=131.0.0.0&acceptformat=crx3&x=id%3D" + id + "%26uc";
                            string xml = await http.GetStringAsync(xmlUrl);
                            var m = Regex.Match(xml ?? "", "codebase=\"([^\"]+)\"");
                            if (m.Success) fileUrl = m.Groups[1].Value.Replace("&amp;", "&");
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
                        byte[] bytes = await http.GetByteArrayAsync(fileUrl);
                        if (bytes != null && bytes.Length > 1000)
                        {
                            string nm = CrxName(bytes);
                            string safe = string.Concat(nm.Split(Path.GetInvalidFileNameChars()));
                            if (string.IsNullOrWhiteSpace(safe)) safe = "extension-" + (id.Length > 0 ? id : "nova");
                            path = Path.Combine(dir, safe + ".crx");
                            File.WriteAllBytes(path, bytes);
                            crxName = nm.Length > 0 ? nm : safe;
                            ok = true;
                        }
                        else err = "The store returned an empty file";
                    }
                    else err = "This extension is not available from the store";
                }
            }
            catch (Exception ex) { err = ex.Message; }
            try
            {
                if (_chrome.CoreWebView2 != null)
                    _chrome.CoreWebView2.PostWebMessageAsJson(
                        JsonSerializer.Serialize(new { type = "crxResult", ok, id, path, err, name = crxName }));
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
            if (_shownUrl != url)
            {
                _shownUrl = url;
                try { _content.CoreWebView2.Navigate(url); } catch { }
            }
            ApplyFrame();
        }
    }
}
