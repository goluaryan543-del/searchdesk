import { ArrowUp, EllipsisVertical, Mic, Plus, Settings, SquarePlus, Sparkles, Square, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

type Msg = { role: 'user' | 'bot'; text: string }
const IDEAS = ['Is page ka summary do', 'Google pe modi search karo', 'YouTube kholo aur pehla video chalao', 'Page ka pehla link kholo']

type Host = { postMessage: (m: string) => void; addEventListener?: (t: string, f: (e: MessageEvent) => void) => void; removeEventListener?: (t: string, f: (e: MessageEvent) => void) => void }
function getHost(): Host | null {
  return (window as unknown as { chrome?: { webview?: Host } }).chrome?.webview || null
}

const TOOLS = [
  { type: 'function', function: { name: 'read_page', description: 'Read the current page: title, url and visible text', parameters: { type: 'object', properties: {} } } },
  { type: 'function', function: { name: 'click', description: 'Click a link or button on the page', parameters: { type: 'object', properties: { text: { type: 'string', description: 'Visible text of the link/button' }, selector: { type: 'string', description: 'CSS selector (optional)' } } } } },
  { type: 'function', function: { name: 'type', description: 'Type text into a page input (search box, form field)', parameters: { type: 'object', properties: { text: { type: 'string' }, selector: { type: 'string' } }, required: ['text'] } } },
  { type: 'function', function: { name: 'press_enter', description: 'Press Enter on the page', parameters: { type: 'object', properties: {} } } },
  { type: 'function', function: { name: 'scroll', description: 'Scroll the page', parameters: { type: 'object', properties: { dy: { type: 'number', description: 'Pixels to scroll, negative = up' } } } } },
  { type: 'function', function: { name: 'navigate', description: 'Open a URL in the current tab', parameters: { type: 'object', properties: { url: { type: 'string' } }, required: ['url'] } } },
  { type: 'function', function: { name: 'back', description: 'Go back in history', parameters: { type: 'object', properties: {} } } },
  { type: 'function', function: { name: 'forward', description: 'Go forward in history', parameters: { type: 'object', properties: {} } } },
  { type: 'function', function: { name: 'reload', description: 'Reload the page', parameters: { type: 'object', properties: {} } } },
]

// Workers AI chat models (text generation; tool calling where the model supports it).
const MODELS: { id: string; label: string }[] = [
  { id: '@cf/zai-org/glm-4.7-flash', label: 'GLM 4.7 Flash — fast, tool calling (default)' },
  { id: '@cf/zai-org/glm-5.3', label: 'GLM 5.3 — strongest, tool calling' },
  { id: '@cf/google/gemma-4-26b-a4b-it', label: 'Gemma 4 26B — efficient, tool calling' },
  { id: '@cf/qwen/qwen3.8-27b', label: 'Qwen 3.8 27B — vision + tool calling' },
  { id: '@cf/meta/llama-4-scout-17b-16e-instruct', label: 'Llama 4 Scout 17B — tool calling' },
  { id: '@cf/meta/llama-3.3-70b-instruct-fp8-fast', label: 'Llama 3.3 70B — tool calling' },
  { id: '@cf/moonshotai/kimi-k2.6', label: 'Kimi K2.6 — tool calling + vision' },
  { id: '@cf/deepseek-ai/deepseek-v4.1-flash-1214', label: 'DeepSeek V4.1 Flash — reasoning, 1M context' },
  { id: '@cf/thinkingmachines/inkling-2-small', label: 'Inkling 2 Small — tool calling, 1M context' },
  { id: '@cf/ibm-granite/granite-4.0-h-micro', label: 'Granite 4.0 Micro — tool calling' },
  { id: '@cf/openai/gpt-oss-120b', label: 'GPT-OSS 120B — reasoning / agentic' },
  { id: '@cf/aisingapore/gemma-sea-lion-v4-27b-it', label: 'Gemma SEA-LION 27B — SEA languages' },
]
const CUSTOM_MODEL = '__custom__'

const SYSTEM = 'You are Crawl AI, the assistant inside the Nova browser. You can act on the open page with the tools you are given (read_page, click, type, press_enter, scroll, navigate, back, forward, reload). Use tools when the user asks you to do something in the browser. After a tool runs, look at the result and continue until the task is done, then answer briefly. Always reply in the same language the user wrote in (Hinglish/Hindi or English).'

export function AiPanel({ open, onClose, accent, soft, say }: { open: boolean; onClose: () => void; accent: string; soft: string; say: (m: string) => void }) {
  const [msgs, setMsgs] = useState<Msg[]>([])
  const [text, setText] = useState('')
  const [busy, setBusy] = useState(false)
  const [status, setStatus] = useState('')
  const [access, setAccess] = useState(true)
  const [settings, setSettings] = useState(false)
  const [account, setAccount] = useState('')
  const [token, setToken] = useState('')
  const [model, setModel] = useState('@cf/zai-org/glm-4.7-flash')
  const [customModel, setCustomModel] = useState('')
  const [hasKey, setHasKey] = useState(false)
  const [testMsg, setTestMsg] = useState('')
  const end = useRef<HTMLDivElement>(null)
  const input = useRef<HTMLTextAreaElement>(null)
  const pending = useRef<Map<string, (v: unknown) => void>>(new Map())
  const stopRef = useRef(false)
  const seq = useRef(0)

  useEffect(() => { end.current?.scrollIntoView({ behavior: 'smooth', block: 'end' }) }, [msgs, busy, status])
  useEffect(() => { if (open) setTimeout(() => input.current?.focus(), 350) }, [open])
  useEffect(() => {
    const el = input.current
    if (el) { el.style.height = 'auto'; el.style.height = Math.min(el.scrollHeight, 140) + 'px' }
  }, [text])

  // host messages: aiAnswer / aiToolResult / aiConfig
  useEffect(() => {
    const host = getHost()
    if (!host || !host.addEventListener) return
    const onMsg = (e: MessageEvent) => {
      let d: unknown = e.data
      if (typeof d === 'string') { try { d = JSON.parse(d) } catch { return } }
      const m = d as { type?: string; id?: string; ok?: boolean; content?: string; toolCalls?: unknown[]; err?: string; hasKey?: boolean; account?: string; model?: string }
      if (!m || !m.type) return
      if (m.type === 'aiTest') {
        const t = m as unknown as { ok?: boolean; err?: string; model?: string }
        setTestMsg(t.ok ? 'Connection OK ✓ (' + (t.model || '') + ')' : 'Error: ' + (t.err || 'test failed'))
        return
      }
      if (m.type === 'aiConfig') {
        setHasKey(!!m.hasKey)
        if (m.account) setAccount(m.account)
        if (m.model) setModel(m.model)
        return
      }
      if ((m.type === 'aiAnswer' || m.type === 'aiToolResult') && m.id) {
        const res = pending.current.get(m.id)
        if (res) { pending.current.delete(m.id); res(m) }
      }
    }
    host.addEventListener('message', onMsg)
    return () => { if (host.removeEventListener) host.removeEventListener('message', onMsg) }
  }, [])

  useEffect(() => {
    if (!open) return
    const host = getHost()
    if (host) host.postMessage(JSON.stringify({ type: 'aiConfig' }))
  }, [open])

  function call(msg: Record<string, unknown>): Promise<{ ok?: boolean; content?: string; toolCalls?: unknown[]; err?: string; data?: string }> {
    const host = getHost()
    if (!host) return Promise.resolve({ ok: false, err: 'Browser ke bahar AI tools nahi chalte' })
    const id = 'a' + ++seq.current
    return new Promise((resolve) => {
      pending.current.set(id, (v) => resolve(v as { ok?: boolean; content?: string; toolCalls?: unknown[]; err?: string; data?: string }))
      host.postMessage(JSON.stringify({ ...msg, id }))
      setTimeout(() => { if (pending.current.has(id)) { pending.current.delete(id); resolve({ ok: false, err: 'timeout' }) } }, 95000)
    })
  }

  async function runTool(name: string, args: Record<string, unknown>): Promise<string> {
    if (!access) return JSON.stringify({ ok: false, err: 'page access is off' })
    setStatus(`Chal raha hoon: ${name}`)
    const r = await call({ type: 'aiTool', name, args })
    setStatus('')
    if (!r.ok) return JSON.stringify({ ok: false, err: r.err || 'tool failed' })
    return r.data || '{"ok":true}'
  }

  async function send(t: string) {
    const q = t.trim()
    if (!q || busy) return
    setText('')
    stopRef.current = false
    setBusy(true)
    setStatus('Soch raha hoon…')
    setMsgs((m) => [...m, { role: 'user', text: q }])
    const convo: Record<string, unknown>[] = [{ role: 'system', content: SYSTEM }]
    for (const m of msgs.slice(-12)) convo.push({ role: m.role === 'user' ? 'user' : 'assistant', content: m.text })
    convo.push({ role: 'user', content: q })
    try {
      const MAX_STEPS = 24
      const sigCount: Record<string, number> = {}
      let lastSig = ''
      let repeat = 0
      for (let step = 0; step < MAX_STEPS; step++) {
        if (stopRef.current) { setMsgs((m) => [...m, { role: 'bot', text: 'Ruk gaya.' }]); return }
        setStatus(`Soch raha hoon… (step ${step + 1}/${MAX_STEPS})`)
        const res = await call({ type: 'aiAsk', messages: convo, tools: TOOLS })
        if (!res.ok) { setMsgs((m) => [...m, { role: 'bot', text: 'Error: ' + (res.err || 'jawab nahi mila') }]); return }
        const calls = (res.toolCalls || []) as { id: string; function: { name: string; arguments: string } }[]
        if (calls.length > 0) {
          convo.push({ role: 'assistant', content: res.content || '', tool_calls: calls })
          for (const tc of calls) {
            let args: Record<string, unknown> = {}
            try { args = JSON.parse(tc.function.arguments || '{}') } catch { args = {} }
            const sig = tc.function.name + '|' + JSON.stringify(args)
            if (sig === lastSig) repeat += 1; else { repeat = 0; lastSig = sig }
            sigCount[sig] = (sigCount[sig] || 0) + 1
            const out = await runTool(tc.function.name, args)
            convo.push({ role: 'tool', tool_call_id: tc.id, content: out })
            // Same action over and over: tell the model, don't let it spin forever.
            if (repeat >= 2) {
              convo.push({ role: 'user', content: 'Note: wahi action dobara-dobara ho raha hai aur result same hai. Kuch alag karo ya jo mila usi se jawab do.' })
            }
            if (sigCount[sig] >= 5) {
              setMsgs((m) => [...m, { role: 'bot', text: 'Ek hi action baar-baar ho raha tha, isliye rok diya. Jo ab tak mila, uske hisaab se batata hoon.' }])
              step = MAX_STEPS
              break
            }
          }
          continue
        }
        setMsgs((m) => [...m, { role: 'bot', text: res.content || '(khali jawab)' }])
        return
      }
      // Steps khatam: tools ke bina ek aakhri baar poochho taaki summary mil jaye.
      setStatus('Summary likh raha hoon…')
      const fin = await call({ type: 'aiAsk', messages: [...convo, { role: 'user', content: 'Steps ki limit khatam ho gayi. Ab tak jo kiya aur jo mila, uske hisaab se short summary do aur batao kya bacha hai.' }], tools: [] })
      const text = fin.ok && fin.content ? fin.content : 'Bahut steps ho gaye, isliye ruk gaya. Jo ab tak mila, wahi upar dikh raha hai.'
      setMsgs((m) => [...m, { role: 'bot', text: text }])
    } finally {
      setBusy(false)
      setStatus('')
    }
  }

  function saveConfig() {
    const host = getHost()
    if (!host) { say('Sirf Nova app me save hota hai'); return }
    const chosen = (customModel.trim() || model.trim())
    host.postMessage(JSON.stringify({ type: 'aiConfig', account: account.trim(), token: token.trim(), model: chosen, save: true }))
    say('Cloudflare settings save ho gayi')
    setToken('')
    setSettings(false)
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
            <button type="button" aria-label="AI settings" title="Cloudflare settings" onClick={() => setSettings((s) => !s)} className="hdr-btn grid size-9 place-items-center rounded-lg"><Settings className="size-[18px]" /></button>
            <button type="button" aria-label="New chat" onClick={() => { stopRef.current = true; setBusy(false); setMsgs([]) }} className="hdr-btn grid size-9 place-items-center rounded-lg"><SquarePlus className="size-5" /></button>
            <button type="button" aria-label="Close" onClick={onClose} className="hdr-btn grid size-9 place-items-center rounded-lg"><X className="size-5" /></button>
          </div>
        </header>

        {settings && (
          <div className="mx-4 mb-2 rounded-xl bg-gray-50 p-3 text-[13px] text-gray-700">
            <p className="mb-2 font-medium">Cloudflare Workers AI</p>
            <input value={account} onChange={(e) => setAccount(e.target.value)} placeholder="Account ID" aria-label="Cloudflare account ID" className="mb-2 h-9 w-full rounded-lg bg-white px-2.5 text-[13px] outline-none select-text" />
            <input value={token} onChange={(e) => setToken(e.target.value)} type="password" placeholder={hasKey ? 'API token set (naya daalne ke liye type karo)' : 'API token'} aria-label="Cloudflare API token" className="mb-2 h-9 w-full rounded-lg bg-white px-2.5 text-[13px] outline-none select-text" />
            <select
              value={MODELS.some((m) => m.id === model) ? model : CUSTOM_MODEL}
              onChange={(e) => {
                const v = e.target.value
                if (v === CUSTOM_MODEL) { setCustomModel(model || '') } else { setModel(v); setCustomModel('') }
              }}
              aria-label="Model"
              className="mb-2 h-9 w-full rounded-lg bg-white px-2 text-[13px] outline-none"
            >
              {MODELS.map((m) => (<option key={m.id} value={m.id}>{m.label}</option>))}
              <option value={CUSTOM_MODEL}>Other — apna model ID likho</option>
            </select>
            {(customModel !== '' || !MODELS.some((m) => m.id === model)) && (
              <input
                value={customModel || model}
                onChange={(e) => { setCustomModel(e.target.value); setModel(e.target.value.trim()) }}
                placeholder="@cf/author/model-id"
                aria-label="Custom model id"
                className="mb-2 h-9 w-full rounded-lg bg-white px-2.5 text-[13px] outline-none select-text"
              />
            )}
            <div className="flex items-center justify-between">
              <span className={hasKey ? 'text-emerald-600' : 'text-amber-600'}>{hasKey ? 'Key saved' : 'Key nahi hai'}</span>
              <div className="flex items-center gap-2">
                <button type="button" onClick={async () => { setTestMsg('Test chal raha hai…'); const r = await call({ type: 'aiTest' }); const t = r as unknown as { ok?: boolean; err?: string; model?: string }; setTestMsg(t.ok ? 'Connection OK ✓ (' + (t.model || '') + ')' : 'Error: ' + (t.err || 'test failed')) }} className="h-8 rounded-lg bg-white px-3 text-gray-700">Test</button>
                <button type="button" onClick={saveConfig} className="h-8 rounded-lg px-3 text-white" style={{ background: accent }}>Save</button>
              </div>
            </div>
            {testMsg && <p className="mt-2 text-[12px] leading-snug text-gray-600">{testMsg}</p>}
          </div>
        )}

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
              {!hasKey && <p className="mt-2 text-[13px] text-amber-600">Pehle settings (⚙) me Cloudflare Account ID aur API token daalo.</p>}
              <div className="mt-5 flex flex-wrap justify-center gap-2">
                {IDEAS.map((c, i) => (
                  <button key={c} type="button" onClick={() => send(c)} className="row-in rounded-full border border-gray-200 px-3.5 py-2 text-sm text-gray-700 transition hover:-translate-y-0.5 hover:border-gray-300 hover:bg-gray-50 active:scale-95" style={{ animationDelay: `${120 + i * 60}ms` }}>{c}</button>
                ))}
              </div>
            </div>
          )}
          {msgs.map((m, i) => (
            <div key={i} className={`anim-pop max-w-[86%] whitespace-pre-wrap rounded-2xl px-3.5 py-2.5 text-[15px] leading-relaxed ${m.role === 'user' ? 'self-end rounded-br-md text-white' : 'self-start rounded-bl-md bg-gray-100 text-gray-900'}`} style={m.role === 'user' ? { background: accent } : undefined}>{m.text || '\u00a0'}</div>
          ))}
          {busy && (
            <div className="anim-pop flex items-center gap-2 self-start rounded-2xl rounded-bl-md bg-gray-100 px-3.5 py-2.5 text-[13px] text-gray-600">
              <span className="size-3 animate-spin rounded-full border-2 border-gray-300 border-t-gray-800" />
              {status || 'Soch raha hoon…'}
            </div>
          )}
          <div ref={end} />
        </div>

        <form onSubmit={(e) => { e.preventDefault(); send(text) }} className="m-3 rounded-2xl bg-gray-100 p-3 transition-shadow focus-within:shadow-[0_0_0_2px_var(--ring)]" style={{ ['--ring' as string]: accent + '66' }}>
          <textarea ref={input} value={text} rows={1} onChange={(e) => setText(e.target.value)} onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send(text) } }} placeholder="Kuch bhi pucho ya bolo…" aria-label="Ask anything" className="block max-h-36 w-full resize-none bg-transparent px-1 text-[17px] outline-none select-text placeholder:text-gray-500" />
          <div className="mt-2 flex items-center justify-between">
            <button type="button" aria-label="Attach" onClick={() => say('Attachments are not connected yet')} className="hdr-btn grid size-9 place-items-center rounded-lg"><Plus className="size-5" /></button>
            <div className="flex items-center gap-1.5">
              {busy ? (
                <button type="button" aria-label="Stop" onClick={() => { stopRef.current = true }} className="grid size-10 place-items-center rounded-full bg-gray-800 text-white"><Square className="size-4" /></button>
              ) : (
                <button type="submit" aria-label="Send" disabled={!text.trim()} className="grid size-10 place-items-center rounded-full text-white transition-all duration-200 enabled:hover:scale-110 enabled:active:scale-90 disabled:bg-gray-300" style={text.trim() ? { background: accent } : undefined}><ArrowUp className="size-5" strokeWidth={2.6} /></button>
              )}
            </div>
          </div>
        </form>
        <p className="px-4 pb-3 text-center text-xs text-gray-500">AI galat ho sakta hai — bade kaam khud check kar lo.</p>
      </aside>
    </div>
  )
}
