# SearchDesk – website

A small site: the Glass new-tab home page and a results page.

## Files

| File | What it is |
| --- | --- |
| `index.html` | Home – search box, live clock, favourites, buttons |
| `results.html` | Results page – reads `?q=`, fetches DuckDuckGo results, glass result cards |
| `favicon.svg` | Tab icon |

## Run locally

Open `index.html` in a browser, or serve the folder:

```
python -m http.server 8000
```

then open http://localhost:8000/

## Put it online (free, any of these)

1. **Netlify Drop** – go to app.netlify.com/drop, drag this folder in, done. You get a link.
2. **GitHub Pages** – make a repo, upload `index.html` + `favicon.svg`, then Settings → Pages → Deploy from branch `main` / root.
3. **Vercel / Cloudflare Pages** – same: upload the folder, no build step.

The page loads Tailwind and the Google Sans font from the internet (cdn.jsdelivr.net, fonts.googleapis.com), so it needs internet to look right.

## How search works

`index.html` submits to `results.html?q=...`. The results page fetches
`https://lite.duckduckgo.com/lite/?q=...` through a public CORS proxy
(allorigins.win, then codetabs, then corsproxy.io) and parses the result rows.
If all of them fail it shows a "Google par kholo" button instead.
