using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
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
        public const string Version = "8.3.5";
        public const string SiteUrl = "https://goluaryan543-del.github.io/searchdesk/new/";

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
        private readonly WebView2 _chrome = new WebView2();
        private readonly WebView2 _content = new WebView2();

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
        private Rectangle _pageBounds = Rectangle.Empty;
        private bool _overlayActive;
        private bool _overlayKeepPage;
        private int _overlayClipTop;
        private int _overlayClipLeft;
        private int _overlayClipRight;
        private readonly Dictionary<string, DownloadInfo> _downloads = new Dictionary<string, DownloadInfo>();

        private sealed class DownloadInfo
        {
            public string id { get; set; }
            public string name { get; set; }
            public string status { get; set; }
            public bool ok { get; set; }
        }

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

        private async Task InitAsync()
        {
            try
            {
                string dataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SearchDesk", "WebView2");
                Directory.CreateDirectory(dataDir);
                var env = await CoreWebView2Environment.CreateAsync(
                    null, dataDir,
                    new CoreWebView2EnvironmentOptions("--disable-blink-features=AutomationControlled"));

                await _chrome.EnsureCoreWebView2Async(env);
                var cs = _chrome.CoreWebView2.Settings;
                cs.IsStatusBarEnabled = false;
                cs.AreDefaultContextMenusEnabled = false;
                cs.IsWebMessageEnabled = true;
                _chrome.CoreWebView2.WebMessageReceived += OnChromeMessage;
                _chrome.CoreWebView2.Navigate(Program.SiteUrl);

                await _content.EnsureCoreWebView2Async(env);
                var ps = _content.CoreWebView2.Settings;
                ps.UserAgent = CleanUserAgent;
                ps.IsStatusBarEnabled = false;
                ps.AreDefaultContextMenusEnabled = false;
                TrackDownloads(_chrome.CoreWebView2);
                TrackDownloads(_content.CoreWebView2);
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
                MessageBox.Show("SearchDesk start error: " + ex.Message, "SearchDesk");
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

        private void TrackDownloads(CoreWebView2 core)
        {
            core.DownloadStarting += (s, e) =>
            {
                var operation = e.DownloadOperation;
                string id = Guid.NewGuid().ToString("N");
                string fileName = Path.GetFileName(operation.ResultFilePath);
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    try { fileName = Path.GetFileName(new Uri(operation.Uri).LocalPath); } catch { fileName = "download"; }
                }
                var info = new DownloadInfo { id = id, name = fileName, status = "Downloading", ok = false };
                _downloads[id] = info;
                SendDownloads();
                operation.StateChanged += (sender, args) =>
                {
                    if (operation.State == CoreWebView2DownloadState.Completed)
                    {
                        info.status = "Download complete";
                        info.ok = true;
                    }
                    else if (operation.State == CoreWebView2DownloadState.Interrupted)
                    {
                        info.status = "Download interrupted";
                        info.ok = false;
                    }
                    else
                    {
                        info.status = "Downloading";
                        info.ok = false;
                    }
                    SendDownloads();
                };
            };
        }

        private void SendDownloads()
        {
            try
            {
                if (!_ready || _chrome.CoreWebView2 == null) return;
                _chrome.CoreWebView2.PostWebMessageAsJson(
                    JsonSerializer.Serialize(new { type = "downloads", items = new List<DownloadInfo>(_downloads.Values) }));
            }
            catch { }
        }

        private void OnChromeMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                // Accept both WebView2 string messages and structured JSON messages.
                using (var envelope = JsonDocument.Parse(e.WebMessageAsJson))
                {
                    JsonElement root = envelope.RootElement;
                    JsonDocument nested = null;
                    if (root.ValueKind == JsonValueKind.String)
                    {
                        nested = JsonDocument.Parse(root.GetString() ?? "");
                        root = nested.RootElement;
                    }

                    try
                    {
                        if (root.ValueKind != JsonValueKind.Object) return;
                        string type = root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String
                            ? (tEl.GetString() ?? "") : "";

                        switch (type)
                        {
                            case "rect":
                                // React reports CSS pixels; scale to the WinForms device coordinates.
                                double dpiScale = DeviceDpi / 96.0;
                                int x = (int)Math.Round(root.GetProperty("x").GetInt32() * dpiScale);
                                int y = (int)Math.Round(root.GetProperty("y").GetInt32() * dpiScale);
                                int w = (int)Math.Round(root.GetProperty("w").GetInt32() * dpiScale);
                                int h = (int)Math.Round(root.GetProperty("h").GetInt32() * dpiScale);
                                // Keep the native page WebView to the right of the 48-DIP sidebar rail.
                                // The page WebView is a separate HWND and otherwise sits above the React
                                // shell, swallowing hover/click events intended for the sidebar.
                                int railWidth = (int)Math.Ceiling(48 * dpiScale);
                                _pageBounds = new Rectangle(
                                    x + railWidth, y, Math.Max(1, w - railWidth), Math.Max(1, h));
                                if (!string.IsNullOrWhiteSpace(_shownUrl))
                                    ApplyPageBounds();
                                break;
                            case "navigate":
                            case "show":
                                string url = root.TryGetProperty("url", out var uEl) ? (uEl.GetString() ?? "") : "";
                                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                                    ShowPage(uri.ToString());
                                break;
                            case "hide":
                                _overlayActive = false;
                                _content.Visible = false;
                                _shownUrl = "";
                                break;
                            case "clearDownloads":
                                _downloads.Clear();
                                SendDownloads();
                                break;
                            case "overlay":
                                _overlayActive = root.TryGetProperty("open", out var openEl) &&
                                    openEl.ValueKind == JsonValueKind.True;
                                _overlayKeepPage = root.TryGetProperty("keepPage", out var keepEl) &&
                                    keepEl.ValueKind == JsonValueKind.True;
                                _overlayClipTop = root.TryGetProperty("clipTop", out var clipTopEl) && clipTopEl.TryGetInt32(out var clipTopValue)
                                    ? clipTopValue : 0;
                                _overlayClipLeft = root.TryGetProperty("clipLeft", out var clipLeftEl) && clipLeftEl.TryGetInt32(out var clipLeftValue)
                                    ? clipLeftValue : 0;
                                _overlayClipRight = root.TryGetProperty("clipRight", out var clipRightEl) && clipRightEl.TryGetInt32(out var clipRightValue)
                                    ? clipRightValue : 0;
                                ApplyPageBounds();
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
                                if (_content.Visible && _content.CoreWebView2 != null && _content.CoreWebView2.CanGoBack)
                                    _content.CoreWebView2.GoBack();
                                break;
                            case "forward":
                                if (_content.Visible && _content.CoreWebView2 != null && _content.CoreWebView2.CanGoForward)
                                    _content.CoreWebView2.GoForward();
                                break;
                            case "reload":
                                if (_content.Visible && _content.CoreWebView2 != null)
                                    _content.CoreWebView2.Reload();
                                break;
                            case "dragstart":
                                ReleaseCapture();
                                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero);
                                break;
                        }
                    }
                    finally
                    {
                        nested?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SearchDesk WebView message error: " + ex.Message);
            }
        }

        private void ToggleMax()
        {
            if (_isMax || WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                if (!_restoreBounds.IsEmpty)
                    Bounds = _restoreBounds;
                _isMax = false;
            }
            else
            {
                _restoreBounds = Bounds;
                Bounds = Screen.FromControl(this).WorkingArea;
                _isMax = true;
            }
        }

        private void ShowPage(string url)
        {
            _overlayActive = false;
            _overlayKeepPage = false;
            _shownUrl = url;
            ApplyPageBounds();
            if (_shownUrl == url)
            {
                try
                {
                    if (!string.Equals(_content.CoreWebView2.Source, url, StringComparison.OrdinalIgnoreCase))
                        _content.CoreWebView2.Navigate(url);
                }
                catch { }
            }
        }

        private void ApplyPageBounds()
        {
            if (_overlayActive && !_overlayKeepPage)
            {
                _content.Visible = false;
                return;
            }
            if (_pageBounds.IsEmpty) return;

            Rectangle bounds = _pageBounds;
            if (_overlayActive)
            {
                double scale = DeviceDpi / 96.0;
                int top = Math.Max(bounds.Top, (int)Math.Ceiling(_overlayClipTop * scale));
                int left = Math.Max(bounds.Left, (int)Math.Ceiling(_overlayClipLeft * scale));
                int right = _overlayClipRight > 0
                    ? Math.Min(bounds.Right, (int)Math.Floor(_overlayClipRight * scale))
                    : bounds.Right;
                top = Math.Min(top, bounds.Bottom - 1);
                left = Math.Min(left, bounds.Right - 1);
                right = Math.Max(left + 1, right);
                right = Math.Min(right, bounds.Right);
                bounds = new Rectangle(left, top, Math.Max(1, right - left), Math.Max(1, bounds.Bottom - top));
            }

            _content.Bounds = bounds;
            _content.Visible = true;
            _content.BringToFront();
        }
    }
}
