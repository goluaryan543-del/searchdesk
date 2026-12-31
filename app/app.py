"""SearchDesk - a desktop search window that opens Google in a WebView.

Run it:        python app.py
Build an .exe: build.bat   (see README.md)

The home screen is our own page; pressing Search loads the real Google
results page inside the same window (Edge WebView2 on Windows), exactly
like a browser does.  No API key, no scraping.
"""

from __future__ import annotations

import json
import os
import subprocess
import sys
import tempfile
import threading
import urllib.parse
import urllib.request
import webbrowser

__version__ = "2.0.11"

GOOGLE_SEARCH = "https://www.google.com/search?udm=14&q="

# The app window shows our own site: the search page + Google-style results.
SITE_URL = "https://goluaryan543-del.github.io/searchdesk/"

LOGO_LETTERS = (
    ("S", "#f2c14e"), ("e", "#e8c25a"), ("a", "#dec366"), ("r", "#d4c472"),
    ("c", "#cac57e"), ("h", "#c0c68a"), ("D", "#b6c796"), ("e", "#acc8a2"),
    ("s", "#a2c9ae"), ("k", "#5eead4"),
)

HOME_HTML = """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>SearchDesk</title>
<style>
  :root { color-scheme: dark; }
  * { box-sizing: border-box; }
  html, body { height: 100%; margin: 0; }
  body { background: #0b0e14; color: #eef2f7; font-family: "Segoe UI", system-ui, sans-serif; display: flex; flex-direction: column; }
  main { flex: 1; display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 0 24px; }
  .logo { display: flex; font-size: 72px; font-weight: 700; line-height: 1; user-select: none; }
  .tagline { margin: 10px 0 30px; font-size: 16px; color: #8b98a9; }
  form { width: 100%; max-width: 800px; display: flex; align-items: center; background: #121a26; border: 2px solid #1f2a3a; border-radius: 16px; padding: 0 10px 0 24px; height: 62px; }
  form:focus-within { border-color: #3b82f6; }
  input { flex: 1; border: 0; outline: 0; background: transparent; color: #eef2f7; font: inherit; font-size: 21px; }
  input::placeholder { color: #4d5b6d; }
  button { background: #f2c14e; color: #0b0e14; font-weight: 700; font-size: 15px; border: 0; border-radius: 12px; padding: 14px 28px; cursor: pointer; }
  button:hover { background: #e0ac3c; }
  .chips { display: flex; gap: 12px; margin-top: 22px; flex-wrap: wrap; justify-content: center; }
  .chip { background: #121a26; border: 1px solid #1f2a3a; color: #5eead4; font: inherit; font-size: 13px; padding: 10px 16px; border-radius: 10px; cursor: pointer; }
  .chip:hover { border-color: #5eead4; }
  footer { padding: 10px 26px; font-size: 11px; color: #5b6675; }
  .notice { margin: 18px 0 0; max-width: 640px; text-align: center; font-size: 13px; color: #f2c14e; min-height: 18px; }
  .chrome { margin-top: 12px; background: #1f2a3a; color: #eef2f7; font-size: 13px; padding: 10px 20px; border-radius: 12px; }
</style>
</head>
<body>
<main>
  <div class="logo" aria-label="SearchDesk">__LOGO__</div>
  <div class="tagline">Search the web, beautifully.</div>
  <form id="search-form" autocomplete="off">
    <input id="q" name="q" placeholder="Type to search…" autofocus>
    <button type="submit">Search</button>
  </form>
  <div class="chips">
    <button class="chip" type="button" data-q="Python download">Python download</button>
    <button class="chip" type="button" data-q="Weather in Delhi">Weather in Delhi</button>
    <button class="chip" type="button" data-q="Today's news">Today's news</button>
  </div>
  <p id="notice" class="notice">__NOTICE__</p>
  <button id="chrome" class="chrome" type="button">Chrome me kholo</button>
</main>
<footer>SearchDesk __VERSION__  ·  opens Google in this window</footer>
<script>
  const form = document.getElementById('search-form');
  const box = document.getElementById('q');
  function go(q) {
    q = (q || '').trim();
    if (!q) return;
    if (window.pywebview && window.pywebview.api) window.pywebview.api.search(q);
  }
  form.addEventListener('submit', (event) => { event.preventDefault(); go(box.value); });
  document.querySelectorAll('.chip').forEach((chip) => {
    chip.addEventListener('click', () => { box.value = chip.dataset.q; go(chip.dataset.q); });
  });
  document.getElementById('chrome').addEventListener('click', () => {
    if (window.pywebview && window.pywebview.api) window.pywebview.api.open_browser(box.value);
  });
</script>
</body>
</html>
"""


def _home_html(notice: str = "") -> str:
    logo = "".join(f'<span style="color:{color}">{letter}</span>' for letter, color in LOGO_LETTERS)
    return (
        HOME_HTML.replace("__LOGO__", logo)
        .replace("__VERSION__", __version__)
        .replace("__NOTICE__", notice)
    )


def search_url(query: str) -> str:
    """The Google results page for a query - the same URL a browser opens."""
    return GOOGLE_SEARCH + urllib.parse.quote_plus(query.strip())


class Api:
    """Called from the home page: window.pywebview.api.search(query)."""

    window = None

    def search(self, query: str) -> None:
        """Load the Google results inside this window."""
        text = (query or "").strip()
        if not text:
            return
        self.window.load_url(search_url(text))

    def home(self) -> None:
        self.window.load_html(_home_html())

    def open_browser(self, query: str = "") -> None:
        """Open the same Google search in the default browser (Chrome/Edge)."""
        text = (query or "").strip()
        if text:
            webbrowser.open(search_url(text))
        else:
            webbrowser.open("https://www.google.com/")


REPO = "goluaryan543-del/searchdesk"
LATEST_RELEASE = f"https://api.github.com/repos/{REPO}/releases/latest"


def _version_tuple(text: str) -> tuple:
    parts = []
    for piece in text.strip().lstrip("vV").split(".")[:3]:
        try:
            parts.append(int(piece))
        except ValueError:
            parts.append(0)
    while len(parts) < 3:
        parts.append(0)
    return tuple(parts)


def check_for_update():
    """Latest GitHub release if it is newer than this build: (version, url)."""
    try:
        req = urllib.request.Request(
            LATEST_RELEASE,
            headers={"User-Agent": "SearchDesk", "Accept": "application/vnd.github+json"},
        )
        with urllib.request.urlopen(req, timeout=6) as response:
            data = json.load(response)
        tag = str(data.get("tag_name") or "")
        if not tag or _version_tuple(tag) <= _version_tuple(__version__):
            return None
        for asset in data.get("assets", []):
            if str(asset.get("name", "")).lower() == "searchdesk.exe":
                return tag.lstrip("vV"), asset.get("browser_download_url")
    except Exception:
        return None
    return None


def _ask_update(version: str) -> bool:
    try:
        import ctypes

        text = (
            f"SearchDesk {version} available hai (aapke paas {__version__} hai).\n\n"
            "Abhi update karein?"
        )
        return ctypes.windll.user32.MessageBoxW(0, text, "SearchDesk update", 4) == 6
    except Exception:
        return False


def apply_update(url: str) -> None:
    """Download the new exe, swap it after this process exits, and restart."""
    exe = sys.executable if getattr(sys, "frozen", False) else None
    if not exe:
        return
    tmp = os.path.join(tempfile.gettempdir(), "SearchDesk-new.exe")
    urllib.request.urlretrieve(url, tmp)
    bat = os.path.join(tempfile.gettempdir(), "searchdesk-update.bat")
    with open(bat, "w", encoding="utf-8") as f:
        f.write("@echo off\r\n")
        f.write("timeout /t 2 /nobreak >nul\r\n")
        f.write(f'copy /y "{tmp}" "{exe}" >nul\r\n')
        f.write(f'start "" "{exe}"\r\n')
    subprocess.Popen(["cmd", "/c", bat], creationflags=0x08000000)
    os._exit(0)


USER_AGENT = (
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
    "(KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36 Edg/126.0.0.0"
)


CHROME_JS = r"""
(function () {
  try {
    if (window.__sdChrome) return;
    if (location.hostname === 'goluaryan543-del.github.io') return;
    window.__sdChrome = true;
    var H = 92;
    function el(tag, css, text) {
      var e = document.createElement(tag);
      if (css) e.style.cssText = css;
      if (text != null) e.textContent = text;
      return e;
    }
    var IC = 'width:34px;height:34px;border-radius:999px;display:flex;align-items:center;justify-content:center;font-size:15px;color:#5b6478;background:transparent;border:0;cursor:pointer;padding:0;font-family:inherit';
    var ROW = 'display:flex;align-items:center;gap:8px';

    var bar = el('div', 'position:fixed;left:0;right:0;top:0;height:' + H + 'px;z-index:2147483647;background:#eef1f8;font-family:"Google Sans","Segoe UI",system-ui,sans-serif;display:flex;flex-direction:column;gap:6px;padding:8px 10px;box-sizing:border-box;box-shadow:0 4px 14px rgba(40,50,90,.18)');
    bar.id = 'sdc';

    var row1 = el('div', ROW);
    var tab = el('div', 'display:flex;align-items:center;gap:8px;background:#fff;border-radius:14px;height:36px;padding:0 12px;width:200px;font-size:12px;font-weight:500;color:#1c2233');
    tab.appendChild(el('span', 'width:16px;height:16px;border-radius:50%;background:conic-gradient(#ea4335,#fbbc05,#34a853,#4285f4,#ea4335)'));
    tab.appendChild(el('span', '', 'Google'));
    row1.appendChild(tab);

    var bNew = el('button', IC, '+');
    bNew.title = 'New tab';
    bNew.onclick = function () { location.href = 'https://goluaryan543-del.github.io/searchdesk/'; };
    row1.appendChild(bNew);
    row1.appendChild(el('div', 'flex:1'));

    var bAi = el('button', 'height:36px;border-radius:999px;background:rgba(255,255,255,.7);padding:0 14px;font-size:12px;font-weight:500;color:#1c2233;border:0;cursor:pointer;font-family:inherit', '\u2726 AI Chat');
    bAi.onclick = function () { location.href = 'https://chatgpt.com/'; };
    row1.appendChild(bAi);

    function api(name) {
      return (window.pywebview && window.pywebview.api && window.pywebview.api[name]) ? window.pywebview.api : null;
    }
    var bMin = el('button', IC, '\u2013');
    bMin.title = 'Minimise';
    bMin.onclick = function () { var a = api('minimise'); if (a) a.minimise(); };
    row1.appendChild(bMin);

    var bMax = el('button', IC, '\u25a1');
    bMax.title = 'Full screen';
    bMax.onclick = function () { var a = api('maximise'); if (a) a.maximise(); };
    row1.appendChild(bMax);

    var bClose = el('button', IC, '\u2715');
    bClose.title = 'Close';
    bClose.onclick = function () { var a = api('close'); if (a) a.close(); };
    row1.appendChild(bClose);

    var row2 = el('div', ROW);
    var bBack = el('button', IC, '\u2190');
    bBack.title = 'Back';
    bBack.onclick = function () { history.back(); };
    row2.appendChild(bBack);

    var bFwd = el('button', IC, '\u2192');
    bFwd.title = 'Forward';
    bFwd.onclick = function () { history.forward(); };
    row2.appendChild(bFwd);

    var bRel = el('button', IC, '\u21bb');
    bRel.title = 'Reload';
    bRel.onclick = function () { location.reload(); };
    row2.appendChild(bRel);

    var addr = el('div', 'flex:1;height:36px;border-radius:999px;background:rgba(255,255,255,.85);display:flex;align-items:center;padding:0 14px;font-size:13px;color:#5b6478;overflow:hidden;white-space:nowrap;text-overflow:ellipsis', location.href);
    row2.appendChild(addr);

    bar.appendChild(row1);
    bar.appendChild(row2);
    (document.documentElement || document.body).appendChild(bar);
    document.documentElement.style.setProperty('margin-top', H + 'px', 'important');
    window.__sdBar = bar;
    window.__sdH = H;
    if (window.__sdWatch) clearInterval(window.__sdWatch);
    window.__sdWatch = setInterval(function () {
      if (!document.getElementById('sdc')) {
        var b = window.__sdBar;
        if (b) (document.documentElement || document.body).appendChild(b);
      }
    }, 1000);
  } catch (e) {}
})();
"""


def _inject_chrome(window) -> None:
    """Draw our own browser chrome over pages loaded inside the app window."""
    try:
        window.evaluate_js(CHROME_JS)
    except Exception:
        pass


def _chrome_watchdog(window) -> None:
    """Every 2 s: if the page lost our header (navigation, rewrite), put it back."""
    import time

    time.sleep(3)
    while True:
        time.sleep(2)
        try:
            has = window.evaluate_js('!!window.__sdChrome')
            if not has:
                _inject_chrome(window)
        except Exception:
            pass


class WindowApi:
    """The window buttons on the site's tab strip (frameless window)."""

    window = None

    def minimise(self) -> None:
        try:
            self.window.minimize()
        except Exception:
            pass

    def maximise(self) -> None:
        try:
            self.window.toggle_fullscreen()
        except Exception:
            pass

    def close(self) -> None:
        try:
            self.window.destroy()
        except Exception:
            pass


def main() -> None:
    if "--version" in sys.argv:
        print(f"SearchDesk {__version__}")
        return

    if "--no-update" not in sys.argv:
        update = check_for_update()
        if update and _ask_update(update[0]):
            apply_update(update[1])

    import webview  # pywebview: Edge WebView2 on Windows

    api = WindowApi()
    window = webview.create_window(
        f"SearchDesk {__version__}",
        url=SITE_URL + '?v=' + __version__,
        width=1200,
        height=820,
        min_size=(720, 520),
        background_color="#0b0e14",
        frameless=True,
        easy_drag=False,
        js_api=api,
    )
    api.window = window
    window.events.loaded += _inject_chrome
    threading.Thread(target=_chrome_watchdog, args=(window,), daemon=True).start()
    webview.start(user_agent=USER_AGENT)


if __name__ == "__main__":
    main()
