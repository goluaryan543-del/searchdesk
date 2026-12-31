# SearchDesk 2.0.0

A desktop search window that opens **Google** inside its own WebView (Edge WebView2 on Windows). The home screen is our dark, gold-teal page; pressing Search loads the real Google results page in the same window - the same URL a browser opens, so there is no API key and no scraping.

## Files

| File | What it is |
| --- | --- |
| `app.py` | The window: home page HTML, search -> Google URL, WebView start, version stamp |
| `search.py` | Optional DuckDuckGo fetcher (not used by the app now; kept for reference) |
| `tests/test_search.py` | Tests for the parser, using the saved page `tests/lite_sample.html` |
| `build.bat` | Builds `dist\SearchDesk.exe` with PyInstaller |
| `requirements.txt` | `pywebview` (runtime), `pyinstaller` (build only) |

## Run it (needs Python 3.10+ on Windows)

1. Install Python from python.org, then `pip install pywebview`.
2. Open a terminal in this folder and run:

   ```
   python app.py
   ```

3. Type a query and press Enter (or click a suggestion chip). The Google results page opens inside the
   window. Use `Alt+Left` (or the WebView2 back button) to come back to the home screen.

Check the version:

```
python app.py --version
```

## Build the .exe

Double-click `build.bat` (or run it in a terminal). It installs PyInstaller and produces:

```
dist\SearchDesk.exe
```

That single file runs on a PC without Python installed. First start is slow (a few seconds) because the exe unpacks itself.

## How it works

- `search.search("query")` requests `https://lite.duckduckgo.com/lite/?q=...` with a normal browser User-Agent.
- The page is parsed with `html.parser`: each `<a class="result-link">` is a result, the following `<td class="result-snippet">` is its snippet, `<span class="link-text">` is the shown address.
- DuckDuckGo redirect links (`//duckduckgo.com/l/?uddg=<url>`) are decoded back to the real URL.
- The search runs on a background thread, so the window does not freeze; errors are shown in the window itself.
- Results are capped at 15 per search. There is no pagination and no image/news tabs.

## Limits worth knowing

- If DuckDuckGo shows its "confirm you are a human" check (it does when the same IP searches very fast), the app says so instead of showing results; wait a minute and search again.
- DuckDuckGo's Lite page is a plain HTML page that they can change; if results stop appearing, `search.py` (`_LiteParser` class names) is the one file to update.
- This is a search *client*, not a search engine with its own index: it asks DuckDuckGo for results.

## Tests

```
python -m unittest discover -s tests -t .
python tests/smoke_gui.py
```

`tests/smoke_gui.py` runs the window class against a fake tkinter (no display needed) and checks: search shows rows, clicking a title opens the URL, the "See all results" link, no-results message, error message, empty query. It does not check how the window looks.
