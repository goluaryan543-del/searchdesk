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
        public const string Version = "7.0.0";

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
                    string action = doc.RootElement.GetProperty("action").GetString() ?? "";
                    switch (action)
                    {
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

        private void OpenGoogle(string query)
        {
            string url = "https://www.google.com/search?q=" + Uri.EscapeDataString(query);
            _content.Visible = true;
            _content.BringToFront();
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
  window.chrome.webview.addEventListener('message', function (ev) {
    try {
      var d = (typeof ev.data === 'string') ? JSON.parse(ev.data) : ev.data;
      if (d && d.type === 'url') {
        var o = document.getElementById('omnibox-input');
        if (o && document.activeElement !== o) o.value = d.value;
      }
    } catch (e) {}
  });
})();
</script>
""";
    }
}
