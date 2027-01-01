import { ArrowRight, ChevronDown, Globe, ImagePlus, Paperclip, Play, SlidersHorizontal, Sparkles, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

const MODELS = ['Crawl Fast', 'Crawl Smart', 'Crawl Vision']
const TOOLS = [
  { id: 'image', label: 'Generate image', icon: ImagePlus },
  { id: 'web', label: 'Web search', icon: Globe },
] as const

export function AiBox({ accent, onRun, say }: { accent: string; onRun: (text: string, tools: string[]) => void; say: (m: string) => void }) {
  const [text, setText] = useState('')
  const [tools, setTools] = useState<string[]>(['web'])
  const [model, setModel] = useState(MODELS[0])
  const [menu, setMenu] = useState<'tools' | 'model' | null>(null)
  const [file, setFile] = useState<string | null>(null)
  const ref = useRef<HTMLDivElement>(null)
  const fileRef = useRef<HTMLInputElement>(null)
  useEffect(() => {
    const d = (e: MouseEvent) => ref.current && !ref.current.contains(e.target as Node) && setMenu(null)
    document.addEventListener('mousedown', d)
    return () => document.removeEventListener('mousedown', d)
  }, [])
  const pop = 'anim-pop absolute bottom-full z-20 mb-2 rounded-2xl bg-white p-1.5 text-gray-900 shadow-[0_10px_30px_rgba(0,0,0,0.25)]'
  return (
    <div ref={ref} className="anim-pop w-full max-w-[680px] rounded-[28px] border border-white/60 bg-white/95 p-4 shadow-[0_14px_50px_rgba(0,0,0,0.28)] backdrop-blur">
      <textarea value={text} onChange={(e) => setText(e.target.value)} onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); if (text.trim()) onRun(text, tools) } }} rows={3} placeholder="Ask Crawl AI anything" aria-label="Ask Crawl AI" className="w-full resize-none bg-transparent px-2 py-1 text-xl outline-none select-text placeholder:text-gray-500" />
      {file && <div className="mx-1 mb-2 inline-flex items-center gap-2 rounded-lg bg-gray-100 px-3 py-1.5 text-sm"><Paperclip className="size-4" />{file}<button type="button" aria-label="Remove file" onClick={() => setFile(null)}><X className="size-4" /></button></div>}
      <div className="flex flex-wrap items-center gap-2">
        <input ref={fileRef} type="file" hidden onChange={(e) => setFile(e.target.files?.[0]?.name ?? null)} />
        <button type="button" aria-label="Attach file" onClick={() => fileRef.current?.click()} className="grid size-10 place-items-center rounded-full bg-gray-100 transition hover:bg-gray-200 active:scale-90"><Paperclip className="size-5" /></button>
        <div className="relative">
          <button type="button" onClick={() => setMenu(menu === 'tools' ? null : 'tools')} className="inline-flex h-10 items-center gap-2 rounded-full bg-gray-100 px-4 text-[15px] font-medium transition hover:bg-gray-200 active:scale-95"><SlidersHorizontal className="size-4" />Tools{tools.length > 0 && <span className="grid size-5 place-items-center rounded-full text-xs text-white" style={{ background: accent }}>{tools.length}</span>}</button>
          {menu === 'tools' && (
            <div className={`${pop} left-0 w-56`}>
              {TOOLS.map((t) => {
                const on = tools.includes(t.id)
                return (
                  <button key={t.id} type="button" onClick={() => { setTools((l) => (on ? l.filter((x) => x !== t.id) : [...l, t.id])); if (t.id === 'image' && !on) say('Image generation is not connected yet') }} className="flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left text-[15px] transition hover:bg-gray-100">
                    <t.icon className="size-5 text-gray-600" />{t.label}
                    <span className="ml-auto grid size-5 place-items-center rounded-full border-2 text-white" style={{ borderColor: accent, background: on ? accent : 'transparent' }}>{on && '✓'}</span>
                  </button>
                )
              })}
            </div>
          )}
        </div>
        <div className="relative ml-auto">
          <button type="button" onClick={() => setMenu(menu === 'model' ? null : 'model')} className="inline-flex h-10 items-center gap-2 rounded-full bg-gray-100 px-4 text-[15px] font-medium transition hover:bg-gray-200 active:scale-95"><Sparkles className="size-4" />{model}<ChevronDown className="size-4" /></button>
          {menu === 'model' && (
            <div className={`${pop} right-0 w-48`}>
              {MODELS.map((m) => <button key={m} type="button" onClick={() => { setModel(m); setMenu(null) }} className="flex w-full items-center rounded-xl px-3 py-2.5 text-left text-[15px] transition hover:bg-gray-100" style={m === model ? { color: accent, fontWeight: 600 } : undefined}>{m}</button>)}
            </div>
          )}
        </div>
        <button type="button" disabled={!text.trim()} onClick={() => onRun(text, tools)} className="inline-flex h-10 items-center gap-2 rounded-full px-5 font-semibold text-white shadow-md transition hover:brightness-110 active:scale-95 disabled:opacity-40" style={{ background: accent }}><Play className="size-4 fill-current" />Run<ArrowRight className="size-4" /></button>
      </div>
    </div>
  )
}
