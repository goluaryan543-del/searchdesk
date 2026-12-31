"""DuckDuckGo Lite search client used by the SearchDesk desktop app.

Standard library only (urllib + html.parser), so nothing needs installing
to run the app.
"""

from __future__ import annotations

import urllib.error
import urllib.parse
import urllib.request
from dataclasses import dataclass
from html.parser import HTMLParser

LITE_URL = "https://lite.duckduckgo.com/lite/"
USER_AGENT = (
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
    "(KHTML, like Gecko) Chrome/124.0 Safari/537.36"
)
MAX_RESULTS = 15
TIMEOUT = 20


class SearchError(Exception):
    """The search request failed, or the reply could not be understood."""


@dataclass
class Result:
    title: str
    url: str
    snippet: str = ""
    display_url: str = ""


def _clean_url(href: str) -> str:
    """Turn DuckDuckGo's /l/?uddg=... redirect link into the real URL."""
    if href.startswith("//"):
        href = "https:" + href
    parts = urllib.parse.urlparse(href)
    if parts.netloc.endswith("duckduckgo.com") and parts.path.startswith("/l/"):
        target = urllib.parse.parse_qs(parts.query).get("uddg")
        if target:
            return target[0]
    return href


class _LiteParser(HTMLParser):
    """Reads the result rows of the DuckDuckGo Lite results page."""

    def __init__(self) -> None:
        super().__init__(convert_charrefs=True)
        self.results: list[Result] = []
        self._current: Result | None = None
        self._capture: str | None = None  # "title" | "snippet" | "display"
        self._buf: list[str] = []

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        attr = {key: (value or "") for key, value in attrs}
        classes = attr.get("class", "").split()
        if tag == "a" and "result-link" in classes:
            self._current = Result(title="", url=_clean_url(attr.get("href", "")))
            self.results.append(self._current)
            self._start("title")
        elif tag == "td" and "result-snippet" in classes and self._current is not None:
            self._start("snippet")
        elif tag == "span" and "link-text" in classes and self._current is not None:
            self._start("display")

    def handle_endtag(self, tag: str) -> None:
        if self._capture == "title" and tag == "a":
            self._finish()
        elif self._capture == "snippet" and tag == "td":
            self._finish()
        elif self._capture == "display" and tag == "span":
            self._finish()

    def handle_data(self, data: str) -> None:
        if self._capture:
            self._buf.append(data)

    def _start(self, what: str) -> None:
        self._capture = what
        self._buf = []

    def _finish(self) -> None:
        text = " ".join("".join(self._buf).split())
        if self._current is not None:
            if self._capture == "title":
                self._current.title = text
            elif self._capture == "snippet":
                self._current.snippet = text
            elif self._capture == "display":
                self._current.display_url = text
        self._capture = None
        self._buf = []


def parse_html(html: str) -> list[Result]:
    """Return the results found in a DuckDuckGo Lite results page."""
    parser = _LiteParser()
    parser.feed(html)
    parser.close()
    return [r for r in parser.results if r.title and r.url]


def search(query: str, max_results: int = MAX_RESULTS, timeout: float = TIMEOUT) -> list[Result]:
    """Search DuckDuckGo for `query` and return up to `max_results` results.

    Raises SearchError with a readable message when the request fails.
    """
    query = query.strip()
    if not query:
        return []

    url = LITE_URL + "?" + urllib.parse.urlencode({"q": query})
    request = urllib.request.Request(
        url,
        headers={
            "User-Agent": USER_AGENT,
            "Accept": "text/html,application/xhtml+xml",
            "Accept-Language": "en-US,en;q=0.9",
        },
    )

    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            charset = response.headers.get_content_charset() or "utf-8"
            html = response.read().decode(charset, "replace")
    except urllib.error.HTTPError as exc:
        raise SearchError(
            f"DuckDuckGo answered with HTTP {exc.code} {exc.reason}. "
            "Wait a minute and try again."
        ) from exc
    except urllib.error.URLError as exc:
        raise SearchError(
            f"Could not reach DuckDuckGo ({exc.reason}). Check your internet connection."
        ) from exc
    except TimeoutError as exc:
        raise SearchError(
            f"DuckDuckGo did not answer within {timeout:.0f} seconds. Try again."
        ) from exc

    results = parse_html(html)
    if not results:
        lowered = html.lower()
        if "challenge" in lowered or "bots use duckduckgo" in lowered:
            raise SearchError(
                "DuckDuckGo asked for a human check (bot protection). "
                "Wait a minute and try again."
            )
        raise SearchError("DuckDuckGo returned a page with no results.")
    return results[:max_results]
