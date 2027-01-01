using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SearchDesk
{
    internal static class Program
    {
        public const string Version = "7.2.1";

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private static readonly IntPtr HTCAPTION = (IntPtr)2;

        private const string CleanUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0";

        private readonly WebView2 _chrome = new WebView2();   // the design (top bar + start page)
        private readonly WebView2 _content = new WebView2();  // the web page, over the viewport frame
        private CoreWebView2Environment _env;
        private bool _isMax;
        private Rectangle _restoreBounds;
        private bool _ready;
        private readonly System.Collections.Generic.Dictionary<string, string> _tabUrls =
            new System.Collections.Generic.Dictionary<string, string>();
        private string _activeTab = "";
        private string _shownUrl = "";

        public MainForm()
        {
            Text = "SearchDesk " + Program.Version;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 860);
            MinimumSize = new Size(820, 560);
            BackColor = Color.White;

            _chrome.Dock = DockStyle.Fill;
            _content.Visible = false;
            Controls.Add(_chrome);
            Controls.Add(_content);

            Load += async (sender, args) => await InitAsync();
        }

        private static string DesignHtml()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream("SearchDesk.design.html"))
            using (var reader = new StreamReader(stream))
            {
                string html = reader.ReadToEnd();
                return html.Replace("</body>", GlueScript + "</body>");
            }
        }

        private async Task InitAsync()
        {
            try
            {
                string dataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SearchDesk", "WebView2");
                Directory.CreateDirectory(dataDir);
                _env = await CoreWebView2Environment.CreateAsync(
                    null, dataDir,
                    new CoreWebView2EnvironmentOptions("--disable-blink-features=AutomationControlled"));

                await _chrome.EnsureCoreWebView2Async(_env);
                var cs = _chrome.CoreWebView2.Settings;
                cs.AreDefaultContextMenusEnabled = false;
                cs.AreDevToolsEnabled = false;
                cs.IsStatusBarEnabled = false;
                cs.IsZoomControlEnabled = false;
                _chrome.CoreWebView2.WebMessageReceived += OnChromeMessage;
                _chrome.CoreWebView2.NavigateToString(DesignHtml());

                await _content.EnsureCoreWebView2Async(_env);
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

                _ready = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("SearchDesk start error: " + ex.Message, "SearchDesk");
            }
        }

        private void SendUrl()
        {
            try
            {
                if (!_ready || _chrome.CoreWebView2 == null) return;
                string url = _content.CoreWebView2.Source ?? "";
                string title = _content.CoreWebView2.DocumentTitle ?? "";
                _shownUrl = url;
                if (_activeTab.Length > 0 && url.Length > 0) _tabUrls[_activeTab] = url;
                _chrome.CoreWebView2.PostWebMessageAsJson(
                    JsonSerializer.Serialize(new { type = "url", value = url, title = title }));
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
                    string action = doc.RootElement.GetProperty("action").GetString() ?? "";
                    switch (action)
                    {
                        case "tabs":
                            HandleTabs(doc.RootElement);
                            break;
                        case "search":
                            string q = doc.RootElement.TryGetProperty("q", out var qEl) ? (qEl.GetString() ?? "") : "";
                            if (q.Length > 0) OpenGoogle(q);
                            break;
                        case "rect":
                            int x = doc.RootElement.GetProperty("x").GetInt32();
                            int y = doc.RootElement.GetProperty("y").GetInt32();
                            int w = doc.RootElement.GetProperty("w").GetInt32();
                            int h = doc.RootElement.GetProperty("h").GetInt32();
                            _content.Bounds = new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h));
                            break;
                        case "back":
                            if (_content.CoreWebView2.CanGoBack) _content.CoreWebView2.GoBack();
                            break;
                        case "forward":
                            if (_content.CoreWebView2.CanGoForward) _content.CoreWebView2.GoForward();
                            break;
                        case "reload":
                            if (_content.Visible) _content.CoreWebView2.Reload();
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
                        case "dragstart":
                            ReleaseCapture();
                            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero);
                            break;
                    }
                }
            }
            catch { }
        }

        private void HandleTabs(JsonElement root)
        {
            try
            {
                if (root.TryGetProperty("active", out var aEl))
                    _activeTab = aEl.GetString() ?? "";

                // drop urls of tabs that no longer exist
                var alive = new System.Collections.Generic.HashSet<string>();
                if (root.TryGetProperty("tabs", out var tEl) && tEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var t in tEl.EnumerateArray())
                    {
                        string id = t.TryGetProperty("id", out var iEl) ? (iEl.GetString() ?? "") : "";
                        if (id.Length > 0) alive.Add(id);
                    }
                }
                foreach (var key in new System.Collections.Generic.List<string>(_tabUrls.Keys))
                    if (!alive.Contains(key)) _tabUrls.Remove(key);

                ShowActiveTab();
            }
            catch { }
        }

        private void ShowActiveTab()
        {
            string url = "";
            if (_activeTab.Length > 0 && _tabUrls.TryGetValue(_activeTab, out var u)) url = u ?? "";

            if (url.Length == 0)
            {
                _content.Visible = false;   // this tab is a start page -> show the design
                _shownUrl = "";
                return;
            }
            _content.Visible = true;
            _content.BringToFront();
            if (_shownUrl != url)
            {
                try { _content.CoreWebView2.Navigate(url); } catch { }
            }
        }

        private void OpenGoogle(string query)
        {
            string url = "https://www.google.com/search?q=" + Uri.EscapeDataString(query);
            if (_activeTab.Length > 0) _tabUrls[_activeTab] = url;
            _content.Visible = true;
            _content.BringToFront();
            _shownUrl = url;
            try { _content.CoreWebView2.Navigate(url); } catch { }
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

        private const string GlueScript = """
<style>
  html,body{height:100%;overflow:hidden}
  .browser-shell{height:100%;min-height:0}
  .workspace-body{min-height:0}
  .icon-btn{width:34px;height:34px;border-radius:10px;color:#0f172a}
  .icon-btn svg{width:18px;height:18px;stroke-width:2.1}
  .icon-btn:hover:not(:disabled){background:#e6ebf3;color:#000}
  .icon-btn:disabled{opacity:.3}
  .win-btn{width:34px;height:30px;border-radius:9px;color:#0f172a}
  .win-btn svg{width:16px;height:16px;stroke-width:2.1}
  .win-btn:hover{background:#e6ebf3}
  .win-btn.close:hover{background:#e81123;color:#fff}
  .new-tab-btn{width:30px;height:30px;border-radius:9px}
  .new-tab-btn svg{width:18px;height:18px;stroke-width:2.2}
  .new-tab-btn:hover{background:#e6ebf3}
  .omnibox-icon-btn{width:28px;height:28px;color:#334155}
  .omnibox-icon-btn svg{width:16px;height:16px;stroke-width:2}
  .bookmarks-btn{height:28px;font-size:12.5px;font-weight:500;color:#0f172a}
  .bookmarks-btn svg{width:15px;height:15px;stroke-width:2}
  .sidebar-btn{width:34px;height:34px;border-radius:9px}
  .sidebar-btn svg{width:17px;height:17px;stroke-width:2}
  .search-badge-btn{height:24px;font-size:12px}
  .tab-close{width:18px;height:18px}
  .tab-close svg{width:11px;height:11px;stroke-width:2.4}
  .vpn-btn,.menu-boxed-btn,.chat-btn{color:#0f172a}
</style>
<script>
(function () {
  function post(o) { try { window.chrome.webview.postMessage(JSON.stringify(o)); } catch (e) {} }

  var form = document.getElementById('web-search-form');
  var input = document.getElementById('web-search-input');
  if (form) {
    form.addEventListener('submit', function (e) {
      e.preventDefault();
      e.stopPropagation();
      var q = (input && input.value || '').trim();
      if (q) post({ action: 'search', q: q });
    }, true);
  }

  function sendRect() {
    var f = document.querySelector('.viewport-frame');
    if (!f) return;
    var r = f.getBoundingClientRect();
    post({ action: 'rect', x: Math.round(r.left), y: Math.round(r.top), w: Math.round(r.width), h: Math.round(r.height) });
  }
  window.addEventListener('resize', function () { setTimeout(sendRect, 30); });
  window.addEventListener('scroll', function () { window.scrollTo(0, 0); }, true);
  setTimeout(sendRect, 80);
  setTimeout(sendRect, 400);

  ['btn-minimize', 'btn-maximize', 'btn-close-win'].forEach(function (id) {
    var b = document.getElementById(id);
    if (!b) return;
    b.addEventListener('click', function () {
      post({ action: id === 'btn-minimize' ? 'min' : (id === 'btn-maximize' ? 'max' : 'close') });
    }, true);
  });
  var tabBar = document.querySelector('.tab-bar');
  if (tabBar) {
    tabBar.addEventListener('mousedown', function (ev) {
      if (ev.target.closest('button, .tab, input')) return;
      post({ action: 'dragstart' });
    }, true);
  }

  // ---- real tabs: tell the app which tab is open ----
  var tabStrip = document.getElementById('tab-strip');
  var seq = 0;
  function tabId(el) { if (!el.dataset.tabId) el.dataset.tabId = 't' + (++seq); return el.dataset.tabId; }
  function activeTabEl() { return document.querySelector('#tab-strip .tab.active'); }
  function sendTabs() {
    if (!tabStrip) return;
    var tabs = Array.prototype.map.call(tabStrip.querySelectorAll('.tab'), function (t) {
      var ttl = t.querySelector('.tab-title');
      return { id: tabId(t), title: ttl ? ttl.textContent : '', url: t.dataset.url || '' };
    });
    var act = activeTabEl();
    post({ action: 'tabs', tabs: tabs, active: act ? tabId(act) : '' });
    setTimeout(sendRect, 0);
  }
  if (tabStrip) {
    new MutationObserver(function () { setTimeout(sendTabs, 0); })
      .observe(tabStrip, { childList: true, subtree: true, attributes: true, attributeFilter: ['class'] });
    tabStrip.addEventListener('click', function () { setTimeout(sendTabs, 0); }, true);
    setTimeout(sendTabs, 200);
  }

  window.chrome.webview.addEventListener('message', function (ev) {
    try {
      var d = (typeof ev.data === 'string') ? JSON.parse(ev.data) : ev.data;
      if (!d || d.type !== 'url') return;
      var o = document.getElementById('omnibox-input');
      if (o && document.activeElement !== o) o.value = d.value || '';
      var t = activeTabEl();
      if (t) {
        if (d.value) t.dataset.url = d.value;
        if (d.title) {
          var ttl = t.querySelector('.tab-title');
          if (ttl) ttl.textContent = d.title;
        }
      }
    } catch (e) {}
  });
})();
</script>
""";
    }
}
