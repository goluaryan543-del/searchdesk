"""Tests for the DuckDuckGo Lite parser (run: python -m unittest discover -s tests -t .)."""

from __future__ import annotations

import os
import unittest

import search

HERE = os.path.dirname(os.path.abspath(__file__))


class CleanUrlTests(unittest.TestCase):
    def test_decodes_duckduckgo_redirect(self) -> None:
        href = (
            "//duckduckgo.com/l/?uddg=https%3A%2F%2Fwww.python.org%2Fdownloads%2F"
            "&amp;rut=abc"
        )
        self.assertEqual(search._clean_url(href.replace("&amp;", "&")), "https://www.python.org/downloads/")

    def test_keeps_plain_url(self) -> None:
        self.assertEqual(search._clean_url("https://example.com/a?b=1"), "https://example.com/a?b=1")


class ParserTests(unittest.TestCase):
    def test_parses_saved_duckduckgo_lite_page(self) -> None:
        with open(os.path.join(HERE, "lite_sample.html"), encoding="utf-8") as handle:
            html = handle.read()
        results = search.parse_html(html)
        self.assertGreaterEqual(len(results), 5, "expected at least five results")
        for item in results:
            self.assertTrue(item.title, "every result needs a title")
            self.assertTrue(item.url.startswith("http"), f"bad url: {item.url!r}")
            self.assertNotIn("duckduckgo.com/l/", item.url, "redirect link was not decoded")
        first = results[0]
        self.assertIn("geeksforgeeks", first.url)
        self.assertTrue(first.snippet, "snippet should be filled")
        self.assertNotIn("<b>", first.snippet, "HTML tags must not leak into the snippet")

    def test_empty_page_gives_no_results(self) -> None:
        self.assertEqual(search.parse_html("<html><body>nothing here</body></html>"), [])

    def test_search_with_empty_query_returns_empty_list(self) -> None:
        self.assertEqual(search.search("   "), [])


if __name__ == "__main__":
    unittest.main()
