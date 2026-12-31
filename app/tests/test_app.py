"""Tests for the WebView (Google) version of SearchDesk."""

from __future__ import annotations

import unittest

import app


class SearchUrlTests(unittest.TestCase):
    def test_builds_google_url(self) -> None:
        self.assertEqual(
            app.search_url("python download"),
            "https://www.google.com/search?udm=14&q=python+download",
        )

    def test_strips_spaces_and_encodes(self) -> None:
        self.assertEqual(
            app.search_url("  weather in delhi  "),
            "https://www.google.com/search?udm=14&q=weather+in+delhi",
        )
        self.assertIn("%26", app.search_url("a&b"))


class HomePageTests(unittest.TestCase):
    def test_home_page_has_box_and_calls_the_api(self) -> None:
        html = app._home_html()
        self.assertIn('id="q"', html)
        self.assertIn("pywebview.api.search", html)
        self.assertIn(f"SearchDesk {app.__version__}", html)
        self.assertNotIn("__LOGO__", html)
        self.assertNotIn("__VERSION__", html)


class ApiTests(unittest.TestCase):
    class FakeWindow:
        def __init__(self) -> None:
            self.urls: list[str] = []
            self.html = ""

        def load_url(self, url: str) -> None:
            self.urls.append(url)

        def load_html(self, html: str) -> None:
            self.html = html

    def test_search_opens_google_in_the_browser(self) -> None:
        opened: list[str] = []
        original = app.webbrowser.open
        app.webbrowser.open = lambda url: opened.append(url) or True
        try:
            api = app.Api()
            api.window = self.FakeWindow()
            api.search("python download")
        finally:
            app.webbrowser.open = original
        self.assertEqual(
            opened,
            ["https://www.google.com/search?udm=14&q=python+download"],
        )

    def test_empty_query_does_nothing(self) -> None:
        api = app.Api()
        api.window = self.FakeWindow()
        api.search("   ")
        api.search("")
        self.assertEqual(api.window.urls, [])

    def test_home_goes_back_to_the_home_page(self) -> None:
        api = app.Api()
        api.window = self.FakeWindow()
        api.home()
        self.assertEqual(api.window.html, app._home_html())


if __name__ == "__main__":
    unittest.main()
