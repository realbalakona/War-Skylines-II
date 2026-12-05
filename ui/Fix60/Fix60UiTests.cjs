// Fix60 UI checks: the War Room reacts to the backend's Esc counter (World Map -> War Room -> closed).
// Usage: node Fix60UiTests.cjs [BUNDLE]
const fs = require('fs'), vm = require('vm'), path = require('path');
const bundle = fs.readFileSync(process.argv[2] || path.join(__dirname, 'Candidate', 'WarSkylinesII.mjs'), 'utf8');
const results = [];
function check(ok, name) { results.push(!!ok); console.log((ok ? 'PASS ' : 'FAIL ') + name); }

// The WarRoomPanel function and the binding declaration, cut from the bundle.
const start = bundle.indexOf('function WarRoomPanel(');
const end = bundle.indexOf('\nfunction QuickPanelShell(', start);
check(start > 0 && end > start, 'WarRoomPanel found in the bundle');
const panelSrc = bundle.slice(start, end);
check(bundle.includes('const warRoomEscapeBinding = api.bindValue(NS,"WarRoomEscape",0);'), 'Bundle binds WarSkylinesII.WarRoomEscape');
check(!panelSrc.includes('window.addEventListener("keydown"'), 'Old World Map keydown listener removed (no double handling)');

// Minimal hook runtime: one component, effects run after render when their deps change.
let hooks = [], hookIndex = 0, pendingEffects = [], rerender = null;
const React = {
  createElement: () => ({}), Fragment: 'F',
  useState(init) { const i = hookIndex++; if (!(i in hooks)) hooks[i] = typeof init === 'function' ? init() : init; return [hooks[i], v => { hooks[i] = typeof v === 'function' ? v(hooks[i]) : v; rerender(); }]; },
  useRef(init) { const i = hookIndex++; if (!(i in hooks)) hooks[i] = { current: init }; return hooks[i]; },
  useEffect(fn, deps) { const i = hookIndex++; const prev = hooks[i]; const changed = !prev || !deps || deps.some((d, k) => d !== prev[k]); hooks[i] = deps; if (changed) pendingEffects.push(fn); },
  useLayoutEffect(fn, deps) { React.useEffect(fn, deps); },
  useMemo(fn) { return fn(); }, useCallback(fn) { return fn; }
};
let escapeCount = 0; const triggers = []; let closed = 0;
const base = {
  React, NS: 'WarSkylinesII', window: { setTimeout: (f) => f(), addEventListener() {}, removeEventListener() {}, innerWidth: 1920, innerHeight: 1080 },
  api: { useValue: b => (b === 'ESC' ? escapeCount : ''), trigger: (...a) => triggers.push(a) },
  warRoomEscapeBinding: 'ESC', WSII_SESSION_PAGE_SCOPE: '', WSII_SESSION_ACTIVE_PAGE: 0, WSII_PAGES: ['a', 'b', 'c', 'd', 'e', 'f', 'g'],
  wsiiSfx() {}, Math, Number, String, Object, Array, JSON
};
const ctx = vm.createContext(new Proxy(base, { has: () => true, get: (t, k) => (k in t ? t[k] : (k === Symbol.unscopables ? undefined : function () { return {}; })) }));
vm.runInContext(panelSrc + '\nthis.WarRoomPanel=WarRoomPanel;', ctx);
const s = { saveScopeKey: 'city', uiActivePage: 0, savePreferencesReady: true, uiScalePercent: 100 };
let page = () => hooks[3]; // shellRef, dragRef, currentPosRef, then activePage
function render() {
  hookIndex = 0; pendingEffects = [];
  base.WarRoomPanel({ s, onClose: () => closed++, onOpenDebug() {}, newsRequest: 0 });
  const effects = pendingEffects; pendingEffects = []; effects.forEach(f => f());
}
rerender = render;
render();
check(closed === 0, 'Opening the War Room does not close it (counter already seen)');
escapeCount = 1; render();
check(closed === 1, 'Esc on a normal page closes the War Room');
closed = 0; hooks = []; escapeCount = 5; render();
hooks[3] = 6; render();
check(page() === 6 && closed === 0, 'World Map page open');
escapeCount = 6; render();
check(page() === 0 && closed === 0, 'Esc on the World Map returns to the War Room');
check(triggers.some(t => t[1] === 'SetUiActivePage' && t[2] === 0), 'Page change is sent to the backend');
escapeCount = 7; render();
check(closed === 1, 'Second Esc closes the War Room');
render();
check(closed === 1, 'Re-render without a new Esc does nothing');

const pass = results.filter(Boolean).length;
console.log(pass + ' passed, ' + (results.length - pass) + ' failed');
process.exitCode = pass === results.length ? 0 : 1;
