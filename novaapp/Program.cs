using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Nova
{
    internal static class Program
    {
        public const string Version = "1.0.5";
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
            Controls.Add(_chrome);
            Controls.Add(_content);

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
                string url = _content.CoreWebView2.Source ?? "";
                _chrome.CoreWebView2.PostWebMessageAsJson(
                    JsonSerializer.Serialize(new { type = "url", value = url }));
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
                            // Old protocol: the design now sends the final page rect itself
                            // (frame minus every open overlay), so nothing to do here.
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
                            if (_content.Visible && _content.CoreWebView2.CanGoBack) _content.CoreWebView2.GoBack();
                            break;
                        case "forward":
                            if (_content.Visible && _content.CoreWebView2.CanGoForward) _content.CoreWebView2.GoForward();
                            break;
                        case "reload":
                            if (_content.Visible) _content.CoreWebView2.Reload();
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
            // The page webview only shows while a real page tab is active and the design
            // gave it room: a zero-size rect means a full-screen overlay (snapshot tool)
            // is open, so the page hides and the overlay sits on top.
            bool show = _pageShown && _frameRect.Width > 1 && _frameRect.Height > 1;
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
