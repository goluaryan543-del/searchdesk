import { createServerFn } from '@tanstack/react-start'

export type Result = { title: string; url: string; snippet: string; thumb?: string; page?: string }

function decode(s: string) {
  return s
    .replace(/<[^>]+>/g, '')
    .replace(/&amp;/g, '&')
    .replace(/&#x27;|&#39;/g, "'")
    .replace(/&quot;/g, '"')
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .trim()
}

export const searchWeb = createServerFn({ method: 'POST' })
  .validator((d: { q: string }) => d)
  .handler(async ({ data }): Promise<{ results: Result[]; error?: string }> => {
    try {
      const r = await fetch('https://html.duckduckgo.com/html/?q=' + encodeURIComponent(data.q), {
        headers: { 'user-agent': 'Mozilla/5.0 (compatible; LaurelSearch/1.0)', accept: 'text/html' },
      })
      const html = await r.text()
      const results: Result[] = []
      const re = /<a[^>]*class="result__a"[^>]*href="([^"]+)"[^>]*>([\s\S]*?)<\/a>[\s\S]*?(?:class="result__snippet"[^>]*>([\s\S]*?)<\/a>)?/g
      let m: RegExpExecArray | null
      while ((m = re.exec(html)) && results.length < 10) {
        let url = decode(m[1])
        const u = /[?&]uddg=([^&]+)/.exec(url)
        if (u) url = decodeURIComponent(u[1])
        if (url.startsWith('//')) url = 'https:' + url
        results.push({ title: decode(m[2]), url, snippet: decode(m[3] || '') })
      }
      return results.length ? { results } : { results, error: 'No results found.' }
    } catch {
      return { results: [], error: 'Search is unavailable right now.' }
    }
  })
