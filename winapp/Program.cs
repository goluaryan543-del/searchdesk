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
        public const string Version = "5.0.0";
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
        private const int ChromeHeight = 116;
        private const int RailWidth = 48;
        private const int PanelWidth = 374;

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
                    string value = doc.RootElement.TryGetProperty("value", out var valEl) ? (valEl.GetString() ?? "") : "";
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
                        case "sidepanel":
                            _sidePanel = _sidePanel == value ? "" : value;
                            _sideOpen = true;
                            LayoutAll();
                            SendSide();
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

        private static readonly string ChromeHtml =
            "<!doctype html><html><head><meta charset=\"utf-8\"><style>" + Design.Css +
            "</style></head><body>" + Design.ChromeBody + "</body></html>";

        private static readonly string SidebarHtml =
            "<!doctype html><html><head><meta charset=\"utf-8\"><style>" + Design.Css +
            "</style></head><body>" + Design.SidebarBody + "</body></html>";
    }
}
