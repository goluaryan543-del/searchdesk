import html2canvas from 'html2canvas-pro'
import {
  Cookie,
  EllipsisVertical,
  Copy,
  Download,
  FileAudio,
  FileVideo,
  Info,
  Lock,
  Pencil,
  Pin,
  PinOff,
  RotateCcw,
  Save,
  ScanLine,
  Settings,
  Trash2,
  Undo2,
  X,
  Check,
  Puzzle,
} from 'lucide-react'
import { useEffect, useLayoutEffect, useRef, useState } from 'react'

/* ---------- generic popover anchored under a button ---------- */
export function Popover({ open, onClose, anchor, width = 360, children, label }: { open: boolean; onClose: () => void; anchor: React.RefObject<HTMLElement | null>; width?: number; children: React.ReactNode; label: string }) {
  const ref = useRef<HTMLDivElement>(null)
  const [pos, setPos] = useState({ left: 0, top: 0, arrow: 20, w: width })
  useLayoutEffect(() => {
    if (!open) return
    const r = anchor.current?.getBoundingClientRect()
    if (!r) return
    const w = Math.min(width, window.innerWidth - 24)
    const cx = r.left + r.width / 2
    const left = Math.max(12, Math.min(window.innerWidth - w - 12, cx - w / 2))
    setPos({ left, top: r.bottom + 12, arrow: cx - left - 9, w })
  }, [open, anchor, width])
  useEffect(() => {
    if (!open) return
    function down(e: MouseEvent) {
      const t = e.target as Node
      if (ref.current?.contains(t) || anchor.current?.contains(t)) return
      onClose()
    }
    function key(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('mousedown', down)
    document.addEventListener('keydown', key)
    return () => {
      document.removeEventListener('mousedown', down)
      document.removeEventListener('keydown', key)
    }
  }, [open, onClose, anchor])
  if (!open) return null
  return (
    <div ref={ref} data-nv-overlay={label} role="dialog" aria-label={label} className="anim-pop fixed z-50 rounded-3xl border border-black/5 bg-white/95 p-5 text-gray-900 shadow-[0_20px_60px_rgba(0,0,0,0.3)] backdrop-blur-xl" style={{ left: pos.left, top: pos.top, width: pos.w }}>
      <span className="absolute -top-[9px] size-[18px] rotate-45 rounded-sm bg-white" style={{ left: pos.arrow }} />
      {children}
    </div>
  )
}

/* ---------- address bar menu ---------- */
export function SiteMenu({ open, onClose, anchor, accent, onSettings, say }: { open: boolean; onClose: () => void; anchor: React.RefObject<HTMLElement | null>; accent: string; onSettings: () => void; say: (m: string) => void }) {
  const [cookies, setCookies] = useState(3)
  const [view, setView] = useState<'main' | 'info' | 'cookies'>('main')
  useEffect(() => {
    if (open) setView('main')
  }, [open])
  const item = 'flex w-full items-center gap-3 rounded-xl px-3 py-3 text-left text-[16px] transition hover:bg-gray-100 active:scale-[0.98]'
  return (
    <Popover open={open} onClose={onClose} anchor={anchor} width={340} label="Address bar menu">
      {view === 'main' && (
        <div className="-m-2">
          <button type="button" className={item} onClick={() => setView('info')}><Info className="size-5 text-gray-600" />Site information</button>
          <button type="button" className={item} onClick={() => setView('cookies')}><Cookie className="size-5 text-gray-600" />Cookies<span className="ml-auto rounded-full bg-gray-100 px-2 py-0.5 text-sm text-gray-600">{cookies}</span></button>
          <button type="button" className={item} onClick={() => { onClose(); say('Permissions: nothing special allowed') }}><Lock className="size-5 text-gray-600" />Permissions</button>
          <hr className="my-1.5 border-gray-200" />
          <button type="button" className={item} onClick={() => { onClose(); onSettings() }}><Settings className="size-5 text-gray-600" />Settings</button>
        </div>
      )}
      {view === 'info' && (
        <div>
          <button type="button" onClick={() => setView('main')} className="mb-3 text-sm text-gray-500 hover:text-gray-900">← Back</button>
          <div className="flex items-center gap-3"><span className="grid size-10 place-items-center rounded-full" style={{ background: accent + '22', color: accent }}><Lock className="size-5" /></span><div><div className="font-semibold">Connection is secure</div><div className="text-sm text-gray-500">{typeof location !== 'undefined' ? location.host : 'this site'}</div></div></div>
          <dl className="mt-4 space-y-2 text-[15px]">
            <div className="flex justify-between"><dt className="text-gray-500">Protocol</dt><dd>{typeof location !== 'undefined' ? location.protocol.replace(':', '').toUpperCase() : 'HTTPS'}</dd></div>
            <div className="flex justify-between"><dt className="text-gray-500">Cookies in use</dt><dd>{cookies}</dd></div>
            <div className="flex justify-between"><dt className="text-gray-500">Camera / mic</dt><dd>Ask</dd></div>
          </dl>
        </div>
      )}
      {view === 'cookies' && (
        <div>
          <button type="button" onClick={() => setView('main')} className="mb-3 text-sm text-gray-500 hover:text-gray-900">← Back</button>
          <div className="font-semibold">Cookies used by this site</div>
          <ul className="mt-3 divide-y divide-gray-100 text-[15px]">
            {['session', 'theme', 'preferences'].slice(0, cookies).map((c) => <li key={c} className="flex items-center gap-2 py-2.5"><Cookie className="size-4 text-gray-500" />{c}</li>)}
            {cookies === 0 && <li className="py-3 text-gray-500">No cookies</li>}
          </ul>
          <button type="button" disabled={cookies === 0} onClick={() => setCookies(0)} className="mt-3 h-10 w-full rounded-xl text-white transition active:scale-95 disabled:opacity-40" style={{ background: accent }}>Clear cookies</button>
        </div>
      )}
    </Popover>
  )
}

/* ---------- extensions ---------- */
function ExtIcon({ x }: { x: Ext }) {
  if (x.icon) return <img src={x.icon} alt="" className="size-10 shrink-0 rounded-xl object-contain" />
  return <span className="grid size-10 shrink-0 place-items-center rounded-xl text-base font-bold text-white" style={{ background: x.color }}>{x.letter}</span>
}

export type Ext = { id: string; name: string; desc: string; color: string; letter: string; pinned: boolean; icon?: string; version?: string; popup?: string; perms?: string[] }
export const INITIAL_EXTS: Ext[] = [
  { id: 'dark', name: 'Night Reader', desc: 'Dark mode for any page', color: '#1f2937', letter: 'N', pinned: true },
  { id: 'vault', name: 'Pass Vault', desc: 'Saved passwords and autofill', color: '#0ea5e9', letter: 'P', pinned: true },
  { id: 'tabs', name: 'Tab Saver', desc: 'Save and restore tab groups', color: '#16a34a', letter: 'T', pinned: false },
  { id: 'grammar', name: 'Write Right', desc: 'Spelling and grammar checks', color: '#e11d48', letter: 'W', pinned: false },
]
export function ExtensionsMenu({ open, onClose, anchor, exts, setExts, accent, say, onInstall, busy, pct, msg, storeId }: { open: boolean; onClose: () => void; anchor: React.RefObject<HTMLElement | null>; exts: Ext[]; setExts: (f: (e: Ext[]) => Ext[]) => void; accent: string; say: (m: string) => void; onInstall: (link: string) => void; busy?: boolean; pct?: number; msg?: { ok: boolean; text: string } | null; storeId?: string }) {
  const [link, setLink] = useState('')
  const [menuFor, setMenuFor] = useState<string | null>(null)
  const [manage, setManage] = useState<Ext | null>(null)
  return (
    <Popover open={open} onClose={onClose} anchor={anchor} width={380} label="Extensions">
      <div className="mb-3 flex items-center justify-between">
        <h2 className="text-xl font-semibold">Extensions</h2>
        <span className="rounded-full bg-gray-100 px-2.5 py-0.5 text-sm text-gray-600">{exts.length} installed</span>
      </div>
      <form
        onSubmit={(e) => { e.preventDefault(); const v = link.trim(); if (v) { onInstall(v); setLink('') } }}
        className="mb-3 flex items-center gap-2"
      >
        <input
          value={link}
          onChange={(e) => setLink(e.target.value)}
          placeholder="Chrome Web Store link or extension ID"
          aria-label="Chrome extension link"
          className="h-10 min-w-0 flex-1 rounded-xl bg-gray-100 px-3 text-[14px] outline-none select-text"
        />
        <button type="submit" className="h-10 shrink-0 rounded-xl px-3.5 text-[14px] font-medium text-white transition hover:brightness-110 active:scale-95" style={{ background: accent }}>Download</button>
      </form>
      {storeId ? (
        <button
          type="button"
          onClick={() => onInstall(storeId)}
          className="mb-3 flex h-11 w-full items-center justify-center gap-2 rounded-xl text-[15px] font-medium text-white transition hover:brightness-110 active:scale-95"
          style={{ background: accent }}
        >
          <Puzzle className="size-4" />
          Download this extension ({storeId.slice(0, 6)}…)
        </button>
      ) : null}
      {busy && (
        <div className="mb-3 rounded-xl bg-gray-100 px-3.5 py-3 text-[15px] text-gray-700">
          <div className="flex items-center gap-2">
            <span className="size-4 animate-spin rounded-full border-2 border-gray-300 border-t-gray-800" />
            Downloading the extension to Downloads…{(pct || 0) > 0 ? ` ${pct}%` : ''}
          </div>
          {(pct || 0) > 0 && (
            <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-gray-200">
              <div className="h-full rounded-full transition-[width]" style={{ width: `${Math.min(100, pct || 0)}%`, background: accent }} />
            </div>
          )}
        </div>
      )}
      {msg && (
        <div className={`mb-3 rounded-xl px-3.5 py-3 text-[14px] ${msg.ok ? 'bg-emerald-50 text-emerald-800' : 'bg-red-50 text-red-700'}`}>{msg.text}</div>
      )}
      {exts.length === 0 && (
        <div className="py-10 text-center">
          <span className="mx-auto grid size-14 place-items-center rounded-2xl bg-gray-100 text-gray-400"><Puzzle className="size-7" /></span>
          <p className="mt-3 font-medium text-gray-700">No extensions yet</p>
          <p className="text-sm text-gray-500">Installed extensions show up here.</p>
        </div>
      )}
      {manage && (
        <div className="mb-3 rounded-xl border border-gray-200 p-3 text-[14px] text-gray-700">
          <div className="mb-2 flex items-center gap-3">
            <ExtIcon x={manage} />
            <div className="min-w-0 flex-1">
              <div className="truncate font-semibold text-gray-900">{manage.name}</div>
              <div className="text-[12px] text-gray-500">v{manage.version || '1.0'} · {manage.id}</div>
            </div>
            <button type="button" aria-label="Close details" onClick={() => setManage(null)} className="grid size-8 place-items-center rounded-lg hover:bg-gray-100"><X className="size-4" /></button>
          </div>
          {manage.desc && <p className="mb-2 text-[13px] text-gray-600">{manage.desc}</p>}
          <p className="text-[12px] text-gray-500">Permissions: {(manage.perms && manage.perms.length ? manage.perms : ['(none listed)']).join(', ')}</p>
          <p className="mt-2 text-[12px] text-amber-700">Note: WebView2 me Chrome extension ka code nahi chalta — sirf icon, naam aur popup page dikh sakta hai.</p>
        </div>
      )}
      <ul className="divide-y divide-gray-100">
        {exts.map((x, i) => (
          <li key={x.id} className="row-in relative flex items-center gap-3 py-3" style={{ animationDelay: `${i * 45}ms` }}>
            <ExtIcon x={x} />
            <div className="min-w-0 flex-1">
              <div className="truncate text-[16px] font-medium">{x.name}</div>
              <div className="truncate text-sm text-gray-500">{x.desc}</div>
            </div>
            <button type="button" aria-label={x.pinned ? `Unpin ${x.name}` : `Pin ${x.name}`} title={x.pinned ? 'Unpin' : 'Pin'} onClick={() => setExts((l) => l.map((e) => (e.id === x.id ? { ...e, pinned: !e.pinned } : e)))} className="grid size-9 place-items-center rounded-lg transition hover:bg-gray-100 active:scale-90" style={x.pinned ? { color: accent } : undefined}>
              {x.pinned ? <Pin className="size-[18px] fill-current" /> : <PinOff className="size-[18px] text-gray-500" />}
            </button>
            <button type="button" aria-label={`More options for ${x.name}`} title="More options" onClick={() => setMenuFor(menuFor === x.id ? null : x.id)} className="grid size-9 place-items-center rounded-lg text-gray-600 transition hover:bg-gray-100 active:scale-90">
              <EllipsisVertical className="size-[18px]" />
            </button>
            {menuFor === x.id && (
              <div role="menu" className="absolute top-12 right-0 z-20 w-[220px] overflow-hidden rounded-xl border border-black/10 bg-white py-1 text-[14px] shadow-[0_10px_30px_rgba(0,0,0,0.2)]">
                {[
                  { k: 'access', label: 'Page access' },
                  { k: 'options', label: 'Options' },
                  { k: 'remove', label: 'Remove extension' },
                  { k: 'manage', label: 'Manage extension' },
                  { k: 'perms', label: 'View web permissions' },
                  { k: 'inspect', label: 'Inspect pop-up' },
                ].map((it) => (
                  <button
                    key={it.k}
                    type="button"
                    role="menuitem"
                    onClick={() => {
                      setMenuFor(null)
                      if (it.k === 'remove') { setExts((l) => l.filter((e) => e.id !== x.id)); say(`${x.name} removed`) }
                      else if (it.k === 'manage') { setManage(x) }
                      else if (it.k === 'perms') { say(`${x.name}: ${(x.perms && x.perms.length ? x.perms : ['no permissions listed']).join(', ')}`) }
                      else if (it.k === 'access') { say(`${x.name}: site access — WebView2 me extension code run nahi hota`) }
                      else if (it.k === 'options' || it.k === 'inspect') {
                        if (x.popup) { (window as unknown as { __nvOpenExtPopup?: (e: Ext) => void }).__nvOpenExtPopup?.(x) }
                        else say(`${x.name} me popup page nahi hai`)
                      }
                    }}
                    className={`flex w-full items-center px-4 py-2 text-left hover:bg-gray-100 ${it.k === 'remove' ? 'text-red-600' : ''}`}
                  >{it.label}</button>
                ))}
              </div>
            )}
          </li>
        ))}
      </ul>
      <button type="button" onClick={() => say('Paste a Chrome Web Store link above and press Download')} className="mt-3 h-11 w-full rounded-xl text-[15px] font-medium text-white transition hover:brightness-110 active:scale-95" style={{ background: accent }}>Get more extensions</button>
    </Popover>
  )
}

/* ---------- media download ---------- */
type Media = { id: string; name: string; kind: 'video' | 'audio'; qualities: string[]; size: string; url?: string; demo?: boolean }

function wavBlob(seconds = 2) {
  const rate = 22050
  const n = rate * seconds
  const buf = new ArrayBuffer(44 + n * 2)
  const v = new DataView(buf)
  const w = (o: number, s: string) => [...s].forEach((c, i) => v.setUint8(o + i, c.charCodeAt(0)))
  w(0, 'RIFF'); v.setUint32(4, 36 + n * 2, true); w(8, 'WAVE'); w(12, 'fmt '); v.setUint32(16, 16, true); v.setUint16(20, 1, true); v.setUint16(22, 1, true)
  v.setUint32(24, rate, true); v.setUint32(28, rate * 2, true); v.setUint16(32, 2, true); v.setUint16(34, 16, true); w(36, 'data'); v.setUint32(40, n * 2, true)
  for (let i = 0; i < n; i++) v.setInt16(44 + i * 2, Math.sin((2 * Math.PI * 440 * i) / rate) * 0.25 * 32767 * (1 - i / n), true)
  return new Blob([buf], { type: 'audio/wav' })
}
function recordCanvasVideo(ms: number, onProgress: (p: number) => void): Promise<Blob> {
  return new Promise((resolve, reject) => {
    const c = document.createElement('canvas')
    c.width = 640
    c.height = 360
    const ctx = c.getContext('2d')!
    const stream = (c as HTMLCanvasElement & { captureStream: (f: number) => MediaStream }).captureStream(30)
    const rec = new MediaRecorder(stream, { mimeType: 'video/webm' })
    const chunks: Blob[] = []
    rec.ondataavailable = (e) => e.data.size && chunks.push(e.data)
    rec.onstop = () => resolve(new Blob(chunks, { type: 'video/webm' }))
    rec.onerror = () => reject(new Error('record'))
    const t0 = performance.now()
    rec.start()
    function frame() {
      const p = Math.min(1, (performance.now() - t0) / ms)
      ctx.fillStyle = `hsl(${p * 280 + 200} 70% 45%)`
      ctx.fillRect(0, 0, 640, 360)
      ctx.fillStyle = '#fff'
      ctx.beginPath()
      ctx.arc(120 + p * 400, 180 + Math.sin(p * 12) * 70, 40, 0, Math.PI * 2)
      ctx.fill()
      ctx.font = '28px sans-serif'
      ctx.fillText('Sample clip', 24, 44)
      onProgress(p)
      if (p < 1) requestAnimationFrame(frame)
      else rec.stop()
    }
    frame()
  })
}
function saveBlob(blob: Blob, name: string) {
  const a = document.createElement('a')
  a.href = URL.createObjectURL(blob)
  a.download = name
  a.click()
  setTimeout(() => URL.revokeObjectURL(a.href), 2000)
}

export function MediaDownloader({ open, onClose, anchor, accent, onSaved }: { open: boolean; onClose: () => void; anchor: React.RefObject<HTMLElement | null>; accent: string; onSaved: (name: string) => void }) {
  const [scanning, setScanning] = useState(false)
  const [items, setItems] = useState<Media[]>([])
  const [quality, setQuality] = useState<Record<string, string>>({})
  const [prog, setProg] = useState<Record<string, number>>({})
  const [done, setDone] = useState<Record<string, boolean>>({})
  const [errs, setErrs] = useState<Record<string, string>>({})

  // Real scan: the page lives in the host's WebView2, so ask the host to scan it
  // (video/audio tags + media network requests) and list what it finds.
  useEffect(() => {
    if (!open) return
    setScanning(true)
    setDone({})
    setProg({})
    setErrs({})
    setItems([])
    const host = (window as unknown as { chrome?: { webview?: { postMessage: (m: string) => void; addEventListener?: (t: string, f: (e: MessageEvent) => void) => void; removeEventListener?: (t: string, f: (e: MessageEvent) => void) => void } } }).chrome?.webview
    if (host) {
      const onMsg = (e: MessageEvent) => {
        let d: unknown = e.data
        if (typeof d === 'string') { try { d = JSON.parse(d) } catch { return } }
        const m = d as { type?: string; items?: { url: string; kind: string; name?: string }[]; ok?: boolean; name?: string }
        if (m && m.type === 'mediaList') {
          const list: Media[] = (m.items || []).map((it, i) => {
            let nm = it.name || ''
            if (!nm) { try { nm = decodeURIComponent(it.url.split('/').pop()?.split('?')[0] || '') } catch { nm = '' } }
            if (!nm) nm = `media-${i + 1}`
            return { id: 'm' + i, name: nm, kind: it.kind === 'audio' ? 'audio' : 'video', qualities: ['Original'], size: '', url: it.url }
          })
          setItems(list)
          setQuality(Object.fromEntries(list.map((x) => [x.id, x.qualities[0]])))
          setScanning(false)
          return
        }
        if (m && m.type === 'mediaSaved') {
          const mm = m as unknown as { ok?: boolean; name?: string; err?: string }
          setItems((list) => {
            const hit = list.find((x) => x.name === mm.name)
            if (hit) {
              setProg((pp) => ({ ...pp, [hit.id]: mm.ok ? 1 : 0 }))
              setDone((dd) => ({ ...dd, [hit.id]: !!mm.ok }))
              if (!mm.ok) setErrs((ee) => ({ ...ee, [hit.id]: mm.err || 'Download failed — file nahi mila' }))
            }
            return list
          })
          if (mm.ok) onSaved(mm.name || 'media')
        }
      }
      host.addEventListener?.('message', onMsg)
      host.postMessage(JSON.stringify({ type: 'scanMedia' }))
      return () => { host.removeEventListener?.('message', onMsg) }
    }
    // No host (opened in a normal browser tab): scan this document instead.
    const t = setTimeout(() => {
      const real: Media[] = []
      document.querySelectorAll<HTMLMediaElement>('video, audio').forEach((m, i) => {
        const url = m.currentSrc || m.src
        if (url) real.push({ id: 'real' + i, name: decodeURIComponent(url.split('/').pop()?.split('?')[0] || `media-${i}`), kind: m.tagName === 'VIDEO' ? 'video' : 'audio', qualities: ['Original'], size: '', url })
      })
      setItems(real)
      setQuality(Object.fromEntries(real.map((m) => [m.id, m.qualities[0]])))
      setScanning(false)
    }, 600)
    return () => clearTimeout(t)
  }, [open, onSaved])

  async function start(m: Media) {
    setProg((p) => ({ ...p, [m.id]: 0.05 }))
    const host = (window as unknown as { chrome?: { webview?: { postMessage: (m: string) => void } } }).chrome?.webview
    if (host && m.url) {
      host.postMessage(JSON.stringify({ type: 'downloadMedia', url: m.url, name: m.name }))
      setProg((p) => ({ ...p, [m.id]: 0.5 }))
      return
    }
    try {
      let blob: Blob
      let name = m.name
      if (m.url) {
        const r = await fetch(m.url)
        blob = await r.blob()
        setProg((p) => ({ ...p, [m.id]: 1 }))
      } else if (m.kind === 'audio') {
        for (let i = 1; i <= 10; i++) {
          await new Promise((r) => setTimeout(r, 90))
          setProg((p) => ({ ...p, [m.id]: i / 10 }))
        }
        blob = wavBlob()
      } else {
        blob = await recordCanvasVideo(2000, (p) => setProg((s) => ({ ...s, [m.id]: Math.max(0.02, p) })))
      }
      saveBlob(blob, name)
      setDone((d) => ({ ...d, [m.id]: true }))
      onSaved(name)
    } catch {
      setProg((p) => ({ ...p, [m.id]: 0 }))
    }
  }

  return (
    <Popover open={open} onClose={onClose} anchor={anchor} width={360} label="Media download">
      <div className="flex items-center justify-between">
        <h2 className="text-xl font-semibold">Media download</h2>
        <button type="button" aria-label="Close" onClick={onClose} className="grid size-8 place-items-center rounded-lg hover:bg-gray-100"><X className="size-5" /></button>
      </div>
      {scanning ? (
        <div className="py-10 text-center">
          <div className="relative mx-auto mb-4 h-16 w-16">
            <span className="absolute inset-0 animate-ping rounded-full opacity-30" style={{ background: accent }} />
            <span className="absolute inset-2 grid place-items-center rounded-full text-white" style={{ background: accent }}><ScanLine className="size-7" /></span>
          </div>
          <p className="text-[16px] text-gray-600">Scanning this page for video and audio…</p>
        </div>
      ) : (
        <>
          <p className="mt-1 text-sm text-gray-500">Found {items.length} file{items.length === 1 ? '' : 's'} on this page.</p>
          <ul className="mt-2 max-h-[62vh] min-h-[300px] divide-y divide-gray-100 overflow-y-auto">
            {items.map((m, i) => (
              <li key={m.id} className="row-in py-3.5" style={{ animationDelay: `${i * 70}ms` }}>
                <div className="flex items-center gap-3">
                  <span className="grid size-11 shrink-0 place-items-center rounded-xl bg-gray-100">{m.kind === 'video' ? <FileVideo className="size-6 text-sky-600" strokeWidth={1.6} /> : <FileAudio className="size-6 text-violet-600" strokeWidth={1.6} />}</span>
                  <div className="min-w-0 flex-1">
                    <div className="truncate text-[16px]">{m.name}</div>
                    <div className="text-sm text-gray-500">{m.kind === 'video' ? 'Video' : 'Audio'}{m.size ? ` · ${m.size}` : ''}{m.demo ? ' · sample' : ''}</div>
                  </div>
                  <select value={quality[m.id]} onChange={(e) => setQuality((q) => ({ ...q, [m.id]: e.target.value }))} aria-label={`Quality for ${m.name}`} className="h-9 rounded-lg bg-gray-100 px-2 text-sm outline-none">
                    {m.qualities.map((q) => <option key={q}>{q}</option>)}
                  </select>
                  <button type="button" aria-label={`Download ${m.name}`} disabled={prog[m.id] > 0 && !done[m.id]} onClick={() => start(m)} className="grid size-10 place-items-center rounded-xl text-white transition-all duration-200 hover:scale-105 active:scale-90 disabled:opacity-60" style={{ background: done[m.id] ? '#16a34a' : accent }}>
                    {done[m.id] ? <Check className="size-5" strokeWidth={3} /> : <Download className="size-5" />}
                  </button>
                </div>
                {prog[m.id] > 0 && (
                  <div className="mt-2.5 h-1.5 overflow-hidden rounded-full bg-gray-100">
                    <div className="h-full rounded-full transition-[width] duration-150" style={{ width: `${(done[m.id] ? 1 : prog[m.id]) * 100}%`, background: done[m.id] ? '#16a34a' : accent }} />
                  </div>
                )}
                {errs[m.id] && <p className="mt-1.5 text-[12px] text-red-600">{errs[m.id]}</p>}
              </li>
            ))}
          </ul>
          <p className="mt-2 text-xs leading-snug text-gray-400">Files are saved straight to your Downloads folder.</p>
        </>
      )}
    </Popover>
  )
}

/* ---------- snapshot ---------- */
type Rect = { x: number; y: number; w: number; h: number }
export function SnapshotTool({ onClose, accent, say }: { onClose: () => void; accent: string; say: (m: string) => void }) {
  const [phase, setPhase] = useState<'select' | 'busy' | 'result' | 'edit'>('select')
  const [rect, setRect] = useState<Rect | null>(null)
  const start = useRef<{ x: number; y: number } | null>(null)
  const [shot, setShot] = useState<HTMLCanvasElement | null>(null)
  const [flash, setFlash] = useState(false)
  const [url, setUrl] = useState('')
  const editRef = useRef<HTMLCanvasElement>(null)
  const history = useRef<ImageData[]>([])
  const [color, setColor] = useState('#ef4444')

  useEffect(() => {
    function key(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', key)
    return () => document.removeEventListener('keydown', key)
  }, [onClose])

  async function capture(r: Rect) {
    setPhase('busy')
    await new Promise((res) => requestAnimationFrame(() => requestAnimationFrame(res)))
    try {
      const urls = new Set<string>()
      document.querySelectorAll<HTMLElement>('*').forEach((el) => {
        const m = /url\("?(https?:[^")]+)"?\)/.exec(el.style.backgroundImage || '')
        if (m) urls.add(m[1])
        if (el instanceof HTMLImageElement && el.src.startsWith('http')) urls.add(el.src)
      })
      const data = new Map<string, string>()
      await Promise.all([...urls].map(async (u) => {
        try {
          const blob = await (await fetch(u, { mode: 'cors', cache: 'reload' })).blob()
          const d = await new Promise<string>((res) => { const fr = new FileReader(); fr.onload = () => res(String(fr.result)); fr.readAsDataURL(blob) })
          data.set(u, d)
        } catch {}
      }))
      const full = await html2canvas(document.body, {
        onclone: (doc) => {
          doc.querySelectorAll<HTMLElement>('*').forEach((el) => {
            const m = /url\("?(https?:[^")]+)"?\)/.exec(el.style.backgroundImage || '')
            if (m && data.has(m[1])) el.style.backgroundImage = `url("${data.get(m[1])}")`
            if (el instanceof HTMLImageElement && data.has(el.src)) el.src = data.get(el.src)!
          })
        },
        useCORS: true,
        backgroundColor: null,
        scale: window.devicePixelRatio || 1,
        x: window.scrollX,
        y: window.scrollY,
        width: window.innerWidth,
        height: window.innerHeight,
        ignoreElements: (el) => (el as HTMLElement).dataset?.snap === '1',
      })
      const k = full.width / window.innerWidth
      const out = document.createElement('canvas')
      out.width = Math.max(1, Math.round(r.w * k))
      out.height = Math.max(1, Math.round(r.h * k))
      out.getContext('2d')!.drawImage(full, r.x * k, r.y * k, r.w * k, r.h * k, 0, 0, out.width, out.height)
      setShot(out)
      setUrl(out.toDataURL('image/png'))
      setFlash(true)
      setTimeout(() => setFlash(false), 350)
      setPhase('result')
    } catch {
      say('Could not capture this area')
      onClose()
    }
  }

  function down(e: React.PointerEvent) {
    if (phase !== 'select') return
    ;(e.target as HTMLElement).setPointerCapture(e.pointerId)
    start.current = { x: e.clientX, y: e.clientY }
    setRect({ x: e.clientX, y: e.clientY, w: 0, h: 0 })
  }
  function move(e: React.PointerEvent) {
    const s = start.current
    if (!s || phase !== 'select') return
    setRect({ x: Math.min(s.x, e.clientX), y: Math.min(s.y, e.clientY), w: Math.abs(e.clientX - s.x), h: Math.abs(e.clientY - s.y) })
  }
  function up() {
    const r = rect
    start.current = null
    if (r && r.w > 20 && r.h > 20) capture(r)
    else setRect(null)
  }

  // edit canvas setup
  useEffect(() => {
    if (phase !== 'edit' || !shot || !editRef.current) return
    const c = editRef.current
    c.width = shot.width
    c.height = shot.height
    c.getContext('2d')!.drawImage(shot, 0, 0)
    history.current = []
  }, [phase, shot])
  function drawStart(e: React.PointerEvent<HTMLCanvasElement>) {
    const c = editRef.current!
    const ctx = c.getContext('2d')!
    history.current.push(ctx.getImageData(0, 0, c.width, c.height))
    c.setPointerCapture(e.pointerId)
    const b = c.getBoundingClientRect()
    const sx = c.width / b.width
    ctx.strokeStyle = color
    ctx.lineWidth = 4 * sx
    ctx.lineCap = 'round'
    ctx.lineJoin = 'round'
    ctx.beginPath()
    ctx.moveTo((e.clientX - b.left) * sx, (e.clientY - b.top) * sx)
    c.onpointermove = (ev) => {
      ctx.lineTo((ev.clientX - b.left) * sx, (ev.clientY - b.top) * sx)
      ctx.stroke()
    }
    c.onpointerup = () => {
      c.onpointermove = null
      c.onpointerup = null
    }
  }
  function undo() {
    const c = editRef.current!
    const prev = history.current.pop()
    if (prev) c.getContext('2d')!.putImageData(prev, 0, 0)
  }
  function finalCanvas() {
    return phase === 'edit' && editRef.current ? editRef.current : shot!
  }
  function done() {
    if (phase === 'edit' && editRef.current) setUrl(editRef.current.toDataURL('image/png'))
    setPhase('result')
    if (editRef.current) {
      const c = document.createElement('canvas')
      c.width = editRef.current.width
      c.height = editRef.current.height
      c.getContext('2d')!.drawImage(editRef.current, 0, 0)
      setShot(c)
    }
  }
  function save() {
    finalCanvas().toBlob((b) => {
      if (b) {
        saveBlob(b, `snapshot-${Date.now()}.png`)
        say('Snapshot saved')
      }
    })
  }
  function copy() {
    finalCanvas().toBlob(async (b) => {
      try {
        await navigator.clipboard.write([new ClipboardItem({ 'image/png': b! })])
        say('Snapshot copied')
      } catch {
        say('Copy is not allowed here. Use Save instead.')
      }
    })
  }

  const dim = 'rgba(8,10,20,0.55)'
  return (
    <div data-snap="1" className="fixed inset-0 z-[70]">
      {phase === 'select' || phase === 'busy' ? (
        <div className="absolute inset-0 cursor-crosshair touch-none" onPointerDown={down} onPointerMove={move} onPointerUp={up} style={{ background: rect && rect.w > 0 ? 'transparent' : dim }}>
          {rect && rect.w > 0 && (
            <div className="absolute" style={{ left: rect.x, top: rect.y, width: rect.w, height: rect.h, boxShadow: `0 0 0 9999px ${dim}`, outline: `2px dashed #fff`, outlineOffset: 0 }}>
              <span className="absolute -top-7 left-0 rounded-md bg-black/70 px-2 py-0.5 text-xs text-white">{Math.round(rect.w)} × {Math.round(rect.h)}</span>
              {['-left-1 -top-1', '-right-1 -top-1', '-left-1 -bottom-1', '-right-1 -bottom-1'].map((c) => <span key={c} className={`absolute size-2.5 rounded-sm bg-white ${c}`} />)}
            </div>
          )}
          {!rect && (
            <div className="pointer-events-none absolute inset-x-0 top-[38%] text-center">
              <div className="anim-pop text-[44px] font-light text-white [text-shadow:0_2px_12px_rgba(0,0,0,0.5)]">Crop to snap</div>
              <div className="mt-2 text-white/80">Drag to select an area. Esc to cancel.</div>
            </div>
          )}
          <div className="absolute top-5 left-1/2 flex -translate-x-1/2 gap-2" onPointerDown={(e) => e.stopPropagation()}>
            <button type="button" onClick={() => capture({ x: 0, y: 0, w: window.innerWidth, h: window.innerHeight })} className="rounded-xl bg-white px-4 py-2 text-[15px] font-medium text-gray-900 shadow-lg transition hover:scale-105 active:scale-95">Capture visible page</button>
            <button type="button" onClick={onClose} className="rounded-xl bg-white/90 px-3 py-2 text-[15px] text-gray-900 shadow-lg transition hover:scale-105 active:scale-95">Cancel</button>
          </div>
          {phase === 'busy' && <div className="absolute inset-0 grid place-items-center"><span className="size-10 animate-spin rounded-full border-4 border-white/30 border-t-white" /></div>}
        </div>
      ) : (
        <div className="absolute inset-0 grid place-items-center bg-black/55 p-4" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
          <div className="anim-pop w-[min(92vw,720px)] rounded-2xl bg-white p-5 shadow-[0_20px_60px_rgba(0,0,0,0.4)]">
            <div className="mb-3 flex items-center justify-between">
              <h2 className="text-xl font-semibold">{phase === 'edit' ? 'Edit snapshot' : 'Snapshot'}</h2>
              <button type="button" aria-label="Close" onClick={onClose} className="grid size-8 place-items-center rounded-lg hover:bg-gray-100"><X className="size-5" /></button>
            </div>
            <div className="grid max-h-[55vh] place-items-center overflow-auto rounded-xl bg-[conic-gradient(#f3f4f6_25%,#fff_0_50%,#f3f4f6_0_75%,#fff_0)] bg-[length:20px_20px] p-2">
              {phase === 'edit' ? (
                <canvas ref={editRef} onPointerDown={drawStart} className="max-h-[50vh] max-w-full cursor-crosshair touch-none rounded-md shadow" />
              ) : (
                <img src={url} alt="Captured area" className="max-h-[50vh] max-w-full rounded-md shadow" />
              )}
            </div>
            {phase === 'edit' ? (
              <div className="mt-4 flex flex-wrap items-center gap-3">
                <div className="flex items-center gap-2">
                  {['#ef4444', '#f59e0b', '#22c55e', '#3b82f6', '#111827', '#ffffff'].map((c) => (
                    <button key={c} type="button" aria-label={`Pen ${c}`} onClick={() => setColor(c)} className="size-7 rounded-full border border-gray-300 transition hover:scale-110" style={{ background: c, boxShadow: color === c ? `0 0 0 3px ${accent}` : undefined }} />
                  ))}
                </div>
                <button type="button" onClick={undo} className="inline-flex h-10 items-center gap-2 rounded-xl bg-gray-100 px-4 hover:bg-gray-200"><Undo2 className="size-4" />Undo</button>
                <button type="button" onClick={done} className="ml-auto inline-flex h-10 items-center gap-2 rounded-xl px-5 font-medium text-white" style={{ background: accent }}><Check className="size-4" />Done</button>
              </div>
            ) : (
              <div className="mt-4 flex flex-wrap items-center gap-2.5">
                <button type="button" onClick={() => setPhase('edit')} className="inline-flex h-11 items-center gap-2 rounded-xl bg-gray-100 px-5 transition hover:bg-gray-200 active:scale-95"><Pencil className="size-4" />Edit</button>
                <button type="button" onClick={save} className="inline-flex h-11 items-center gap-2 rounded-xl px-5 font-medium text-white transition hover:brightness-110 active:scale-95" style={{ background: accent }}><Save className="size-4" />Save</button>
                <button type="button" onClick={copy} className="inline-flex h-11 items-center gap-2 rounded-xl bg-gray-100 px-5 transition hover:bg-gray-200 active:scale-95"><Copy className="size-4" />Copy</button>
                <button type="button" onClick={() => { setRect(null); setShot(null); setPhase('select') }} className="ml-auto inline-flex h-11 items-center gap-2 rounded-xl px-4 text-gray-600 transition hover:bg-gray-100"><RotateCcw className="size-4" />Retake</button>
              </div>
            )}
          </div>
        </div>
      )}
      {flash && <div className="pointer-events-none absolute inset-0 animate-[flash_0.35s_ease-out_both] bg-white" />}
    </div>
  )
}


/* ---------- VPN ---------- */
export function VpnMenu({ open, onClose, anchor, accent, on, place, places, warp, onToggle, onPlace, onInstall }: {
  open: boolean
  onClose: () => void
  anchor: React.RefObject<HTMLElement | null>
  accent: string
  on: boolean
  place: number
  places: { name: string }[]
  warp?: string
  onToggle: (v: boolean) => void
  onPlace: (i: number) => void
  onInstall?: () => void
}) {
  const wstate = warp || 'unknown'
  const wLabel = wstate === 'connected' ? 'Connected' : wstate === 'connecting' ? 'Connecting…' : wstate === 'disconnected' ? 'Disconnected' : wstate === 'missing' ? 'Not installed' : 'Unknown'
  return (
    <Popover open={open} onClose={onClose} anchor={anchor} width={340} label="VPN">
      <div className="flex items-center justify-between">
        <h2 className="text-xl font-semibold">VPN</h2>
        <button type="button" aria-label="Close" onClick={onClose} className="grid size-8 place-items-center rounded-lg hover:bg-gray-100"><X className="size-5" /></button>
      </div>
      <div className="mt-3 flex items-center justify-between gap-3 rounded-2xl bg-gray-50 px-4 py-3.5">
        <div className="min-w-0">
          <div className="text-[15px] font-medium">{on ? 'VPN is on' : 'VPN is off'}</div>
          <div className="truncate text-[13px] text-gray-500">{on ? `Location: ${places[place]?.name || 'Random'}` : 'Turn it on to hide your real location'}</div>
        </div>
        <button type="button" role="switch" aria-checked={on} aria-label="VPN" onClick={() => onToggle(!on)} className="relative h-7 w-12 shrink-0 rounded-full transition-colors duration-200" style={{ background: on ? accent : '#d1d5db' }}>
          <span className="absolute top-1 left-1 size-5 rounded-full bg-white shadow transition-transform duration-200" style={{ transform: on ? 'translateX(20px)' : undefined }} />
        </button>
      </div>
      <div className="mt-3">
        <div className="mb-1.5 text-[13px] font-medium text-gray-600">Location</div>
        <div className="max-h-[236px] overflow-y-auto">
          {places.length === 0 && <p className="px-3 py-2 text-[13px] text-gray-500">Loading locations…</p>}
          {places.map((pl, i) => (
            <button key={pl.name + i} type="button" onClick={() => onPlace(i)} className={`flex w-full items-center justify-between rounded-xl px-3 py-2 text-left text-[14px] transition hover:bg-gray-100 ${place === i ? 'bg-gray-100 font-medium' : ''}`}>
              <span className="truncate">{pl.name}</span>
              {place === i && <Check className="size-4 shrink-0" />}
            </button>
          ))}
        </div>
      </div>
      <div className="mt-3 flex items-center justify-between gap-3 rounded-xl bg-gray-50 px-3.5 py-2.5">
        <div className="min-w-0">
          <div className="text-[13px] font-medium text-gray-800">Cloudflare WARP</div>
          <div className={`text-[12px] ${wstate === 'connected' ? 'text-green-600' : wstate === 'missing' ? 'text-red-600' : 'text-gray-500'}`}>{wLabel}</div>
        </div>
        {wstate === 'missing' && (
          <button type="button" onClick={() => onInstall?.()} className="h-8 shrink-0 rounded-full px-3 text-[12px] font-medium text-white" style={{ background: accent }}>Install WARP</button>
        )}
        {wstate !== 'missing' && (
          <span className={`size-2.5 shrink-0 rounded-full ${wstate === 'connected' ? 'bg-green-500' : wstate === 'connecting' ? 'animate-pulse bg-amber-400' : 'bg-gray-300'}`} />
        )}
      </div>
      {wstate === 'missing' && (
        <p className="mt-2 text-[12px] leading-snug text-gray-500">Cloudflare WARP (1.1.1.1) install karo — uske baad VPN switch asli WARP tunnel on/off karega.</p>
      )}
      <p className="mt-3 text-[12px] leading-snug text-gray-500">When VPN is on, sites see the location of the chosen country instead of yours.</p>
    </Popover>
  )
}
