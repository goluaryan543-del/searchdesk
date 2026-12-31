using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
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
        public const string Version = "4.0.2";
        public const string Repo = "goluaryan543-del/searchdesk";
        public const string SiteUrl = "https://goluaryan543-del.github.io/searchdesk/?app=1";

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class TabItem
    {
        public string Id;
        public WebView2 View;
        public string Title = "New Tab";
        public string Url = "";
    }

    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private static readonly IntPtr HTCAPTION = (IntPtr)2;
        private const int ChromeHeight = 96;
        private const int RailWidth = 56;
        private const int PanelWidth = 330;

        private readonly WebView2 _chrome = new WebView2();
        private readonly WebView2 _sidebar = new WebView2();
        private readonly Panel _host = new Panel();
        private readonly List<TabItem> _tabs = new List<TabItem>();
        private readonly List<string> _history = new List<string>();
        private readonly List<string> _bookmarks = new List<string>();
        private readonly List<string> _notes = new List<string>();
        private TabItem _active;
        private int _seq;
        private bool _sideOpen;
        private string _sidePanel = "";
        private bool _isMax;
        private Rectangle _restoreBounds;
        private bool _ready;
        private CoreWebView2Environment _env;
        private const string CleanUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0";

        public MainForm()
        {
            Text = "SearchDesk " + Program.Version;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 860);
            MinimumSize = new Size(820, 560);
            BackColor = Color.FromArgb(238, 241, 248);

            _host.BackColor = Color.FromArgb(238, 241, 248);
            Controls.Add(_host);
            Controls.Add(_chrome);
            Controls.Add(_sidebar);

            LoadBookmarks();
            Resize += (s, e) => LayoutAll();
            Load += async (sender, args) => await InitAsync();
        }

        private string DataDir()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SearchDesk");
            Directory.CreateDirectory(dir);
            return dir;
        }

        private void LoadBookmarks()
        {
            try
            {
                string file = Path.Combine(DataDir(), "bookmarks.json");
                if (File.Exists(file))
                {
                    var list = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file));
                    if (list != null) _bookmarks.AddRange(list);
                }
            }
            catch { }
        }

        private void SaveBookmarks()
        {
            try
            {
                File.WriteAllText(Path.Combine(DataDir(), "bookmarks.json"), JsonSerializer.Serialize(_bookmarks));
            }
            catch { }
        }

        private void Note(string text)
        {
            _notes.Insert(0, DateTime.Now.ToString("HH:mm") + "  " + text);
            if (_notes.Count > 30) _notes.RemoveAt(_notes.Count - 1);
            SendSide();
        }

        private async Task InitAsync()
        {
            try
            {
                // persistent profile (cookies survive) + plain browser user-agent
                _env = await CoreWebView2Environment.CreateAsync(
                    null,
                    Path.Combine(DataDir(), "WebView2"),
                    new CoreWebView2EnvironmentOptions("--disable-blink-features=AutomationControlled"));
                await _chrome.EnsureCoreWebView2Async(_env);
                await _sidebar.EnsureCoreWebView2Async(_env);

                var cs = _chrome.CoreWebView2.Settings;
                cs.AreDefaultContextMenusEnabled = false;
                cs.AreDevToolsEnabled = false;
                cs.IsStatusBarEnabled = false;
                cs.IsZoomControlEnabled = false;
                _chrome.CoreWebView2.WebMessageReceived += OnChromeMessage;
                _chrome.CoreWebView2.NavigationCompleted += (s2, e2) => { SendState(); SendSide(); };
                _chrome.CoreWebView2.NavigateToString(ChromeHtml);

                var ss = _sidebar.CoreWebView2.Settings;
                ss.AreDefaultContextMenusEnabled = false;
                ss.AreDevToolsEnabled = false;
                ss.IsStatusBarEnabled = false;
                ss.IsZoomControlEnabled = false;
                _sidebar.CoreWebView2.WebMessageReceived += OnSideMessage;
                _sidebar.CoreWebView2.NavigationCompleted += (s2, e2) => SendSide();
                _sidebar.CoreWebView2.NavigateToString(SidebarHtml);

                _ready = true;
                LayoutAll();
                await NewTabAsync(Program.SiteUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show("SearchDesk start error: " + ex.Message, "SearchDesk");
            }
        }

        private void LayoutAll()
        {
            int side = _sideOpen ? (_sidePanel.Length > 0 ? PanelWidth : RailWidth) : 0;
            _sidebar.Visible = _sideOpen;
            _sidebar.Bounds = new Rectangle(0, 0, side, ClientSize.Height);
            _chrome.Bounds = new Rectangle(side, 0, Math.Max(200, ClientSize.Width - side), ChromeHeight);
            _host.Bounds = new Rectangle(side, ChromeHeight, Math.Max(200, ClientSize.Width - side), Math.Max(100, ClientSize.Height - ChromeHeight));
        }

        // ---------------- tabs ----------------

        private async Task<TabItem> NewTabAsync(string url)
        {
            var view = new WebView2 { Dock = DockStyle.Fill, Visible = false };
            _host.Controls.Add(view);
            var tab = new TabItem { Id = "t" + (++_seq), View = view, Url = url ?? "" };
            _tabs.Add(tab);
            try
            {
                await view.EnsureCoreWebView2Async(_env);
                var st = view.CoreWebView2.Settings;
                st.AreDefaultContextMenusEnabled = false;
                st.IsStatusBarEnabled = false;
                st.UserAgent = CleanUserAgent;
                view.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    var ignored = NewTabAsync(e.Uri);
                };
                view.CoreWebView2.SourceChanged += (s, e) => Touch(tab);
                view.CoreWebView2.DocumentTitleChanged += (s, e) => Touch(tab);
                view.CoreWebView2.NavigationCompleted += async (s, e) =>
                {
                    Touch(tab);
                    try
                    {
                        await view.CoreWebView2.ExecuteScriptAsync(
                            "document.body && document.body.classList.add('app-mode')");
                    }
                    catch { }
                };
                if (!string.IsNullOrEmpty(url)) view.CoreWebView2.Navigate(url);
            }
            catch { }
            Activate(tab);
            Note("New tab opened");
            return tab;
        }

        private void Touch(TabItem tab)
        {
            try
            {
                tab.Url = tab.View.CoreWebView2.Source ?? tab.Url;
                string title = tab.View.CoreWebView2.DocumentTitle;
                if (!string.IsNullOrEmpty(title)) tab.Title = title;
                if (!string.IsNullOrEmpty(tab.Url))
                {
                    string entry = tab.Title + " | " + tab.Url;
                    if (!_history.Contains(entry))
                    {
                        _history.Insert(0, entry);
                        if (_history.Count > 100) _history.RemoveAt(_history.Count - 1);
                    }
                }
            }
            catch { }
            if (tab == _active) SendState();
        }

        private void Activate(TabItem tab)
        {
            _active = tab;
            foreach (var t in _tabs) t.View.Visible = (t == tab);
            SendState();
        }

        private void CloseTab(string id)
        {
            var tab = _tabs.FirstOrDefault(t => t.Id == id);
            if (tab == null) return;
            int index = _tabs.IndexOf(tab);
            _tabs.Remove(tab);
            try { _host.Controls.Remove(tab.View); tab.View.Dispose(); } catch { }
            if (_active == tab)
            {
                if (_tabs.Count == 0) { var ignored = NewTabAsync(Program.SiteUrl); return; }
                Activate(_tabs[Math.Min(index, _tabs.Count - 1)]);
            }
            else SendState();
        }

        private void SendState()
        {
            try
            {
                if (!_ready || _chrome.CoreWebView2 == null) return;
                var payload = new
                {
                    type = "state",
                    tabs = _tabs.Select(t => new { id = t.Id, title = t.Title, url = t.Url }).ToArray(),
                    active = _active == null ? "" : _active.Id,
                    url = _active == null ? "" : _active.Url,
                    canBack = _active != null && _active.View.CoreWebView2 != null && _active.View.CoreWebView2.CanGoBack,
                    canForward = _active != null && _active.View.CoreWebView2 != null && _active.View.CoreWebView2.CanGoForward,
                    bookmarked = _active != null && _bookmarks.Contains(_active.Url),
                    sideOpen = _sideOpen
                };
                _chrome.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
            }
            catch { }
        }

        private void SendSide()
        {
            try
            {
                if (!_ready || _sidebar.CoreWebView2 == null) return;
                var payload = new
                {
                    type = "side",
                    panel = _sidePanel,
                    history = _history.Take(40).ToArray(),
                    bookmarks = _bookmarks.ToArray(),
                    notes = _notes.ToArray()
                };
                _sidebar.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
            }
            catch { }
        }

        private static string NormalizeUrl(string url)
        {
            url = (url ?? "").Trim();
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return url;
            if (url.Contains(" ") || !url.Contains("."))
                return "https://www.google.com/search?q=" + Uri.EscapeDataString(url);
            return "https://" + url;
        }

        private void NavigateActive(string url)
        {
            if (_active == null) { var ignored = NewTabAsync(NormalizeUrl(url)); return; }
            try { _active.View.CoreWebView2.Navigate(NormalizeUrl(url)); } catch { }
        }

        // ---------------- chrome messages ----------------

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
                    string id = doc.RootElement.TryGetProperty("id", out var idEl) ? (idEl.GetString() ?? "") : "";
                    string url = doc.RootElement.TryGetProperty("url", out var uEl) ? (uEl.GetString() ?? "") : "";
                    switch (action)
                    {
                        case "newtab":
                            { var ignored = NewTabAsync(Program.SiteUrl); }
                            break;
                        case "closetab":
                            CloseTab(id);
                            break;
                        case "switchtab":
                            var tab = _tabs.FirstOrDefault(t => t.Id == id);
                            if (tab != null) Activate(tab);
                            break;
                        case "back":
                            if (_active != null && _active.View.CoreWebView2.CanGoBack) _active.View.CoreWebView2.GoBack();
                            break;
                        case "forward":
                            if (_active != null && _active.View.CoreWebView2.CanGoForward) _active.View.CoreWebView2.GoForward();
                            break;
                        case "reload":
                            if (_active != null) _active.View.CoreWebView2.Reload();
                            break;
                        case "home":
                            NavigateActive(Program.SiteUrl);
                            break;
                        case "navigate":
                            NavigateActive(url);
                            break;
                        case "bookmark":
                            ToggleBookmark();
                            break;
                        case "toggleside":
                            _sideOpen = !_sideOpen;
                            if (!_sideOpen) _sidePanel = "";
                            LayoutAll();
                            SendSide();
                            SendState();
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

        private void ToggleBookmark()
        {
            if (_active == null || string.IsNullOrEmpty(_active.Url)) return;
            if (_bookmarks.Contains(_active.Url)) _bookmarks.Remove(_active.Url);
            else
            {
                _bookmarks.Insert(0, _active.Url);
                Note("Bookmark saved");
            }
            SaveBookmarks();
            SendState();
            SendSide();
        }

        // ---------------- sidebar messages ----------------

        private void OnSideMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string raw;
            try { raw = e.TryGetWebMessageAsString(); } catch { return; }
            if (string.IsNullOrEmpty(raw)) return;
            try
            {
                using (var doc = JsonDocument.Parse(raw))
                {
                    string action = doc.RootElement.GetProperty("action").GetString() ?? "";
                    string value = doc.RootElement.TryGetProperty("value", out var vEl) ? (vEl.GetString() ?? "") : "";
                    if (action == "panel")
                    {
                        _sidePanel = _sidePanel == value ? "" : value;
                        _sideOpen = true;
                        LayoutAll();
                        SendSide();
                    }
                    else if (action == "closepanel")
                    {
                        _sidePanel = "";
                        LayoutAll();
                        SendSide();
                    }
                    else if (action == "navigate")
                    {
                        NavigateActive(value);
                    }
                    else if (action == "newtab")
                    {
                        var ignored = NewTabAsync(NormalizeUrl(value));
                    }
                }
            }
            catch { }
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

        private const string ChromeHtml = """
<!doctype html>
<html><head><meta charset="utf-8">
<style>
  html,body{margin:0;height:100%;font-family:"Google Sans","Segoe UI",system-ui,sans-serif;background:#eef1f8;overflow:hidden}
  body{display:flex;flex-direction:column;gap:6px;padding:8px 10px;box-sizing:border-box}
  .row{display:flex;align-items:center;gap:8px;min-width:0}
  .tabs{display:flex;align-items:center;gap:6px;flex:1;min-width:0;overflow:hidden}
  .tab{display:flex;align-items:center;gap:8px;background:rgba(255,255,255,.55);border-radius:14px;height:36px;padding:0 8px 0 12px;max-width:220px;min-width:90px;font-size:12px;font-weight:500;color:#5b6478;cursor:pointer;border:1px solid transparent;transition:background .15s,color .15s,border-color .15s}
  .tab:hover{background:rgba(255,255,255,.85);color:#1c2233}
  .tab.active{background:#fff;color:#1c2233;border-color:rgba(28,34,51,.08);box-shadow:0 4px 14px -8px rgba(40,50,90,.45)}
  .tab .dot{width:15px;height:15px;border-radius:50%;background:conic-gradient(#ea4335,#fbbc05,#34a853,#4285f4,#ea4335);flex:none}
  .tab .ttl{flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .tab .x{width:22px;height:22px;border-radius:999px;display:grid;place-items:center;border:0;background:transparent;color:#8a94a6;font-size:12px;cursor:pointer;flex:none}
  .tab .x:hover{background:rgba(28,34,51,.1);color:#1c2233}
  .sp{flex:1;height:36px;cursor:grab}
  button{border:0;background:transparent;cursor:pointer;font:inherit;color:#5b6478}
  .ic{width:34px;height:34px;border-radius:999px;display:grid;place-items:center;font-size:15px;transition:background .15s,color .15s,transform .12s}
  .ic:hover{background:rgba(28,34,51,.09);color:#1c2233}
  .ic:active{transform:scale(.94)}
  .ic[disabled]{opacity:.32;cursor:default}
  .ic[disabled]:hover{background:transparent;color:#5b6478}
  .nav{width:36px;height:36px;border-radius:12px;display:grid;place-items:center;background:rgba(255,255,255,.6);border:1px solid rgba(28,34,51,.06);transition:background .15s,border-color .15s,transform .12s,box-shadow .15s}
  .nav:hover{background:#fff;border-color:rgba(28,34,51,.14);box-shadow:0 4px 12px -6px rgba(40,50,90,.5)}
  .nav:active{transform:scale(.95)}
  .nav[disabled]{opacity:.35;cursor:default;box-shadow:none}
  .nav svg{width:16px;height:16px;stroke:currentColor;fill:none;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}
  .pill{height:36px;border-radius:999px;background:rgba(255,255,255,.7);padding:0 14px;font-size:12px;font-weight:500;color:#1c2233;transition:background .15s}
  .pill:hover{background:#fff}
  .addr{flex:1;height:36px;border-radius:999px;background:rgba(255,255,255,.88);display:flex;align-items:center;padding:0 14px;font-size:13px;color:#5b6478;outline:none;border:1px solid transparent;transition:border-color .15s,background .15s}
  .addr:focus{background:#fff;border-color:rgba(59,108,246,.45)}
  .star{font-size:15px}
  .star.on{color:#f0b400}
</style></head>
<body>
  <div class="row">
    <div class="tabs" id="tabs"></div>
    <button class="ic" id="newtab" title="New tab">+</button>
    <div class="sp" id="drag" title="Drag window"></div>
    <button class="pill" id="ai">&#10022; AI Chat</button>
    <button class="ic" id="min" title="Minimise">&#8211;</button>
    <button class="ic" id="max" title="Full screen">&#9633;</button>
    <button class="ic" id="close" title="Close">&#10005;</button>
  </div>
  <div class="row">
    <button class="nav" id="back" title="Back"><svg viewBox="0 0 24 24"><path d="M19 12H5M11 6l-6 6 6 6"/></svg></button>
    <button class="nav" id="fwd" title="Forward"><svg viewBox="0 0 24 24"><path d="M5 12h14M13 6l6 6-6 6"/></svg></button>
    <button class="nav" id="reload" title="Reload"><svg viewBox="0 0 24 24"><path d="M20 12a8 8 0 1 1-2.3-5.7"/><path d="M20 4v4h-4"/></svg></button>
    <button class="nav" id="home" title="Home"><svg viewBox="0 0 24 24"><path d="M4 11l8-6 8 6"/><path d="M6 10v9h12v-9"/></svg></button>
    <input class="addr" id="addr" spellcheck="false" placeholder="Search or enter address">
    <button class="ic star" id="star" title="Bookmark">&#9734;</button>
    <button class="ic" id="side" title="Sidebar">&#9776;</button>
  </div>
<script>
  function post(o){ try { window.chrome.webview.postMessage(JSON.stringify(o)); } catch(e){} }
  var tabsEl = document.getElementById('tabs');
  var addr = document.getElementById('addr');
  var star = document.getElementById('star');
  var back = document.getElementById('back'), fwd = document.getElementById('fwd');

  document.getElementById('newtab').onclick = function(){ post({action:'newtab'}); };
  document.getElementById('min').onclick = function(){ post({action:'min'}); };
  document.getElementById('max').onclick = function(){ post({action:'max'}); };
  document.getElementById('close').onclick = function(){ post({action:'close'}); };
  document.getElementById('drag').onmousedown = function(){ post({action:'dragstart'}); };
  document.getElementById('ai').onclick = function(){ post({action:'navigate', url:'https://chatgpt.com/'}); };
  back.onclick = function(){ post({action:'back'}); };
  fwd.onclick = function(){ post({action:'forward'}); };
  document.getElementById('reload').onclick = function(){ post({action:'reload'}); };
  document.getElementById('home').onclick = function(){ post({action:'home'}); };
  document.getElementById('side').onclick = function(){ post({action:'toggleside'}); };
  star.onclick = function(){ post({action:'bookmark'}); };
  addr.onkeydown = function(e){ if (e.key === 'Enter') { post({action:'navigate', url: addr.value}); addr.blur(); } };
  addr.onfocus = function(){ addr.select(); };

  function drawTabs(tabs, active){
    tabsEl.textContent = '';
    (tabs || []).forEach(function(t){
      var el = document.createElement('div');
      el.className = 'tab' + (t.id === active ? ' active' : '');
      el.title = t.title;
      var dot = document.createElement('span'); dot.className = 'dot';
      var ttl = document.createElement('span'); ttl.className = 'ttl'; ttl.textContent = t.title || 'New Tab';
      var x = document.createElement('button'); x.className = 'x'; x.textContent = '\u2715'; x.title = 'Close tab';
      x.onclick = function(ev){ ev.stopPropagation(); post({action:'closetab', id: t.id}); };
      el.onclick = function(){ post({action:'switchtab', id: t.id}); };
      el.appendChild(dot); el.appendChild(ttl); el.appendChild(x);
      tabsEl.appendChild(el);
    });
  }

  window.chrome.webview.addEventListener('message', function(ev){
    try {
      var d = (typeof ev.data === 'string') ? JSON.parse(ev.data) : ev.data;
      if (!d || d.type !== 'state') return;
      drawTabs(d.tabs, d.active);
      if (document.activeElement !== addr) addr.value = d.url || '';
      back.disabled = !d.canBack;
      fwd.disabled = !d.canForward;
      star.className = 'ic star' + (d.bookmarked ? ' on' : '');
      star.textContent = d.bookmarked ? '\u2605' : '\u2606';
    } catch(e){}
  });
</script>
</body></html>
""";

        private const string SidebarHtml = """
<!doctype html>
<html><head><meta charset="utf-8">
<style>
  html,body{margin:0;height:100%;font-family:"Google Sans","Segoe UI",system-ui,sans-serif;background:#eef1f8;overflow:hidden}
  body{display:flex;height:100%}
  .rail{width:56px;flex:none;display:flex;flex-direction:column;align-items:center;gap:6px;padding:10px 0;box-sizing:border-box;border-right:1px solid rgba(28,34,51,.07)}
  .rail button{width:38px;height:38px;border-radius:12px;border:0;background:transparent;cursor:pointer;font-size:16px;color:#5b6478;display:grid;place-items:center;transition:background .15s,color .15s,transform .12s}
  .rail button:hover{background:rgba(28,34,51,.09);color:#1c2233}
  .rail button:active{transform:scale(.94)}
  .rail button.on{background:#fff;color:#1c2233;box-shadow:0 4px 12px -8px rgba(40,50,90,.5)}
  .sep{width:26px;height:1px;background:rgba(28,34,51,.12);margin:6px 0}
  .panel{flex:1;min-width:0;display:none;flex-direction:column;overflow:hidden;background:rgba(255,255,255,.7)}
  .panel.open{display:flex}
  .head{display:flex;align-items:center;gap:8px;padding:12px 14px;font-size:13px;font-weight:600;color:#1c2233;border-bottom:1px solid rgba(28,34,51,.08)}
  .head button{margin-left:auto;border:0;background:transparent;cursor:pointer;font-size:14px;color:#5b6478}
  .list{flex:1;overflow:auto;padding:8px}
  .item{display:block;width:100%;text-align:left;border:0;background:transparent;border-radius:10px;padding:8px 10px;font-size:12px;color:#1c2233;cursor:pointer;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .item:hover{background:rgba(28,34,51,.07)}
  .empty{padding:14px;font-size:12px;color:#8a94a6}
</style></head>
<body>
  <div class="rail">
    <button id="history" title="History">&#128337;</button>
    <button id="bookmarks" title="Bookmarks">&#9733;</button>
    <button id="notes" title="Notifications">&#128276;</button>
    <div class="sep"></div>
    <button data-url="https://www.instagram.com/" title="Instagram">&#128247;</button>
    <button data-url="https://www.youtube.com/" title="YouTube">&#9654;</button>
    <button data-url="https://mail.google.com/" title="Gmail">&#9993;</button>
    <button data-url="https://web.whatsapp.com/" title="WhatsApp">&#128172;</button>
    <button data-url="https://x.com/" title="X">&#120143;</button>
    <button data-url="https://chatgpt.com/" title="ChatGPT">&#10022;</button>
  </div>
  <div class="panel" id="panel">
    <div class="head"><span id="ptitle">History</span><button id="pclose">&#10005;</button></div>
    <div class="list" id="plist"></div>
  </div>
<script>
  function post(o){ try { window.chrome.webview.postMessage(JSON.stringify(o)); } catch(e){} }
  var panel = document.getElementById('panel');
  var plist = document.getElementById('plist');
  var ptitle = document.getElementById('ptitle');
  var buttons = {history:'History', bookmarks:'Bookmarks', notes:'Notifications'};
  var current = '';

  ['history','bookmarks','notes'].forEach(function(k){
    document.getElementById(k).onclick = function(){ post({action:'panel', value:k}); };
  });
  document.querySelectorAll('.rail button[data-url]').forEach(function(b){
    b.onclick = function(){ post({action:'navigate', value: b.getAttribute('data-url')}); };
  });
  document.getElementById('pclose').onclick = function(){ post({action:'closepanel'}); };

  function render(d){
    current = d.panel || '';
    Object.keys(buttons).forEach(function(k){
      document.getElementById(k).classList.toggle('on', current === k);
    });
    panel.classList.toggle('open', current !== '');
    if (!current) return;
    ptitle.textContent = buttons[current];
    var items = current === 'history' ? (d.history || []) : (current === 'bookmarks' ? (d.bookmarks || []) : (d.notes || []));
    plist.textContent = '';
    if (!items.length) {
      var e = document.createElement('div'); e.className = 'empty'; e.textContent = 'Kuch nahi hai abhi.';
      plist.appendChild(e);
      return;
    }
    items.forEach(function(it){
      var b = document.createElement('button'); b.className = 'item';
      if (current === 'history') {
        var parts = String(it).split(' | ');
        b.textContent = parts[0] || parts[1] || it;
        b.title = parts[1] || '';
        b.onclick = function(){ post({action:'navigate', value: parts[1] || parts[0]}); };
      } else {
        b.textContent = it;
        b.title = it;
        if (current === 'bookmarks') b.onclick = function(){ post({action:'navigate', value: it}); };
      }
      plist.appendChild(b);
    });
  }

  window.chrome.webview.addEventListener('message', function(ev){
    try { var d = (typeof ev.data === 'string') ? JSON.parse(ev.data) : ev.data; if (d && d.type === 'side') render(d); } catch(e){}
  });
</script>
</body></html>
""";
    }
}
