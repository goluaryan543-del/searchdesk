import { ArrowUp, EllipsisVertical, Mic, Plus, SquarePlus, Sparkles, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

type Msg = { role: 'user' | 'bot'; text: string }
const IDEAS = ['Summarize this page', 'Plan a weekend trip', 'Explain something simply', 'Write a polite email']

export function AiPanel({ open, onClose, accent, soft, say }: { open: boolean; onClose: () => void; accent: string; soft: string; say: (m: string) => void }) {
  const [msgs, setMsgs] = useState<Msg[]>([])
  const [text, setText] = useState('')
  const [busy, setBusy] = useState(false)
  const [access, setAccess] = useState(false)
  const end = useRef<HTMLDivElement>(null)
  const input = useRef<HTMLTextAreaElement>(null)
  const timer = useRef<number | undefined>(undefined)

  useEffect(() => { end.current?.scrollIntoView({ behavior: 'smooth', block: 'end' }) }, [msgs, busy])
  useEffect(() => { if (open) setTimeout(() => input.current?.focus(), 350) }, [open])
  useEffect(() => () => window.clearInterval(timer.current), [])
  useEffect(() => {
    const el = input.current
    if (el) { el.style.height = 'auto'; el.style.height = Math.min(el.scrollHeight, 140) + 'px' }
  }, [text])

  function send(t: string) {
    const q = t.trim()
    if (!q || busy) return
    setText('')
    setBusy(true)
    setMsgs((m) => [...m, { role: 'user', text: q }])
    const reply = `Got it! Working on "${q}".${access ? ' I can see the page you are on.' : ''}`
    setTimeout(() => {
      setBusy(false)
      setMsgs((m) => [...m, { role: 'bot', text: '' }])
      let i = 0
      timer.current = window.setInterval(() => {
        i += 2
        setMsgs((m) => m.map((x, k) => (k === m.length - 1 ? { ...x, text: reply.slice(0, i) } : x)))
        if (i >= reply.length) window.clearInterval(timer.current)
      }, 22)
    }, 700)
  }

  return (
    <div data-nv-overlay={open ? "ai" : undefined} className="shrink-0 overflow-hidden transition-[width] duration-[420ms] ease-[cubic-bezier(0.22,1,0.36,1)]" style={{ width: open ? 400 : 0 }} aria-hidden={!open} {...(!open ? { inert: true } : {})}>
      <aside aria-label="Crawl AI" className={`m-1 ml-1.5 flex h-[calc(100%-8px)] w-[384px] flex-col overflow-hidden rounded-2xl bg-white shadow-[0_2px_16px_rgba(0,0,0,0.12)] transition-[opacity,transform] duration-[420ms] ease-[cubic-bezier(0.22,1,0.36,1)] ${open ? 'translate-x-0 opacity-100' : 'translate-x-10 opacity-0'}`}>
        <header className="flex items-center justify-between px-4 pt-4 pb-2">
          <div className="flex items-center gap-2.5">
            <span className="grid size-8 place-items-center rounded-xl text-white" style={{ background: accent }}><Sparkles className="size-[18px]" /></span>
            <h2 className="text-lg font-semibold">Crawl AI</h2>
          </div>
          <div className="flex items-center gap-0.5 text-gray-700">
            <button type="button" aria-label="More" onClick={() => say('More options')} className="hdr-btn grid size-9 place-items-center rounded-lg"><EllipsisVertical className="size-5" /></button>
            <button type="button" aria-label="New chat" onClick={() => { window.clearInterval(timer.current); setBusy(false); setMsgs([]) }} className="hdr-btn grid size-9 place-items-center rounded-lg"><SquarePlus className="size-5" /></button>
            <button type="button" aria-label="Close" onClick={onClose} className="hdr-btn grid size-9 place-items-center rounded-lg"><X className="size-5" /></button>
          </div>
        </header>

        <label className="mx-4 mb-1 flex cursor-pointer items-center justify-between rounded-xl bg-gray-50 px-3.5 py-3 text-[15px] text-gray-600">
          Allow access to page content
          <span className="relative h-6 w-11 rounded-full transition-colors duration-300" style={{ background: access ? accent : '#d1d5db' }}>
            <input type="checkbox" role="switch" checked={access} onChange={(e) => setAccess(e.target.checked)} className="absolute inset-0 cursor-pointer opacity-0" aria-label="Allow access to page content" />
            <span className="absolute top-0.5 left-0.5 size-5 rounded-full bg-white shadow transition-transform duration-300 ease-[cubic-bezier(0.34,1.56,0.64,1)]" style={{ transform: access ? 'translateX(20px)' : undefined }} />
          </span>
        </label>

        <div className="flex min-h-0 flex-1 flex-col gap-3 overflow-y-auto px-4 py-3 select-text">
          {msgs.length === 0 && (
            <div className="row-in my-auto text-center">
              <span className="mx-auto grid size-14 place-items-center rounded-2xl" style={{ background: soft, color: accent }}><Sparkles className="size-7" /></span>
              <p className="mt-4 text-xl font-semibold">How can I help?</p>
              <div className="mt-5 flex flex-wrap justify-center gap-2">
                {IDEAS.map((c, i) => (
                  <button key={c} type="button" onClick={() => send(c)} className="row-in rounded-full border border-gray-200 px-3.5 py-2 text-sm text-gray-700 transition hover:-translate-y-0.5 hover:border-gray-300 hover:bg-gray-50 active:scale-95" style={{ animationDelay: `${120 + i * 60}ms` }}>{c}</button>
                ))}
              </div>
            </div>
          )}
          {msgs.map((m, i) => (
            <div key={i} className={`anim-pop max-w-[86%] rounded-2xl px-3.5 py-2.5 text-[15px] leading-relaxed ${m.role === 'user' ? 'self-end rounded-br-md text-white' : 'self-start rounded-bl-md bg-gray-100 text-gray-900'}`} style={m.role === 'user' ? { background: accent } : undefined}>{m.text || '\u00a0'}</div>
          ))}
          {busy && (
            <div className="anim-pop flex w-16 items-center justify-center gap-1 self-start rounded-2xl rounded-bl-md bg-gray-100 py-3.5" aria-label="Thinking">
              {[0, 1, 2].map((d) => <span key={d} className="size-2 animate-bounce rounded-full bg-gray-400" style={{ animationDelay: `${d * 140}ms` }} />)}
            </div>
          )}
          <div ref={end} />
        </div>

        <form onSubmit={(e) => { e.preventDefault(); send(text) }} className="m-3 rounded-2xl bg-gray-100 p-3 transition-shadow focus-within:shadow-[0_0_0_2px_var(--ring)]" style={{ ['--ring' as string]: accent + '66' }}>
          <textarea ref={input} value={text} rows={1} onChange={(e) => setText(e.target.value)} onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send(text) } }} placeholder="Ask anything" aria-label="Ask anything" className="block max-h-36 w-full resize-none bg-transparent px-1 text-[17px] outline-none select-text placeholder:text-gray-500" />
          <div className="mt-2 flex items-center justify-between">
            <button type="button" aria-label="Attach" onClick={() => say('Attachments are not connected yet')} className="hdr-btn grid size-9 place-items-center rounded-lg"><Plus className="size-5" /></button>
            <div className="flex items-center gap-1.5">
              <button type="button" aria-label="Voice input" onClick={() => say('Voice input is not connected yet')} className="hdr-btn grid size-9 place-items-center rounded-lg"><Mic className="size-5" /></button>
              <button type="submit" aria-label="Send" disabled={!text.trim() || busy} className="grid size-10 place-items-center rounded-full text-white transition-all duration-200 enabled:hover:scale-110 enabled:active:scale-90 disabled:bg-gray-300" style={text.trim() && !busy ? { background: accent } : undefined}><ArrowUp className="size-5" strokeWidth={2.6} /></button>
            </div>
          </div>
        </form>
        <p className="px-4 pb-3 text-center text-xs text-gray-500">AI responses can be inaccurate or misleading.</p>
      </aside>
    </div>
  )
}
