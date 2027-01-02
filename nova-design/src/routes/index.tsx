import { createFileRoute } from '@tanstack/react-router'
import { page } from '@whop/cli/pages'
import {
  ArrowLeft,
  ArrowRight,
  Camera,
  Download,
  LayoutGrid,
  Minus,
  Plus,
  RotateCw,
  Search,
  SlidersHorizontal,
  Smile,
  Sparkles,
  Square,
  X,
  Box,
  EllipsisVertical,
  Settings,
  Star,
  Heart,
  SquarePen,
  History,
  Ellipsis,
  Pin,
  Newspaper,
  Lightbulb,
  Check,
  ChevronDown,
  ChevronUp,
  ShieldCheck,
  Trash2,
  Megaphone,
  EyeOff,
  House,
  Plane,
  PanelTop,
  Folder,
  Lock,
  Clapperboard,
  EllipsisVertical as MoreV,
  FileVideo,
  type LucideIcon,
} from 'lucide-react'
import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { AiPanel } from '../components/ai-panel'
import { AiBox } from '../components/ai-box'
import { CSE_ID, GoogleResults } from '../components/google-cse'
import { searchWeb, type Result } from '../server/search'
import { ExtensionsMenu, MediaDownloader, SnapshotTool, type Ext } from '../components/browser-tools'
import { siDiscord, siFacebook, siGmail, siGooglecalendar, siGooglegemini, siGoogletranslate, siInstagram, siMessenger, siReddit, siTelegram, siWhatsapp, siX, siYoutube, siYoutubemusic } from 'simple-icons'

const WALLPAPER = 'https://assets-2-prod.whop.com/public/uploads/2027-01-01/9ebdbc0e-6f08-4738-9a5d-d98240fcd524/image.png'

const CDN = 'https://assets-2-prod.whop.com/public/uploads/2027-01-01/'
const CRAWL_LOGO = 'https://assets-2-prod.whop.com/public/uploads/2027-01-01/fc72ce03-d5ba-4181-a3d9-a6575be15f60/image.webp'
const IMG = {
  globe: WALLPAPER,
  sleigh: CDN + 'a1aa851f-08fa-487f-9587-f139321e2218/image.png',
  stocking: CDN + 'e85c4038-931b-47c2-8dd2-c3cd6c5b73a1/image.png',
  lights: CDN + 'fdcd44ff-3315-4fe2-a1f5-13d946c28ab8/image.png',
}
const CLASSIC_BGS = [
  'linear-gradient(155deg,#090d24 0%,#1e1b4b 60%,#431407 100%)',
  'linear-gradient(135deg,#0f172a,#312e81 65%,#7c2d12)',
  'linear-gradient(135deg,#1e293b,#0f766e)',
]

type ThemeId = 'winterfest' | 'christmas' | 'classic' | 'aurora' | 'sakura' | 'neon' | 'forest'
const THEMES: Record<ThemeId, { label: string; thumb: string; walls: string[]; tabs: string; omni: string; accent: string; accentSoft: string }> = {
  winterfest: { label: 'Winterfest', thumb: IMG.sleigh, walls: [IMG.globe, IMG.sleigh, IMG.stocking], tabs: '#f8cddd', omni: '#efc3d5', accent: '#ff0f6b', accentSoft: '#f3d0de' },
  christmas: { label: 'Christmas Li...', thumb: IMG.lights, walls: [IMG.lights, IMG.sleigh, IMG.stocking], tabs: '#cfd6f5', omni: '#d9def6', accent: '#5b5bf0', accentSoft: '#d9def6' },
  aurora: { label: 'Aurora', thumb: CDN + '106815f4-0ce8-4bef-9b4c-1f2c4bbdeb81/image.png', walls: [CDN + '106815f4-0ce8-4bef-9b4c-1f2c4bbdeb81/image.png'], tabs: '#c9ece1', omni: '#d6f1e8', accent: '#0f9d77', accentSoft: '#cdeee3' },
  sakura: { label: 'Sakura', thumb: CDN + 'c379a3d7-e3e3-4cba-a2cf-97c0a2e76961/image.png', walls: [CDN + 'c379a3d7-e3e3-4cba-a2cf-97c0a2e76961/image.png'], tabs: '#fbd6e4', omni: '#fbe0ea', accent: '#e0527f', accentSoft: '#f9d5e2' },
  neon: { label: 'Neon City', thumb: CDN + 'fac11b35-5b50-4dc0-891d-6d5599078351/image.png', walls: [CDN + 'fac11b35-5b50-4dc0-891d-6d5599078351/image.png'], tabs: '#d9cdf5', omni: '#e3d9f8', accent: '#9333ea', accentSoft: '#e3d5f7' },
  forest: { label: 'Misty Forest', thumb: CDN + 'ef8e69bc-bc94-415e-80af-8194aa74583c/image.png', walls: [CDN + 'ef8e69bc-bc94-415e-80af-8194aa74583c/image.png'], tabs: '#d4e3cc', omni: '#e0ecd9', accent: '#4d8a3c', accentSoft: '#d8e8d0' },
  classic: { label: 'Classic', thumb: CLASSIC_BGS[0], walls: CLASSIC_BGS, tabs: '#e4e4ec', omni: '#ececf3', accent: '#7c3aed', accentSoft: '#e4dcf7' },
}

type AppItem = { id: string; label: string; group: string; color: string; glyph: string; url: string; on: boolean; more?: boolean }
const APPS: AppItem[] = [
  { id: 'chatgpt', label: 'ChatGPT', group: 'AI Services', color: '#10a37f', glyph: 'C', url: 'https://chatgpt.com', on: false },
  { id: 'gemini', label: 'Gemini', group: 'AI Services', color: '#6366f1', glyph: '✦', url: 'https://gemini.google.com', on: false },
  { id: 'calendar', label: 'Calendar', group: 'Google Services', color: '#3b82f6', glyph: '31', url: 'https://calendar.google.com', on: false },
  { id: 'gmail', label: 'Gmail', group: 'Google Services', color: '#ea4335', glyph: 'M', url: 'https://mail.google.com', on: false },
  { id: 'translate', label: 'Translate', group: 'Google Services', color: '#4285f4', glyph: 'G', url: 'https://translate.google.com', on: false },
  { id: 'messenger', label: 'Facebook Messenger', group: 'Messengers', color: '#0a7cff', glyph: 'm', url: 'https://www.messenger.com', on: false },
  { id: 'whatsapp', label: 'WhatsApp', group: 'Messengers', color: '#22c55e', glyph: 'W', url: 'https://web.whatsapp.com', on: true },
  { id: 'telegram', label: 'Telegram', group: 'Messengers', color: '#2aabee', glyph: 'T', url: 'https://web.telegram.org', on: false },
  { id: 'discord', label: 'Discord', group: 'Messengers', color: '#5865f2', glyph: 'D', url: 'https://discord.com/app', on: false, more: true },
  { id: 'slack', label: 'Slack', group: 'Messengers', color: '#611f69', glyph: 'S', url: 'https://slack.com', on: false, more: true },
  { id: 'instagram', label: 'Instagram', group: 'Social Media', color: '#e1306c', glyph: 'ig', url: 'https://www.instagram.com', on: true },
  { id: 'youtube', label: 'YouTube', group: 'Social Media', color: '#ef4444', glyph: '▶', url: 'https://www.youtube.com', on: true },
  { id: 'x', label: 'X', group: 'Social Media', color: '#111111', glyph: 'X', url: 'https://x.com', on: false },
  { id: 'facebook', label: 'Facebook', group: 'Social Media', color: '#1877f2', glyph: 'f', url: 'https://www.facebook.com', on: false, more: true },
  { id: 'reddit', label: 'Reddit', group: 'Social Media', color: '#ff4500', glyph: 'r', url: 'https://www.reddit.com', on: false, more: true },
  { id: 'player', label: 'Player', group: 'Special Features', color: '#ef4444', glyph: '♫', url: 'https://music.youtube.com', on: false },
]
type ToolItem = { id: string; label: string; icon: LucideIcon; on: boolean; rail: boolean; dropdown?: boolean }
const TOOLS: ToolItem[] = [
  { id: 'speeddial', label: 'Speed Dial', icon: LayoutGrid, on: false, rail: false },
  { id: 'bookmarks', label: 'Bookmarks', icon: Heart, on: true, rail: true, dropdown: true },
  { id: 'news', label: 'Personal news', icon: Newspaper, on: false, rail: false },
  { id: 'pinboards', label: 'Pinboards', icon: SquarePen, on: true, rail: true },
  { id: 'tabs', label: 'Tabs', icon: PanelTop, on: false, rail: false },
  { id: 'history', label: 'History', icon: History, on: true, rail: true, dropdown: true },
  { id: 'downloads', label: 'Downloads', icon: Download, on: true, rail: true },
  { id: 'extensions', label: 'Extensions', icon: Box, on: true, rail: true },
  { id: 'settings', label: 'Settings', icon: Settings, on: true, rail: true },
  { id: 'tutorials', label: 'Tutorials', icon: Lightbulb, on: false, rail: false },
]
const WORKSPACES = [
  { id: 1, label: 'Workspace 1', icon: House },
  { id: 2, label: 'Workspace 2', icon: Star },
  { id: 3, label: 'Workspace 3', icon: Plane },
]
const EMBED: Record<string, string> = {
  youtube: 'https://www.youtube.com/embed?listType=search&list=trending',
}
const ENGINES = {
  crawl: { label: 'Crawl Search', url: 'https://duckduckgo.com/?q=', ph: 'Search with Crawl' },
  google: { label: 'Google Search', url: 'https://www.google.com/search?q=', ph: 'Search the web' },
  bing: { label: 'Bing Search', url: 'https://www.bing.com/search?q=', ph: 'Search with Bing' },
  ai: { label: 'Crawl AI', url: 'https://duck.ai/?q=', ph: 'Ask Crawl AI anything' },
} as const
const APP_GROUPS = ['AI Services', 'Google Services', 'Messengers', 'Social Media', 'Special Features']

// Set to false to show the text results instead of the reserved browser-engine frame.
const RESERVE_FRAME = true

export const Route = createFileRoute('/')({
  staticData: page('pg_3240330a55e2'),
  head: () => ({
    meta: [
      { title: 'Speed Dial — Basil & Laurel Studios' },
      { property: 'og:image', content: WALLPAPER },
    ],
  }),
  component: Home,
})

type Tab = { id: number; title: string; kind: 'dial' | 'google' | 'settings' | 'page' | 'results'; url?: string }

// Thin strip kept clear at the left of the page so the sidebar hover zone is reachable.
const RAIL_STRIP = 12

// Download popup ke liye chhote formatters
function fmtBytes(n: number): string {
  if (!n || n <= 0) return ''
  const mb = n / (1024 * 1024)
  if (mb >= 1024) return (mb / 1024).toFixed(2) + ' GB'
  if (mb >= 1) return mb.toFixed(1) + ' MB'
  return Math.max(1, Math.round(n / 1024)) + ' KB'
}
const SETTING_TABS: { id: string; label: string; icon: LucideIcon }[] = [
  { id: 'you', label: 'You and Google', icon: Smile },
  { id: 'autofill', label: 'Autofill and passwords', icon: Lock },
  { id: 'privacy', label: 'Privacy and security', icon: ShieldCheck },
  { id: 'performance', label: 'Performance', icon: Sparkles },
  { id: 'appearance', label: 'Appearance', icon: SlidersHorizontal },
  { id: 'search', label: 'Search engine', icon: Search },
  { id: 'downloads', label: 'Downloads', icon: Download },
  { id: 'languages', label: 'Languages', icon: Newspaper },
  { id: 'accessibility', label: 'Accessibility', icon: Heart },
  { id: 'system', label: 'System', icon: Settings },
]
function playThemeSound() {
  try {
    const AC = (window as unknown as { AudioContext?: typeof AudioContext; webkitAudioContext?: typeof AudioContext }).AudioContext || (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext
    if (!AC) return
    const ctx = new AC()
    const o = ctx.createOscillator()
    const g = ctx.createGain()
    o.type = 'sine'
    o.frequency.setValueAtTime(660, ctx.currentTime)
    o.frequency.exponentialRampToValueAtTime(880, ctx.currentTime + 0.12)
    g.gain.setValueAtTime(0.06, ctx.currentTime)
    g.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + 0.25)
    o.connect(g); g.connect(ctx.destination)
    o.start(); o.stop(ctx.currentTime + 0.26)
    setTimeout(() => { try { ctx.close() } catch {} }, 600)
  } catch {}
}
function agoStr(t: number): string {
  const s = Math.max(0, Math.floor((Date.now() - t) / 1000))
  if (s < 60) return 'just now'
  const m = Math.floor(s / 60)
  if (m < 60) return m + (m === 1 ? ' minute ago' : ' minutes ago')
  const h = Math.floor(m / 60)
  if (h < 24) return h + (h === 1 ? ' hour ago' : ' hours ago')
  const d = Math.floor(h / 24)
  return d + (d === 1 ? ' day ago' : ' days ago')
}

function hostPost(msg: Record<string, unknown>) {
  const host = (window as unknown as { chrome?: { webview?: { postMessage: (m: string) => void } } }).chrome?.webview
  if (host) host.postMessage(JSON.stringify(msg))
}

function Home() {
  const [tabs, setTabs] = useState<Tab[]>([{ id: 1, title: 'Speed Dial', kind: 'dial' }])
  const [active, setActive] = useState(1)
  const nextId = useRef(2)
  // Har tab ka apna search box text — ek tab me likha hua doosre tab me nahi dikhna chahiye.
  const [qByTab, setQByTab] = useState<Record<number, string>>({})
  const q = qByTab[active] ?? ''
  const setQ = (v: string) => setQByTab((m) => ({ ...m, [active]: v }))
  const [addr, setAddr] = useState('')
  const [zoom, setZoom] = useState(1)
  const [zoomOpen, setZoomOpen] = useState(false)
  const zoomRef = useRef(1)
  const applyZoomRef = useRef<(v: number) => void>(() => {})
  // Address bar ka Chrome jaisa right-click menu (Undo / Cut / Copy / Paste / Paste and go ...)
  const addrRef = useRef<HTMLInputElement>(null)
  const addrValRef = useRef('')
  const goRef = useRef<(t: string) => void>(() => {})
  const addrPasteGo = useRef(false)
  const [addrMenu, setAddrMenu] = useState<{ x: number; y: number; sel: boolean } | null>(null)
  function addrCmd(cmd: string) {
    const el = addrRef.current
    if (!el) return
    try { el.focus() } catch {}
    try { document.execCommand(cmd) } catch {}
    if (cmd === 'selectAll') { try { el.select() } catch {} }
  }
  function addrClipboard(andGo: boolean) {
    addrPasteGo.current = andGo
    hostPost({ type: 'clipboardRead' })
  }
  function addrPasteText(text: string) {
    const el = addrRef.current
    const v = addrValRef.current
    const s0 = el && el.selectionStart != null ? el.selectionStart : v.length
    const e0 = el && el.selectionEnd != null ? el.selectionEnd : v.length
    const next = v.slice(0, s0) + text + v.slice(e0)
    setAddr(next)
    const goNow = addrPasteGo.current
    addrPasteGo.current = false
    if (goNow && text.trim()) { goRef.current(next); return }
    requestAnimationFrame(() => {
      try { el?.focus(); const pos = s0 + text.length; el?.setSelectionRange(pos, pos) } catch {}
    })
  }
  function applyZoom(v: number) {
    const z = Math.round(Math.max(0.25, Math.min(5, v)) * 100) / 100
    setZoom(z)
    hostPost({ type: 'zoom', value: z })
  }
  const [toast, setToast] = useState('')
  const [extra, setExtra] = useState<{ name: string; url: string }[]>([])
  const [pageMenu, setPageMenu] = useState<{ x: number; y: number; canBack: boolean; canFwd: boolean; url: string } | null>(null)
  const [extCard, setExtCard] = useState<{ id: string; name: string; icon?: string; version?: string; desc?: string; popup?: string; perms?: string[] } | null>(null)
  const [spin, setSpin] = useState(false)
  const [panel, setPanel] = useState<'none' | 'setup' | 'ai'>('none')
  const [theme, setTheme] = useState<ThemeId>('winterfest')
  const [wall, setWall] = useState(0)
  const [themeSounds, setThemeSounds] = useState(false)
  const [forceDark, setForceDark] = useState(false)
  const [lucid, setLucid] = useState(true)
  const [lucidLevel, setLucidLevel] = useState(5)
  const [blockAds, setBlockAds] = useState(true)
  const [blockTrackers, setBlockTrackers] = useState(true)
  useEffect(() => {
    // Settings ka Block ads toggle host ko bhejo — host CDP se ad requests block karta hai
    // aur har page pe ad boxes chhupane wala CSS lagata hai.
    hostPost({ type: 'blockAds', on: blockAds })
    hostPost({ type: 'getProtections' })
  }, [blockAds])
  useEffect(() => {
    // Block trackers on: tracker domains block + location (GPS) hamesha shehar-level fallback
    hostPost({ type: 'blockTrackers', on: blockTrackers })
    hostPost({ type: 'getProtections' })
  }, [blockTrackers])
  const T = THEMES[theme]
  const [appOn, setAppOn] = useState<Record<string, boolean>>(() => Object.fromEntries(APPS.map((a) => [a.id, a.on])))
  const [toolOn, setToolOn] = useState<Record<string, boolean>>(() => Object.fromEntries(TOOLS.map((t) => [t.id, t.on])))
  const [toolMode, setToolMode] = useState<Record<string, string>>({ bookmarks: 'Open full page', history: 'Open full page' })
  const [showSidebar, setShowSidebar] = useState(true)
  const [autoHide, setAutoHide] = useState(true)
  const [notify, setNotify] = useState(true)
  const [workspacesOn, setWorkspacesOn] = useState(true)
  const [workspace, setWorkspace] = useState(2)
  const [moreOpen, setMoreOpen] = useState<Record<string, boolean>>({})
  const [railHover, setRailHover] = useState(false)
  const [setupOpen, setSetupOpen] = useState(false)
  const [openApp, setOpenApp] = useState<string | null>(null)
  // Real browsing history (host se aati hai) + recently closed tabs
  const [histItems, setHistItems] = useState<{ url: string; title: string; time: number }[]>([])
  const [histQ, setHistQ] = useState('')
  const [histSel, setHistSel] = useState<Record<string, boolean>>({})
  const [recentClosed, setRecentClosed] = useState<{ url: string; title: string; time: number }[]>([])
  const [histAll, setHistAll] = useState(false)
  const openAppRef = useRef<string | null>(null)
  const [histClearOpen, setHistClearOpen] = useState(false)
  const [engine, setEngine] = useState<'crawl' | 'google' | 'bing' | 'ai'>('google')
  const [snapOpen, setSnapOpen] = useState(false)
  const [mediaOpen, setMediaOpen] = useState(false)
  const [extOpen, setExtOpen] = useState(false)
  const [menuOpen, setMenuOpen] = useState(false)
  const [exts, setExts] = useState<Ext[]>([])
  const tablistRef = useRef<HTMLDivElement>(null)
  const [tabW, setTabW] = useState(170)
  const [dragId, setDragId] = useState<number | null>(null)
  const [overId, setOverId] = useState<number | null>(null)
  const dragRef = useRef<{ id: number; x: number } | null>(null)
  const overRef = useRef<number | null>(null)
  const activeRef = useRef(1)
  const activeKindRef = useRef<string>('dial')
  const [crxBusy, setCrxBusy] = useState(false)
  const [crxPct, setCrxPct] = useState(0)
  const [crxMsg, setCrxMsg] = useState<{ ok: boolean; text: string } | null>(null)
  const [canBack, setCanBack] = useState(false)
  const [canFwd, setCanFwd] = useState(false)
  const hasHost = typeof window !== 'undefined' && !!(window as unknown as { chrome?: { webview?: unknown } }).chrome?.webview
  const mediaBtn = useRef<HTMLButtonElement>(null)
  const extBtn = useRef<HTMLButtonElement>(null)
  const [panelKey, setPanelKey] = useState(0)
  const [sideW, setSideW] = useState(392)
  const [easyW, setEasyW] = useState(860)
  const [dlOpen, setDlOpen] = useState(false)
  const [dlPos, setDlPos] = useState({ left: 0, top: 0, arrow: 40, width: 630 })
  const [downloads, setDownloads] = useState<{ id: number; name: string; state: string; received: number; total: number; path?: string; time: number }[]>([])
  const [disk, setDisk] = useState<{ free: number; total: number; used: number; drive: string; dir?: string } | null>(null)
  const [setTab, setSetTab] = useState('downloads')
  const [customWall, setCustomWall] = useState<{ data: string; kind: string; name?: string } | null>(null)
  const [dlAskSave, setDlAskSave] = useState(false)
  const [dlShowDone, setDlShowDone] = useState(true)
  const [dlAutoOpen, setDlAutoOpen] = useState(false)
  const dlShowDoneRef = useRef(true)
  const [earlyBird, setEarlyBird] = useState(false)
  const sideRef = useRef<HTMLDivElement>(null)
  const easyRef = useRef<HTMLElement>(null)
  const dlRef = useRef<HTMLDivElement>(null)
  const dlBtn = useRef<HTMLButtonElement>(null)
  const engRefs = useRef<Record<string, HTMLButtonElement | null>>({})
  const [ind, setInd] = useState({ left: 0, width: 0 })
  const railVisible = showSidebar && (!autoHide || railHover || setupOpen || !!openApp)

  useEffect(() => {
    try {
      setExtra(JSON.parse(localStorage.getItem('dial-extra') || '[]'))
      const saved = JSON.parse(localStorage.getItem('dial-theme') || 'null')
      if (saved && THEMES[saved.theme as ThemeId]) {
        setTheme(saved.theme)
        setWall(saved.wall || 0)
      }
    } catch {}
  }, [])

  useEffect(() => {
    function onDown(e: MouseEvent) {
      const t = e.target as HTMLElement
      if (t.closest('[data-keep]')) return
      if ((setupOpen || openApp) && sideRef.current && !sideRef.current.contains(t)) {
        setSetupOpen(false)
        setOpenApp(null)
      }
      if (panel === 'setup' && easyRef.current && !easyRef.current.contains(t)) setPanel('none')
      if (dlOpen && dlRef.current && !dlRef.current.contains(t)) setDlOpen(false)
    }
    document.addEventListener('mousedown', onDown)
    return () => document.removeEventListener('mousedown', onDown)
  }, [setupOpen, openApp, panel, dlOpen])

  useLayoutEffect(() => {
    function measure() {
      const el = engRefs.current[engine]
      if (el) setInd({ left: el.offsetLeft, width: el.offsetWidth })
    }
    measure()
    window.addEventListener('resize', measure)
    return () => window.removeEventListener('resize', measure)
  }, [engine, panel, openApp, setupOpen])

  function startResize(e: React.PointerEvent, start: number, set: (n: number) => void, dir: 1 | -1) {
    e.preventDefault()
    const x0 = e.clientX
    const max = Math.floor(window.innerWidth / 2)
    document.body.style.cursor = 'col-resize'
    function move(ev: PointerEvent) {
      set(Math.max(300, Math.min(max, start + (ev.clientX - x0) * dir)))
    }
    function up() {
      document.body.style.cursor = ''
      window.removeEventListener('pointermove', move)
      window.removeEventListener('pointerup', up)
    }
    window.addEventListener('pointermove', move)
    window.addEventListener('pointerup', up)
  }

  function openDownloads() {
    const r = dlBtn.current?.getBoundingClientRect()
    if (r) {
      const width = 320
      const left = Math.max(12, Math.min(window.innerWidth - width - 12, r.right - width + 12))
      setDlPos({ left, top: r.bottom + 10, arrow: r.left + r.width / 2 - left - 9, width })
    }
    hostPost({ type: 'getDownloads' })
    hostPost({ type: 'diskSpace' })
    setDlOpen((o) => !o)
  }

  function applyTheme(t: ThemeId, w = 0) {
    setTheme(t)
    setWall(w)
    if (themeSounds) playThemeSound()
    try {
      localStorage.setItem('dial-theme', JSON.stringify({ theme: t, wall: w }))
    } catch {}
  }
  function togglePanel(p: 'setup' | 'ai') {
    setPanel((cur) => (cur === p ? 'none' : p))
  }
  function say(m: string) {
    setToast(m)
    setTimeout(() => setToast(''), 1700)
  }
  const [res, setRes] = useState<{ q: string; kind?: string; page?: number; items: Result[]; loading: boolean; error?: string } | null>(null)
  function runCrawlSearch(q: string, kind = 'web', page = 1) {
    setRes({ q, kind, page, items: [], loading: true })
    setTabs((t) => t.map((x) => (x.id === active ? { ...x, title: q.slice(0, 22), kind: 'results', url: `https://duckduckgo.com/?q=${encodeURIComponent(q)}` } : x)))
    hostPost({ type: 'crawlSearch', q, kind, page })
  }
  async function runSearch(q: string) {
    if (engine === 'crawl' && (window as unknown as { chrome?: { webview?: unknown } }).chrome?.webview) { runCrawlSearch(q); return }
    setRes({ q, items: [], loading: true })
    setTabs((t) => t.map((x) => (x.id === active ? { ...x, title: q.slice(0, 22), kind: 'page', url: `${ENGINES[engine].url}${encodeURIComponent(q)}` } : x)))
    if (CSE_ID && engine === 'google') { setRes({ q, items: [], loading: false }); return }
    const r = await searchWeb({ data: { q } })
    setRes({ q, items: r.results, loading: false, error: r.error })
  }
  const [hist, setHist] = useState<{ q: string }[]>([{ q: '' }])
  const [hi, setHi] = useState(0)
  function visit(q: string) {
    setHist((h) => [...h.slice(0, hi + 1), { q }])
    setHi((i) => i + 1)
  }
  function nav(d: number) {
    const n = hi + d
    if (n < 0 || n >= hist.length) return
    setHi(n)
    const q = hist[n].q
    if (q) runSearch(q)
    else { setRes(null); setTabs((t) => t.map((x) => (x.id === active ? { ...x, title: 'Speed Dial', kind: 'dial' } : x))) }
  }
  // Speed Dial tile: seedha usi URL ko kholo (search me nahi badalna)
  function openSite(url: string) {
    let u = url.trim()
    if (!u) return
    if (!/^https?:\/\//i.test(u)) u = 'https://' + u
    hostPost({ type: 'navigate', url: u, title: u.replace(/^https?:\/\//, '').slice(0, 22) })
    setTabs((list) => list.map((x) => (x.id === active ? { ...x, title: u.replace(/^https?:\/\//, '').slice(0, 22), kind: 'page', url: u } : x)))
  }
  function go(text: string) {
    const t = text.trim()
    if (!t) return
    const isUrl = /^(https?:\/\/)?([a-z0-9-]+\.)+[a-z]{2,}(\/\S*)?$/i.test(t)
    if (!isUrl && engine === 'crawl') { visit(t); runCrawlSearch(t); return }
    const url = isUrl ? (t.startsWith('http') ? t : `https://${t}`) : `${ENGINES[engine].url}${encodeURIComponent(t)}`
    const host = (window as unknown as { chrome?: { webview?: { postMessage: (m: string) => void } } }).chrome?.webview
    if (host) {
      host.postMessage(JSON.stringify({ type: 'navigate', url, title: t.slice(0, 22) }))
      setTabs((list) => list.map((x) => (x.id === active ? { ...x, title: t.slice(0, 22), kind: 'page', url } : x)))
      return
    }
    if (isUrl) window.open(url, '_blank', 'noopener')
    else { visit(t); runSearch(t) }
  }
  function installExtension(link: string) {
    const m = /([a-p]{32})/.exec(link)
    if (!m) { say('Paste a Chrome Web Store link or the 32-letter extension ID'); return }
    const id = m[1]
    setCrxBusy(true)
    setCrxPct(0)
    setCrxMsg(null)
    hostPost({ type: 'downloadCrx', id, url: `https://clients2.google.com/service/update2/crx?response=redirect&prodversion=131.0&acceptformat=crx2,crx3&x=id%3D${id}%26uc` })
    say('Downloading extension...')
  }
  function newTab(afterId?: number) {
    const id = nextId.current++
    setTabs((t) => {
      const i = afterId == null ? t.length - 1 : t.findIndex((x) => x.id === afterId)
      const n = [...t]
      n.splice(i + 1, 0, { id, title: 'Speed Dial', kind: 'dial' })
      return n
    })
    setActive(id)
    setRes(null)
    setAddr('')
    setPageShot(null)
  }
  function openTabUrl(url: string) {
    const id = nextId.current++
    let u = url.trim()
    if (!u) return
    if (!/^https?:\/\//i.test(u)) u = 'https://' + u
    setTabs((t) => [...t, { id, title: u.replace(/^https?:\/\//, '').slice(0, 22), kind: 'page', url: u }])
    setActive(id)
    hostPost({ type: 'navigate', url: u })
  }
  function closeTab(id: number) {
    if (tabs.length === 1) return
    const cur = tabs.find((x) => x.id === id)
    if (cur && cur.url) {
      setRecentClosed((r) => [{ url: cur.url as string, title: cur.title || (cur.url as string), time: Date.now() }, ...r].slice(0, 20))
    }
    const rest = tabs.filter((x) => x.id !== id)
    setTabs(rest)
    if (id === active) setActive(rest[rest.length - 1].id)
  }
  const [siteDialog, setSiteDialog] = useState(false)
  const [siteName, setSiteName] = useState('')
  const [siteUrl, setSiteUrl] = useState('')
  const [siteEdit, setSiteEdit] = useState<number | null>(null)
  const [siteMenu, setSiteMenu] = useState<number | null>(null)
  function addSite() {
    setSiteEdit(null)
    setSiteName('')
    setSiteUrl('')
    setSiteDialog(true)
  }
  function editSite(i: number) {
    const it = extra[i]
    if (!it) return
    setSiteMenu(null)
    setSiteEdit(i)
    setSiteName(it.name)
    setSiteUrl(it.url)
    setSiteDialog(true)
  }
  function deleteSite(i: number) {
    const it = extra[i]
    setSiteMenu(null)
    const next = extra.filter((_, k) => k !== i)
    setExtra(next)
    try { localStorage.setItem('dial-extra', JSON.stringify(next)) } catch {}
    if (it) say(`${it.name} removed`)
  }
  function saveSite() {
    const raw = siteUrl.trim()
    if (!raw) return
    const url = raw.startsWith('http') ? raw : `https://${raw}`
    let name = siteName.trim()
    if (!name) {
      try { name = new URL(url).hostname.replace(/^www\./, '') } catch { name = raw }
    }
    const editing = siteEdit != null && siteEdit < extra.length
    const next = editing ? extra.map((x, k) => (k === siteEdit ? { name, url } : x)) : [...extra, { name, url }]
    setExtra(next)
    try { localStorage.setItem('dial-extra', JSON.stringify(next)) } catch {}
    setSiteDialog(false)
    setSiteEdit(null)
    say(editing ? `${name} updated` : `${name} added to Speed Dial`)
  }

  const current = tabs.find((t) => t.id === active)
  activeRef.current = active
  activeKindRef.current = current ? current.kind : 'dial'
  addrValRef.current = addr
  goRef.current = go
  zoomRef.current = zoom
  applyZoomRef.current = applyZoom
  openAppRef.current = openApp
  dlShowDoneRef.current = dlShowDone
  const frameRef = useRef<HTMLDivElement>(null)
  const syncRef = useRef<() => void>(() => {})
  const overlayOn = useRef(false)
  const [pageShot, setPageShot] = useState<string | null>(null)
  const [prot, setProt] = useState<{ total: number; ads: number; trackers: number; sites: { host: string; ads: number; trackers: number; count: number }[]; entities: { name: string; count: number; domain?: string }[] }>({ total: 0, ads: 0, trackers: 0, sites: [], entities: [] })
  const [protTab, setProtTab] = useState<'summary' | 'details'>('details')
  const [protOpen, setProtOpen] = useState(true)

  useEffect(() => {
    const host = (window as unknown as { chrome?: { webview?: { postMessage: (m: string) => void } } }).chrome?.webview
    if (!host) return
    // The page is a native WebView2 window sitting on top of this design, so it can
    // never be painted over. Like Opera: the page is never moved or resized. The
    // page rect stays fixed (the frame minus a thin left strip for the sidebar
    // hover), and whenever an overlay opens on top of it the host freezes the page
    // into a screenshot, hides the real webview and the overlay is drawn over that
    // frozen picture. Closing the overlay brings the live page back.
    const frameRect = () => {
      const el = frameRef.current
      if (!el) return null
      const f = el.getBoundingClientRect()
      const d = window.devicePixelRatio || 1
      const left = f.left + RAIL_STRIP
      return {
        f,
        rect: {
          type: 'rect',
          x: Math.round(left * d),
          y: Math.round(f.top * d),
          w: Math.max(0, Math.round((f.width - RAIL_STRIP) * d)),
          h: Math.round(f.height * d),
        },
      }
    }
    const sendRect = () => {
      const r = frameRect()
      if (r) host.postMessage(JSON.stringify(r.rect))
    }
    const sendOverlay = () => {
      const r = frameRect()
      if (!r) return
      const { f } = r
      const cl = f.left + RAIL_STRIP
      let on = false
      document.querySelectorAll<HTMLElement>('[data-nv-overlay], [data-snap="1"]').forEach((o) => {
        const b = o.getBoundingClientRect()
        if (b.width < 2 || b.height < 2) return
        if (b.right <= cl + 1 || b.left >= f.right - 1) return
        if (b.bottom <= f.top + 1 || b.top >= f.bottom - 1) return
        on = true
      })
      if (on !== overlayOn.current) {
        overlayOn.current = on
        host.postMessage(JSON.stringify({ type: 'overlay', on }))
      }
    }
    const sync = () => { sendRect(); sendOverlay() }
    syncRef.current = sync
    sync()
    window.addEventListener('resize', sync)
    let ro: ResizeObserver | null = null
    const el = frameRef.current
    if (el && typeof ResizeObserver !== 'undefined') {
      ro = new ResizeObserver(() => sync())
      ro.observe(el)
    }
    // Moving the window to a monitor with another display scale changes the DPR.
    let mq: MediaQueryList | null = null
    const onDpr = () => {
      if (mq) mq.removeEventListener('change', onDpr)
      sync()
      mq = window.matchMedia(`(resolution: ${window.devicePixelRatio}dppx)`)
      mq.addEventListener('change', onDpr)
    }
    onDpr()
    const t = setTimeout(sync, 300)
    return () => {
      window.removeEventListener('resize', sync)
      clearTimeout(t)
      if (ro) ro.disconnect()
      if (mq) mq.removeEventListener('change', onDpr)
    }
  }, [])

  // Saved custom wallpaper (gallery se chuni hui image/video) load karo
  useEffect(() => {
    hostPost({ type: 'getWallpaper' })
    hostPost({ type: 'getSettings' })
    try {
      const sd = localStorage.getItem('dl-show-done')
      if (sd === '0') setDlShowDone(false)
      if (localStorage.getItem('theme-sounds') === '1') setThemeSounds(true)
    } catch {}
  }, [])

  // History panel khulte hi host se asli history maango
  useEffect(() => {
    if (openApp === 'tool:history') hostPost({ type: 'getHistory' })
  }, [openApp])

  // Sidebar apps run as a real WebView2 laid over this panel (no iframe, so sites
  // like WhatsApp Web, Instagram and YouTube work). Send its rect while the panel is open.
  const sideFrameRef = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const app = openApp ? APPS.find((a) => a.id === openApp) : null
    const send = () => {
      const el = sideFrameRef.current
      if (!app || setupOpen || !el) { hostPost({ type: 'sideApp', url: '', x: 0, y: 0, w: 0, h: 0 }); return }
      const r = el.getBoundingClientRect()
      const d = window.devicePixelRatio || 1
      hostPost({
        type: 'sideApp',
        url: app.url,
        x: Math.round(r.left * d),
        y: Math.round(r.top * d),
        w: Math.round(r.width * d),
        h: Math.round(r.height * d),
      })
    }
    if (!hasHost) return
    send()
    let ro: ResizeObserver | null = null
    const el = sideFrameRef.current
    if (el && typeof ResizeObserver !== 'undefined') { ro = new ResizeObserver(send); ro.observe(el) }
    window.addEventListener('resize', send)
    // The panel slides/scales in (panel-open + row-in animations), so a rect measured
    // early is shifted: re-send once the animation has finished.
    const timers = [60, 180, 360, 520].map((ms) => setTimeout(send, ms))
    return () => {
      timers.forEach(clearTimeout)
      if (ro) ro.disconnect()
      window.removeEventListener('resize', send)
      hostPost({ type: 'sideApp', url: '', x: 0, y: 0, w: 0, h: 0 })
    }
  }, [openApp, setupOpen, sideW, panelKey, railVisible])

  // Re-check overlays whenever one opens, closes, moves or resizes.
  const overlayKey = [panel, setupOpen, openApp, railVisible, menuOpen, extOpen, mediaOpen, dlOpen, snapOpen, sideW, easyW, dlPos.left, dlPos.top, dlPos.width, addrMenu ? 'am' : '', zoomOpen ? 'zo' : ''].join('|')
  useEffect(() => {
    const r1 = requestAnimationFrame(() => syncRef.current())
    const t1 = setTimeout(() => syncRef.current(), 260)
    const t2 = setTimeout(() => syncRef.current(), 480)
    return () => { cancelAnimationFrame(r1); clearTimeout(t1); clearTimeout(t2) }
  }, [overlayKey])

  // Chrome-style tab strip: tabs shrink to fit the strip instead of overlapping.
  useEffect(() => {
    const el = tablistRef.current
    if (!el) return
    const measure = () => {
      const n = Math.max(1, tabs.length)
      const avail = Math.max(120, el.clientWidth - 44)
      setTabW(Math.max(32, Math.min(170, Math.floor(avail / n) - 2)))
    }
    measure()
    let ro: ResizeObserver | null = null
    if (typeof ResizeObserver !== 'undefined') { ro = new ResizeObserver(measure); ro.observe(el) }
    window.addEventListener('resize', measure)
    return () => { if (ro) ro.disconnect(); window.removeEventListener('resize', measure) }
  }, [tabs.length])

  // The host sends a picture of the live page while an overlay covers it.
  useEffect(() => {
    const host = (window as unknown as { chrome?: { webview?: { addEventListener?: (t: string, f: (e: MessageEvent) => void) => void; removeEventListener?: (t: string, f: (e: MessageEvent) => void) => void } } }).chrome?.webview
    if (!host || !host.addEventListener) return
    const onMsg = (e: MessageEvent) => {
      let d: unknown = e.data
      if (typeof d === 'string') { try { d = JSON.parse(d) } catch { return } }
      const m = d as { type?: string; data?: string | null; value?: string; ok?: boolean; id?: string; path?: string; name?: string; canBack?: boolean; canFwd?: boolean; err?: string }
      if (!m) return
      if (m.type === 'settings') {
        const sm = m as unknown as { dlDir?: string; askSave?: boolean; autoOpen?: boolean; lucid?: boolean; lucidLevel?: number; forceDark?: boolean; earlyBird?: boolean }
        if (typeof sm.askSave === 'boolean') setDlAskSave(sm.askSave)
        if (typeof sm.autoOpen === 'boolean') setDlAutoOpen(sm.autoOpen)
        if (typeof sm.lucid === 'boolean') setLucid(sm.lucid)
        if (typeof sm.lucidLevel === 'number') setLucidLevel(sm.lucidLevel)
        if (typeof sm.forceDark === 'boolean') setForceDark(sm.forceDark)
        if (typeof sm.earlyBird === 'boolean') setEarlyBird(sm.earlyBird)
        if (typeof sm.dlDir === 'string' && sm.dlDir) setDisk((d) => (d ? { ...d, dir: sm.dlDir as string } : { free: 0, total: 0, used: 0, drive: 'C:', dir: sm.dlDir as string }))
        return
      }
      if (m.type === 'wallpaper') {
        const wm = m as unknown as { data?: string | null; kind?: string; name?: string }
        setCustomWall(wm && typeof wm.data === 'string' && wm.data ? { data: wm.data, kind: wm.kind || 'image', name: wm.name || '' } : null)
        return
      }
      if (m.type === 'downloads') {
        const dm = m as unknown as { items?: { id?: number; name?: string; state?: string; received?: number; total?: number; path?: string; time?: number }[] }
        const next = (dm.items || []).map((x, i) => ({ id: x.id || i, name: x.name || 'download', state: x.state || 'done', received: x.received || 0, total: x.total || 0, path: x.path || '', time: x.time || Date.now() }))
        setDownloads((prev) => {
          const doneNow = next.some((x) => x.state === 'done' && !prev.some((p) => p.id === x.id && p.state === 'done'))
          if (doneNow && dlShowDoneRef.current) setDlOpen(true)
          return next
        })
        return
      }
      if (m.type === 'diskSpace') {
        const ds = m as unknown as { free?: number; total?: number; used?: number; drive?: string; dir?: string }
        setDisk({ free: ds.free || 0, total: ds.total || 0, used: ds.used || 0, drive: ds.drive || 'C:', dir: ds.dir || '' })
        return
      }
      if (m.type === 'historyChanged') { if (openAppRef.current === 'tool:history') hostPost({ type: 'getHistory' }); return }
      if (m.type === 'history') {
        const hm = m as unknown as { items?: { url?: string; title?: string; time?: number }[] }
        setHistItems((hm.items || []).filter((h) => h && h.url).map((h) => ({ url: h.url || '', title: h.title || h.url || '', time: h.time || 0 })))
        return
      }
      if (m.type === 'pageShot') { setPageShot(typeof m.data === 'string' ? m.data : null); return }
      if (m.type === 'zoom' && typeof (m as unknown as { value?: number }).value === 'number') { setZoom((m as unknown as { value: number }).value); return }
      if (m.type === 'protections') {
        const pm = m as unknown as { total?: number; ads?: number; trackers?: number; sites?: { host: string; ads: number; trackers: number; count: number }[]; entities?: { name: string; count: number; domain?: string }[] }
        setProt({ total: pm.total || 0, ads: pm.ads || 0, trackers: pm.trackers || 0, sites: pm.sites || [], entities: pm.entities || [] })
        return
      }
      if (m.type === 'crawlResults') {
        const cr = m as unknown as { q?: string; kind?: string; page?: number; items?: Result[]; err?: string }
        setRes({ q: cr.q || '', kind: cr.kind || 'web', page: cr.page || 1, items: cr.items || [], loading: false, error: cr.err || undefined })
        return
      }
      if (m.type === 'pageMenu') {
        const mm = m as unknown as { relX?: number; relY?: number; canBack?: boolean; canFwd?: boolean; url?: string }
        const fr = frameRef.current?.getBoundingClientRect()
        const lx = (fr ? fr.left + RAIL_STRIP : 100) + (mm.relX || 0)
        const ly = (fr ? fr.top : 100) + (mm.relY || 0)
        const MW = 300, MH = 470
        setPageMenu({
          x: Math.max(8, Math.min(lx, window.innerWidth - MW - 8)),
          y: Math.max(8, Math.min(ly, window.innerHeight - MH)),
          canBack: !!mm.canBack,
          canFwd: !!mm.canFwd,
          url: mm.url || '',
        })
        return
      }
      if (m.type === 'clipboardText') { addrPasteText((m as unknown as { text?: string }).text || ''); return }
      if (m.type === 'toast') { const tt = (m as unknown as { text?: string }).text; if (tt) say(tt); return }
      if (m.type === 'url' && typeof m.value === 'string') {
        const u = m.value
        setCanBack(!!m.canBack)
        setCanFwd(!!m.canFwd)
        // Sirf asli page tab hi url update karta hai. Naya (Speed Dial) tab pichhle page ka
        // url message le kar khud 'page' ban jata tha — isi se naye tab me purana link chal jata tha.
        if (activeKindRef.current === 'page') {
          setAddr(u)
          setTabs((list) => list.map((x) => (x.id === activeRef.current && x.kind === 'page' ? { ...x, url: u } : x)))
        }
        return
      }
      if (m.type === 'crxStart') { setCrxBusy(true); setCrxPct(0); setCrxMsg(null); return }
      if (m.type === 'crxProgress') {
        const p = (m as unknown as { pct?: number }).pct || 0
        setCrxPct(p)
        return
      }
      if (m.type === 'crxResult') {
        setCrxBusy(false)
        setCrxPct(0)
        const nm = (m.name && m.name.trim()) || (m.id ? 'Extension ' + m.id.slice(0, 4) : 'Extension')
        if (m.ok && m.id) {
          const id = m.id
          const xm = m as unknown as { icon?: string; version?: string; desc?: string; popup?: string; perms?: string[] }
          setExts((l) => (l.some((x) => x.id === id) ? l : [...l, {
            id, name: nm,
            desc: (xm.desc && xm.desc.trim()) || ('Chrome extension' + (xm.version ? ' v' + xm.version : '')),
            color: '#4f46e5', letter: (nm[0] || 'E').toUpperCase(), pinned: true,
            icon: xm.icon || '', version: xm.version || '', popup: xm.popup || '', perms: xm.perms || [],
          }]))
          setDownloads((d) => [{ id: Date.now(), name: nm + '.crx', state: 'done', received: 0, total: 0, time: Date.now() }, ...d])
          setCrxMsg({ ok: true, text: 'Saved: ' + nm + '.crx (Downloads)' })
          say('Extension saved: ' + nm + '.crx')
        } else {
          const msg = m.err ? `Download failed: ${m.err}` : 'Could not download that extension'
          setDownloads((d) => [{ id: Date.now(), name: nm + '.crx', state: 'failed', received: 0, total: 0, time: Date.now() }, ...d])
          setCrxMsg({ ok: false, text: msg })
          say(msg)
        }
      }
    }
    host.addEventListener('message', onMsg)
    return () => { if (host.removeEventListener) host.removeEventListener('message', onMsg) }
  }, [])

  useEffect(() => {
    const host = (window as unknown as { chrome?: { webview?: { postMessage: (m: string) => void } } }).chrome?.webview
    if (!host) return
    const cur = tabs.find((x) => x.id === active)
    if (cur && cur.kind === 'page') host.postMessage(JSON.stringify({ type: 'show', url: cur.url || null }))
    else host.postMessage(JSON.stringify({ type: 'hide' }))
    // Speed Dial (or our own results page) has no page url of its own: clear the address bar
    if (cur && cur.kind === 'dial') setAddr('')
  }, [active, tabs])

  function openExtPopup(x: { id: string; name: string; icon?: string; version?: string; desc?: string; popup?: string; perms?: string[] }) {
    setExtCard(x)
  }
  function tryExtPopupPage(x: { id: string; popup?: string }) {
    if (!x.popup) { say('Is extension me popup page nahi hai'); return }
    const url = `https://nova-ext/${x.id}/${x.popup.replace(/^\/+/, '')}`
    const d = window.devicePixelRatio || 1
    const w = Math.round(400 * d)
    const h = Math.round(520 * d)
    const px = Math.max(8, Math.round((window.innerWidth - 420) * d))
    hostPost({ type: 'extPopup', url, x: px, y: Math.round(112 * d), w, h })
    say('Popup page khul raha hai — chrome APIs na hone se kai popups khali dikhte hain')
  }
  useEffect(() => {
    (window as unknown as { __nvOpenExtPopup?: (e: { id: string; name: string; popup?: string }) => void }).__nvOpenExtPopup = openExtPopup
  }, [])

  function closePageMenu() {
    setPageMenu(null)
    hostPost({ type: 'pageMenuClose' })
  }
  function pageMenuAct(action: string) {
    const m = pageMenu
    setPageMenu(null)
    if (action === 'addDial' || action === 'bookmark') {
      hostPost({ type: 'pageMenuClose' })
      if (m && m.url) {
        let nm = m.url
        try { nm = new URL(m.url).hostname.replace(/^www\./, '') } catch { /* ignore */ }
        setExtra((l) => (l.some((x) => x.url === m.url) ? l : [...l, { name: nm, url: m.url }]))
        say(action === 'addDial' ? 'Added to Speed Dial' : 'Bookmarked')
      }
      return
    }
    if (action === 'copyAddr') {
      hostPost({ type: 'pageMenuClose' })
      const u = m ? m.url : addr
      try { navigator.clipboard.writeText(u).then(() => say('Address copied')).catch(() => say('Copy failed')) } catch { say('Copy failed') }
      return
    }
    hostPost({ type: 'pageMenuAction', action })
  }
  useEffect(() => {
    if (!pageMenu) return
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') closePageMenu() }
    const onDown = (e: MouseEvent) => { if (!(e.target as HTMLElement).closest('[data-page-menu]')) closePageMenu() }
    window.addEventListener('keydown', onKey)
    window.addEventListener('mousedown', onDown)
    return () => { window.removeEventListener('keydown', onKey); window.removeEventListener('mousedown', onDown) }
  }, [pageMenu])

  useEffect(() => {
    // Chrome-style keyboard shortcuts on the page: F5 reload, Alt+Left/Right back/forward.
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'F5') { e.preventDefault(); hostPost({ type: 'reload' }) }
      else if (e.altKey && e.key === 'ArrowLeft') { e.preventDefault(); hostPost({ type: 'back' }) }
      else if (e.altKey && e.key === 'ArrowRight') { e.preventDefault(); hostPost({ type: 'forward' }) }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  useEffect(() => {
    // Chrome-style: the top chrome never zooms or scrolls. Block Ctrl/Cmd + wheel
    // and trackpad pinch (which Chromium delivers as ctrl+wheel), and Ctrl +/-/0.
    // Home page (Speed Dial) aur apne results page par ye zoom hamare page ke liye use hota hai.
    const pageZoomable = () => activeKindRef.current === 'dial' || activeKindRef.current === 'results'
    const blockWheel = (e: WheelEvent) => {
      if (!(e.ctrlKey || e.metaKey)) return
      e.preventDefault()
      if (!pageZoomable()) return
      applyZoomRef.current(zoomRef.current + (e.deltaY < 0 ? 0.1 : -0.1))
    }
    const blockKeys = (e: KeyboardEvent) => {
      if (!(e.ctrlKey || e.metaKey)) return
      const k = e.key.toLowerCase()
      if (k === '+' || k === '-' || k === '=' || k === '0') {
        e.preventDefault()
        if (!pageZoomable()) return
        if (k === '0') applyZoomRef.current(1)
        else applyZoomRef.current(zoomRef.current + (k === '-' ? -0.1 : 0.1))
      }
    }
    let pinchStart = 1
    const blockGesture = (e: Event) => e.preventDefault()
    const onGestureStart = (e: Event) => { e.preventDefault(); pinchStart = zoomRef.current }
    const onGestureChange = (e: Event) => {
      e.preventDefault()
      if (!pageZoomable()) return
      const sc = (e as unknown as { scale?: number }).scale || 1
      applyZoomRef.current(pinchStart * sc)
    }
    window.addEventListener('wheel', blockWheel, { passive: false })
    window.addEventListener('keydown', blockKeys)
    document.addEventListener('gesturestart', onGestureStart)
    document.addEventListener('gesturechange', onGestureChange)
    return () => {
      window.removeEventListener('wheel', blockWheel)
      window.removeEventListener('keydown', blockKeys)
      document.removeEventListener('gesturestart', onGestureStart)
      document.removeEventListener('gesturechange', onGestureChange)
    }
  }, [])

  const isDial = current?.kind === 'dial'

  return (
    <div className="nv-shell flex h-[100dvh] flex-col overflow-hidden text-[#1d1d1f] select-none" style={{ background: T.tabs,  fontFamily: "'Segoe UI', 'Inter', system-ui, sans-serif" }}>
      {/* Top chrome: tab strip + toolbar. Fixed height, never shrinks, never scrolls. */}
      <div className="nv-topbar shrink-0">
      {/* Tab strip */}
      <div className="flex h-[46px] shrink-0 items-center gap-1 pr-2 pl-2" style={{ background: T.tabs }} onMouseDown={(e) => { if ((e.target as HTMLElement).closest('button, [role="tablist"], [role="tab"]')) return; hostPost({ type: "dragstart" }) }}>
        <button type="button" aria-label="Menu" onClick={() => say('Menu')} className="grid size-8 shrink-0 place-items-center rounded-full">
          <span className="grid size-6 place-items-center rounded-full text-[13px] font-bold text-white" style={{ background: T.accent }}>O</span>
        </button>
        <div ref={tablistRef} role="tablist" className="flex min-w-0 flex-1 items-end gap-1 overflow-x-auto px-1 pt-1.5 pr-2 [scrollbar-width:none]">
          {tabs.map((t, i) => {
            const on = t.id === active
            return (
              <div
                key={t.id}
                data-tab-id={t.id}
                style={{ width: tabW }}
                className={`relative flex min-w-0 shrink items-center transition-all duration-200 ${dragId === t.id ? 'scale-95 opacity-40' : ''} ${overId === t.id && dragId !== t.id ? 'translate-x-1.5' : ''}`}
              >
                <div
                  role="tab"
                  aria-selected={on}
                  tabIndex={0}
                  onClick={() => setActive(t.id)}
                  onKeyDown={(e) => e.key === 'Enter' && setActive(t.id)}
                  onPointerDown={(e) => {
                    if (e.button !== 0 || (e.target as HTMLElement).closest('button')) return
                    dragRef.current = { id: t.id, x: e.clientX }
                    const move = (ev: PointerEvent) => {
                      const s = dragRef.current
                      if (!s || s.id !== t.id) return
                      if (!dragId && Math.abs(ev.clientX - s.x) < 6) return
                      if (!dragId) setDragId(t.id)
                      const under = document.elementFromPoint(ev.clientX, ev.clientY) as HTMLElement | null
                      const tabEl = under?.closest('[data-tab-id]') as HTMLElement | null
                      const id = tabEl ? Number(tabEl.dataset.tabId) : null
                      if (id != null && id !== overRef.current) { overRef.current = id; setOverId(id) }
                    }
                    const up = () => {
                      window.removeEventListener('pointermove', move)
                      window.removeEventListener('pointerup', up)
                      const s = dragRef.current
                      dragRef.current = null
                      const target = overRef.current
                      overRef.current = null
                      if (s) {
                        if (target != null && target !== s.id) {
                          setTabs((list) => {
                            const from = list.findIndex((x) => x.id === s.id)
                            const to = list.findIndex((x) => x.id === target)
                            if (from < 0 || to < 0) return list
                            const n = [...list]
                            const [m] = n.splice(from, 1)
                            n.splice(to, 0, m)
                            return n
                          })
                        } else {
                          setActive(s.id)
                        }
                      }
                      setDragId(null)
                      setOverId(null)
                    }
                    window.addEventListener('pointermove', move)
                    window.addEventListener('pointerup', up)
                  }}
                  className={`group relative flex h-[37px] w-full min-w-0 cursor-pointer items-center gap-2 overflow-hidden px-3 text-[15px] transition-all duration-200 ease-out ${on ? 'rounded-t-[13px] bg-white font-medium shadow-[0_-1px_0_rgba(0,0,0,0.04),0_1px_0_rgba(0,0,0,0.04)]' : 'rounded-t-[13px] hover:bg-white/40'} ${!on && i > 0 && tabs[i - 1]?.id !== active ? 'before:absolute before:left-0 before:h-4 before:w-px before:bg-black/15' : ''} ${!on ? 'hover:before:opacity-0' : ''}`}
                >
                  {tabW >= 96 ? (
                    <>
                      <span className="shrink-0 transition-transform duration-200 group-hover:scale-110"><TabIcon tab={t} /></span>
                      <span className="min-w-0 flex-1 truncate">{t.title}</span>
                      <button
                        type="button"
                        aria-label="Close tab"
                        onClick={(e) => { e.stopPropagation(); closeTab(t.id) }}
                        className={`grid size-5 shrink-0 place-items-center rounded-full transition-all duration-150 hover:bg-black/10 hover:scale-110 active:scale-90 ${on ? 'opacity-100' : 'opacity-0 group-hover:opacity-100'}`}
                      >
                        <X className="size-3.5" />
                      </button>
                    </>
                  ) : (
                    <>
                      <span className="grid flex-1 place-items-center group-hover:hidden"><TabIcon tab={t} /></span>
                      <button type="button" aria-label="Close tab" title="Close tab" onClick={(e) => { e.stopPropagation(); closeTab(t.id) }} className="mx-auto hidden size-5 shrink-0 place-items-center rounded group-hover:grid hover:bg-black/10">
                        <X className="size-3.5" />
                      </button>
                    </>
                  )}
                </div>
              </div>
            )
          })}
          <button type="button" aria-label="New tab" title="New tab" onClick={() => newTab()} className="ml-0.5 mb-0.5 grid size-8 shrink-0 place-items-center self-center rounded-full text-gray-900/80 transition-all duration-200 hover:scale-110 hover:bg-black/10 hover:text-gray-900 active:scale-90">
            <Plus className="size-[18px]" strokeWidth={2.4} />
          </button>
        </div>
        <div className="h-full w-5 shrink-0" />
        <div className="ml-2 flex shrink-0 items-center gap-1.5 text-gray-900">
          <button type="button" aria-label="Minimize" onClick={() => hostPost({ type: 'min' })} className="hidden size-9 place-items-center rounded-[10px] transition hover:bg-black/15 active:scale-90 sm:grid">
            <Minus className="size-5" />
          </button>
          <button type="button" aria-label="Restore" onClick={() => hostPost({ type: 'max' })} className="hidden size-9 place-items-center rounded-[10px] transition hover:bg-black/15 active:scale-90 sm:grid">
            <Square className="size-4" />
          </button>
          <button type="button" aria-label="Close window" onClick={() => hostPost({ type: 'close' })} className="hidden size-9 place-items-center rounded-[10px] transition hover:bg-black/15 active:scale-90 sm:grid">
            <X className="size-5" />
          </button>
        </div>
      </div>

      {/* Toolbar */}
      <div className="flex h-[56px] shrink-0 items-center gap-1.5 bg-white px-2.5 shadow-[0_1px_0_rgba(0,0,0,0.06)]">
        <ToolBtn label="Back" dim={hasHost ? !canBack : hi <= 0} onClick={() => { if (hasHost) hostPost({ type: 'back' }); else nav(-1) }}>
          <ArrowLeft className="size-5" />
        </ToolBtn>
        <ToolBtn label="Forward" dim={hasHost ? !canFwd : hi >= hist.length - 1} onClick={() => { if (hasHost) hostPost({ type: 'forward' }); else nav(1) }}>
          <ArrowRight className="size-5" />
        </ToolBtn>
        <button
          type="button"
          aria-label="Reload"
          title="Reload"
          onClick={() => {
            setSpin(true)
            setTimeout(() => setSpin(false), 750)
            hostPost({ type: 'reload' })
            if (res) runSearch(res.q)
          }}
          className={`group relative grid size-10 shrink-0 place-items-center rounded-full bg-gray-900/[0.06] text-gray-800 shadow-[inset_0_0_0_1px_rgba(0,0,0,0.06)] transition-all duration-200 hover:-translate-y-px hover:bg-gray-900 hover:text-white hover:shadow-[0_4px_12px_rgba(0,0,0,0.25)] active:translate-y-0 active:scale-90 ${spin ? 'text-gray-900' : ''}`}
        >
          {spin && (
            <svg aria-hidden className="pointer-events-none absolute inset-0 size-10 -rotate-90" viewBox="0 0 40 40">
              <circle cx="20" cy="20" r="17" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeDasharray="107" className="reload-arc" />
            </svg>
          )}
          <RotateCw className={`size-[19px] transition-transform duration-300 ${spin ? 'reload-spin' : 'group-hover:rotate-90'}`} strokeWidth={2.2} />
        </button>
        <form
          onSubmit={(e) => {
            e.preventDefault()
            go(addr)
          }}
          className="mx-auto my-1 flex h-12 min-w-0 max-w-[720px] flex-1 items-center gap-3 rounded-full px-5 shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-shadow duration-200 focus-within:shadow-[inset_0_0_0_1.5px_rgba(0,0,0,0.25)]" style={{ background: T.omni }}
        >
          <Search className="size-5 shrink-0" />
          <input
            ref={addrRef}
            value={addr}
            onChange={(e) => setAddr(e.target.value)}
            onContextMenu={(e) => {
              e.preventDefault()
              const el = e.currentTarget
              const sel = el.selectionStart != null && el.selectionEnd != null && el.selectionEnd > el.selectionStart
              setAddrMenu({ x: Math.max(8, Math.min(e.clientX, window.innerWidth - 244)), y: Math.max(8, Math.min(e.clientY, window.innerHeight - 300)), sel })
            }}
            placeholder="Enter search or web address"
            aria-label="Address"
            className="min-w-0 flex-1 bg-transparent text-[17px] outline-none select-text placeholder:text-[#3d3d3d]"
          />
          <span className="relative shrink-0">
            <button type="button" aria-label="Zoom" title="Zoom" aria-expanded={zoomOpen} onClick={() => setZoomOpen((o) => !o)} className={`grid h-8 min-w-8 shrink-0 place-items-center rounded-full px-2 text-[13px] font-medium transition-all duration-200 hover:bg-gray-900 hover:text-white active:scale-90 ${zoomOpen ? 'bg-gray-900 text-white' : 'text-gray-800'}`}>
              {Math.round(zoom * 100)}%
            </button>
            {zoomOpen && (
              <div data-nv-overlay="zoom" className="absolute top-10 right-0 z-50 flex items-center gap-1 rounded-xl border border-black/10 bg-white p-1.5 shadow-[0_10px_30px_rgba(0,0,0,0.2)]">
                <button type="button" aria-label="Zoom out" title="Zoom out" onClick={() => applyZoom(zoom - 0.1)} className="grid size-8 place-items-center rounded-lg text-lg hover:bg-gray-100 active:scale-90">−</button>
                <button type="button" aria-label="Reset zoom" title="Reset zoom" onClick={() => applyZoom(1)} className="h-8 min-w-[64px] rounded-lg px-2 text-[14px] font-medium hover:bg-gray-100">{Math.round(zoom * 100)}%</button>
                <button type="button" aria-label="Zoom in" title="Zoom in" onClick={() => applyZoom(zoom + 0.1)} className="grid size-8 place-items-center rounded-lg text-lg hover:bg-gray-100 active:scale-90">+</button>
              </div>
            )}
          </span>
        </form>
        <div className="hidden items-center gap-1.5 sm:flex">
          {exts.filter((x) => x.pinned).map((x) => (
            <button key={x.id} type="button" title={x.name} aria-label={x.name} onClick={() => openExtPopup(x)} className="anim-pop grid size-9 place-items-center overflow-hidden rounded-lg text-sm font-bold text-white transition hover:scale-110 active:scale-90" style={{ background: x.icon ? 'transparent' : x.color }}>
              {x.icon ? <img src={x.icon} alt="" className="size-7 object-contain" /> : x.letter}
            </button>
          ))}
          <ToolBtn label="Snapshot" onClick={() => { setMenuOpen(false); setMediaOpen(false); setExtOpen(false); setSnapOpen(true) }}>
            <Camera className="size-5" />
          </ToolBtn>
          <button ref={mediaBtn} type="button" aria-label="Media download" title="Media download" aria-expanded={mediaOpen} onClick={() => { setExtOpen(false); setMenuOpen(false); setMediaOpen((o) => !o) }} className={`grid size-10 shrink-0 place-items-center rounded-xl shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-all duration-200 hover:-translate-y-px hover:bg-gray-900 hover:text-white active:scale-90 ${mediaOpen ? 'bg-gray-900 text-white' : 'bg-gray-900/[0.08] text-gray-900'}`}>
            <Clapperboard className="size-5" />
          </button>
          <button ref={dlBtn} data-keep type="button" aria-label="Downloads" title="Downloads" aria-expanded={dlOpen} onClick={openDownloads} className={`grid size-10 shrink-0 place-items-center rounded-xl shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-all duration-200 hover:-translate-y-px hover:bg-gray-900 hover:text-white active:scale-90 ${dlOpen ? 'bg-gray-900 text-white' : 'bg-gray-900/[0.08] text-gray-900'}`}>
            <Download className="size-5" />
          </button>
          <button data-keep type="button" aria-label="Easy setup" title="Easy setup" aria-expanded={panel === 'setup'} onClick={() => togglePanel('setup')} className={`grid size-10 shrink-0 place-items-center rounded-xl shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-all duration-200 hover:-translate-y-px hover:bg-gray-900 hover:text-white active:scale-90 ${panel === 'setup' ? 'bg-gray-900 text-white' : 'bg-gray-900/[0.08] text-gray-900'}`}>
            <SlidersHorizontal className="size-5" />
          </button>
          <span className="mx-1 grid size-10 place-items-center rounded-xl bg-[#0aa5b8] text-[17px] font-semibold text-white">A</span>
        </div>
        <button ref={extBtn} type="button" aria-label="Extensions" title="Extensions" aria-expanded={extOpen} onClick={() => { setMediaOpen(false); setMenuOpen(false); setExtOpen((o) => !o) }} className={`ml-1 hidden h-11 items-center gap-2.5 rounded-xl px-3 shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-all duration-200 hover:-translate-y-px hover:bg-gray-900 hover:text-white active:scale-95 md:flex ${extOpen ? 'bg-gray-900 text-white' : 'bg-gray-900/[0.08] text-gray-900'}`}>
          <Box className={`size-5 ${crxBusy ? 'animate-spin' : ''}`} />
          <span className="h-6 w-1.5 rounded-full" style={{ background: T.accent }} />
        </button>
        <button data-keep type="button" aria-pressed={panel === 'ai'} onClick={() => togglePanel('ai')} className={`ml-1 hidden h-11 items-center gap-1.5 rounded-xl px-4 text-base font-medium shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-all duration-200 hover:-translate-y-px hover:bg-gray-900 hover:text-white active:scale-95 md:flex ${panel === 'ai' ? 'bg-gray-900 text-white' : 'bg-gray-900/[0.08] text-gray-900'}`}>
          <Sparkles className="size-[18px]" />
          AI
        </button>
      </div>
      </div>

      {/* Page */}
      <div className="relative flex min-h-0 flex-1 bg-white">
      {showSidebar && (
        <div
          ref={sideRef}
          data-nv-overlay="side"
          className={`absolute inset-y-0 left-0 z-30 flex ${railVisible ? '' : 'w-3'}`}
          onMouseEnter={() => setRailHover(true)}
          onMouseLeave={() => setRailHover(false)}
        >
          {railVisible && (
            <>
              <nav aria-label="Sidebar" className="anim-left flex w-12 shrink-0 flex-col items-center justify-between rounded-r-xl bg-white py-3 shadow-[2px_0_10px_rgba(0,0,0,0.06)]">
                <div className="flex flex-col items-center gap-3">
                  <button type="button" aria-label="Sidebar setup" title="Sidebar setup" aria-expanded={setupOpen} onClick={() => setSetupOpen((o) => !o)} className="rail-btn rail-in grid size-9 place-items-center rounded-lg hover:bg-black/5" style={setupOpen ? { background: T.accentSoft } : undefined}>
                    <Star className="size-[22px]" />
                  </button>
                  <div className="mt-4 flex flex-col items-center gap-2.5">
                    {APPS.filter((a) => appOn[a.id]).map((a, i) => (
                      <button key={a.id} type="button" aria-label={a.label} title={a.label} onClick={() => { setOpenApp(openApp === a.id ? null : a.id); setSetupOpen(false) }} className="rail-btn rail-in grid size-[38px] place-items-center rounded-[11px]" style={{ animationDelay: `${80 + i * 60}ms`, boxShadow: openApp === a.id ? `0 0 0 3px ${T.accent}66` : undefined }}>
                        <AppLogo id={a.id} size={34} />
                      </button>
                    ))}
                  </div>
                </div>
                <div className="flex flex-col items-center gap-2">
                  {TOOLS.filter((t) => toolOn[t.id] && t.rail).map((t, i) => (
                    <button key={t.id} type="button" aria-label={t.label} title={t.label} onClick={() => { setOpenApp(openApp === 'tool:' + t.id ? null : 'tool:' + t.id); setSetupOpen(false) }} className="rail-btn rail-in grid size-9 place-items-center rounded-lg hover:bg-black/5" style={{ animationDelay: `${120 + i * 50}ms`, ...(openApp === 'tool:' + t.id ? { background: T.accentSoft } : {}) }}>
                      <t.icon className="size-[22px]" strokeWidth={1.6} />
                    </button>
                  ))}
                  <button type="button" aria-label="More" title="Sidebar setup" onClick={() => setSetupOpen((o) => !o)} className="rail-btn rail-in grid size-9 place-items-center rounded-lg hover:bg-black/5" style={{ animationDelay: '420ms' }}>
                    <Ellipsis className="size-[22px]" />
                  </button>
                </div>
              </nav>

              {setupOpen && (
                <section aria-label="Sidebar setup" className="panel-open relative ml-1.5 flex flex-col overflow-hidden rounded-xl bg-white shadow-[0_4px_24px_rgba(0,0,0,0.18)]" style={{ width: sideW, maxWidth: 'calc(100vw - 70px)' }}>
                  <ResizeHandle side="right" onStart={(e) => startResize(e, sideW, setSideW, 1)} />
                  <div className="grid h-[52px] shrink-0 grid-cols-[1fr_auto_1fr] items-center border-b border-gray-100 px-3.5 text-[16px]">
                    <button type="button" aria-label="Reset" onClick={() => { setAppOn(Object.fromEntries(APPS.map((a) => [a.id, a.on]))); setToolOn(Object.fromEntries(TOOLS.map((t) => [t.id, t.on]))); say('Sidebar reset') }} className="hdr-btn grid size-8 place-items-center justify-self-start rounded-lg"><RotateCw className="size-4" /></button>
                    <span>Sidebar setup</span>
                    <button type="button" aria-label="Pin sidebar" aria-pressed={!autoHide} onClick={() => setAutoHide((v) => !v)} className="hdr-btn grid size-8 place-items-center justify-self-end rounded-lg" style={!autoHide ? { background: T.accentSoft } : undefined}><Pin className="size-4" /></button>
                  </div>
                  <div className="flex-1 overflow-y-auto px-7 pb-6 text-[17px]">
                    <div className="flex items-center justify-between pt-7">
                      <h3 className="text-[22px] font-medium">Workspaces</h3>
                      <SmallSwitch on={workspacesOn} onChange={setWorkspacesOn} accent={T.accent} label="Workspaces" />
                    </div>
                    <div className="mt-6 space-y-3.5">
                      <button type="button" onClick={() => say('Add workspace')} className="flex items-center gap-3 text-gray-800"><SquarePlusIcon />Add more</button>
                      {WORKSPACES.map((w) => (
                        <div key={w.id} className="setup-row row-in flex items-center gap-3 py-1" style={{ animationDelay: `${120 + w.id * 40}ms` }}>
                          <w.icon className="size-5 text-gray-700" strokeWidth={1.6} />
                          <span className="flex-1">{w.label}</span>
                          <Ellipsis className="size-5 text-gray-600" />
                          <Radio on={workspace === w.id} onClick={() => setWorkspace(w.id)} accent={T.accent} label={w.label} dim={!workspacesOn} />
                        </div>
                      ))}
                    </div>

                    {APP_GROUPS.map((g) => {
                      const list = APPS.filter((a) => a.group === g)
                      const base = list.filter((a) => !a.more)
                      const extra = list.filter((a) => a.more)
                      const shown = moreOpen[g] ? list : base
                      return (
                        <div key={g}>
                          <hr className="my-7 border-gray-200" />
                          <h3 className="text-[22px] font-medium">{g}</h3>
                          <div className="mt-5 space-y-3.5">
                            {shown.map((a, ai) => (
                              <div key={a.id} className="setup-row row-in flex items-center gap-3 py-1" style={{ animationDelay: `${200 + ai * 35}ms` }}>
                                <AppLogo id={a.id} size={24} />
                                <span className="flex-1">{a.label}</span>
                                <Ellipsis className="size-5 text-gray-600" />
                                <Radio on={!!appOn[a.id]} onClick={() => setAppOn((m) => ({ ...m, [a.id]: !m[a.id] }))} accent={T.accent} label={a.label} />
                              </div>
                            ))}
                          </div>
                          {extra.length > 0 && (
                            <button type="button" onClick={() => setMoreOpen((m) => ({ ...m, [g]: !m[g] }))} className="mt-4 flex items-center gap-2 text-[17px]" style={{ color: T.accent }}>
                              {moreOpen[g] ? 'Show less' : 'Show more'}
                              <ChevronDown className={`size-4 ${moreOpen[g] ? 'rotate-180' : ''}`} />
                            </button>
                          )}
                        </div>
                      )
                    })}

                    <hr className="my-7 border-gray-200" />
                    <h3 className="text-[22px] font-medium">Opera Tools</h3>
                    <div className="mt-5 space-y-3.5">
                      {TOOLS.map((t) => (
                        <div key={t.id} className="setup-row flex items-center gap-3 py-1">
                          <t.icon className="size-5 text-gray-700" strokeWidth={1.6} />
                          <span className="flex-1">{t.label}</span>
                          {t.dropdown && (
                            <select value={toolMode[t.id]} onChange={(e) => setToolMode((m) => ({ ...m, [t.id]: e.target.value }))} aria-label={`${t.label} opens`} className="h-9 rounded-lg px-2.5 text-[15px] outline-none" style={{ background: T.accentSoft }}>
                              <option>Open full page</option>
                              <option>Open in panel</option>
                            </select>
                          )}
                          <Radio on={!!toolOn[t.id]} onClick={() => setToolOn((m) => ({ ...m, [t.id]: !m[t.id] }))} accent={T.accent} label={t.label} />
                        </div>
                      ))}
                    </div>

                    <hr className="my-7 border-gray-200" />
                    <h3 className="text-[22px] font-medium">Sidebar Extensions</h3>
                    <button type="button" onClick={() => say('Opens the extensions store')} className="mt-5 flex items-center gap-3"><SquarePlusIcon />Add more</button>

                    <hr className="my-7 border-gray-200" />
                    <h3 className="text-[22px] font-medium">Settings</h3>
                    <div className="mt-5 space-y-4">
                      <div className="flex items-center justify-between">Show sidebar<SmallSwitch on={showSidebar} onChange={setShowSidebar} accent={T.accent} label="Show sidebar" /></div>
                      <div className="flex items-center justify-between">Automatically hide sidebar<SmallSwitch on={autoHide} onChange={setAutoHide} accent={T.accent} label="Automatically hide sidebar" /></div>
                      <div className="flex items-center justify-between">Enable notifications for messengers<SmallSwitch on={notify} onChange={setNotify} accent={T.accent} label="Enable notifications for messengers" /></div>
                    </div>
                  </div>
                </section>
              )}
              {openApp && !setupOpen && (() => {
        const app = APPS.find((a) => a.id === openApp)
        const tool = TOOLS.find((t) => 'tool:' + t.id === openApp)
        const title = app?.label ?? tool?.label ?? ''
        return (
          <section key={openApp} aria-label={title} className="panel-open relative ml-1.5 flex flex-col overflow-hidden rounded-xl bg-white shadow-[0_4px_24px_rgba(0,0,0,0.18)]" style={{ width: sideW, maxWidth: 'calc(100vw - 70px)' }}>
            <ResizeHandle side="right" onStart={(e) => startResize(e, sideW, setSideW, 1)} />
            <div className="grid h-[52px] shrink-0 grid-cols-[auto_auto_1fr_auto_auto] items-center gap-1 border-b border-gray-100 px-2.5">
              <span aria-hidden className="grid size-7 cursor-grab place-items-center text-gray-400"><EllipsisVertical className="size-4" /></span>
              <button type="button" aria-label="Reload" onClick={() => { if (app && hasHost) hostPost({ type: 'sideReload' }); if (tool?.id === 'history') hostPost({ type: 'getHistory' }); setPanelKey((k) => k + 1) }} className="hdr-btn grid size-8 place-items-center rounded-lg text-gray-800"><RotateCw className="size-[18px]" /></button>
              <div className="flex min-w-0 items-center justify-center gap-2 px-2 text-[16px] text-gray-900">
                <Lock className="size-4 shrink-0" />
                <span className="truncate">{title}</span>
              </div>
              {app ? (
                <a href={app.url} target="_blank" rel="noopener noreferrer" aria-label="Open in a tab" title="Open in a tab" className="hdr-btn grid size-8 place-items-center rounded-lg text-gray-800"><Smile className="size-[18px]" /></a>
              ) : <span />}
              <button type="button" aria-label="Close panel" title="Close" onClick={() => setOpenApp(null)} className="hdr-btn grid size-8 place-items-center rounded-lg text-gray-800"><Pin className="size-[18px] rotate-45" /></button>
            </div>
            <div key={panelKey} className={`row-in min-h-0 flex-1 overflow-y-auto text-[15px] text-gray-600 select-text ${app && hasHost ? 'p-0' : 'p-4'}`}>
              {app && (
                hasHost ? (
                  <div className="h-full w-full overflow-hidden">
                    <div ref={sideFrameRef} data-side-app={app.id} className="h-full w-full bg-white" />
                  </div>
                ) : (
                  <div className="flex h-full flex-col items-center justify-center gap-4 text-center">
                    <AppLogo id={app.id} size={72} />
                    <div className="text-xl font-semibold text-gray-900">{app.label}</div>
                    <a href={app.url} target="_blank" rel="noopener noreferrer" className="rounded-xl px-5 py-2.5 font-medium text-white" style={{ background: T.accent }}>Open {app.label}</a>
                  </div>
                )
              )}
              {tool?.id === 'history' && (() => {
                const hq = histQ.trim().toLowerCase()
                const fmtTime = (t: number) => new Date(t).toLocaleTimeString('en-IN', { hour: 'numeric', minute: '2-digit' })
                const dayLabel = (t: number) => {
                  const d = new Date(t)
                  const n = new Date()
                  const same = (a: Date, b: Date) => a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate()
                  if (same(d, n)) return 'Today - ' + d.toLocaleDateString('en-IN', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
                  const y = new Date(n); y.setDate(n.getDate() - 1)
                  if (same(d, y)) return 'Yesterday'
                  return d.toLocaleDateString('en-IN', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
                }
                const hostOf = (u: string) => { try { return new URL(u).hostname.replace(/^www\./, '') } catch { return u } }
                const shown = histItems.filter((h) => !hq || h.title.toLowerCase().includes(hq) || h.url.toLowerCase().includes(hq))
                const cap = histAll ? 400 : 14
                const limited = shown.slice(0, cap)
                const groups: { label: string; items: typeof limited }[] = []
                for (const h of limited) {
                  const label = dayLabel(h.time)
                  const g = groups[groups.length - 1]
                  if (g && g.label === label) g.items.push(h)
                  else groups.push({ label, items: [h] })
                }
                const selKeys = Object.keys(histSel).filter((k) => histSel[k])
                const keyOf = (h: { url: string; time: number }) => h.url + '|' + h.time
                const delRow = (h: { url: string; time: number }) => {
                  setHistItems((l) => l.filter((x) => !(x.url === h.url && x.time === h.time)))
                  hostPost({ type: 'deleteHistory', url: h.url, time: h.time })
                }
                return (
                  <div className="flex flex-col gap-3 text-[14px] text-gray-800">
                    <div className="flex items-center justify-between gap-2">
                      <div className="flex items-center gap-2">
                        <History className="size-5 text-gray-700" />
                        <h2 className="text-[18px] font-semibold text-gray-900">History</h2>
                      </div>
                      <button type="button" onClick={() => setHistClearOpen(true)} className="shrink-0 rounded-full bg-gray-100 px-3 py-1.5 text-[12px] font-medium text-gray-700 transition hover:bg-gray-200 active:scale-95">Delete browsing data...</button>
                    </div>
                    <label className="flex items-center gap-2 rounded-full border border-gray-300 bg-white px-3 py-2 transition focus-within:border-gray-500">
                      <Search className="size-4 shrink-0 text-gray-500" />
                      <input value={histQ} onChange={(e) => setHistQ(e.target.value)} placeholder="Search history" aria-label="Search history" className="w-full min-w-0 bg-transparent text-[13px] outline-none select-text" />
                      {histQ && <button type="button" aria-label="Clear search" onClick={() => setHistQ('')} className="grid size-5 shrink-0 place-items-center rounded-full hover:bg-gray-100"><X className="size-3.5" /></button>}
                    </label>
                    {selKeys.length > 0 && (
                      <div className="flex items-center justify-between rounded-xl bg-gray-50 px-3 py-2 text-[13px]">
                        <span>{selKeys.length} selected</span>
                        <button type="button" onClick={() => { for (const k of selKeys) { const i = k.lastIndexOf('|'); delRow({ url: k.slice(0, i), time: Number(k.slice(i + 1)) }) } setHistSel({}) }} className="rounded-full bg-gray-900 px-3 py-1 text-[12px] font-medium text-white hover:bg-black">Delete selected</button>
                      </div>
                    )}
                    {recentClosed.length > 0 && !hq && (
                      <section className="rounded-xl border border-gray-200 bg-white p-2.5">
                        <div className="flex items-center justify-between px-1 pb-1.5">
                          <h3 className="text-[13px] font-semibold text-gray-900">Recently closed</h3>
                          <button type="button" onClick={() => setRecentClosed([])} className="text-[11.5px] font-medium text-gray-600 underline underline-offset-2 hover:text-gray-900">Clear</button>
                        </div>
                        {recentClosed.slice(0, 5).map((c) => (
                          <div key={c.url + c.time} className="flex items-center gap-2 rounded-lg px-1.5 py-1.5 hover:bg-gray-50">
                            <span className="w-[52px] shrink-0 text-[11.5px] tabular-nums text-gray-500">{fmtTime(c.time)}</span>
                            <Favicon plain domain={hostOf(c.url)} label={c.title} size="size-4" />
                            <button type="button" onClick={() => openTabUrl(c.url)} title={c.url} className="min-w-0 flex-1 truncate text-left text-[12.5px] text-gray-900 hover:underline">{c.title}</button>
                          </div>
                        ))}
                      </section>
                    )}
                    {groups.length === 0 ? (
                      <p className="rounded-xl bg-gray-50 px-4 py-6 text-center text-[14px] text-gray-500">{histItems.length === 0 ? 'No history yet. Pages you open will appear here.' : 'No history matches this search.'}</p>
                    ) : groups.map((g) => (
                      <section key={g.label} className="rounded-xl border border-gray-200 bg-white p-2.5">
                        <h3 className="px-1.5 pb-1.5 text-[13px] font-semibold text-gray-900">{g.label}</h3>
                        <div className="flex flex-col">
                          {g.items.map((h) => {
                            const k = keyOf(h)
                            return (
                              <div key={k} className="group flex items-center gap-2 rounded-lg px-1.5 py-1.5 transition hover:bg-gray-50">
                                <input type="checkbox" checked={!!histSel[k]} onChange={(e) => setHistSel((m) => ({ ...m, [k]: e.target.checked }))} aria-label={`Select ${h.title}`} className="size-3.5 shrink-0 accent-gray-900" />
                                <span className="w-[48px] shrink-0 text-[11.5px] tabular-nums text-gray-500">{fmtTime(h.time)}</span>
                                <Favicon plain domain={hostOf(h.url)} label={h.title} size="size-4" />
                                <button type="button" onClick={() => openTabUrl(h.url)} title={h.url} className="min-w-0 flex-1 truncate text-left text-[13px] text-gray-900 hover:underline">{h.title}</button>
                                <span className="hidden max-w-[72px] shrink-0 truncate text-[11px] text-gray-400 sm:block">{hostOf(h.url)}</span>
                                <button type="button" aria-label="Remove item" onClick={() => delRow(h)} className="grid size-6 shrink-0 place-items-center rounded-md opacity-0 transition hover:bg-gray-200 group-hover:opacity-100"><Trash2 className="size-3.5" /></button>
                              </div>
                            )
                          })}
                        </div>
                      </section>
                    ))}
                    {shown.length > cap && !histAll && (
                      <button type="button" onClick={() => setHistAll(true)} className="self-center text-[12.5px] font-medium text-gray-700 underline underline-offset-2 hover:text-gray-900">Show more</button>
                    )}
                    {histClearOpen && (
                      <div className="fixed inset-0 z-[95] grid place-items-center bg-black/40 p-4" onClick={() => setHistClearOpen(false)}>
                        <div onClick={(e) => e.stopPropagation()} className="anim-pop w-full max-w-[380px] rounded-2xl bg-white p-5 text-gray-900 shadow-[0_20px_60px_rgba(0,0,0,0.35)]">
                          <h3 className="text-[19px] font-semibold">Delete browsing data</h3>
                          <p className="mt-1 text-[13px] text-gray-500">Choose how much history to remove.</p>
                          <div className="mt-4 flex flex-col gap-1.5">
                            {[
                              { label: 'Last hour', ms: 3600000 },
                              { label: 'Last 24 hours', ms: 86400000 },
                              { label: 'Last 7 days', ms: 604800000 },
                              { label: 'All time', ms: 0 },
                            ].map((o) => (
                              <button
                                key={o.label}
                                type="button"
                                onClick={() => {
                                  const since = o.ms ? Date.now() - o.ms : 0
                                  if (o.ms) setHistItems((l) => l.filter((h) => h.time < since))
                                  else setHistItems([])
                                  setHistSel({})
                                  if (!o.ms) setRecentClosed([])
                                  hostPost({ type: 'clearHistory', since })
                                  setHistClearOpen(false)
                                  say(o.ms ? `History deleted: ${o.label.toLowerCase()}` : 'Browsing data cleared')
                                }}
                                className="flex items-center justify-between rounded-xl bg-gray-50 px-3.5 py-2.5 text-left text-[14px] font-medium transition hover:bg-gray-100 active:scale-[0.99]"
                              >
                                <span>{o.label}</span>
                                <ChevronDown className="size-4 -rotate-90 text-gray-400" />
                              </button>
                            ))}
                          </div>
                          <button type="button" onClick={() => setHistClearOpen(false)} className="mt-4 h-10 w-full rounded-xl bg-gray-100 text-[14px] font-medium text-gray-700 transition hover:bg-gray-200">Cancel</button>
                        </div>
                      </div>
                    )}
                  </div>
                )
              })()}
              {tool?.id === 'bookmarks' && (
                <ul className="divide-y divide-gray-100">
                  {extra.length === 0 && <li className="py-3 text-gray-400">No bookmarks yet.</li>}
                  {extra.map((d) => (<li key={d.url}><a href={d.url} target="_blank" rel="noopener noreferrer" className="block py-3 hover:underline">{d.name}</a></li>))}
                </ul>
              )}
              {tool && tool.id !== 'history' && tool.id !== 'bookmarks' && (
                <p className="rounded-xl bg-gray-50 p-4">{tool.label} is empty for now.</p>
              )}
            </div>
          </section>
        )
              })()}
            </>
          )}
        </div>
      )}

      <div ref={frameRef} className="@container relative min-h-0 min-w-0 flex-1 overflow-y-auto bg-cover bg-center" style={{ backgroundImage: isDial ? (customWall && customWall.kind === 'image' ? `url(${customWall.data})` : theme === 'classic' ? T.walls[wall] : `url(${T.walls[wall]})`) : undefined, backgroundColor: isDial ? undefined : forceDark ? '#15151a' : '#ffffff' }}>
        {isDial && customWall && customWall.kind === 'video' && (
          <video src={customWall.data} autoPlay loop muted playsInline className="pointer-events-none absolute inset-0 h-full w-full object-cover" />
        )}
        {pageShot && !isDial && (
          <img
            src={pageShot}
            alt=""
            draggable={false}
            onLoad={() => {
              // Picture paint hone ke baad host ko batao — tabhi page webview chhupta hai,
              // isliye popup khulte waqt screen ek pal ke liye bhi khali nahi hoti.
              requestAnimationFrame(() => requestAnimationFrame(() => hostPost({ type: 'shotReady' })))
            }}
            className="pointer-events-none absolute inset-y-0 right-0 h-full w-[calc(100%-12px)] object-fill select-none"
            style={{ left: 12 }}
          />
        )}
        {isDial ? (
          <>
            <div className="relative z-10 mx-auto flex w-full max-w-[1320px] flex-col items-center px-5 pt-16 pb-10 sm:pt-[170px]" style={{ zoom }}>
              <div className="anim-pop flex w-full flex-col items-center">
                <div role="tablist" aria-label="Search engine" className="relative mb-6 flex max-w-full flex-wrap items-center justify-center gap-1 rounded-full border border-white/30 bg-black/25 p-1.5 shadow-[0_8px_30px_rgba(0,0,0,0.25)] backdrop-blur-xl">
                  <span aria-hidden className="absolute top-1.5 bottom-1.5 rounded-full bg-white shadow-[0_2px_10px_rgba(0,0,0,0.25)] transition-[left,width] duration-[380ms] ease-[cubic-bezier(0.34,1.3,0.5,1)]" style={{ left: ind.left, width: ind.width }} />
                  {(Object.keys(ENGINES) as (keyof typeof ENGINES)[]).map((k) => (
                    <button key={k} ref={(el) => { engRefs.current[k] = el }} type="button" role="tab" aria-selected={engine === k} onClick={() => setEngine(k)} className={`relative z-10 inline-flex h-10 items-center gap-2 rounded-full px-4 text-[15px] font-semibold transition-colors duration-300 ${engine === k ? 'text-gray-900' : 'text-white/90 hover:text-white'}`}>
                      <span className={`transition-transform duration-300 ${engine === k ? 'scale-110' : 'scale-100'}`}>
                        {k === 'google' ? <GoogleG size={18} /> : k === 'bing' ? <BingLogo /> : <img src={CRAWL_LOGO} alt="" className="size-5 rounded-[5px]" />}
                      </span>
                      {ENGINES[k].label}
                    </button>
                  ))}
                </div>
                {engine === 'ai' && <AiBox accent={T.accent} say={say} onRun={(t) => window.open(`${ENGINES.ai.url}${encodeURIComponent(t)}`, '_blank', 'noopener')} />}
                <form
                  role="search"
                  onSubmit={(e) => {
                    e.preventDefault()
                    go(q)
                  }}
                  className={`group ${engine === 'ai' ? 'hidden' : 'flex'} h-[60px] w-full max-w-[640px] items-center gap-3.5 rounded-full border border-white/60 bg-white/95 pr-2 pl-5 shadow-[0_10px_40px_rgba(0,0,0,0.22)] backdrop-blur transition-all duration-300 focus-within:max-w-[680px] focus-within:shadow-[0_14px_50px_rgba(0,0,0,0.3)] focus-within:ring-4 sm:h-[68px]`}
                  style={{ '--tw-ring-color': T.accent + '55' } as React.CSSProperties}
                >
                  <span key={engine} className="anim-pop grid shrink-0 place-items-center">
                    {engine === 'google' ? <GoogleG /> : engine === 'bing' ? <BingLogo size={28} /> : <img src={CRAWL_LOGO} alt="" className="size-8 rounded-lg" />}
                  </span>
                  <input value={q} onChange={(e) => setQ(e.target.value)} placeholder={ENGINES[engine].ph} aria-label={ENGINES[engine].label} className="min-w-0 flex-1 bg-transparent text-xl outline-none select-text placeholder:text-gray-500" />
                  <button type="button" aria-label="Search by image" onClick={() => say('Search by image')} className="grid size-10 place-items-center rounded-full text-gray-600 transition hover:bg-gray-100 active:scale-90">
                    <Camera className="size-5" />
                  </button>
                  <button type="submit" aria-label="Search" className="group/s grid size-11 place-items-center rounded-full text-white shadow-[0_6px_16px_rgba(0,0,0,0.25),inset_0_1px_0_rgba(255,255,255,0.35)] ring-2 ring-white/70 transition-all duration-300 hover:scale-110 hover:rotate-[-8deg] active:scale-90 sm:size-12" style={{ background: `linear-gradient(135deg, ${T.accent}, ${T.accent}cc)` }}>
                    <Search className="size-5" strokeWidth={2.4} />
                  </button>
                </form>
              </div>

              {extra.length > 0 || true ? (
                <div className="mt-16 flex w-full max-w-[1170px] flex-wrap justify-center gap-x-5 gap-y-6">
                  {extra.map((e, i) => (
                    <div key={e.url + i} className="group relative w-[150px] sm:w-[175px]">
                      <button type="button" title={e.url} onClick={() => openSite(e.url)} className="block w-full text-left">
                        <div className="grid aspect-[1.64] w-full place-items-center rounded-2xl bg-white/90 shadow-[0_2px_10px_rgba(0,0,0,0.15)] transition group-hover:-translate-y-0.5 group-hover:shadow-[0_8px_22px_rgba(0,0,0,0.25)] group-active:scale-95">
                          <Favicon plain domain={e.url.replace(/^https?:\/\//, '').split('/')[0]} label={e.name} size="size-10" />
                        </div>
                        <div className="mt-2.5 truncate text-center text-base text-white [text-shadow:0_1px_3px_rgba(0,0,0,0.55)]">{e.name}</div>
                      </button>
                      <button
                        type="button"
                        aria-label={`${e.name} options`}
                        title="Options"
                        onClick={() => setSiteMenu(siteMenu === i ? null : i)}
                        className={`absolute top-1.5 right-1.5 grid size-7 place-items-center rounded-full bg-white/95 text-gray-700 shadow-[0_2px_8px_rgba(0,0,0,0.25)] transition hover:bg-white active:scale-90 ${siteMenu === i ? 'opacity-100' : 'opacity-0 group-hover:opacity-100'}`}
                      >
                        <EllipsisVertical className="size-4" />
                      </button>
                      {siteMenu === i && (
                        <>
                          <div className="fixed inset-0 z-10" onClick={() => setSiteMenu(null)} onContextMenu={(ev) => { ev.preventDefault(); setSiteMenu(null) }} />
                          <div role="menu" className="anim-pop absolute top-9 right-1 z-20 w-[136px] overflow-hidden rounded-xl border border-black/10 bg-white py-1 text-[14px] text-gray-800 shadow-[0_10px_30px_rgba(0,0,0,0.3)]">
                            <button type="button" role="menuitem" onClick={() => editSite(i)} className="flex w-full items-center gap-2 px-3 py-2 text-left hover:bg-gray-100">Edit</button>
                            <button type="button" role="menuitem" onClick={() => deleteSite(i)} className="flex w-full items-center gap-2 px-3 py-2 text-left text-red-600 hover:bg-red-50">Delete</button>
                          </div>
                        </>
                      )}
                    </div>
                  ))}
                  <button type="button" onClick={addSite} className="group block w-[104px] text-left sm:w-[120px]">
                    <div className="grid aspect-[1.64] w-full place-items-center rounded-[22px] border border-white/40 bg-white/20 shadow-[0_6px_20px_rgba(0,0,0,0.15)] backdrop-blur-md transition-all duration-300 group-hover:-translate-y-1 group-hover:bg-white/30 group-hover:shadow-[0_12px_28px_rgba(0,0,0,0.25)] group-active:scale-95">
                      <span className="grid size-10 place-items-center rounded-full bg-white text-gray-900 shadow-[0_4px_12px_rgba(0,0,0,0.2)] transition-transform duration-300 group-hover:rotate-90 group-hover:scale-110" style={{ color: T.accent }}>
                        <Plus className="size-5" strokeWidth={2.6} />
                      </span>
                    </div>
                    <div className="mt-2.5 truncate text-center text-base font-medium text-white [text-shadow:0_1px_3px_rgba(0,0,0,0.55)]">Add a site</div>
                  </button>
                </div>
              ) : null}

              <div className="anim-pop relative mt-10 w-full max-w-[620px] overflow-hidden rounded-[28px] bg-white text-gray-900 shadow-[0_18px_50px_rgba(0,0,0,0.28)]">
                <div aria-hidden className="pointer-events-none absolute -top-24 -right-20 size-56 rounded-full bg-emerald-400/25 blur-3xl" />
                <div className="relative p-6">
                  <div className="flex items-center justify-between">
                    <div className="flex items-center gap-3">
                      <span className="grid size-10 place-items-center rounded-2xl bg-emerald-500/10 text-emerald-600 ring-1 ring-emerald-500/25">
                        <ShieldCheck className="size-5" />
                      </span>
                      <div>
                        <h3 className="text-[19px] leading-tight font-semibold">Protections Report</h3>
                        {protOpen && <p className="text-[12px] text-gray-500">Ad &amp; tracker blocking</p>}
                      </div>
                      {!protOpen && prot.total > 0 && (
                        <span className="rounded-full bg-emerald-50 px-3 py-1 text-[16px] font-semibold text-emerald-700 ring-1 ring-emerald-200">{prot.total}</span>
                      )}
                    </div>
                    <button type="button" aria-label="Collapse" onClick={() => setProtOpen((o) => !o)} className="grid size-9 place-items-center rounded-full bg-gray-100 text-gray-600 transition hover:bg-gray-200 active:scale-90">
                      <ChevronUp className={`size-5 transition-transform duration-300 ${protOpen ? '' : 'rotate-180'}`} />
                    </button>
                  </div>
                  {protOpen && (
                    <>
                      {prot.total > 0 ? (
                        <>
                          <div className="mt-5 flex items-end gap-3">
                            <div className="text-[52px] leading-none font-semibold tracking-tight">{prot.total}</div>
                            <div className="pb-1.5 text-[16px] text-gray-600">Tracking attempts blocked</div>
                          </div>
                          <div className="mt-4 grid grid-cols-2 gap-3">
                            <div className="rounded-2xl bg-gray-50 px-4 py-3 ring-1 ring-black/5">
                              <div className="flex items-center gap-2 text-[13px] text-gray-500"><Megaphone className="size-4 text-amber-500" /> Ads blocked</div>
                              <div className="mt-1 text-[24px] leading-none font-semibold">{prot.ads}</div>
                            </div>
                            <div className="rounded-2xl bg-gray-50 px-4 py-3 ring-1 ring-black/5">
                              <div className="flex items-center gap-2 text-[13px] text-gray-500"><EyeOff className="size-4 text-violet-500" /> Trackers blocked</div>
                              <div className="mt-1 text-[24px] leading-none font-semibold">{prot.trackers}</div>
                            </div>
                          </div>
                        </>
                      ) : (
                        <div className="mt-5 rounded-2xl bg-gray-50 px-4 py-4 text-[16px] text-gray-600 ring-1 ring-black/5">No recent tracking activity</div>
                      )}
                      <div className="relative mt-5 flex rounded-full bg-gray-100 p-1 text-[15px]">
                        <span aria-hidden className={`absolute top-1 bottom-1 w-[calc(50%-4px)] rounded-full bg-white shadow-[0_1px_6px_rgba(0,0,0,0.12)] transition-all duration-300 ease-out ${protTab === 'summary' ? 'left-1' : 'left-[calc(50%+3px)]'}`} />
                        <button type="button" onClick={() => setProtTab('summary')} className={`relative z-10 h-9 flex-1 rounded-full transition-colors ${protTab === 'summary' ? 'font-semibold text-gray-900' : 'text-gray-600'}`}>Summary</button>
                        <button type="button" onClick={() => setProtTab('details')} className={`relative z-10 h-9 flex-1 rounded-full transition-colors ${protTab === 'details' ? 'font-semibold text-gray-900' : 'text-gray-600'}`}>Details</button>
                      </div>
                      {protTab === 'details' ? (
                        prot.sites.length === 0 ? (
                          <p className="mt-5 text-[15px] text-gray-500">Recently visited sites will appear here. Keep browsing to see how many trackers we block.</p>
                        ) : (
                          <ul className="mt-4 space-y-1">
                            {prot.sites.map((sp, i) => (
                              <li key={sp.host} className="row-in flex items-start gap-3 rounded-2xl px-2 py-3 transition duration-200 hover:bg-gray-50" style={{ animationDelay: `${i * 40}ms` }}>
                                <Favicon plain domain={sp.host} label={sp.host} size="size-7" />
                                <div className="min-w-0 flex-1">
                                  <div className="truncate text-[16px] font-semibold text-gray-900">{sp.host}</div>
                                  <span className="mt-1.5 inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-2.5 py-0.5 text-[13px] text-emerald-700">
                                    <Check className="size-3.5" /> {sp.count} tracking attempt{sp.count === 1 ? '' : 's'} blocked
                                  </span>
                                  <div className="mt-1 text-[12px] text-gray-500">{sp.ads} ads · {sp.trackers} trackers</div>
                                </div>
                              </li>
                            ))}
                          </ul>
                        )
                      ) : prot.entities.length === 0 ? (
                        <p className="mt-5 text-[15px] text-gray-500">{blockAds || blockTrackers ? 'Abhi tak kuch block nahi hua. Koi site kholo — ad/tracker requests yahan company ke naam se dikhengi.' : 'Block ads aur Block trackers dono band hain, isliye kuch block nahi ho raha.'}</p>
                      ) : (
                        <>
                          <ul className="mt-4 space-y-1">
                            {prot.entities.map((en, i) => {
                              const max = Math.max(1, prot.entities[0]?.count || 1)
                              const pct = Math.max(6, Math.round((en.count / max) * 100))
                              return (
                                <li key={en.name} className="row-in group rounded-2xl bg-gray-50/80 px-3 py-2.5 transition duration-200 hover:-translate-y-px hover:bg-white hover:shadow-[0_6px_18px_rgba(0,0,0,0.08)]" style={{ animationDelay: `${i * 40}ms` }}>
                                  <div className="flex items-center gap-3">
                                    <span className="w-4 shrink-0 text-right text-[12px] font-semibold text-gray-400">{i + 1}</span>
                                    <Favicon plain domain={en.domain || en.name} label={en.name} size="size-6" />
                                    <span className="min-w-0 flex-1 truncate text-[15px] font-semibold text-gray-900">{en.name}</span>
                                    <span className="shrink-0 rounded-full bg-white px-2.5 py-0.5 text-[13px] font-semibold text-gray-700 ring-1 ring-black/5 transition group-hover:bg-emerald-50 group-hover:text-emerald-700 group-hover:ring-emerald-200">{en.count}</span>
                                  </div>
                                  <div className="mt-2 ml-[3.25rem] h-1.5 overflow-hidden rounded-full bg-gray-200/80">
                                    <span className="bar-grow block h-full rounded-full bg-gradient-to-r from-emerald-500 to-emerald-400" style={{ width: `${pct}%`, animationDelay: `${120 + i * 50}ms` }} />
                                  </div>
                                </li>
                              )
                            })}
                          </ul>
                          <p className="mt-4 text-[13px] text-gray-500">Ye requests ad/tracker domain list se match hui, isliye block hui — company ke naam se gin li gayi hain.</p>
                        </>
                      )}
                    </>
                  )}
                </div>
              </div>
            </div>

            {siteDialog && (
              <div className="fixed inset-0 z-[90] grid place-items-center bg-black/45 p-4" onClick={() => setSiteDialog(false)}>
                <form
                  onClick={(e) => e.stopPropagation()}
                  onSubmit={(e) => { e.preventDefault(); saveSite() }}
                  className="anim-pop w-full max-w-[420px] rounded-2xl bg-white p-6 text-gray-900 shadow-[0_20px_60px_rgba(0,0,0,0.4)]"
                >
                  <h3 className="text-[20px] font-semibold">{siteEdit != null ? 'Edit site' : 'Add a site'}</h3>
                  <p className="mt-1 text-[14px] text-gray-500">{siteEdit != null ? 'Naam ya URL badlo' : 'Speed Dial pe ek naya shortcut'}</p>
                  <label className="mt-5 block text-[14px] font-medium text-gray-700">
                    Site name
                    <input autoFocus value={siteName} onChange={(e) => setSiteName(e.target.value)} placeholder="YouTube" aria-label="Site name" className="mt-1.5 h-11 w-full rounded-xl border border-gray-300 px-3 text-[16px] outline-none focus:border-gray-500" />
                  </label>
                  <label className="mt-4 block text-[14px] font-medium text-gray-700">
                    Website URL
                    <input value={siteUrl} onChange={(e) => setSiteUrl(e.target.value)} placeholder="youtube.com" aria-label="Website URL" className="mt-1.5 h-11 w-full rounded-xl border border-gray-300 px-3 text-[16px] outline-none focus:border-gray-500" />
                  </label>
                  <div className="mt-6 flex justify-end gap-2">
                    <button type="button" onClick={() => setSiteDialog(false)} className="h-11 rounded-xl px-4 text-[15px] font-medium text-gray-700 hover:bg-gray-100">Cancel</button>
                    <button type="submit" disabled={!siteUrl.trim()} className="h-11 rounded-xl px-5 text-[15px] font-semibold text-white transition hover:brightness-110 active:scale-95 disabled:opacity-40" style={{ background: T.accent }}>{siteEdit != null ? 'Save' : 'Add site'}</button>
                  </div>
                </form>
              </div>
            )}

            <button type="button" aria-label="Customize" onClick={() => say('Easy setup')} className="absolute top-[268px] right-5 hidden text-white/80 lg:block">
              <Smile className="size-5" />
            </button>
          </>
        ) : res && (current?.kind === 'page' || current?.kind === 'results') ? (
          <div className="mx-auto max-w-3xl px-5 py-8 select-text" style={{ zoom }}>
            <form onSubmit={(e) => { e.preventDefault(); go(q || res.q) }} className="mb-6 flex h-12 items-center gap-3 rounded-full border border-gray-300 bg-white px-4">
              <Search className="size-5 text-gray-500" />
              <input defaultValue={res.q} onChange={(e) => setQ(e.target.value)} aria-label="Search" className="min-w-0 flex-1 bg-transparent outline-none" />
            </form>
            {RESERVE_FRAME && current?.kind !== 'results' ? <EngineFrame query={res.q} /> : <>
            {CSE_ID && engine === 'google' ? <GoogleResults query={res.q} /> : null}
            {CSE_ID && engine === 'google' ? null : <>
            {current?.kind === 'results' && (
              <div className="mb-5 flex flex-wrap items-center gap-1.5">
                {([['web', 'Web'], ['images', 'Images'], ['videos', 'Videos'], ['news', 'News']] as const).map(([k, label]) => (
                  <button key={k} type="button" onClick={() => runCrawlSearch(res.q, k, 1)} className={`h-10 rounded-full px-4 text-[15px] transition ${(res.kind || 'web') === k ? 'bg-gray-900 text-white' : 'bg-gray-100 text-gray-700 hover:bg-gray-200'}`}>{label}</button>
                ))}
              </div>
            )}
            {res.loading && <div className="flex items-center gap-3 py-10 text-gray-500"><span className="size-5 animate-spin rounded-full border-2 border-gray-300 border-t-gray-700" />Searching for “{res.q}”…</div>}
            {res.error && !res.loading && <p className="py-10 text-gray-500">{res.error}</p>}
            {(res.kind || 'web') === 'images' ? (
              <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
                {res.items.map((r, i) => (
                  <button key={r.url + i} type="button" onClick={() => openTabUrl(r.page || r.url)} className="row-in group overflow-hidden rounded-xl border border-gray-200 text-left" style={{ animationDelay: `${i * 30}ms` }}>
                    <img src={r.thumb || r.url} alt={r.title} loading="lazy" className="h-36 w-full bg-gray-100 object-cover transition group-hover:scale-105" />
                    <span className="line-clamp-2 block px-2.5 py-2 text-[13px] text-gray-700">{r.title || r.url}</span>
                  </button>
                ))}
              </div>
            ) : (res.kind || 'web') === 'videos' ? (
              <ul className="space-y-5">
                {res.items.map((r, i) => (
                  <li key={r.url + i} className="row-in flex gap-4" style={{ animationDelay: `${i * 40}ms` }}>
                    <button type="button" onClick={() => openTabUrl(r.url)} className="relative h-[90px] w-[160px] shrink-0 overflow-hidden rounded-xl bg-gray-100">
                      {r.thumb ? <img src={r.thumb} alt={r.title} loading="lazy" className="size-full object-cover" /> : <span className="grid size-full place-items-center text-2xl">▶</span>}
                      <span className="absolute inset-0 grid place-items-center text-white drop-shadow">▶</span>
                    </button>
                    <div className="min-w-0 flex-1">
                      <button type="button" onClick={() => openTabUrl(r.url)} className="line-clamp-2 text-left text-[18px] text-blue-700 hover:underline">{r.title}</button>
                      <p className="mt-1 truncate text-sm text-gray-500">{r.url}</p>
                    </div>
                  </li>
                ))}
              </ul>
            ) : (
              <ul className="space-y-6">
                {res.items.map((r, i) => (
                  <li key={r.url + i} className="row-in" style={{ animationDelay: `${i * 40}ms` }}>
                    <div className="truncate text-sm text-gray-500">{r.url}</div>
                    <button type="button" onClick={() => openTabUrl(r.url)} className="text-left text-xl text-blue-700 hover:underline">{r.title}</button>
                    <p className="mt-1 text-[15px] text-gray-700">{r.snippet}</p>
                  </li>
                ))}
              </ul>
            )}
            {current?.kind === 'results' && !res.loading && res.items.length > 0 && (
              <div className="mt-9 flex items-center justify-center gap-2">
                <button type="button" disabled={(res.page || 1) <= 1} onClick={() => runCrawlSearch(res.q, res.kind || 'web', (res.page || 1) - 1)} className="h-10 rounded-full bg-gray-100 px-4 text-[15px] text-gray-700 hover:bg-gray-200 disabled:opacity-40">Pichla</button>
                {[1, 2, 3, 4, 5].map((pg) => (
                  <button key={pg} type="button" onClick={() => runCrawlSearch(res.q, res.kind || 'web', pg)} className={`size-10 rounded-full text-[15px] transition ${(res.page || 1) === pg ? 'bg-gray-900 text-white' : 'bg-gray-100 text-gray-700 hover:bg-gray-200'}`}>{pg}</button>
                ))}
                <button type="button" onClick={() => runCrawlSearch(res.q, res.kind || 'web', (res.page || 1) + 1)} className="h-10 rounded-full bg-gray-100 px-4 text-[15px] text-gray-700 hover:bg-gray-200">Agla</button>
              </div>
            )}
            </>}
            </>}
          </div>
        ) : (
          <div className={`grid h-full place-items-center px-6 text-center ${forceDark ? "text-gray-400" : "text-gray-500"}`}>
            <div>
              <LayoutGrid className="mx-auto mb-3 size-8" />
              <p className={`text-lg font-medium ${forceDark ? "text-gray-200" : "text-gray-700"}`}>{current?.title}</p>
              <p className="mt-1 text-sm">This tab is a placeholder. Open a Speed Dial tab to see the start page.</p>
            </div>
          </div>
        )}
      </div>

      <AiPanel open={panel === 'ai'} onClose={() => setPanel('none')} accent={T.accent} soft={T.accentSoft} say={say} tabs={tabs} active={active} addr={addr} onOpenTab={openTabUrl} onSwitchTab={(id) => setActive(id)} onCloseTab={closeTab} />

      {panel === 'setup' && (
        <aside ref={easyRef} data-nv-overlay="setup" aria-label="Settings" className="anim-right absolute top-0 right-0 bottom-0 z-20 flex overflow-hidden rounded-l-2xl bg-[#f8f9fa] shadow-[-4px_0_24px_rgba(0,0,0,0.12)]" style={{ width: easyW, maxWidth: '100%' }}>
          <ResizeHandle side="left" onStart={(e) => startResize(e, easyW, setEasyW, -1)} />
          <aside aria-label="Settings sections" className="w-[214px] shrink-0 overflow-y-auto py-4 pr-2">
            <nav className="flex flex-col gap-0.5">
              {SETTING_TABS.map((t) => (
                <button key={t.id} type="button" aria-current={setTab === t.id ? 'page' : undefined} onClick={() => setSetTab(t.id)} className={`flex items-center gap-3 rounded-r-full px-4 py-2.5 text-left text-[12px] transition ${setTab === t.id ? 'bg-[#d3e3fd] font-medium text-[#041e49]' : 'text-gray-700 hover:bg-black/[0.05]'}`}>
                  <t.icon className={`size-5 shrink-0 ${setTab === t.id ? 'text-[#0b57d0]' : 'text-gray-600'}`} strokeWidth={1.8} />
                  <span className="truncate">{t.label}</span>
                </button>
              ))}
            </nav>
          </aside>
          <div className="min-w-0 flex-1 overflow-y-auto px-7 py-6 text-[#1f1f1f]">
            <div className="mx-auto flex max-w-[560px] flex-col gap-5">
              {setTab === 'downloads' && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">Downloads</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">Choose where files are saved and how the download popup behaves when transfers finish.</p>
                  </div>
                  <section className="divide-y divide-[#e3e3e3] overflow-hidden rounded-lg border border-[#e3e3e3] bg-white shadow-sm">
                    <div className="flex items-center justify-between gap-4 p-5">
                      <div className="min-w-0">
                        <div className="flex items-center gap-2">
                          <h3 className="text-[13px] font-medium">Location</h3>
                          <span className="rounded-full bg-[#d3e3fd] px-2 py-0.5 text-[11.5px] text-[#041e49]">Default</span>
                        </div>
                        <p className="mt-1 truncate font-mono text-[11.5px] text-[#444746]">{disk?.dir || 'Downloads'}</p>
                      </div>
                      <button type="button" onClick={() => hostPost({ type: 'pickDownloadFolder' })} className="h-9 shrink-0 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] font-medium text-[#0b57d0] transition hover:bg-[#f1f3f4]">Change</button>
                    </div>
                    <label className="flex cursor-pointer items-center justify-between gap-5 p-5 transition hover:bg-[#f8f9fa]">
                      <div>
                        <span className="block text-[13px]">Ask where to save each file before downloading</span>
                        <span className="mt-1 block text-[11.5px] text-[#444746]">Prompts a folder picker for every new file instead of saving directly.</span>
                      </div>
                      <Switch on={dlAskSave} onChange={(v) => { setDlAskSave(v); hostPost({ type: 'setSetting', key: 'askSave', value: v }) }} accent="#0b57d0" label="Ask where to save each file before downloading" />
                    </label>
                    <label className="flex cursor-pointer items-center justify-between gap-5 p-5 transition hover:bg-[#f8f9fa]">
                      <div>
                        <span className="block text-[13px]">Show downloads when they're done</span>
                        <span className="mt-1 block text-[11.5px] text-[#444746]">Automatically opens the Recent download history popup from the toolbar when a download completes.</span>
                      </div>
                      <Switch on={dlShowDone} onChange={(v) => { setDlShowDone(v); try { localStorage.setItem('dl-show-done', v ? '1' : '0') } catch {} }} accent="#0b57d0" label="Show downloads when they're done" />
                    </label>
                    <div className="flex items-center justify-between gap-4 p-5">
                      <div>
                        <h3 className="text-[13px]">Open certain file types automatically after downloading</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Archive files (.zip) are set to stay in your downloads folder until opened manually.</p>
                      </div>
                      <Switch on={dlAutoOpen} onChange={(v) => { setDlAutoOpen(v); hostPost({ type: 'setSetting', key: 'autoOpen', value: v }) }} accent="#0b57d0" label="Open certain file types automatically after downloading" />
                    </div>
                  </section>
                  <section className="divide-y divide-[#e3e3e3] overflow-hidden rounded-lg border border-[#e3e3e3] bg-white shadow-sm">
                    <div className="flex flex-col gap-3 p-5">
                      <div className="flex items-center justify-between gap-4">
                        <div>
                          <h3 className="text-[13px]">Disk space</h3>
                          <p className="mt-1 text-[11.5px] text-[#444746]">{disk ? `${fmtBytes(disk.free)} available on Local Disk (${disk.drive}) • ${fmtBytes(disk.used) || '0 KB'} used by Downloads` : 'Reading disk space…'}</p>
                        </div>
                        <span className="shrink-0 rounded-full bg-[#e6f4ea] px-2.5 py-1 text-[11.5px] text-[#146c2e]">Healthy</span>
                      </div>
                      <div className="h-2 w-full overflow-hidden rounded-full bg-[#e3e3e3]">
                        <div className="h-full rounded-full bg-[#0b57d0] transition-[width] duration-300" style={{ width: `${disk && disk.total > 0 ? Math.min(100, Math.max(3, Math.round(((disk.total - disk.free) / disk.total) * 100))) : 0}%` }} />
                      </div>
                    </div>
                    <div className="flex items-center justify-between gap-4 p-5">
                      <div>
                        <h3 className="text-[13px]">Download history</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Manage or clear your recent download records without deleting saved files.</p>
                      </div>
                      <div className="flex shrink-0 items-center gap-2">
                        <button type="button" onClick={() => { hostPost({ type: 'clearDownloads' }); setDownloads([]); say('Download history cleared') }} className="h-9 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] text-[#444746] transition hover:bg-[#f1f3f4]">Clear history</button>
                        <button type="button" onClick={() => hostPost({ type: 'openDownloadsFolder' })} className="inline-flex h-9 items-center gap-2 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] transition hover:bg-[#f1f3f4]"><Folder className="size-4 text-[#0b57d0]" />Open folder</button>
                      </div>
                    </div>
                  </section>
                </>
              )}
              {setTab === 'appearance' && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">Appearance</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">Pick a theme and a wallpaper for your start page.</p>
                  </div>
                  <section className="rounded-lg border border-[#e3e3e3] bg-white p-5 shadow-sm">
                    <div className="flex items-center justify-between gap-3">
                      <h3 className="text-[13px] font-medium">Themes</h3>
                      <button type="button" onClick={() => hostPost({ type: 'pickWallpaper' })} className="h-9 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] font-medium text-[#0b57d0] transition hover:bg-[#f1f3f4] active:scale-95">Open Gallery</button>
                    </div>
                    <div className="mt-4 grid grid-cols-3 gap-3.5">
                      {(Object.keys(THEMES) as ThemeId[]).map((id) => {
                        const t = THEMES[id]
                        const on = theme === id
                        return (
                          <button key={id} type="button" aria-label={t.label} title={t.label} aria-pressed={on} onClick={() => applyTheme(id)} className="relative h-[130px] rounded-xl bg-cover bg-center transition duration-200 hover:-translate-y-0.5 hover:shadow-[0_8px_20px_rgba(0,0,0,0.18)]" style={{ backgroundImage: id === 'classic' ? t.thumb : `url(${t.thumb})`, boxShadow: on ? `0 0 0 3px ${T.accent}` : undefined }} />
                        )
                      })}
                    </div>
                    <div className="mt-4 space-y-4 text-[12px]">
                      <div className="flex items-center justify-between">Enable Theme sounds<Switch on={themeSounds} onChange={(v) => { setThemeSounds(v); try { localStorage.setItem('theme-sounds', v ? '1' : '0') } catch {} ; if (v) playThemeSound() }} accent={T.accent} label="Enable Theme sounds" /></div>
                      <div className="flex items-center justify-between">Force dark mode on pages<Switch on={forceDark} onChange={(v) => { setForceDark(v); hostPost({ type: 'setSetting', key: 'forceDark', value: v }) }} accent={T.accent} label="Force dark mode on pages" /></div>
                    </div>
                  </section>
                  <section className="rounded-lg border border-[#e3e3e3] bg-white p-5 shadow-sm">
                    <div className="flex items-center justify-between gap-3">
                      <h3 className="text-[13px] font-medium">Wallpapers</h3>
                      {customWall && (
                        <button type="button" onClick={() => { setCustomWall(null); hostPost({ type: 'clearWallpaper' }) }} className="h-8 rounded-full border border-[#c4c7c5] bg-white px-3 text-[11.5px] text-[#444746] transition hover:bg-[#f1f3f4]">Remove custom wallpaper</button>
                      )}
                    </div>
                    <p className="mt-1 text-[11.5px] text-[#444746]">{customWall ? `Custom wallpaper: ${customWall.name || (customWall.kind === 'video' ? 'video' : 'image')}` : theme === 'classic' ? 'Pick a background for your Classic theme.' : 'Opera Themes have dedicated wallpapers. To add your own wallpaper, use Classic Theme.'}</p>
                    <div className="mt-4 grid grid-cols-3 gap-2.5">
                      {T.walls.map((w, i) => (
                        <button key={w} type="button" aria-label={`Wallpaper ${i + 1}`} aria-pressed={wall === i} onClick={() => applyTheme(theme, i)} className="h-[96px] rounded-lg bg-cover bg-center" style={{ backgroundImage: theme === 'classic' ? w : `url(${w})`, boxShadow: wall === i ? `0 0 0 3px ${T.accent}` : undefined }} />
                      ))}
                    </div>
                    {theme !== 'classic' && (
                      <div className="mt-4">
                        <button type="button" onClick={() => applyTheme('classic')} className="h-9 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] font-medium transition hover:bg-[#f1f3f4]">Switch to Classic Theme</button>
                      </div>
                    )}
                  </section>
                </>
              )}
              {setTab === 'privacy' && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">Privacy and security</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">Control what gets blocked and clear your browsing data.</p>
                  </div>
                  <section className="divide-y divide-[#e3e3e3] overflow-hidden rounded-lg border border-[#e3e3e3] bg-white shadow-sm">
                    <div className="flex items-center justify-between gap-5 p-5">
                      <div>
                        <h3 className="text-[13px]">Block ads</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Blocks known ad networks on every page.</p>
                      </div>
                      <Switch on={blockAds} onChange={setBlockAds} accent={T.accent} label="Block ads" />
                    </div>
                    <div className="flex items-center justify-between gap-5 p-5">
                      <div>
                        <h3 className="text-[13px]">Block trackers</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Blocks tracking scripts and spoofs your location to another country.</p>
                      </div>
                      <Switch on={blockTrackers} onChange={setBlockTrackers} accent={T.accent} label="Block trackers" />
                    </div>
                    <div className="flex items-center justify-between gap-4 p-5">
                      <div>
                        <h3 className="text-[13px]">Browsing data</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Clears saved Speed Dial shortcuts on this device.</p>
                      </div>
                      <button type="button" onClick={() => { setExtra([]); try { localStorage.removeItem('dial-extra') } catch {} ; say('Browsing data cleared') }} className="h-9 shrink-0 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] transition hover:bg-[#f1f3f4]">Clear</button>
                    </div>
                  </section>
                </>
              )}
              {setTab === 'performance' && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">Performance</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">Lucid mode sharpens videos on all sites.</p>
                  </div>
                  <section className="divide-y divide-[#e3e3e3] overflow-hidden rounded-lg border border-[#e3e3e3] bg-white shadow-sm">
                    <div className="flex items-center justify-between gap-5 p-5">
                      <div>
                        <h3 className="text-[13px]">Sharpen videos on all sites</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Applies the Lucid mode sharpening filter.</p>
                      </div>
                      <Switch on={lucid} onChange={(v) => { setLucid(v); hostPost({ type: 'setSetting', key: 'lucid', value: v }) }} accent={T.accent} label="Sharpen videos" />
                    </div>
                    <div className="p-5">
                      <h3 className="text-[13px]">Lucid mode intensity</h3>
                      <input type="range" min={1} max={5} step={1} value={lucidLevel} disabled={!lucid} onChange={(e) => { const v = +e.target.value; setLucidLevel(v); hostPost({ type: 'setSetting', key: 'lucidLevel', value: v }) }} aria-label="Lucid mode intensity" className="mt-3 w-full disabled:opacity-40" style={{ accentColor: T.accent }} />
                    </div>
                  </section>
                </>
              )}
              {setTab === 'search' && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">Search engine</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">Choose the engine used by the start page search box.</p>
                  </div>
                  <section className="divide-y divide-[#e3e3e3] overflow-hidden rounded-lg border border-[#e3e3e3] bg-white shadow-sm">
                    {(Object.keys(ENGINES) as (keyof typeof ENGINES)[]).map((k) => (
                      <button key={k} type="button" onClick={() => setEngine(k)} aria-pressed={engine === k} className="flex w-full items-center justify-between gap-3 p-5 text-left transition hover:bg-[#f8f9fa]">
                        <span className="text-[12px]">{ENGINES[k].label}</span>
                        <span className={`grid size-5 place-items-center rounded-full border-2 ${engine === k ? 'border-[#0b57d0]' : 'border-[#9aa0a6]'}`}>{engine === k && <span className="size-2.5 rounded-full bg-[#0b57d0]" />}</span>
                      </button>
                    ))}
                  </section>
                </>
              )}
              {setTab === 'system' && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">System</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">Default browser and early builds.</p>
                  </div>
                  <section className="divide-y divide-[#e3e3e3] overflow-hidden rounded-lg border border-[#e3e3e3] bg-white shadow-sm">
                    <div className="flex items-center justify-between gap-4 p-5">
                      <div>
                        <h3 className="text-[13px]">Early Bird</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Get new builds earlier and test features still in development.</p>
                      </div>
                      <Switch on={earlyBird} onChange={(v) => { setEarlyBird(v); hostPost({ type: 'setSetting', key: 'earlyBird', value: v }); say(v ? 'Early Bird enabled' : 'Early Bird off') }} accent="#0b57d0" label="Early Bird" />
                    </div>
                    <div className="flex items-center justify-between gap-4 p-5">
                      <div>
                        <h3 className="text-[13px]">Default browser</h3>
                        <p className="mt-1 text-[11.5px] text-[#444746]">Nova is not currently your default browser.</p>
                      </div>
                      <button type="button" onClick={() => hostPost({ type: 'openDefaultApps' })} className="h-9 shrink-0 rounded-full border border-[#c4c7c5] bg-white px-4 text-[12px] transition hover:bg-[#f1f3f4]">Make default</button>
                    </div>
                  </section>
                </>
              )}
              {(setTab === 'you' || setTab === 'autofill' || setTab === 'languages' || setTab === 'accessibility') && (
                <>
                  <div>
                    <h2 className="text-[20px] leading-tight">{SETTING_TABS.find((t) => t.id === setTab)?.label}</h2>
                    <p className="mt-1.5 text-[12px] text-[#444746]">
                      {setTab === 'you' && 'Sign in to sync bookmarks, history and settings across devices.'}
                      {setTab === 'autofill' && 'Saved passwords, addresses and payment methods will appear here.'}
                      {setTab === 'languages' && 'Preferred languages for web pages and the browser interface.'}
                      {setTab === 'accessibility' && 'Accessibility options like larger text and high contrast.'}
                    </p>
                  </div>
                  <p className="rounded-lg border border-[#e3e3e3] bg-white px-5 py-6 text-center text-[13.5px] text-[#444746] shadow-sm">Nothing to set up here yet.</p>
                </>
              )}
            </div>
          </div>
        </aside>
      )}
      </div>

      {snapOpen && <SnapshotTool onClose={() => setSnapOpen(false)} accent={T.accent} say={say} />}
      <MediaDownloader open={mediaOpen} onClose={() => setMediaOpen(false)} anchor={mediaBtn} accent={T.accent} onSaved={(n) => { say(`Saved ${n}`); setDownloads((d) => [{ id: Date.now(), name: n, state: 'done', received: 0, total: 0, time: Date.now() }, ...d]) }} />
      <ExtensionsMenu open={extOpen} onClose={() => setExtOpen(false)} anchor={extBtn} exts={exts} setExts={setExts} accent={T.accent} say={say} onInstall={installExtension} busy={crxBusy} pct={crxPct} msg={crxMsg} storeId={(/([a-p]{32})/.exec(addr) || [])[1] || ''} />

      {extCard && (
        <div role="dialog" aria-label={`${extCard.name} details`} className="anim-pop fixed top-[108px] right-4 z-[85] w-[340px] rounded-2xl border border-black/10 bg-white p-4 shadow-[0_16px_50px_rgba(0,0,0,0.28)]">
          <div className="flex items-start gap-3">
            {extCard.icon ? <img src={extCard.icon} alt="" className="size-12 shrink-0 rounded-xl object-contain" /> : <span className="grid size-12 shrink-0 place-items-center rounded-xl bg-gray-100 text-lg font-bold">{extCard.name.slice(0, 1).toUpperCase()}</span>}
            <div className="min-w-0 flex-1">
              <div className="truncate text-[16px] font-semibold">{extCard.name}</div>
              <div className="truncate text-[12px] text-gray-500">{extCard.version ? 'v' + extCard.version + ' · ' : ''}{extCard.id}</div>
            </div>
            <button type="button" aria-label="Close" onClick={() => setExtCard(null)} className="grid size-8 place-items-center rounded-lg hover:bg-gray-100"><X className="size-4" /></button>
          </div>
          {extCard.desc && <p className="mt-3 text-[13px] leading-snug text-gray-700">{extCard.desc}</p>}
          <p className="mt-2 text-[12px] text-gray-500">Permissions: {(extCard.perms && extCard.perms.length ? extCard.perms : ['(none listed)']).join(', ')}</p>
          <p className="mt-2 rounded-lg bg-amber-50 px-2.5 py-2 text-[12px] leading-snug text-amber-800">WebView2 me Chrome extension ka code nahi chalta (chrome.* APIs nahi hote), isliye iska popup/kaam yahan nahi chalega.</p>
          <div className="mt-3 flex gap-2">
            <button type="button" onClick={() => { tryExtPopupPage(extCard); setExtCard(null) }} className="h-9 flex-1 rounded-lg bg-gray-100 text-[13px] font-medium text-gray-800 hover:bg-gray-200">Popup page try karo</button>
            <button type="button" onClick={() => { setExts((l) => l.filter((e) => e.id !== extCard.id)); say(`${extCard.name} removed`); setExtCard(null) }} className="h-9 rounded-lg px-3 text-[13px] font-medium text-red-600 hover:bg-red-50">Remove</button>
          </div>
        </div>
      )}

      {addrMenu && (
        <div data-nv-overlay="addrMenu" className="fixed inset-0 z-[95]" onMouseDown={() => setAddrMenu(null)} onContextMenu={(e) => { e.preventDefault(); setAddrMenu(null) }}>
          <div
            role="menu"
            aria-label="Address bar menu"
            className="absolute w-[236px] overflow-hidden rounded-xl border border-black/10 bg-white py-1.5 text-[14px] text-gray-800 shadow-[0_12px_36px_rgba(0,0,0,0.25)]"
            style={{ left: addrMenu.x, top: addrMenu.y }}
            onMouseDown={(e) => e.stopPropagation()}
          >
            {([
              { l: 'Undo', k: 'Ctrl+Z', f: () => addrCmd('undo') },
              { sep: true },
              { l: 'Cut', k: 'Ctrl+X', d: !addrMenu.sel, f: () => addrCmd('cut') },
              { l: 'Copy', k: 'Ctrl+C', d: !addrMenu.sel, f: () => addrCmd('copy') },
              { l: 'Paste', k: 'Ctrl+V', f: () => addrClipboard(false) },
              { l: 'Paste and go', k: '', f: () => addrClipboard(true) },
              { sep: true },
              { l: 'Select all', k: 'Ctrl+A', f: () => addrCmd('selectAll') },
              { sep: true },
              { l: 'Edit search engines...', k: '', f: () => setPanel('setup') },
            ] as { l?: string; k?: string; d?: boolean; sep?: boolean; f?: () => void }[]).map((it, i) => it.sep
              ? <div key={'s' + i} className="my-1.5 h-px bg-gray-200" />
              : (
                <button key={it.l} type="button" role="menuitem" disabled={!!it.d} onClick={() => { setAddrMenu(null); it.f?.() }} className="flex w-full items-center justify-between px-4 py-2 text-left transition hover:bg-gray-100 disabled:cursor-default disabled:opacity-40">
                  <span>{it.l}</span>
                  <span className="text-[13px] text-gray-400">{it.k}</span>
                </button>
              ))}
          </div>
        </div>
      )}

      {pageMenu && (
        <div data-page-menu="1" role="menu" aria-label="Page menu" className="anim-pop fixed z-[80] w-[300px] overflow-hidden rounded-xl border border-black/10 bg-white py-1.5 text-[15px] text-gray-900 shadow-[0_12px_40px_rgba(0,0,0,0.25)]" style={{ left: pageMenu.x, top: pageMenu.y }}>
          {[
            { a: 'back', label: 'Back', key: 'Alt+Left', dis: !pageMenu.canBack },
            { a: 'forward', label: 'Forward', key: 'Shift+Backspace', dis: !pageMenu.canFwd },
            { a: 'reload', label: 'Reload', key: 'F5', dis: false },
            { sep: true },
            { a: 'addDial', label: 'Add to Speed Dial', key: '', dis: false },
            { a: 'bookmark', label: 'Bookmark this page', key: '', dis: false },
            { sep: true },
            { a: 'fullscreen', label: 'Enter full screen', key: 'F11', dis: false },
            { a: 'copyAddr', label: 'Copy address', key: '', dis: false },
            { sep: true },
            { a: 'saveAs', label: 'Save as…', key: 'Ctrl+S', dis: false },
            { a: 'savePdf', label: 'Save as PDF…', key: '', dis: false },
            { a: 'print', label: 'Print…', key: 'Ctrl+P', dis: false },
            { a: 'cast', label: 'Cast…', key: '', dis: false },
            { a: 'translate', label: 'Translate to English', key: '', dis: false },
            { sep: true },
            { a: 'source', label: 'Page source', key: 'Ctrl+U', dis: false },
            { a: 'inspect', label: 'Inspect element', key: 'Ctrl+Shift+C', dis: false },
          ].map((it, i) => it.sep ? (
            <div key={'s' + i} className="my-1 h-px bg-gray-200" />
          ) : (
            <button
              key={it.a}
              type="button"
              role="menuitem"
              disabled={it.dis}
              onClick={() => pageMenuAct(it.a as string)}
              className={`flex w-full items-center justify-between px-4 py-2 text-left transition-colors ${it.dis ? 'cursor-default text-gray-400' : 'hover:bg-gray-100'}`}
            >
              <span>{it.label}</span>
              {it.key && <span className={`text-[13px] ${it.dis ? 'text-gray-300' : 'text-gray-500'}`}>{it.key}</span>}
            </button>
          ))}
        </div>
      )}

      {dlOpen && (
        <div ref={dlRef} data-nv-overlay="downloads" role="dialog" aria-label="Downloads" className="anim-pop fixed z-50 overflow-hidden rounded-[14px] border border-black/[0.08] bg-white text-[#1f1f1f] shadow-[0_6px_24px_rgba(0,0,0,0.14),0_1px_4px_rgba(0,0,0,0.06)]" style={{ left: dlPos.left, top: dlPos.top, width: dlPos.width }}>
          {(() => {
            const downloading = downloads.filter((d) => d.state === 'downloading').length
            const latest = downloads[0]
            const latestDone = !!latest && latest.state === 'done'
            const title = downloading > 0 ? `Downloading ${downloading} file${downloading === 1 ? '' : 's'}` : latestDone ? 'Download complete' : 'Recent download history'
            return (
              <>
                <div className="flex items-center justify-between gap-2 bg-white pt-[15px] pr-4 pb-[10px] pl-[18px]">
                  <h2 className="text-[15.5px] leading-[22px] tracking-[-0.01em] text-[#1f1f1f]">{title}</h2>
                  <div className="flex shrink-0 items-center gap-2">
                    {downloading === 0 && latestDone && <span className="rounded-full bg-[#e6f4ea] px-2.5 py-0.5 text-[11.5px] font-medium text-[#146c2e]">Done</span>}
                    <button type="button" aria-label="Close" onClick={() => setDlOpen(false)} className="grid size-[22px] shrink-0 place-items-center rounded-full border-2 border-[#0b57d0] bg-white text-[#1f1f1f] transition hover:bg-[#edf2fa]">
                      <X className="size-3" strokeWidth={2.4} />
                    </button>
                  </div>
                </div>
                <div className="max-h-[368px] overflow-y-auto pb-1">
                  {downloads.length === 0 && <p className="px-[18px] py-8 text-center text-[13px] text-[#444746]">No recent downloads</p>}
                  {downloads.map((d) => {
                    const pct = d.total > 0 ? Math.min(100, Math.round((d.received / d.total) * 100)) : 0
                    const meta = d.state === 'downloading'
                      ? [pct + '%', fmtBytes(d.received) && d.total > 0 ? fmtBytes(d.received) + ' / ' + fmtBytes(d.total) : '', agoStr(d.time)].filter(Boolean).join(' • ')
                      : d.state === 'failed'
                        ? 'Failed'
                        : [fmtBytes(d.total || d.received), agoStr(d.time)].filter(Boolean).join(' • ')
                    return (
                      <div key={d.id} className="group flex min-h-[50px] items-center gap-[13px] px-[14px] py-2 pl-[18px] transition-colors hover:bg-[#f2f2f2]">
                        <span className="grid size-5 shrink-0 place-items-center">
                          {d.state === 'downloading'
                            ? <Download className="size-[18px] text-[#0b57d0]" />
                            : d.state === 'failed'
                              ? <X className="size-[18px] text-[#b3261e]" />
                              : <span className="grid size-5 place-items-center rounded-full bg-[#e6f4ea]"><Check className="size-3 text-[#146c2e]" /></span>}
                        </span>
                        <div className="min-w-0 flex-1">
                          <div className="truncate text-[13px] leading-[18px]">{d.name}</div>
                          <div className={`truncate text-[11.5px] leading-4 ${d.state === 'failed' ? 'text-[#b3261e]' : 'text-[#444746]'}`}>{meta}</div>
                          {d.state === 'downloading' && (
                            <div className="mt-1.5 h-1 w-full overflow-hidden rounded-full bg-[#e3e3e3]">
                              <span className="block h-full rounded-full bg-[#0b57d0] transition-[width] duration-200" style={{ width: `${pct}%` }} />
                            </div>
                          )}
                        </div>
                        <div className="hidden shrink-0 items-center gap-1 group-hover:flex">
                          {d.state !== 'downloading' && (
                            <>
                              <button type="button" aria-label="Show in folder" title="Show in folder" onClick={() => hostPost({ type: 'showDownload', path: d.path || '' })} className="grid size-7 place-items-center rounded-full text-[#444746] transition hover:bg-black/10 hover:text-[#1f1f1f]">
                                <Folder className="size-4" />
                              </button>
                              {d.state === 'done' && (
                                <button type="button" aria-label="Open" title="Open" onClick={() => hostPost({ type: 'openDownload', path: d.path || '' })} className="grid size-7 place-items-center rounded-full text-[#444746] transition hover:bg-black/10 hover:text-[#1f1f1f]">
                                  <svg width="15" height="15" viewBox="0 0 20 20" fill="none" aria-hidden><path d="M11 3.5H16.5V9M16.2 3.8L9.5 10.5M14.5 11.5V15.2C14.5 15.92 13.92 16.5 13.2 16.5H4.8C4.08 16.5 3.5 15.92 3.5 15.2V6.8C3.5 6.08 4.08 5.5 4.8 5.5H8.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" /></svg>
                                </button>
                              )}
                            </>
                          )}
                        </div>
                      </div>
                    )
                  })}
                </div>
                <button type="button" onClick={() => { setDlOpen(false); setSetTab('downloads'); setPanel('setup') }} className="flex w-full items-center justify-between border-t border-[#e3e3e3] bg-white pt-3 pr-4 pb-[13px] pl-[18px] text-left transition-colors hover:bg-[#f2f2f2]">
                  <span className="text-[13px] font-medium leading-[18px]">Full download history</span>
                  <svg width="15" height="15" viewBox="0 0 20 20" fill="none" className="text-[#444746]" aria-hidden><path d="M11 3.5H16.5V9M16.2 3.8L9.5 10.5M14.5 11.5V15.2C14.5 15.92 13.92 16.5 13.2 16.5H4.8C4.08 16.5 3.5 15.92 3.5 15.2V6.8C3.5 6.08 4.08 5.5 4.8 5.5H8.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" /></svg>
                </button>
              </>
            )
          })()}
        </div>
      )}

      {toast && (
        <div role="status" className="fixed bottom-6 left-1/2 z-[90] -translate-x-1/2 rounded-full bg-gray-900 px-4 py-2 text-sm text-white shadow-lg">
          {toast}
        </div>
      )}
    </div>
  )
}

function ToolBtn({ label, children, onClick, dim, small, className = '' }: { label: string; children: React.ReactNode; onClick?: () => void; dim?: boolean; small?: boolean; className?: string }) {
  return (
    <button type="button" aria-label={label} title={label} onClick={onClick} disabled={dim} className={`grid ${small ? 'size-7 rounded-lg' : 'size-10 rounded-xl'} shrink-0 place-items-center bg-gray-900/[0.08] text-gray-900 shadow-[inset_0_0_0_1px_rgba(0,0,0,0.05)] transition-all duration-200 enabled:hover:-translate-y-px enabled:hover:bg-gray-900 enabled:hover:text-white enabled:hover:shadow-[0_4px_10px_rgba(0,0,0,0.25)] enabled:active:translate-y-0 enabled:active:scale-90 disabled:bg-gray-900/[0.04] disabled:text-gray-400 ${className}`}>
      {children}
    </button>
  )
}

// Company/site ka asli logo (favicon); na mile to letter avatar
function Favicon({ domain, label, size = 'size-9', plain = false }: { domain?: string; label: string; size?: string; plain?: boolean }) {
  const [step, setStep] = useState(0)
  const sources = domain
    ? [
        `https://www.google.com/s2/favicons?sz=64&domain=${encodeURIComponent(domain)}`,
        `https://icons.duckduckgo.com/ip3/${encodeURIComponent(domain)}.ico`,
      ]
    : []
  if (domain && step < sources.length) {
    if (plain) {
      return (
        <img
          src={sources[step]}
          alt=""
          draggable={false}
          onError={() => setStep((n) => n + 1)}
          className={`${size} shrink-0 rounded object-contain`}
        />
      )
    }
    return (
      <span className={`grid ${size} shrink-0 place-items-center overflow-hidden rounded-[10px] border border-gray-200 bg-white`}>
        <img
          src={sources[step]}
          alt=""
          draggable={false}
          onError={() => setStep((n) => n + 1)}
          className="size-[62%] object-contain"
        />
      </span>
    )
  }
  if (plain) {
    return <span className={`grid ${size} shrink-0 place-items-center rounded-full bg-gray-100 text-[12px] font-bold text-gray-600`}>{label.slice(0, 1).toUpperCase()}</span>
  }
  return <span className={`grid ${size} shrink-0 place-items-center rounded-[10px] bg-gray-100 text-[14px] font-bold text-gray-600`}>{label.slice(0, 1).toUpperCase()}</span>
}

function TabIcon({ tab }: { tab: Tab }) {
  const [bad, setBad] = useState(false)
  let host = ''
  try { host = new URL(tab.url || '').hostname } catch { host = '' }
  if (tab.url && host && !bad) {
    return (
      <img
        src={`https://www.google.com/s2/favicons?sz=64&domain=${host}`}
        alt=""
        draggable={false}
        onError={() => setBad(true)}
        className="size-[18px] shrink-0 rounded-[4px]"
      />
    )
  }
  if (tab.kind === 'google') return <GoogleG size={18} />
  if (tab.kind === 'settings') return <SlidersHorizontal className="size-[18px] shrink-0 text-gray-600" />
  if (tab.kind === 'page') return <span className="grid size-[18px] shrink-0 place-items-center rounded-full bg-[#c4161c] text-[10px] text-white">●</span>
  return <LayoutGrid className="size-[18px] shrink-0 text-gray-700" />
}

function GoogleG({ size = 30 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden className="shrink-0">
      <path fill="#4285F4" d="M23.5 12.3c0-.8-.1-1.6-.2-2.3H12v4.5h6.5c-.3 1.5-1.1 2.8-2.4 3.6v3h3.9c2.3-2.1 3.5-5.2 3.5-8.8z" />
      <path fill="#34A853" d="M12 24c3.2 0 6-1.1 8-3l-3.9-3c-1.1.7-2.5 1.2-4.1 1.2-3.2 0-5.9-2.1-6.8-5H1.2v3.1C3.2 21.3 7.3 24 12 24z" />
      <path fill="#FBBC05" d="M5.2 14.2c-.2-.7-.4-1.4-.4-2.2s.1-1.5.4-2.2V6.7H1.2C.4 8.3 0 10.1 0 12s.4 3.7 1.2 5.3l4-3.1z" />
      <path fill="#EA4335" d="M12 4.8c1.8 0 3.3.6 4.6 1.8l3.4-3.4C18 1.2 15.2 0 12 0 7.3 0 3.2 2.7 1.2 6.7l4 3.1c.9-2.9 3.6-5 6.8-5z" />
    </svg>
  )
}

function Switch({ on, onChange, accent, label }: { on: boolean; onChange: (v: boolean) => void; accent: string; label: string }) {
  return (
    <button type="button" role="switch" aria-checked={on} aria-label={label} onClick={() => onChange(!on)} className="relative h-8 w-14 shrink-0 rounded-full transition" style={{ background: on ? accent : '#f0cfdd' }}>
      <span className="absolute top-1 left-1 size-6 rounded-full bg-white shadow transition-transform" style={{ transform: on ? 'translateX(24px)' : undefined }} />
    </button>
  )
}

function Radio({ on, onClick, accent, label, dim }: { on: boolean; onClick: () => void; accent: string; label: string; dim?: boolean }) {
  return (
    <button type="button" role="checkbox" aria-checked={on} aria-label={label} onClick={onClick} className="grid size-[22px] shrink-0 place-items-center rounded-full border-[1.5px] transition-all duration-200 hover:scale-110 active:scale-90" style={{ borderColor: accent, background: on ? accent : 'transparent', opacity: dim ? 0.4 : 1 }}>
      {on && <Check className="check-pop size-3.5 text-white" strokeWidth={3} />}
    </button>
  )
}

function SmallSwitch({ on, onChange, accent, label }: { on: boolean; onChange: (v: boolean) => void; accent: string; label: string }) {
  return (
    <button type="button" role="switch" aria-checked={on} aria-label={label} onClick={() => onChange(!on)} className="relative h-[30px] w-[58px] shrink-0 rounded-full transition-colors duration-300 active:scale-95" style={{ background: on ? accent : '#d9d9de' }}>
      <span className="absolute top-[3px] left-[3px] size-6 rounded-full bg-white shadow transition-transform duration-300 ease-[cubic-bezier(0.34,1.56,0.64,1)]" style={{ transform: on ? 'translateX(28px)' : undefined }} />
    </button>
  )
}

function SquarePlusIcon() {
  return <span className="grid size-5 place-items-center rounded-md border border-gray-500 text-gray-700"><Plus className="size-3.5" /></span>
}

type Logo = { path?: string; bg: string; fg?: string; custom?: 'slack' | 'chatgpt' | 'instagram' }
const LOGOS: Record<string, Logo> = {
  whatsapp: { path: siWhatsapp.path, bg: '#25D366', fg: '#fff' },
  telegram: { path: siTelegram.path, bg: '#26A5E4', fg: '#fff' },
  messenger: { path: siMessenger.path, bg: '#0866FF', fg: '#fff' },
  discord: { path: siDiscord.path, bg: '#5865F2', fg: '#fff' },
  instagram: { path: siInstagram.path, bg: 'linear-gradient(45deg,#feda75,#fa7e1e 25%,#d62976 50%,#962fbf 75%,#4f5bd5)', fg: '#fff' },
  youtube: { path: siYoutube.path, bg: '#FF0000', fg: '#fff' },
  x: { path: siX.path, bg: '#000', fg: '#fff' },
  facebook: { path: siFacebook.path, bg: '#0866FF', fg: '#fff' },
  reddit: { path: siReddit.path, bg: '#FF4500', fg: '#fff' },
  gemini: { path: siGooglegemini.path, bg: '#fff', fg: '#8E75B2' },
  calendar: { path: siGooglecalendar.path, bg: '#fff', fg: '#4285F4' },
  gmail: { path: siGmail.path, bg: '#fff', fg: '#EA4335' },
  translate: { path: siGoogletranslate.path, bg: '#fff', fg: '#4285F4' },
  player: { path: siYoutubemusic.path, bg: '#FF0000', fg: '#fff' },
  slack: { bg: '#fff', custom: 'slack' },
  chatgpt: { bg: '#10a37f', custom: 'chatgpt' },
}

function AppLogo({ id, size }: { id: string; size: number }) {
  const l = LOGOS[id]
  if (!l) return null
  const inner = Math.round(size * 0.62)
  return (
    <span className="grid shrink-0 place-items-center overflow-hidden" style={{ width: size, height: size, borderRadius: Math.round(size * 0.28), background: l.bg, boxShadow: l.bg === '#fff' ? 'inset 0 0 0 1px rgba(0,0,0,0.12)' : undefined }} aria-hidden>
      {l.path && (
        <svg width={inner} height={inner} viewBox="0 0 24 24" fill={l.fg}>
          <path d={l.path} />
        </svg>
      )}
      {l.custom === 'slack' && (
        <svg width={inner} height={inner} viewBox="0 0 24 24">
          <path fill="#36C5F0" d="M5.04 15.16a2.53 2.53 0 1 1-2.52-2.52h2.52zM6.31 15.16a2.53 2.53 0 0 1 5.06 0v6.32a2.53 2.53 0 1 1-5.06 0z" />
          <path fill="#2EB67D" d="M8.84 5.04a2.53 2.53 0 1 1 2.53-2.52v2.52zM8.84 6.31a2.53 2.53 0 0 1 0 5.06H2.52a2.53 2.53 0 1 1 0-5.06z" />
          <path fill="#ECB22E" d="M18.96 8.84a2.53 2.53 0 1 1 2.52 2.53h-2.52zM17.69 8.84a2.53 2.53 0 0 1-5.06 0V2.52a2.53 2.53 0 1 1 5.06 0z" />
          <path fill="#E01E5A" d="M15.16 18.96a2.53 2.53 0 1 1-2.53 2.52v-2.52zM15.16 17.69a2.53 2.53 0 0 1 0-5.06h6.32a2.53 2.53 0 1 1 0 5.06z" />
        </svg>
      )}
      {l.custom === 'chatgpt' && (
        <svg width={inner} height={inner} viewBox="0 0 24 24" fill="none" stroke="#fff" strokeWidth="1.6" strokeLinejoin="round">
          {[0, 60, 120].map((r) => (
            <path key={r} transform={`rotate(${r} 12 12)`} d="M12 3.2c2 0 3.2 1.4 3.2 3.2v3.6L12 12 8.8 10V6.4C8.8 4.6 10 3.2 12 3.2z" opacity="0" />
          ))}
          {[0, 60, 120, 180, 240, 300].map((r) => (
            <path key={r} transform={`rotate(${r} 12 12)`} d="M12 12V5.6a3.2 3.2 0 0 1 5.6-2" opacity="0.95" />
          ))}
        </svg>
      )}
    </span>
  )
}

function BingLogo({ size = 18 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="#00809D" aria-hidden className="shrink-0">
      <path d="M5 3v16.5l4.6 2.5 8.9-5.1v-4.2l-6.1-2.2 1.8 4.4-4.2 2.4V5.2L5 3z" />
    </svg>
  )
}

function ResizeHandle({ side, onStart }: { side: 'left' | 'right'; onStart: (e: React.PointerEvent) => void }) {
  return (
    <div role="separator" aria-orientation="vertical" aria-label="Resize panel" onPointerDown={onStart} className={`group/h absolute inset-y-0 z-20 w-3 cursor-col-resize touch-none ${side === 'right' ? 'right-0' : 'left-0'}`}>
      <span className={`absolute inset-y-0 w-[3px] rounded-full bg-transparent transition-colors group-hover/h:bg-gray-400/60 group-active/h:bg-gray-500 ${side === 'right' ? 'right-0.5' : 'left-0.5'}`} />
    </div>
  )
}

function EngineFrame({ query }: { query: string }) {
  return (
    <div role="status" aria-busy="true" aria-label={`Results for ${query} will appear here`} className="anim-pop">
      <div className="relative h-[calc(100vh-260px)] min-h-[420px] overflow-hidden rounded-2xl border border-dashed border-gray-300 bg-gray-50">
        <div className="flex items-center gap-2 border-b border-gray-200 bg-white px-4 py-3">
          <span className="size-3 rounded-full bg-gray-200" /><span className="size-3 rounded-full bg-gray-200" /><span className="size-3 rounded-full bg-gray-200" />
          <span className="skeleton ml-3 h-6 flex-1 rounded-full" />
        </div>
        <div className="space-y-7 p-6">
          {[0, 1, 2, 3].map((i) => (
            <div key={i} className="space-y-2.5">
              <span className="skeleton block h-3 w-1/4 rounded" />
              <span className="skeleton block h-5 w-3/5 rounded" />
              <span className="skeleton block h-3 w-full rounded" />
              <span className="skeleton block h-3 w-4/5 rounded" />
            </div>
          ))}
        </div>
        <div className="pointer-events-none absolute inset-x-0 bottom-4 text-center text-sm text-gray-400">Browser engine area reserved for “{query}”</div>
      </div>
    </div>
  )
}
