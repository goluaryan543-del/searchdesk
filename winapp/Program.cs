using System;
using System.Drawing;
using System.IO;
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
        public const string Version = "8.3.3";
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
                                _content.Bounds = new Rectangle(
                                    x + railWidth, y, Math.Max(1, w - railWidth), Math.Max(1, h));
                                break;
                            case "navigate":
                            case "show":
                                string url = root.TryGetProperty("url", out var uEl) ? (uEl.GetString() ?? "") : "";
                                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                                    ShowPage(uri.ToString());
                                break;
                            case "hide":
                                _content.Visible = false;
                                _shownUrl = "";
                                break;
                            case "overlay":
                                bool overlayOpen = root.TryGetProperty("open", out var openEl) &&
                                    openEl.ValueKind == JsonValueKind.True;
                                if (overlayOpen)
                                {
                                    _content.Visible = false;
                                }
                                else if (!string.IsNullOrWhiteSpace(_shownUrl))
                                {
                                    _content.Visible = true;
                                    _content.BringToFront();
                                }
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
            _content.Visible = true;
            _content.BringToFront();
            if (_shownUrl != url)
            {
                _shownUrl = url;
                try { _content.CoreWebView2.Navigate(url); } catch { }
            }
        }
    }
}
