using System;
using System.Drawing;
using System.IO;
using System.Net.Http;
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
        public const string Version = "3.0.2";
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

    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private static readonly IntPtr HTCAPTION = (IntPtr)2;

        private readonly WebView2 _chrome = new WebView2();
        private readonly WebView2 _content = new WebView2();
        private bool _isMax;
        private Rectangle _restoreBounds;

        public MainForm()
        {
            Text = "SearchDesk " + Program.Version;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1200, 820);
            MinimumSize = new Size(760, 520);
            BackColor = Color.FromArgb(238, 241, 248);

            _chrome.Dock = DockStyle.Top;
            _chrome.Height = 96;
            _content.Dock = DockStyle.Fill;

            Controls.Add(_content);
            Controls.Add(_chrome);

            Load += async (sender, args) => await InitAsync();
        }

        private async Task InitAsync()
        {
            try
            {
                await _chrome.EnsureCoreWebView2Async();
                await _content.EnsureCoreWebView2Async();

                var cs = _chrome.CoreWebView2.Settings;
                cs.AreDefaultContextMenusEnabled = false;
                cs.AreDevToolsEnabled = false;
                cs.IsStatusBarEnabled = false;
                cs.IsZoomControlEnabled = false;

                _chrome.CoreWebView2.WebMessageReceived += OnChromeMessage;
                _chrome.CoreWebView2.NavigateToString(ChromeHtml);

                var ps = _content.CoreWebView2.Settings;
                ps.AreDefaultContextMenusEnabled = false;
                ps.IsStatusBarEnabled = false;

                _content.CoreWebView2.NewWindowRequested += OnNewWindow;
                _content.CoreWebView2.SourceChanged += (s, e) => SendUrl();
                _content.CoreWebView2.NavigationCompleted += OnContentNavigated;
                _content.CoreWebView2.Navigate(Program.SiteUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show("SearchDesk start error: " + ex.Message, "SearchDesk");
            }
        }

        private async void OnContentNavigated(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            SendUrl();
            try
            {
                // hide the site's own tab strip / toolbar: this window already has a header
                await _content.CoreWebView2.ExecuteScriptAsync(
                    "document.body && document.body.classList.add('app-mode')");
            }
            catch { }
        }

        private void OnNewWindow(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            try { _content.CoreWebView2.Navigate(e.Uri); } catch { }
        }

        private void SendUrl()
        {
            try
            {
                string url = _content.CoreWebView2.Source ?? "";
                string json = JsonSerializer.Serialize(new { type = "url", value = url });
                _chrome.CoreWebView2.PostWebMessageAsJson(json);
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
                        case "back":
                            if (_content.CoreWebView2.CanGoBack) _content.CoreWebView2.GoBack();
                            break;
                        case "forward":
                            if (_content.CoreWebView2.CanGoForward) _content.CoreWebView2.GoForward();
                            break;
                        case "reload":
                            _content.CoreWebView2.Reload();
                            break;
                        case "home":
                        case "newtab":
                            _content.CoreWebView2.Navigate(Program.SiteUrl);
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
                        case "navigate":
                            string url = doc.RootElement.TryGetProperty("url", out var u) ? (u.GetString() ?? "") : "";
                            if (url.Length > 0) _content.CoreWebView2.Navigate(NormalizeUrl(url));
                            break;
                    }
                }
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
  .row{display:flex;align-items:center;gap:8px}
  .tab{display:flex;align-items:center;gap:8px;background:#fff;border-radius:14px;height:36px;padding:0 12px;width:200px;font-size:12px;font-weight:500;color:#1c2233;box-shadow:0 4px 14px -6px rgba(40,50,90,.25)}
  .dot{width:16px;height:16px;border-radius:50%;background:conic-gradient(#ea4335,#fbbc05,#34a853,#4285f4,#ea4335)}
  .sp{flex:1;height:36px;cursor:grab}
  button{border:0;background:transparent;cursor:pointer;font:inherit;color:#5b6478}
  .ic{width:34px;height:34px;border-radius:999px;display:grid;place-items:center;font-size:15px}
  .ic:hover{background:rgba(28,34,51,.08);color:#1c2233}
  .pill{height:36px;border-radius:999px;background:rgba(255,255,255,.7);padding:0 14px;font-size:12px;font-weight:500;color:#1c2233}
  .addr{flex:1;height:36px;border-radius:999px;background:rgba(255,255,255,.85);display:flex;align-items:center;padding:0 14px;font-size:13px;color:#5b6478;outline:none;border:0}
</style></head>
<body>
  <div class="row">
    <div class="tab"><span class="dot"></span><span>Google</span></div>
    <button class="ic" id="newtab" title="New tab">+</button>
    <div class="sp" id="drag" title="Drag window"></div>
    <button class="pill" id="ai">&#10022; AI Chat</button>
    <button class="ic" id="min" title="Minimise">&#8211;</button>
    <button class="ic" id="max" title="Full screen">&#9633;</button>
    <button class="ic" id="close" title="Close">&#10005;</button>
  </div>
  <div class="row">
    <button class="ic" id="back" title="Back">&#8592;</button>
    <button class="ic" id="fwd" title="Forward">&#8594;</button>
    <button class="ic" id="reload" title="Reload">&#8635;</button>
    <input class="addr" id="addr" spellcheck="false" placeholder="Search or enter address">
  </div>
<script>
  function post(o){ try { window.chrome.webview.postMessage(JSON.stringify(o)); } catch(e){} }
  var acts = {back:'back', fwd:'forward', reload:'reload', newtab:'newtab', min:'min', max:'max', close:'close'};
  Object.keys(acts).forEach(function(k){
    document.getElementById(k).addEventListener('click', function(){ post({action: acts[k]}); });
  });
  document.getElementById('ai').addEventListener('click', function(){ post({action:'navigate', url:'https://chatgpt.com/'}); });
  document.getElementById('drag').addEventListener('mousedown', function(){ post({action:'dragstart'}); });
  var addr = document.getElementById('addr');
  addr.addEventListener('keydown', function(e){
    if (e.key === 'Enter') { post({action:'navigate', url: addr.value}); addr.blur(); }
  });
  addr.addEventListener('focus', function(){ addr.select(); });
  window.chrome.webview.addEventListener('message', function(ev){
    try { var d = JSON.parse(ev.data); if (d && d.type === 'url' && document.activeElement !== addr) addr.value = d.value; } catch(e){}
  });
</script>
</body></html>
""";
    }
}
