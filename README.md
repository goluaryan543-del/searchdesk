# SearchDesk

SearchDesk — a glass-styled new tab search page (`docs/`) and a Windows desktop app (`app/`) that shows Google in a WebView.

## Folders

| Folder | What it is |
| --- | --- |
| `docs/` | The website (GitHub Pages): `index.html`, `results.html`, `favicon.svg` |
| `app/` | The Windows app: `app.py` (pywebview), `build.bat`, `requirements.txt`, tests |
| `.github/workflows/build.yml` | Builds `SearchDesk.exe` on every push and attaches it to a GitHub Release |

## Website

Open `docs/index.html`, or enable GitHub Pages: Settings → Pages → branch `main`, folder `/docs`.
URL: https://goluaryan543-del.github.io/searchdesk/

## Windows app

```
cd app
pip install -r requirements.txt
python app.py
```

Build the exe locally with `app\build.bat`, or let GitHub Actions build it:
every push to `main` creates/updates the release for the version in `app/app.py`
(`__version__`) and uploads `SearchDesk.exe` to it.

## Updates

The app checks the latest GitHub release when it starts. If the release tag
(`vX.Y.Z`) is newer than its own `__version__`, it offers to update: it
downloads the new `SearchDesk.exe` and swaps itself, then restarts.

To publish an update: bump `__version__` in `app/app.py`, commit and push.
