import { ArrowUp, Mic, Plus, Settings, SquarePlus, Sparkles, Square, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

type Msg = { role: 'user' | 'bot'; text: string; image?: string }
type TabInfo = { id: number; title: string; url?: string; kind: string }
const IDEAS = ['Is page ka summary do', 'Google pe modi search karo', 'YouTube kholo aur pehla video chalao', 'Page ka pehla link kholo']

type Host = { postMessage: (m: string) => void; addEventListener?: (t: string, f: (e: MessageEvent) => void) => void; removeEventListener?: (t: string, f: (e: MessageEvent) => void) => void }
function getHost(): Host | null {
  return (window as unknown as { chrome?: { webview?: Host } }).chrome?.webview || null
}

const fn = (name: string, description: string, properties: Record<string, unknown> = {}, required: string[] = []) => ({
  type: 'function',
  function: { name, description, parameters: { type: 'object', properties, required } },
})

const TOOLS = [
  fn('read_page', 'Read the page: an accessibility tree with refs like [e6] button "Sign in", plus title, url and a short text. Call this first, and again after a navigation or a failed action.'),
  fn('page_state', 'Current url, title and scroll position.'),
  fn('click', 'Click an element by its ref from read_page (best, e.g. "e6"), or by text.', { ref: { type: 'string', description: 'ref from read_page, like e6' }, text: { type: 'string' }, selector: { type: 'string' } }),
  fn('hover', 'Move the mouse over an element (for menus that open on hover).', { ref: { type: 'string' }, text: { type: 'string' } }),
  fn('type', 'Type into an input or textarea. Give the ref from read_page. Use submit:true to press Enter after typing.', { text: { type: 'string' }, ref: { type: 'string' }, selector: { type: 'string' }, submit: { type: 'boolean' } }, ['text']),
  fn('press', 'Press a key on the page: Enter, Escape, Tab.', { key: { type: 'string' } }, ['key']),
  fn('select_option', 'Choose an option in a dropdown (select element).', { ref: { type: 'string' }, value: { type: 'string' } }, ['value']),
  fn('scroll', 'Scroll the page. Negative dy scrolls up.', { dy: { type: 'number' } }),
  fn('wait_for', 'Wait until text or a selector appears on the page (max 15s).', { text: { type: 'string' }, selector: { type: 'string' }, ms: { type: 'number' } }),
  fn('screenshot', 'Take a screenshot of the page. It is saved to Downloads and shown to the user in the chat.'),
  fn('find_popups', 'Check whether a popup, cookie banner or modal is covering the page and list its buttons.'),
  fn('close_popup', 'Close the popup / cookie banner / modal that is covering the page (clicks its close or reject button, then Escape, then hides it).'),
  fn('extract_links', 'List the visible links on the page (text + url).'),
  fn('navigate', 'Open a URL in the current tab.', { url: { type: 'string' } }, ['url']),
  fn('back', 'Go back in history.'),
  fn('forward', 'Go forward in history.'),
  fn('reload', 'Reload the page.'),
  fn('list_tabs', 'List the open tabs with their ids and urls.'),
  fn('open_tab', 'Open a URL in a new tab.', { url: { type: 'string' } }, ['url']),
  fn('switch_tab', 'Switch to a tab by id.', { id: { type: 'number' } }, ['id']),
  fn('close_tab', 'Close a tab by id.', { id: { type: 'number' } }, ['id']),
  fn('remember', 'Save a note about this website for future tasks.', { note: { type: 'string' } }, ['note']),
  fn('save_skill', 'Save the steps you just did as a reusable skill.', { name: { type: 'string' } }, ['name']),
  fn('list_skills', 'List saved skills.'),
  fn('get_skill', 'Show the steps of a saved skill.', { name: { type: 'string' } }, ['name']),
  fn('get_text', 'Read the visible text of the page (prices, dates, seat numbers, order totals). Use limit to get more.', { limit: { type: 'number' } }),
  fn('find_text', 'Find text on the page and scroll to it. Returns found and count.', { text: { type: 'string' } }, ['text']),
  fn('scroll_to', 'Scroll an element (by ref or text) into the middle of the screen.', { ref: { type: 'string' }, text: { type: 'string' } }),
  fn('wait', 'Wait a moment (ms, up to 10000) for a slow page or animation.', { ms: { type: 'number' } }),
  fn('fill_form', 'Fill several fields in one call (fast for booking/order forms).', { fields: { type: 'array', items: { type: 'object', properties: { ref: { type: 'string' }, text: { type: 'string' }, submit: { type: 'boolean' } } } } }, ['fields']),
  fn('plan', 'Write or update your step plan for a long task so you do not lose track.', { steps: { type: 'array', items: { type: 'string' } } }, ['steps']),
  fn('ask_user', 'Ask the user a question when you need info only they have (OTP, card details, which option to pick, address).', { question: { type: 'string' } }, ['question']),
]

const VISION_HINTS = ['qwen3.8', 'kimi', 'llama-4-scout', 'gemma-4', 'llama-3.2-11b', 'deepseek-v4']

const BASE_PROMPT = `You are Crawl AI, an agent working inside the Nova browser. You act in steps with tools.
Rules:
1. Start with read_page. It returns an accessibility tree with refs like [e6] button "Sign in". Always act with the ref (click {ref:"e6"}, type {ref:"e4"}) instead of guessing text or a selector.
2. After every action look at the result (the reply includes the new title/url). If nothing changed, or an action failed, call read_page again for fresh refs (refs die when the page changes) instead of rewording the text.
3. If read_page says popup is set, the page has an overlay: only its own elements get refs, so close it with close_popup first.
4. When a page is loading, call wait_for with text or a selector.
5. Use screenshot only if the page is visual (canvas, images, maps).
6. If a popup, cookie banner or modal blocks the page, call close_popup (find_popups first if unsure what is on screen).
7. If the user asks for a screenshot, call screenshot — it is saved to Downloads and shown to the user in the chat.
8. Use remember to store a site note you learned (e.g. "YouTube: after load, the search box is the input element").
9. Never pay, buy, delete, send or submit on the user's behalf without asking — those clicks show a confirm card to the user.
10. For long tasks (booking, ordering, filling a form over many pages) use plan to write the steps, then work step by step: fill forms with fill_form, read details with get_text, and check the result after each step.
11. If you need something only the user has (OTP, card number, address, which option they want), call ask_user and wait for the answer — never guess.
12. If a page is slow or a step failed, wait and read_page again; do not give up after one try.
13. Work until the task is done, then answer briefly in the same language the user wrote (Hinglish/Hindi or English).`

function loadMem(): Record<string, string[]> {
  try { return JSON.parse(localStorage.getItem('crawl-memory') || '{}') } catch { return {} }
}
function saveMem(m: Record<string, string[]>) {
  try { localStorage.setItem('crawl-memory', JSON.stringify(m)) } catch { /* ignore */ }
}
function loadSkills(): Record<string, string[]> {
  try { return JSON.parse(localStorage.getItem('crawl-skills') || '{}') } catch { return {} }
}

export function AiPanel({ open, onClose, accent, soft, say, tabs, active, addr, onOpenTab, onSwitchTab, onCloseTab }: {
  open: boolean; onClose: () => void; accent: string; soft: string; say: (m: string) => void
  tabs?: TabInfo[]; active?: number; addr?: string
  onOpenTab?: (url: string) => void; onSwitchTab?: (id: number) => void; onCloseTab?: (id: number) => void
}) {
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
  const [confirmReq, setConfirmReq] = useState<{ name: string; args: Record<string, unknown>; label: string } | null>(null)
  const [askReq, setAskReq] = useState<{ question: string } | null>(null)
  const [askText, setAskText] = useState('')
  const askResolve = useRef<((v: string) => void) | null>(null)
  const [planSteps, setPlanSteps] = useState<string[]>([])
  const confirmResolve = useRef<((ok: boolean) => void) | null>(null)
  const end = useRef<HTMLDivElement>(null)
  const input = useRef<HTMLTextAreaElement>(null)
  const pending = useRef<Map<string, (v: unknown) => void>>(new Map())
  const stopRef = useRef(false)
  const seq = useRef(0)
  const pendingImage = useRef<string>('')
  const actionLog = useRef<string[]>([])

  useEffect(() => { end.current?.scrollIntoView({ behavior: 'smooth', block: 'end' }) }, [msgs, busy, status])
  useEffect(() => { if (open) setTimeout(() => input.current?.focus(), 350) }, [open])
  useEffect(() => {
    const el = input.current
    if (el) { el.style.height = 'auto'; el.style.height = Math.min(el.scrollHeight, 140) + 'px' }
  }, [text])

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

  function askConfirm(name: string, args: Record<string, unknown>, label: string): Promise<boolean> {
    return new Promise((resolve) => {
      confirmResolve.current = resolve
      setConfirmReq({ name, args, label })
    })
  }
  function answerConfirm(ok: boolean) {
    const r = confirmResolve.current
    confirmResolve.current = null
    setConfirmReq(null)
    if (r) r(ok)
  }

  function designTool(name: string, args: Record<string, unknown>): string | null {
    const list = tabs || []
    if (name === 'list_tabs') return JSON.stringify(list.map((t) => ({ id: t.id, title: t.title, url: t.url || '', active: t.id === active })))
    if (name === 'open_tab') { const u = String(args.url || ''); if (!u) return JSON.stringify({ ok: false, err: 'url missing' }); onOpenTab?.(u); return JSON.stringify({ ok: true, url: u }) }
    if (name === 'switch_tab') { const id = Number(args.id); if (!list.some((t) => t.id === id)) return JSON.stringify({ ok: false, err: 'no such tab' }); onSwitchTab?.(id); return JSON.stringify({ ok: true, id }) }
    if (name === 'close_tab') { const id = Number(args.id); onCloseTab?.(id); return JSON.stringify({ ok: true, id }) }
    if (name === 'remember') {
      const note = String(args.note || '').trim()
      if (!note) return JSON.stringify({ ok: false, err: 'note missing' })
      let site = ''
      try { site = new URL(addr || '').hostname } catch { site = '' }
      const mem = loadMem()
      mem[site] = [...(mem[site] || []).slice(-8), note]
      saveMem(mem)
      return JSON.stringify({ ok: true, site, note })
    }
    if (name === 'save_skill') {
      const nm = String(args.name || '').trim()
      if (!nm) return JSON.stringify({ ok: false, err: 'name missing' })
      const sk = loadSkills()
      sk[nm] = actionLog.current.slice(-25)
      try { localStorage.setItem('crawl-skills', JSON.stringify(sk)) } catch { /* ignore */ }
      return JSON.stringify({ ok: true, name: nm, steps: sk[nm].length })
    }
    if (name === 'plan') {
      const raw = Array.isArray(args.steps) ? (args.steps as unknown[]).map((x) => String(x)) : []
      setPlanSteps(raw)
      return JSON.stringify({ ok: true, steps: raw })
    }
    if (name === 'ask_user') {
      const question = String(args.question || '').trim()
      if (!question) return JSON.stringify({ ok: false, err: 'question missing' })
      return new Promise<string>((resolve) => {
        askResolve.current = resolve
        setAskText('')
        setAskReq({ question })
      })
    }
    if (name === 'list_skills') return JSON.stringify(Object.keys(loadSkills()))
    if (name === 'get_skill') {
      const sk = loadSkills()
      const nm = String(args.name || '')
      return sk[nm] ? JSON.stringify({ ok: true, steps: sk[nm] }) : JSON.stringify({ ok: false, err: 'skill not found' })
    }
    return null
  }

  async function runTool(name: string, args: Record<string, unknown>): Promise<string> {
    const local = designTool(name, args) as string | Promise<string> | null
    if (local !== null) return await local
    if (!access) return JSON.stringify({ ok: false, err: 'page access is off' })
    setStatus(`Chal raha hoon: ${name}`)
    const r = await call({ type: 'aiTool', name, args })
    setStatus('')
    if (!r.ok) return JSON.stringify({ ok: false, err: r.err || 'tool failed' })
    const out = r.data || '{"ok":true}'
    // risky action: host asked for a confirm card before doing it
    try {
      const parsed = JSON.parse(out) as { needsConfirm?: boolean; label?: string; image?: string }
      if (parsed.needsConfirm) {
        const allowed = await askConfirm(name, args, parsed.label || name)
        if (!allowed) return JSON.stringify({ ok: false, err: 'user ne cancel kiya' })
        setStatus(`Chal raha hoon: ${name}`)
        const r2 = await call({ type: 'aiTool', name, args: { ...args, force: true } })
        setStatus('')
        return r2.ok ? (r2.data || '{"ok":true}') : JSON.stringify({ ok: false, err: r2.err || 'tool failed' })
      }
      if (name === 'screenshot' && parsed.image) {
        pendingImage.current = parsed.image
        setMsgs((m) => [...m, { role: 'bot', text: 'Screenshot', image: parsed.image }])
        return JSON.stringify({ ok: true, saved: (parsed as unknown as { saved?: string }).saved || '', note: 'screenshot shown to the user and saved to Downloads' })
      }
    } catch { /* plain text result */ }
    return out
  }

  async function send(t: string) {
    const q = t.trim()
    if (!q || busy) return
    setText('')
    stopRef.current = false
    setBusy(true)
    setStatus('Soch raha hoon…')
    setMsgs((m) => [...m, { role: 'user', text: q }])
    actionLog.current = []
    let site = ''
    try { site = new URL(addr || '').hostname } catch { site = '' }
    const notes = site ? (loadMem()[site] || []) : []
    const sys = BASE_PROMPT + (notes.length ? `\n\nSite notes for ${site}:\n- ` + notes.join('\n- ') : '')
    const convo: Record<string, unknown>[] = [{ role: 'system', content: sys }]
    for (const m of msgs.slice(-12)) convo.push({ role: m.role === 'user' ? 'user' : 'assistant', content: m.text })
    convo.push({ role: 'user', content: q })
    const vision = VISION_HINTS.some((v) => model.toLowerCase().includes(v))
    try {
      const MAX_STEPS = 200
      const MAX_MS = 25 * 60 * 1000
      const startedAt = Date.now()
      const sigCount: Record<string, number> = {}
      let lastSig = ''
      let repeat = 0
      for (let step = 0; step < MAX_STEPS; step++) {
        if (stopRef.current) { setMsgs((m) => [...m, { role: 'bot', text: 'Ruk gaya.' }]); return }
        if (Date.now() - startedAt > MAX_MS) { setMsgs((m) => [...m, { role: 'bot', text: 'Time limit (25 min) khatam ho gaya, isliye ruk raha hoon.' }]); return }
        const mins = Math.floor((Date.now() - startedAt) / 60000)
        setStatus(`Kaam chal raha hai… step ${step + 1}${mins > 0 ? ` · ${mins} min` : ''}`)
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
            actionLog.current.push(tc.function.name + ' ' + JSON.stringify(args))
            const out = await runTool(tc.function.name, args)
            convo.push({ role: 'tool', tool_call_id: tc.id, content: out })
            if (pendingImage.current) {
              const img = pendingImage.current
              pendingImage.current = ''
              if (vision) {
                convo.push({ role: 'user', content: [{ type: 'text', text: 'Screenshot of the page:' }, { type: 'image_url', image_url: { url: img } }] })
              } else {
                convo.push({ role: 'user', content: 'Note: is model me vision nahi hai, screenshot nahi dekh sakta. read_page se kaam karo.' })
              }
            }
            if (repeat >= 2) convo.push({ role: 'user', content: 'Note: wahi action dobara-dobara ho raha hai aur result same hai. Kuch alag karo ya jo mila usi se jawab do.' })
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
      setStatus('Summary likh raha hoon…')
      const fin = await call({ type: 'aiAsk', messages: [...convo, { role: 'user', content: 'Steps ki limit khatam ho gayi. Ab tak jo kiya aur jo mila, uske hisaab se short summary do aur batao kya bacha hai.' }], tools: [] })
      const outText = fin.ok && fin.content ? fin.content : 'Bahut steps ho gaye, isliye ruk gaya. Jo ab tak mila, wahi upar dikh raha hai.'
      setMsgs((m) => [...m, { role: 'bot', text: outText }])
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
            <select value={MODELS.some((m) => m.id === model) ? model : CUSTOM_MODEL} onChange={(e) => { const v = e.target.value; if (v === CUSTOM_MODEL) setCustomModel(model || ''); else { setModel(v); setCustomModel('') } }} aria-label="Model" className="mb-2 h-9 w-full rounded-lg bg-white px-2 text-[13px] outline-none">
              {MODELS.map((m) => (<option key={m.id} value={m.id}>{m.label}</option>))}
              <option value={CUSTOM_MODEL}>Other — apna model ID likho</option>
            </select>
            {(customModel !== '' || !MODELS.some((m) => m.id === model)) && (
              <input value={customModel || model} onChange={(e) => { setCustomModel(e.target.value); setModel(e.target.value.trim()) }} placeholder="@cf/author/model-id" aria-label="Custom model id" className="mb-2 h-9 w-full rounded-lg bg-white px-2.5 text-[13px] outline-none select-text" />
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
            <div key={i} className={`anim-pop max-w-[86%] whitespace-pre-wrap rounded-2xl px-3.5 py-2.5 text-[15px] leading-relaxed ${m.role === 'user' ? 'self-end rounded-br-md text-white' : 'self-start rounded-bl-md bg-gray-100 text-gray-900'}`} style={m.role === 'user' ? { background: accent } : undefined}>
              {m.image ? (
                <>
                  <img src={m.image} alt="Screenshot" className="mb-1 w-full rounded-lg" />
                  <span className="text-[12px] text-gray-500">Screenshot — Downloads me save bhi ho gaya</span>
                </>
              ) : (m.text || '\u00a0')}
            </div>
          ))}
          {busy && (
            <div className="anim-pop flex items-center gap-2 self-start rounded-2xl rounded-bl-md bg-gray-100 px-3.5 py-2.5 text-[13px] text-gray-600">
              <span className="size-3 animate-spin rounded-full border-2 border-gray-300 border-t-gray-800" />
              {status || 'Soch raha hoon…'}
            </div>
          )}
          <div ref={end} />
        </div>

        {askReq && (
          <div className="mx-3 mb-2 rounded-2xl border border-sky-300 bg-sky-50 p-3 text-[14px] text-sky-900">
            <p className="font-medium">Crawl AI aap se poochh raha hai:</p>
            <p className="mt-1 break-words">{askReq.question}</p>
            <form onSubmit={(e) => { e.preventDefault(); const r = askResolve.current; askResolve.current = null; setAskReq(null); if (r) r(askText.trim()) }} className="mt-2 flex gap-2">
              <input value={askText} onChange={(e) => setAskText(e.target.value)} autoFocus aria-label="Answer Crawl AI" placeholder="Apna jawab likho…" className="h-9 min-w-0 flex-1 rounded-lg border border-sky-300 bg-white px-2.5 text-[14px] outline-none" />
              <button type="submit" className="h-9 shrink-0 rounded-lg bg-sky-600 px-3 text-[13px] font-medium text-white">Bhejo</button>
            </form>
          </div>
        )}

        {planSteps.length > 0 && busy && (
          <div className="mx-3 mb-2 rounded-2xl bg-gray-50 p-2.5 text-[12.5px] text-gray-600">
            <div className="mb-1 font-medium text-gray-800">Plan</div>
            {planSteps.slice(0, 8).map((st, i) => (<div key={i} className="truncate">• {st}</div>))}
          </div>
        )}

        {confirmReq && (
          <div className="mx-3 mb-2 rounded-2xl border border-amber-300 bg-amber-50 p-3 text-[14px] text-amber-900">
            <p className="font-medium">Crawl AI ye karna chahta hai:</p>
            <p className="mt-1 break-words">{confirmReq.name} — {confirmReq.label}</p>
            <div className="mt-2 flex gap-2">
              <button type="button" onClick={() => answerConfirm(true)} className="h-9 flex-1 rounded-lg bg-amber-600 font-medium text-white">Allow</button>
              <button type="button" onClick={() => answerConfirm(false)} className="h-9 flex-1 rounded-lg bg-white text-amber-900">Cancel</button>
            </div>
          </div>
        )}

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
