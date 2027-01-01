import { useEffect } from 'react'

// Paste your Google Programmable Search Engine ID (the "cx" value) here.
export const CSE_ID = ''

declare global {
  interface Window {
    google?: { search?: { cse?: { element?: { getElement: (n: string) => { execute: (q: string) => void } | undefined } } } }
    __gcseCallback?: () => void
  }
}

export function GoogleResults({ query }: { query: string }) {
  useEffect(() => {
    function run() {
      window.google?.search?.cse?.element?.getElement('laurel')?.execute(query)
    }
    if (window.google?.search?.cse?.element?.getElement('laurel')) {
      run()
      return
    }
    window.__gcseCallback = () => setTimeout(run, 50)
    if (!document.getElementById('gcse-script')) {
      ;(window as unknown as Record<string, unknown>).__gcse = { parsetags: 'onload', callback: () => window.__gcseCallback?.() }
      const s = document.createElement('script')
      s.id = 'gcse-script'
      s.async = true
      s.src = `https://cse.google.com/cse.js?cx=${CSE_ID}`
      document.body.appendChild(s)
    }
  }, [query])
  return <div className="gcse-searchresults-only" data-gname="laurel" />
}
