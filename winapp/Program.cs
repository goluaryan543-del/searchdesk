using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SearchDesk
{
    internal static class Program
    {
        public const string Version = "8.1.0";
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
        private readonly WebView2 _view = new WebView2();
        private const string CleanUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0";

        public MainForm()
        {
            Text = "SearchDesk " + Program.Version;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1200, 820);
            MinimumSize = new Size(720, 520);
            BackColor = Color.White;

            _view.Dock = DockStyle.Fill;
            Controls.Add(_view);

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
                await _view.EnsureCoreWebView2Async(env);

                var st = _view.CoreWebView2.Settings;
                st.UserAgent = CleanUserAgent;
                st.IsStatusBarEnabled = false;

                _view.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    try { _view.CoreWebView2.Navigate(e.Uri); } catch { }
                };
                _view.CoreWebView2.Navigate(Program.SiteUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show("SearchDesk start error: " + ex.Message, "SearchDesk");
            }
        }
    }
}
