namespace SearchDesk
{
    internal static class Design
    {
        public const string Css = """
*, *::before, *::after {
      box-sizing: border-box;
      margin: 0;
      padding: 0;
    }

    :root {
      --bg-chrome: #ffffff;
      --bg-omnibox: #f1f3f5;
      --bg-omnibox-hover: #e9ecef;
      --bg-viewport: #ffffff;
      --border-subtle: #e5e7eb;
      --border-active-tab: #6366f1;
      --text-primary: #111827;
      --text-secondary: #4b5563;
      --text-muted: #6b7280;
      --hover-bg: #f3f4f6;
      --search-pill-bg: #e59b4c;
      --avatar-teal: #0f766e;
      --brand-yellow: #facc15;
    }

    html, body {
      width: 100%;
      min-height: 640px;
      background-color: var(--bg-chrome);
      font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
      color: var(--text-primary);
      -webkit-font-smoothing: antialiased;
    }

    .browser-shell {
      width: 100%;
      min-height: 640px;
      display: flex;
      flex-direction: column;
      background-color: var(--bg-chrome);
      user-select: none;
    }

    /* Row 1: Top Tab Bar */
    .tab-bar {
      height: 38px;
      padding: 4px 10px 0 10px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      background-color: var(--bg-chrome);
    }

    .tab-strip {
      display: flex;
      align-items: center;
      gap: 4px;
      flex: 1;
      min-width: 0;
      overflow: hidden;
    }

    .tab {
      height: 30px;
      padding: 0 12px;
      border-radius: 9px;
      display: inline-flex;
      align-items: center;
      gap: 8px;
      font-size: 12.5px;
      font-weight: 400;
      color: var(--text-primary);
      cursor: pointer;
      border: 1.5px solid transparent;
      background: transparent;
      white-space: nowrap;
      position: relative;
      transition: background-color 130ms ease, border-color 130ms ease, transform 90ms ease;
    }

    .tab.wide {
      min-width: 120px;
      max-width: 180px;
    }

    .tab:not(.active):hover {
      background-color: var(--hover-bg);
    }

    .tab.active {
      background-color: #ffffff;
      border-color: var(--border-active-tab);
      font-weight: 500;
    }

    .tab-close {
      width: 16px;
      height: 16px;
      border: none;
      background: transparent;
      border-radius: 4px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-muted);
      cursor: pointer;
      margin-left: 2px;
      opacity: 0;
      transition: opacity 120ms ease, background-color 120ms ease, color 120ms ease;
    }

    .tab:hover .tab-close,
    .tab.active .tab-close {
      opacity: 1;
    }

    .tab-close:hover {
      background-color: #e5e7eb;
      color: var(--text-primary);
    }

    .tab-close svg {
      width: 11px;
      height: 11px;
      stroke: currentColor;
      stroke-width: 2;
      fill: none;
    }

    .tab-divider {
      width: 1px;
      height: 16px;
      background-color: var(--border-subtle);
      margin: 0 2px;
      flex-shrink: 0;
    }

    .neo-badge {
      width: 16px;
      height: 16px;
      border-radius: 4px;
      background-color: var(--brand-yellow);
      color: #111827;
      font-size: 10px;
      font-weight: 700;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      line-height: 1;
    }

    .tab-icon-svg {
      width: 15px;
      height: 15px;
      stroke: var(--text-secondary);
      stroke-width: 1.75;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
      flex-shrink: 0;
    }

    .new-tab-btn {
      width: 28px;
      height: 28px;
      border: none;
      background: transparent;
      border-radius: 8px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-primary);
      cursor: pointer;
      margin-left: 2px;
      flex-shrink: 0;
      transition: background-color 130ms ease, transform 90ms ease;
    }

    .new-tab-btn:hover {
      background-color: var(--hover-bg);
    }

    .new-tab-btn:active {
      transform: scale(0.93);
    }

    .new-tab-btn svg {
      width: 15px;
      height: 15px;
      stroke: currentColor;
      stroke-width: 1.85;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
    }

    .window-controls {
      display: flex;
      align-items: center;
      gap: 4px;
      flex-shrink: 0;
    }

    .win-btn {
      width: 30px;
      height: 28px;
      border: none;
      background: transparent;
      border-radius: 7px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-primary);
      cursor: pointer;
      transition: background-color 130ms ease, color 130ms ease, transform 90ms ease;
    }

    .win-btn:hover {
      background-color: var(--hover-bg);
    }

    .win-btn:active {
      transform: scale(0.92);
    }

    .win-btn.is-active {
      background-color: #eef2ff;
      color: #4f46e5;
    }

    .win-btn.close:hover {
      background-color: #fee2e2;
      color: #dc2626;
    }

    .win-btn svg {
      width: 14px;
      height: 14px;
      stroke: currentColor;
      stroke-width: 1.75;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
    }

    /* Row 2: Navigation & Omnibox Bar */
    .nav-bar {
      min-height: 44px;
      padding: 0 12px;
      display: flex;
      align-items: center;
      gap: 10px;
      background-color: var(--bg-chrome);
    }

    .nav-left {
      display: flex;
      align-items: center;
      gap: 4px;
      flex-shrink: 0;
    }

    .icon-btn {
      width: 30px;
      height: 30px;
      border: none;
      background: transparent;
      border-radius: 8px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-primary);
      cursor: pointer;
      transition: background-color 130ms ease, color 130ms ease, transform 90ms ease;
    }

    .icon-btn:hover:not(:disabled) {
      background-color: var(--hover-bg);
    }

    .icon-btn:active:not(:disabled) {
      transform: scale(0.92);
    }

    .icon-btn.is-active {
      background-color: #eef2ff;
      color: #4f46e5;
    }

    .icon-btn:disabled {
      color: #9ca3af;
      cursor: default;
    }

    .icon-btn svg {
      width: 16px;
      height: 16px;
      stroke: currentColor;
      stroke-width: 1.75;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
    }

    .icon-btn.spinning svg {
      animation: spin 520ms linear;
    }

    @keyframes spin {
      from { transform: rotate(0deg); }
      to { transform: rotate(360deg); }
    }

    .omnibox {
      flex: 1;
      min-width: 160px;
      height: 32px;
      padding: 0 10px 0 14px;
      background-color: var(--bg-omnibox);
      border-radius: 9999px;
      border: 1.5px solid transparent;
      display: grid;
      grid-template-columns: 1fr auto 1fr;
      align-items: center;
      gap: 8px;
      transition: background-color 150ms ease, border-color 150ms ease, box-shadow 150ms ease;
    }

    .omnibox:hover {
      background-color: var(--bg-omnibox-hover);
    }

    .omnibox:focus-within {
      background-color: #ffffff;
      border-color: var(--border-active-tab);
      box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.12);
    }

    .omnibox-center {
      grid-column: 2;
      display: inline-flex;
      align-items: center;
      gap: 8px;
      justify-self: center;
      min-width: 0;
    }

    .omnibox-input {
      border: none;
      outline: none;
      background: transparent;
      font-family: inherit;
      font-size: 13px;
      font-weight: 400;
      color: var(--text-primary);
      width: 110px;
      text-align: center;
      transition: width 160ms ease;
    }

    .omnibox:focus-within .omnibox-input {
      width: 220px;
      text-align: left;
    }

    .omnibox-right {
      grid-column: 3;
      justify-self: end;
      display: flex;
      align-items: center;
      gap: 4px;
    }

    .omnibox-icon-btn {
      width: 24px;
      height: 24px;
      border: none;
      background: transparent;
      border-radius: 9999px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-secondary);
      cursor: pointer;
      transition: background-color 130ms ease, color 130ms ease, transform 90ms ease;
    }

    .omnibox-icon-btn:hover {
      background-color: rgba(0, 0, 0, 0.06);
      color: var(--text-primary);
    }

    .omnibox-icon-btn:active {
      transform: scale(0.9);
    }

    .omnibox-icon-btn.shield-active svg path {
      fill: #0f766e;
    }

    .omnibox-icon-btn svg {
      width: 14px;
      height: 14px;
      stroke: currentColor;
      stroke-width: 1.8;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
    }

    .nav-right {
      display: flex;
      align-items: center;
      gap: 6px;
      flex-shrink: 0;
    }

    .menu-boxed-btn {
      width: 28px;
      height: 28px;
      border: 1px solid transparent;
      background: transparent;
      border-radius: 8px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-primary);
      cursor: pointer;
      transition: background-color 160ms cubic-bezier(0.22, 1, 0.36, 1), border-color 160ms ease, color 160ms ease, transform 110ms ease;
    }

    .menu-boxed-btn:hover {
      background-color: var(--hover-bg);
    }

    .menu-boxed-btn.is-active {
      background-color: #eef2ff;
      border-color: rgba(99, 102, 241, 0.28);
      color: #4f46e5;
    }

    .menu-boxed-btn:active {
      transform: scale(0.92);
    }

    .vpn-btn {
      height: 26px;
      padding: 0 7px;
      border: 1px solid transparent;
      background: transparent;
      border-radius: 7px;
      display: inline-flex;
      align-items: center;
      gap: 3px;
      font-family: inherit;
      font-size: 12px;
      font-weight: 600;
      color: var(--text-primary);
      cursor: pointer;
      transition: background-color 130ms ease, color 130ms ease, border-color 130ms ease, transform 90ms ease;
    }

    .vpn-btn:hover {
      background-color: var(--hover-bg);
    }

    .vpn-btn:active {
      transform: scale(0.94);
    }

    .vpn-btn.vpn-connected {
      background-color: #ecfdf5;
      border-color: #a7f3d0;
      color: #047857;
    }

    .chat-btn {
      height: 28px;
      padding: 0 11px 0 9px;
      border: 1px solid rgba(99, 102, 241, 0.18);
      background: linear-gradient(135deg, #ffffff 0%, #f3f4ff 100%);
      border-radius: 9999px;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-family: inherit;
      font-size: 12.5px;
      font-weight: 600;
      letter-spacing: -0.01em;
      color: #1f2937;
      cursor: pointer;
      box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04), inset 0 1px 0 rgba(255, 255, 255, 0.8);
      transition: background 220ms cubic-bezier(0.22, 1, 0.36, 1),
                  border-color 220ms cubic-bezier(0.22, 1, 0.36, 1),
                  color 220ms cubic-bezier(0.22, 1, 0.36, 1),
                  box-shadow 220ms cubic-bezier(0.22, 1, 0.36, 1),
                  transform 160ms cubic-bezier(0.22, 1, 0.36, 1);
    }

    .chat-btn:hover {
      background: linear-gradient(135deg, #f5f7ff 0%, #e0e7ff 100%);
      border-color: rgba(99, 102, 241, 0.36);
      color: #312e81;
      box-shadow: 0 3px 10px rgba(99, 102, 241, 0.16), inset 0 1px 0 rgba(255, 255, 255, 0.9);
      transform: translateY(-0.5px);
    }

    .chat-btn:active {
      transform: scale(0.96);
    }

    .chat-btn.is-active {
      background: linear-gradient(135deg, #4f46e5 0%, #6366f1 100%);
      border-color: #4f46e5;
      color: #ffffff;
      box-shadow: 0 3px 12px rgba(79, 70, 229, 0.28);
    }

    .chat-btn.is-active .chat-icon-badge {
      color: #fde047;
      transform: rotate(12deg) scale(1.06);
    }

    .chat-icon-badge {
      width: 15px;
      height: 15px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: #6366f1;
      flex-shrink: 0;
      transition: color 220ms ease, transform 220ms cubic-bezier(0.22, 1, 0.36, 1);
    }

    .chat-thread {
      display: flex;
      flex-direction: column;
      gap: 10px;
    }

    .chat-msg {
      max-width: 88%;
      padding: 8px 11px;
      border-radius: 11px;
      font-size: 12.5px;
      line-height: 1.45;
      word-break: break-word;
    }

    .chat-msg.bot {
      align-self: flex-start;
      background: #f3f4f6;
      color: var(--text-primary);
      border-bottom-left-radius: 4px;
    }

    .chat-msg.user {
      align-self: flex-end;
      background: #4f46e5;
      color: #ffffff;
      border-bottom-right-radius: 4px;
    }

    .chat-chips {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
      margin-top: 2px;
    }

    .chat-chip {
      border: 1px solid var(--border-subtle);
      background: #ffffff;
      border-radius: 9999px;
      padding: 4px 9px;
      font-family: inherit;
      font-size: 11px;
      color: var(--text-secondary);
      cursor: pointer;
    }

    .chat-chip:hover {
      background: var(--hover-bg);
      color: var(--text-primary);
    }

    .chat-composer {
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .chat-composer input {
      flex: 1;
      height: 32px;
      padding: 0 10px;
      border: 1px solid var(--border-subtle);
      border-radius: 8px;
      font-family: inherit;
      font-size: 12.5px;
      outline: none;
    }

    .chat-composer input:focus {
      border-color: var(--border-active-tab);
    }

    .chat-send-btn {
      height: 32px;
      padding: 0 11px;
      border: none;
      border-radius: 8px;
      background: #111827;
      color: #ffffff;
      font-family: inherit;
      font-size: 12px;
      font-weight: 500;
      cursor: pointer;
    }

    .chat-send-btn:hover {
      background: #1f2937;
    }

    /* Row 3: Search / Bookmarks Strip */
    .sub-bar {
      height: 34px;
      padding: 0 12px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      background-color: var(--bg-chrome);
    }

    .sub-bar-left {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .search-badge-btn {
      height: 22px;
      padding: 0 8px;
      border: none;
      border-radius: 6px;
      background-color: var(--search-pill-bg);
      color: #ffffff;
      font-family: inherit;
      font-size: 11.5px;
      font-weight: 500;
      cursor: pointer;
      transition: filter 130ms ease, transform 90ms ease;
    }

    .search-badge-btn:hover {
      filter: brightness(0.95);
    }

    .search-badge-btn:active {
      transform: scale(0.94);
    }

    .sub-bar-right {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .bookmarks-btn {
      height: 26px;
      padding: 0 8px;
      border: none;
      background: transparent;
      border-radius: 7px;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-family: inherit;
      font-size: 12px;
      font-weight: 400;
      color: var(--text-primary);
      cursor: pointer;
      transition: background-color 130ms ease, transform 90ms ease;
    }

    .bookmarks-btn:hover,
    .bookmarks-btn.is-active {
      background-color: var(--hover-bg);
    }

    .bookmarks-btn:active {
      transform: scale(0.96);
    }

    .bookmarks-btn svg {
      width: 14px;
      height: 14px;
      stroke: currentColor;
      stroke-width: 1.75;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
    }

    /* Workspace Body: Left Sidebar + Clean Empty Browser Frame */
    .workspace-body {
      flex: 1;
      display: flex;
      min-height: 0;
      background-color: var(--bg-chrome);
      padding-right: 10px;
      padding-bottom: 10px;
      position: relative;
    }

    .browser-shell.is-maximized .workspace-body {
      padding-right: 0;
      padding-bottom: 0;
    }

    .browser-shell.is-maximized .viewport-frame {
      border-radius: 0;
      border-right: none;
      border-bottom: none;
    }

    /* Left Sidebar */
    .sidebar {
      width: 48px;
      padding: 12px 0 14px 0;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: space-between;
      flex-shrink: 0;
      background-color: var(--bg-chrome);
      transition: width 160ms ease, opacity 160ms ease;
    }

    .sidebar.collapsed {
      width: 0;
      padding: 0;
      overflow: hidden;
      opacity: 0;
    }

    .sidebar-top {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 12px;
    }

    .sidebar-avatar {
      width: 24px;
      height: 24px;
      border-radius: 9999px;
      border: 2px solid transparent;
      background-color: var(--avatar-teal);
      color: #ffffff;
      font-family: inherit;
      font-size: 12px;
      font-weight: 600;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      cursor: pointer;
      transition: transform 90ms ease, box-shadow 130ms ease;
    }

    .sidebar-avatar:hover {
      box-shadow: 0 0 0 3px rgba(15, 118, 110, 0.16);
    }

    .sidebar-avatar:active {
      transform: scale(0.92);
    }

    .sidebar-btn {
      width: 32px;
      height: 32px;
      border: none;
      background: transparent;
      border-radius: 8px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-primary);
      cursor: pointer;
      position: relative;
      transition: background-color 130ms ease, color 130ms ease, transform 90ms ease;
    }

    .sidebar-btn:hover {
      background-color: var(--hover-bg);
    }

    .sidebar-btn:active {
      transform: scale(0.92);
    }

    .sidebar-btn.is-active {
      background-color: #eef2ff;
      color: #4f46e5;
    }

    .sidebar-btn svg {
      width: 17px;
      height: 17px;
      stroke: currentColor;
      stroke-width: 1.75;
      stroke-linecap: round;
      stroke-linejoin: round;
      fill: none;
    }

    .notif-dot {
      position: absolute;
      top: 6px;
      right: 6px;
      width: 6px;
      height: 6px;
      border-radius: 9999px;
      background-color: #ef4444;
      border: 1px solid #ffffff;
      transition: opacity 150ms ease, transform 150ms ease;
    }

    .notif-dot.hidden {
      opacity: 0;
      transform: scale(0);
    }

    .sidebar-divider {
      width: 24px;
      height: 1px;
      background-color: var(--border-subtle);
      margin: 2px 0;
    }

    .sidebar-bottom {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 10px;
    }

    /* Clean Empty Content Frame (no middle content per request) */
    .viewport-frame {
      flex: 1;
      border: 1px solid var(--border-subtle);
      border-radius: 14px;
      background-color: var(--bg-viewport);
      box-shadow: 0 1px 4px rgba(15, 23, 42, 0.03);
      transition: border-radius 160ms ease;
      min-width: 0;
    }

    /* Docked Slide-Out Side Panel (Opera-style from video) */
    .side-panel {
      width: 0;
      opacity: 0;
      overflow: hidden;
      flex-shrink: 0;
      display: flex;
      flex-direction: column;
      background-color: #ffffff;
      border: 0 solid var(--border-subtle);
      border-radius: 14px;
      margin-right: 0;
      box-shadow: 0 4px 16px rgba(15, 23, 42, 0.05);
      transition: width 190ms cubic-bezier(0.2, 0.8, 0.2, 1), opacity 150ms ease, margin-right 190ms ease;
    }

    .side-panel.open {
      width: 316px;
      opacity: 1;
      border-width: 1px;
      margin-right: 10px;
    }

    .side-panel-header {
      height: 46px;
      padding: 0 12px 0 14px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      border-bottom: 1px solid var(--border-subtle);
      flex-shrink: 0;
    }

    .side-panel-title {
      font-size: 13.5px;
      font-weight: 600;
      color: var(--text-primary);
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .side-panel-actions {
      display: flex;
      align-items: center;
      gap: 6px;
      flex-shrink: 0;
    }

    .panel-action-btn {
      height: 26px;
      padding: 0 9px;
      border: 1px solid var(--border-subtle);
      background: #ffffff;
      border-radius: 7px;
      font-family: inherit;
      font-size: 11.5px;
      font-weight: 500;
      color: var(--text-primary);
      cursor: pointer;
      white-space: nowrap;
    }

    .panel-action-btn:hover {
      background-color: var(--hover-bg);
    }

    .panel-close-btn {
      width: 26px;
      height: 26px;
      border: none;
      background: transparent;
      border-radius: 7px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      color: var(--text-secondary);
      cursor: pointer;
    }

    .panel-close-btn:hover {
      background-color: var(--hover-bg);
      color: var(--text-primary);
    }

    .panel-close-btn svg {
      width: 14px;
      height: 14px;
      stroke: currentColor;
      stroke-width: 2;
      fill: none;
    }

    .side-panel-body {
      flex: 1;
      overflow-y: auto;
      padding: 12px 14px;
      display: flex;
      flex-direction: column;
      gap: 14px;
    }

    .side-panel-footer {
      padding: 10px 14px;
      border-top: 1px solid var(--border-subtle);
      flex-shrink: 0;
    }

    .panel-footer-btn {
      width: 100%;
      height: 32px;
      border: 1px solid var(--border-subtle);
      background: #f9fafb;
      border-radius: 8px;
      font-family: inherit;
      font-size: 12px;
      font-weight: 500;
      color: var(--text-primary);
      cursor: pointer;
    }

    .panel-footer-btn:hover {
      background: var(--hover-bg);
    }

    /* Sidebar Setup Sections */
    .setup-section-title {
      font-size: 12px;
      font-weight: 600;
      color: var(--text-primary);
      margin-bottom: 6px;
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .setup-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 5px 4px;
      border-radius: 7px;
      cursor: pointer;
      transition: background-color 120ms ease;
    }

    .setup-row:hover {
      background-color: var(--hover-bg);
    }

    .setup-row-left {
      display: flex;
      align-items: center;
      gap: 9px;
      font-size: 12.5px;
      color: var(--text-primary);
      min-width: 0;
    }

    .setup-icon-dot {
      width: 18px;
      height: 18px;
      border-radius: 5px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      font-size: 10px;
      font-weight: 700;
      color: #ffffff;
      flex-shrink: 0;
    }

    .setup-check {
      width: 17px;
      height: 17px;
      border-radius: 9999px;
      border: 1.5px solid #cbd5e1;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      transition: background-color 130ms ease, border-color 130ms ease;
    }

    .setup-check.checked {
      background-color: #6366f1;
      border-color: #6366f1;
    }

    .setup-check svg {
      width: 10px;
      height: 10px;
      stroke: #ffffff;
      stroke-width: 2.5;
      fill: none;
      opacity: 0;
    }

    .setup-check.checked svg {
      opacity: 1;
    }

    .setup-switch {
      width: 32px;
      height: 18px;
      border-radius: 9999px;
      background-color: #cbd5e1;
      position: relative;
      border: none;
      cursor: pointer;
      flex-shrink: 0;
      transition: background-color 150ms ease;
    }

    .setup-switch::after {
      content: '';
      position: absolute;
      top: 2px;
      left: 2px;
      width: 14px;
      height: 14px;
      border-radius: 9999px;
      background: #ffffff;
      box-shadow: 0 1px 2px rgba(0, 0, 0, 0.2);
      transition: transform 150ms ease;
    }

    .setup-switch.on {
      background-color: #6366f1;
    }

    .setup-switch.on::after {
      transform: translateX(14px);
    }

    /* History & List Panel Styles */
    .panel-search-row {
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .panel-search-input {
      flex: 1;
      height: 32px;
      padding: 0 10px;
      border: 1px solid var(--border-subtle);
      border-radius: 8px;
      font-family: inherit;
      font-size: 12.5px;
      outline: none;
    }

    .panel-search-input:focus {
      border-color: var(--border-active-tab);
    }

    .history-group-title {
      font-size: 11.5px;
      font-weight: 600;
      color: var(--text-muted);
      margin-bottom: 4px;
    }

    .history-item {
      width: 100%;
      border: none;
      background: transparent;
      border-radius: 8px;
      padding: 6px 8px;
      display: flex;
      align-items: center;
      gap: 8px;
      text-align: left;
      font-family: inherit;
      cursor: pointer;
    }

    .history-item:hover {
      background-color: var(--hover-bg);
    }

    .history-time {
      font-size: 11px;
      color: var(--text-muted);
      flex-shrink: 0;
      width: 52px;
    }

    .history-text {
      font-size: 12.5px;
      color: var(--text-primary);
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
      flex: 1;
    }

    .sidebar-rail-group {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
    }

    .sidebar-rail-icon {
      width: 18px;
      height: 18px;
      border-radius: 5px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      font-size: 10px;
      font-weight: 700;
      color: #ffffff;
    }

    /* Right-Docked Easy Setup Panel (Images 01-03) */
    .easy-setup-panel {
      width: 0;
      opacity: 0;
      overflow: hidden;
      flex-shrink: 0;
      display: flex;
      flex-direction: column;
      background-color: #ffffff;
      border: 0 solid var(--border-subtle);
      border-radius: 14px;
      margin-left: 0;
      box-shadow: 0 8px 24px rgba(15, 23, 42, 0.08);
      transition: width 210ms cubic-bezier(0.22, 1, 0.36, 1), opacity 160ms ease, margin-left 210ms cubic-bezier(0.22, 1, 0.36, 1);
    }

    .easy-setup-panel.open {
      width: 318px;
      opacity: 1;
      border-width: 1px;
      margin-left: 10px;
    }

    .easy-setup-scroll {
      flex: 1;
      overflow-y: auto;
      padding: 12px 14px 16px;
      display: flex;
      flex-direction: column;
      gap: 14px;
    }

    .easy-section {
      display: flex;
      flex-direction: column;
      gap: 8px;
      padding-bottom: 14px;
      border-bottom: 1px solid var(--border-subtle);
    }

    .easy-section:last-child {
      border-bottom: none;
      padding-bottom: 4px;
    }

    .easy-section-heading {
      font-size: 13px;
      font-weight: 600;
      color: var(--text-primary);
      letter-spacing: -0.01em;
    }

    .easy-cards-row {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 8px;
    }

    .easy-theme-card {
      position: relative;
      height: 108px;
      border-radius: 10px;
      border: 2px solid transparent;
      overflow: hidden;
      cursor: pointer;
      padding: 0;
      background: #0f172a;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      text-align: left;
      transition: transform 120ms ease, border-color 140ms ease, box-shadow 140ms ease;
    }

    .easy-theme-card:hover {
      transform: translateY(-1px);
    }

    .easy-theme-card.selected {
      border-color: #4f46e5;
      box-shadow: 0 0 0 1px #4f46e5;
    }

    .easy-theme-icons {
      display: flex;
      align-items: center;
      gap: 5px;
      padding: 7px 7px 0;
      font-size: 10px;
      color: rgba(255, 255, 255, 0.9);
    }

    .easy-theme-label {
      margin: 4px;
      padding: 5px 7px;
      border-radius: 6px;
      background: #ffffff;
      color: #111827;
      font-family: inherit;
      font-size: 11px;
      font-weight: 500;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .easy-primary-pill {
      align-self: center;
      height: 30px;
      padding: 0 18px;
      border: none;
      border-radius: 9999px;
      background: #4f46e5;
      color: #ffffff;
      font-family: inherit;
      font-size: 12px;
      font-weight: 500;
      cursor: pointer;
      transition: background-color 140ms ease, transform 90ms ease;
    }

    .easy-primary-pill:hover {
      background: #4338ca;
    }

    .easy-primary-pill:active {
      transform: scale(0.96);
    }

    .easy-wall-card {
      height: 54px;
      border-radius: 8px;
      border: 2px solid transparent;
      overflow: hidden;
      cursor: pointer;
      position: relative;
      padding: 0;
      background: #0f172a;
      transition: border-color 140ms ease, transform 120ms ease;
    }

    .easy-wall-card.selected {
      border-color: #4f46e5;
    }

    .easy-wall-card span {
      position: absolute;
      inset: auto 0 4px 0;
      text-align: center;
      font-size: 10.5px;
      font-weight: 600;
      color: #ffffff;
      text-shadow: 0 1px 3px rgba(0, 0, 0, 0.7);
    }

    .easy-btn-pair {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 8px;
    }

    .easy-soft-pill {
      height: 28px;
      padding: 0 10px;
      border: none;
      border-radius: 9999px;
      background: #e5e7eb;
      color: #1f2937;
      font-family: inherit;
      font-size: 11.5px;
      font-weight: 500;
      cursor: pointer;
      white-space: nowrap;
      transition: background-color 130ms ease, transform 90ms ease;
    }

    .easy-soft-pill:hover {
      background: #d1d5db;
    }

    .easy-soft-pill:active {
      transform: scale(0.97);
    }

    .easy-toggle-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
      padding: 2px 0;
      cursor: pointer;
    }

    .easy-toggle-label {
      font-size: 12.5px;
      color: var(--text-primary);
      line-height: 1.35;
    }

    .easy-helper-text {
      font-size: 11.5px;
      color: var(--text-muted);
      line-height: 1.4;
    }

    .easy-slider-wrap {
      padding: 6px 2px 2px;
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .easy-range {
      width: 100%;
      accent-color: #4f46e5;
      height: 4px;
      cursor: pointer;
    }

    .easy-full-settings-btn {
      width: 100%;
      padding: 8px 4px 2px;
      border: none;
      background: transparent;
      display: flex;
      align-items: center;
      gap: 8px;
      font-family: inherit;
      font-size: 12.5px;
      font-weight: 500;
      color: var(--text-primary);
      cursor: pointer;
      text-align: left;
    }

    .easy-full-settings-btn:hover {
      color: #4f46e5;
    }

    @media (max-width: 720px) {
      .side-panel.open {
        position: absolute;
        left: 48px;
        top: 0;
        bottom: 10px;
        z-index: 50;
        width: min(300px, calc(100vw - 64px));
      }
      .easy-setup-panel.open {
        position: absolute;
        right: 8px;
        top: 0;
        bottom: 10px;
        z-index: 50;
        width: min(300px, calc(100vw - 32px));
      }
    }

    /* Focus ring for keyboard accessibility */
    button:focus-visible {
      outline: 2px solid var(--border-active-tab);
      outline-offset: 1px;
    }

    /* Lightweight Anchored Popover */
    .chrome-popover {
      position: fixed;
      z-index: 1000;
      min-width: 220px;
      max-width: 280px;
      background: #ffffff;
      border: 1px solid var(--border-subtle);
      border-radius: 12px;
      box-shadow: 0 10px 28px rgba(15, 23, 42, 0.12), 0 2px 6px rgba(15, 23, 42, 0.05);
      padding: 8px;
      font-size: 12.5px;
      color: var(--text-primary);
      display: none;
      animation: popIn 120ms ease-out;
    }

    .chrome-popover.open {
      display: block;
    }

    @keyframes popIn {
      from { opacity: 0; transform: translateY(-4px) scale(0.98); }
      to { opacity: 1; transform: translateY(0) scale(1); }
    }

    .popover-header {
      padding: 4px 8px 6px 8px;
      font-size: 11px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: var(--text-muted);
      border-bottom: 1px solid var(--border-subtle);
      margin-bottom: 4px;
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .popover-item {
      width: 100%;
      border: none;
      background: transparent;
      border-radius: 7px;
      padding: 7px 8px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      font-family: inherit;
      font-size: 12.5px;
      color: var(--text-primary);
      cursor: pointer;
      text-align: left;
    }

    .popover-item:hover {
      background-color: var(--hover-bg);
    }

    .popover-pill {
      font-size: 10.5px;
      font-weight: 600;
      padding: 2px 7px;
      border-radius: 9999px;
      background: #f3f4f6;
      color: var(--text-secondary);
    }

    .popover-pill.on {
      background: #ecfdf5;
      color: #047857;
    }

    .popover-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 6px;
      padding: 4px 2px;
    }

    .popover-app-btn {
      border: 1px solid transparent;
      background: #f9fafb;
      border-radius: 8px;
      padding: 8px 4px;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 4px;
      font-family: inherit;
      font-size: 11px;
      color: var(--text-primary);
      cursor: pointer;
    }

    .popover-app-btn:hover {
      background: var(--hover-bg);
      border-color: var(--border-subtle);
    }

    /* Subtle Bottom Status Toast */
    .chrome-toast {
      position: fixed;
      bottom: 18px;
      right: 18px;
      z-index: 1001;
      background: #111827;
      color: #ffffff;
      font-size: 12px;
      font-weight: 500;
      padding: 7px 12px;
      border-radius: 8px;
      box-shadow: 0 6px 18px rgba(15, 23, 42, 0.18);
      opacity: 0;
      transform: translateY(6px);
      pointer-events: none;
      transition: opacity 150ms ease, transform 150ms ease;
    }

    .chrome-toast.show {
      opacity: 1;
      transform: translateY(0);
    }

    /* Responsive adjustments for smaller widths */
    .tab-strip {
      overflow-x: auto;
      scrollbar-width: none;
    }

    .tab-strip::-webkit-scrollbar {
      display: none;
    }

    @media (max-width: 900px) {
      .tab.wide {
        min-width: 96px;
      }

      .omnibox {
        grid-template-columns: auto 1fr auto;
      }

      .omnibox-center {
        grid-column: 1 / 3;
        justify-self: start;
      }

      .omnibox:focus-within .omnibox-input {
        width: 140px;
      }

      .chat-btn span {
        display: none;
      }
    }

    @media (max-width: 640px) {
      .nav-bar {
        flex-wrap: wrap;
        padding: 6px 10px;
        gap: 6px;
      }

      .omnibox {
        order: 3;
        flex: 1 1 100%;
      }

      .nav-right {
        margin-left: auto;
      }

      .window-controls .win-btn[title="Tab options"] {
        display: none;
      }
    }
""";
        public const string ChromeBody = """
<div class="browser-shell" id="browser-shell" style="height:100vh;min-height:0">
<div class="tab-bar" role="tablist" aria-label="Browser tabs">
      <div class="tab-strip" id="tab-strip">
        <button type="button" class="new-tab-btn" id="btn-new-tab" title="New tab" aria-label="New tab">
          <svg viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"></path></svg>
        </button>
      </div>

      <div class="window-controls" aria-label="Window controls">
        <button type="button" class="win-btn" id="btn-tab-options" title="Tab options" aria-label="Tab options">
          <svg viewBox="0 0 24 24">
            <rect x="3" y="4" width="18" height="16" rx="2"></rect>
            <path d="M9 4v16"></path>
            <path d="M4 4l16 16"></path>
          </svg>
        </button>
        <button type="button" class="win-btn" id="btn-minimize" title="Minimize" aria-label="Minimize">
          <svg viewBox="0 0 24 24"><path d="M5 12h14"></path></svg>
        </button>
        <button type="button" class="win-btn" id="btn-maximize" title="Maximize" aria-label="Maximize">
          <svg viewBox="0 0 24 24"><rect x="5" y="5" width="14" height="14" rx="2"></rect></svg>
        </button>
        <button type="button" class="win-btn close" id="btn-close-win" title="Close" aria-label="Close">
          <svg viewBox="0 0 24 24"><path d="M18 6L6 18M6 6l12 12"></path></svg>
        </button>
      </div>
    </div>
<header class="nav-bar" role="banner">
      <div class="nav-left">
        <button type="button" class="icon-btn is-active" id="btn-toggle-sidebar" title="Toggle sidebar" aria-label="Toggle sidebar" aria-pressed="true">
          <svg viewBox="0 0 24 24">
            <rect x="3" y="4" width="18" height="16" rx="3"></rect>
            <path d="M9 4v16"></path>
          </svg>
        </button>
        <button type="button" class="icon-btn" id="btn-back" title="Back" aria-label="Back" disabled="">
          <svg viewBox="0 0 24 24"><path d="M15 18l-6-6 6-6"></path></svg>
        </button>
        <button type="button" class="icon-btn" id="btn-forward" title="Forward" aria-label="Forward" disabled="">
          <svg viewBox="0 0 24 24"><path d="M9 18l6-6-6-6"></path></svg>
        </button>
        <button type="button" class="icon-btn" id="btn-refresh" title="Refresh" aria-label="Refresh">
          <svg viewBox="0 0 24 24">
            <path d="M21 12a9 9 0 1 1-2.64-6.36"></path>
            <polyline points="21 3 21 9 15 9"></polyline>
          </svg>
        </button>
      </div>

      <div class="omnibox">
        <div class="omnibox-center">
          <span class="neo-badge">n</span>
          <input type="text" class="omnibox-input" id="omnibox-input" value="Magic Page" aria-label="Search or enter address">
        </div>
        <div class="omnibox-right">
          <button type="button" class="omnibox-icon-btn" id="btn-omnibox-search" title="Search" aria-label="Search">
            <svg viewBox="0 0 24 24">
              <circle cx="11" cy="11" r="7"></circle>
              <path d="M21 21l-4.35-4.35"></path>
            </svg>
          </button>
          <button type="button" class="omnibox-icon-btn shield-active" id="btn-privacy-shield" title="Privacy Shield" aria-label="Privacy Shield" aria-pressed="true">
            <svg viewBox="0 0 24 24">
              <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" fill="#9ca3af" stroke="none"></path>
            </svg>
          </button>
        </div>
      </div>

      <div class="nav-right">
        <button type="button" class="icon-btn" id="btn-extensions" title="Extensions" aria-label="Extensions">
          <svg viewBox="0 0 24 24">
            <path d="M19.439 7.85c-.049.322.059.648.289.878l1.568 1.568c.47.47.706 1.087.706 1.704s-.235 1.233-.706 1.704l-1.611 1.611a.98.98 0 0 1-.837.276c-.47-.07-.802-.48-.968-.925a2.501 2.501 0 1 0-3.214 3.214c.446.166.855.497.925.968a.979.979 0 0 1-.276.837l-1.61 1.61a2.404 2.404 0 0 1-1.705.707 2.402 2.402 0 0 1-1.704-.706l-1.568-1.568a1.026 1.026 0 0 0-.877-.29c-.493.074-.84.504-1.02.968a2.5 2.5 0 1 1-3.237-3.237c.464-.18.894-.527.967-1.02a1.026 1.026 0 0 0-.289-.877l-1.568-1.568A2.402 2.402 0 0 1 1.998 12c0-.617.236-1.234.706-1.704L4.23 8.77c.24-.24.581-.353.917-.303.515.077.877.528 1.073 1.01a2.5 2.5 0 1 0 3.259-3.259c-.482-.196-.933-.558-1.01-1.073-.05-.336.062-.676.303-.917l1.525-1.525A2.402 2.402 0 0 1 12 1.998c.617 0 1.234.236 1.704.706l1.568 1.568c.23.23.556.338.877.29.493-.074.84-.504 1.02-.968a2.5 2.5 0 1 1 3.237 3.237c-.464.18-.894.527-.967 1.02Z"></path>
          </svg>
        </button>

        <span class="tab-divider" aria-hidden="true"></span>

        <button type="button" class="icon-btn" id="btn-video" title="Video" aria-label="Video">
          <svg viewBox="0 0 24 24">
            <rect x="2" y="6" width="14" height="12" rx="2"></rect>
            <polygon points="22 8 16 12 22 16 22 8"></polygon>
          </svg>
        </button>
        <button type="button" class="menu-boxed-btn" id="btn-menu" title="Easy setup" aria-label="Easy setup" aria-expanded="false">
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
            <line x1="4" y1="6" x2="20" y2="6"></line>
            <line x1="15" y1="4" x2="15" y2="8"></line>
            <line x1="4" y1="12" x2="20" y2="12"></line>
            <line x1="9" y1="10" x2="9" y2="14"></line>
            <line x1="4" y1="18" x2="20" y2="18"></line>
            <line x1="14" y1="16" x2="14" y2="20"></line>
          </svg>
        </button>
        <button type="button" class="vpn-btn" id="btn-vpn" title="VPN" aria-label="VPN" aria-pressed="false">
          <span>VPN</span>
          <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8">
            <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"></path>
          </svg>
        </button>
        <button type="button" class="chat-btn" id="btn-chat" title="AI Chat" aria-label="AI Chat" aria-pressed="false">
          <span class="chat-icon-badge" aria-hidden="true">
            <svg width="13" height="13" viewBox="0 0 24 24" fill="currentColor">
              <path d="M12 2L14.4 9.6L22 12L14.4 14.4L12 22L9.6 14.4L2 12L9.6 9.6L12 2Z"></path>
            </svg>
          </span>
          <span>AI Chat</span>
        </button>
      </div>
    </header>
<div class="sub-bar">
      <div class="sub-bar-left">
        <button type="button" class="search-badge-btn" id="btn-search-pill">Search</button>
        <button type="button" class="icon-btn" id="btn-apps" title="Apps" aria-label="Apps">
          <svg viewBox="0 0 24 24">
            <rect x="4" y="4" width="6" height="6" rx="1.2"></rect>
            <rect x="14" y="4" width="6" height="6" rx="1.2"></rect>
            <rect x="4" y="14" width="6" height="6" rx="1.2"></rect>
            <rect x="14" y="14" width="6" height="6" rx="1.2"></rect>
          </svg>
        </button>
      </div>
      <div class="sub-bar-right">
        <span class="tab-divider" aria-hidden="true"></span>
        <button type="button" class="bookmarks-btn" id="btn-bookmarks">
          <svg viewBox="0 0 24 24">
            <path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"></path>
          </svg>
          <span>All Bookmarks</span>
        </button>
      </div>
    </div>
</div>

<script>
  function post(o){ try { window.chrome.webview.postMessage(JSON.stringify(o)); } catch(e){} }
  var tabStrip = document.getElementById('tab-strip');
  var btnNew = document.getElementById('btn-new-tab');
  var omnibox = document.getElementById('omnibox-input');
  var btnBack = document.getElementById('btn-back');
  var btnForward = document.getElementById('btn-forward');

  btnNew.onclick = function(){ post({action:'newtab'}); };
  document.getElementById('btn-minimize').onclick = function(){ post({action:'min'}); };
  document.getElementById('btn-maximize').onclick = function(){ post({action:'max'}); };
  document.getElementById('btn-close-win').onclick = function(){ post({action:'close'}); };
  document.getElementById('btn-back').onclick = function(){ post({action:'back'}); };
  document.getElementById('btn-forward').onclick = function(){ post({action:'forward'}); };
  document.getElementById('btn-refresh').onclick = function(){ post({action:'reload'}); };
  document.getElementById('btn-toggle-sidebar').onclick = function(){ post({action:'toggleside'}); };
  document.getElementById('btn-chat').onclick = function(){ post({action:'navigate', url:'https://chatgpt.com/'}); };
  document.getElementById('btn-bookmarks').onclick = function(){ post({action:'sidepanel', value:'bookmarks'}); };
  document.getElementById('btn-search-pill').onclick = function(){ omnibox.focus(); };
  document.getElementById('btn-omnibox-search').onclick = function(){ post({action:'navigate', url: omnibox.value}); };
  omnibox.onkeydown = function(e){ if (e.key === 'Enter') { post({action:'navigate', url: omnibox.value}); omnibox.blur(); } };
  omnibox.onfocus = function(){ omnibox.select(); };
  document.querySelector('.tab-bar').addEventListener('mousedown', function(ev){
    if (ev.target.closest('button, .tab, input')) return;
    post({action:'dragstart'});
  });

  var TAB_ICON = '<svg class="tab-icon-svg" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"></circle><path d="M3 12h18M12 3c3 3.5 3 14 0 18"></path></svg>';

  function drawTabs(tabs, active){
    tabs = tabs || [];
    Array.prototype.slice.call(tabStrip.querySelectorAll('.tab, .tab-divider')).forEach(function(n){ n.remove(); });
    tabs.forEach(function(t){
      var el = document.createElement('div');
      el.className = 'tab' + (t.id === active ? ' active' : '');
      el.setAttribute('role', 'tab');
      el.title = t.title || 'New Tab';
      el.innerHTML = TAB_ICON + '<span class="tab-title"></span><button type="button" class="tab-close" title="Close tab" aria-label="Close tab"><svg viewBox="0 0 24 24"><path d="M18 6L6 18M6 6l12 12"></path></svg></button>';
      el.querySelector('.tab-title').textContent = t.title || 'New Tab';
      el.querySelector('.tab-close').onclick = function(ev){ ev.stopPropagation(); post({action:'closetab', id: t.id}); };
      el.onclick = function(){ post({action:'switchtab', id: t.id}); };
      tabStrip.insertBefore(el, btnNew);
    });
  }

  window.chrome.webview.addEventListener('message', function(ev){
    try {
      var d = (typeof ev.data === 'string') ? JSON.parse(ev.data) : ev.data;
      if (!d || d.type !== 'state') return;
      drawTabs(d.tabs, d.active);
      if (document.activeElement !== omnibox) omnibox.value = d.url || '';
      btnBack.disabled = !d.canBack;
      btnForward.disabled = !d.canForward;
    } catch(e){}
  });
</script>
""";
        public const string SidebarBody = """
<div class="workspace-body" style="height:100vh;min-height:0">
<aside class="sidebar" id="sidebar" aria-label="Browser sidebar">
        <div class="sidebar-top" id="sidebar-top-rail">
          <button type="button" class="sidebar-btn" data-url="https://www.instagram.com/" title="Instagram" aria-label="Instagram"><svg viewBox="0 0 24 24"><rect x="3" y="3" width="18" height="18" rx="5"></rect><circle cx="12" cy="12" r="4"></circle><circle cx="17.5" cy="6.5" r="1" fill="currentColor" stroke="none"></circle></svg></button>
          <button type="button" class="sidebar-btn" data-url="https://www.youtube.com/" title="YouTube" aria-label="YouTube"><svg viewBox="0 0 24 24"><rect x="2" y="5" width="20" height="14" rx="4"></rect><polygon points="10 9 15 12 10 15 10 9" fill="currentColor" stroke="none"></polygon></svg></button>
          <button type="button" class="sidebar-btn" data-url="https://mail.google.com/" title="Gmail" aria-label="Gmail"><svg viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="14" rx="3"></rect><path d="M3 7l9 6 9-6"></path></svg></button>
          <button type="button" class="sidebar-btn" data-url="https://web.whatsapp.com/" title="WhatsApp" aria-label="WhatsApp"><svg viewBox="0 0 24 24"><path d="M21 12a9 9 0 1 1-3.6-7.2"></path><path d="M3 21l1.8-5.2"></path><path d="M8.5 9.5c0 3.5 2.5 6 6 6"></path></svg></button>
          <button type="button" class="sidebar-btn" data-url="https://x.com/" title="X" aria-label="X"><svg viewBox="0 0 24 24"><path d="M4 4l16 16M20 4L4 20"></path></svg></button>
          <button type="button" class="sidebar-btn" data-url="https://chatgpt.com/" title="ChatGPT" aria-label="ChatGPT"><svg viewBox="0 0 24 24"><path d="M12 3l2 6 6 2-6 2-2 6-2-6-6-2 6-2z"></path></svg></button>
        </div>

        <div class="sidebar-bottom" id="sidebar-bottom-rail">
          <span class="sidebar-divider" aria-hidden="true"></span>
          <button type="button" class="sidebar-btn" data-panel="history" id="btn-history" title="History" aria-label="History">
            <svg viewBox="0 0 24 24">
              <path d="M3 12a9 9 0 1 0 3-6.7L3 8"></path>
              <path d="M3 3v5h5"></path>
              <path d="M12 7v5l3 2"></path>
            </svg>
          </button>
          <button type="button" class="sidebar-btn" data-panel="downloads" id="btn-downloads" title="Downloads" aria-label="Downloads">
            <svg viewBox="0 0 24 24">
              <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path>
              <polyline points="7 10 12 15 17 10"></polyline>
              <line x1="12" y1="15" x2="12" y2="3"></line>
            </svg>
          </button>
          <button type="button" class="sidebar-btn" data-panel="extensions" id="btn-side-extensions" title="Extensions" aria-label="Extensions">
            <svg viewBox="0 0 24 24">
              <path d="M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z"></path>
              <polyline points="3.27 6.96 12 12.01 20.73 6.96"></polyline>
              <line x1="12" y1="22.08" x2="12" y2="12"></line>
            </svg>
          </button>
          <button type="button" class="sidebar-btn" data-panel="settings" id="btn-settings" title="Settings" aria-label="Settings">
            <svg viewBox="0 0 24 24">
              <circle cx="12" cy="12" r="3"></circle>
              <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"></path>
            </svg>
          </button>
          <button type="button" class="sidebar-btn" data-panel="setup" id="btn-sidebar-setup" title="Sidebar setup" aria-label="Sidebar setup">
            <svg viewBox="0 0 24 24">
              <circle cx="12" cy="5" r="1.5" fill="currentColor" stroke="none"></circle>
              <circle cx="12" cy="12" r="1.5" fill="currentColor" stroke="none"></circle>
              <circle cx="12" cy="19" r="1.5" fill="currentColor" stroke="none"></circle>
            </svg>
          </button>
        </div>
      </aside>
      <aside class="side-panel" id="side-panel" aria-label="Sidebar panel"></aside>
</div>

<script>
  function post(o){ try { window.chrome.webview.postMessage(JSON.stringify(o)); } catch(e){} }
  var panel = document.getElementById('side-panel');

  document.querySelectorAll('.sidebar-btn[data-panel]').forEach(function(b){
    b.onclick = function(){ post({action:'panel', value: b.getAttribute('data-panel')}); };
  });
  document.querySelectorAll('.sidebar-btn[data-url]').forEach(function(b){
    b.onclick = function(){ post({action:'newtab', value: b.getAttribute('data-url')}); };
  });

  var TITLES = {history:'History', bookmarks:'Bookmarks', notes:'Notifications', downloads:'Downloads', extensions:'Extensions', settings:'Settings', setup:'Sidebar setup'};

  function render(d){
    var name = d.panel || '';
    if (!name) { panel.classList.remove('open'); panel.innerHTML = ''; return; }
    panel.classList.add('open');
    panel.innerHTML = '<div class="side-panel-header"><span id="ptitle"></span><button type="button" class="panel-action-btn" id="panel-close" style="margin-left:auto">Close</button></div><div id="panel-list"></div>';
    document.getElementById('ptitle').textContent = TITLES[name] || name;
    document.getElementById('panel-close').onclick = function(){ post({action:'closepanel'}); };
    var list = document.getElementById('panel-list');
    var items = name === 'history' ? (d.history || []) : name === 'bookmarks' ? (d.bookmarks || []) : name === 'notes' ? (d.notes || []) : [];
    if (!items.length) {
      list.innerHTML = '<div style="padding:14px;font-size:12px;color:#6b7280">Kuch nahi hai abhi.</div>';
      return;
    }
    items.forEach(function(it){
      var b = document.createElement('button');
      b.type = 'button';
      b.className = 'panel-action-btn';
      b.style.cssText = 'display:block;width:calc(100% - 20px);margin:6px 10px;text-align:left;overflow:hidden;text-overflow:ellipsis;white-space:nowrap';
      if (name === 'history') {
        var parts = String(it).split(' | ');
        b.textContent = parts[0] || parts[1] || it;
        b.title = parts[1] || '';
        b.onclick = function(){ post({action:'navigate', value: parts[1] || parts[0]}); };
      } else {
        b.textContent = it;
        b.title = it;
        if (name === 'bookmarks') b.onclick = function(){ post({action:'navigate', value: it}); };
      }
      list.appendChild(b);
    });
  }

  window.chrome.webview.addEventListener('message', function(ev){
    try { var d = (typeof ev.data === 'string') ? JSON.parse(ev.data) : ev.data; if (d && d.type === 'side') render(d); } catch(e){}
  });
</script>
""";
    }
}
