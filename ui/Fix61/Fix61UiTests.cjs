// Fix61 UI checks: navigation (jump buttons), War Room hotkey wiring, Ground Forces tab, mode bar, quick panel bit,
// plus the Fix60 Esc behaviour still working with the new navigation listener.
// Usage: node Fix61UiTests.cjs [BUNDLE]
const fs = require('fs'), vm = require('vm'), path = require('path');
const bundle = fs.readFileSync(process.argv[2] || path.join(__dirname, 'Candidate', 'WarSkylinesII.mjs'), 'utf8');
const results = [];
function check(ok, name) { results.push(!!ok); console.log((ok ? 'PASS ' : 'FAIL ') + name); }
const count = k => bundle.split(k).length - 1;

// ---- Static checks on the bundle ----
check(bundle.includes('api.bindValue(NS,"WarRoomToggle",0)'), 'Bundle binds WarSkylinesII.WarRoomToggle');
check(bundle.includes('api.bindValue(NS,"WarRoomHotkey",'), 'Bundle binds WarSkylinesII.WarRoomHotkey');
check(/WSII_PAGES\s*=\s*\[[^\]]*"Ground Forces"/.test(bundle) || /WSII_PAGES\s*=\s*\[[^\]]*'Ground Forces'/.test(bundle), 'Tab 3 is named Ground Forces');
check(count('GroundForcesPage') >= 2, 'Ground Forces page is used');
check(count('quickPanelMask||0)&31') === 0 && count('&63') >= 8, 'Quick panel mask widened to 6 bits');
check(count('GroundWarSettings') >= 2, 'Ground War settings card is placed');
check(count('React.createElement(GroundModeBar') >= 1, 'In-world mode bar is used by the placement toolbar');
check(count('GroundEnemyAlertFix61') >= 2, 'New enemy alert is used');
check(count('warToggleSeenRef') >= 2, 'Root reacts to the hotkey counter');

// ---- Fix61Ground block, run on its own ----
const gStart = bundle.indexOf('// Fix61 UI: navigation between pages');
const gEnd = bundle.indexOf('let WSII_SESSION_PAGE_SCOPE=', gStart);
check(gStart > 0 && gEnd > gStart, 'Fix61 block found before the session scope');
const el = (type, props, ...children) => ({ type, props: props || {}, children: children.flat(Infinity).filter(c => c != null && c !== false) });
const find = (node, pred, out = []) => { if (!node || typeof node !== 'object') return out; if (pred(node)) out.push(node); (node.children || []).forEach(c => find(c, pred, out)); return out; };
const text = node => typeof node === 'string' || typeof node === 'number' ? String(node) : node && node.children ? node.children.map(text).join('') : '';
const triggers = [];
const gBase = {
  React: { createElement: el, useState: v => [v, () => {}] }, NS: 'WarSkylinesII', api: { useValue: () => '{}', trigger: (...a) => triggers.push(a) },
  C: new Proxy({}, { get: () => '#fff' }), wsiiSfx() {}, wsiiFontFamily: () => 'x', groundUiState: v => [v, () => {}],
  groundCommandView: g => Object.assign({ groups: [], selectedIds: [], routePoints: 0, order: null, mode: 0, alert: null }, g && g.cmd || {}),
  groundSlotsUsed: g => Number(g && g.slots || 0), groundPlacementArt: () => 'img.png', GROUND_PLACEMENT_TITLES: { 1: 'M1 ABRAMS' },
  GROUND_CMD: {}, groundSmallButton: l => el('button', {}, l), DefenseGlyph: 'glyph', Math, Number, String, Object, Array, Set, RegExp
};
const gCtx = vm.createContext(gBase);
vm.runInContext(bundle.slice(gStart, gEnd) + '\nthis.T={wsiiGo,wsiiTakeNav,groundSummary,GroundModeBar,get pending(){return WSII_NAV_PENDING;},get cat(){return WSII_GROUND_LAST_CATEGORY;},get acq(){return WSII_ACQ_LAST_TYPE;},listeners:WSII_NAV_LISTENERS};', gCtx);
const T = gBase.T;
const heard = []; T.listeners.add(p => heard.push(p));
T.wsiiGo(4, { acqType: 'offense', node: 'tank_m1' });
check(heard[0] === 4 && T.pending === 4 && T.acq === 'offense', 'Jump to Acquisitions notifies listeners and remembers the tree');
check(T.wsiiTakeNav('node') === 'tank_m1' && T.wsiiTakeNav('node') === undefined, 'Jump options are read once');
T.wsiiGo(2, { groundCategory: 'artillery' });
check(T.cat === 'artillery', 'Jump to Ground Forces opens the asked category');
check(T.groundSummary({ ready: true, active: true, wave: 3, units: 9 }).status === 'Wave in progress', 'Status: wave in progress');
check(T.groundSummary({ ready: true, nextWave: 41.2 }).status === 'Next wave in 42s', 'Status: next wave countdown');
check(T.groundSummary(null).status === 'Waiting for a city', 'Status: no city');
let bar = T.GroundModeBar({ g: { placementKind: 1, placementYaw: 90 } });
check(bar.props['data-mode-bar'] === 'place' && text(bar).includes('M1 ABRAMS') && text(bar).includes('rotate'), 'Mode bar: placing shows the unit and R to rotate');
bar = T.GroundModeBar({ g: { placementKind: 1, placementMessage: 'Blocked by a building' } });
check(find(bar, n => n.props['data-placement-message'] === 'blocked').length === 1, 'Mode bar: blocked spot is marked');
bar = T.GroundModeBar({ g: { placementKind: 0 } });
check(bar.props['data-mode-bar'] === 'remove' && text(bar).includes('CANCEL'), 'Mode bar: remove mode');
bar = T.GroundModeBar({ g: { placementKind: 7, cmd: { selectedIds: [1, 2], groups: [{ name: '1st Battalion', selected: true }] } } });
check(bar.props['data-mode-bar'] === 'command' && text(bar).includes('1st Battalion') && text(bar).includes('EXIT'), 'Mode bar: command mode names the selected group');
const cancel = find(bar, n => n.props['data-mode-cancel'])[0]; cancel.props.onClick();
check(triggers.some(t => t[1] === 'GroundPlacementCancel'), 'Mode bar button cancels through the backend');

// ---- WarRoomPanel: Fix60 Esc behaviour and Fix61 navigation ----
const start = bundle.indexOf('function WarRoomPanel(');
const end = bundle.indexOf('\nfunction QuickPanelShell(', start);
const panelSrc = bundle.slice(start, end);
let hooks = [], hookIndex = 0, pendingEffects = [], cleanups = {}, rerender = null;
const React = {
  createElement: () => ({}), Fragment: 'F',
  useState(init) { const i = hookIndex++; if (!(i in hooks)) hooks[i] = typeof init === 'function' ? init() : init; return [hooks[i], v => { hooks[i] = typeof v === 'function' ? v(hooks[i]) : v; rerender(); }]; },
  useRef(init) { const i = hookIndex++; if (!(i in hooks)) hooks[i] = { current: init }; return hooks[i]; },
  useEffect(fn, deps) { const i = hookIndex++; const prev = hooks[i]; const changed = !prev || !deps || deps.some((d, k) => d !== prev[k]); hooks[i] = deps || []; if (changed) pendingEffects.push([i, fn]); },
  useLayoutEffect(fn, deps) { React.useEffect(fn, deps); },
  useMemo(fn) { return fn(); }, useCallback(fn) { return fn; }
};
let escapeCount = 0; const ptrig = []; let closed = 0;
const base = {
  React, NS: 'WarSkylinesII', window: { setTimeout: (f) => f(), addEventListener() {}, removeEventListener() {}, innerWidth: 1920, innerHeight: 1080 },
  api: { useValue: b => (b === 'ESC' ? escapeCount : ''), trigger: (...a) => ptrig.push(a) },
  warRoomEscapeBinding: 'ESC', WSII_SESSION_PAGE_SCOPE: '', WSII_SESSION_ACTIVE_PAGE: 0, WSII_PAGES: ['a', 'b', 'c', 'd', 'e', 'f', 'g'],
  WSII_NAV_LISTENERS: new Set(), WSII_NAV_PENDING: null, WSII_HOTKEY_LABEL: 'Ctrl+W',
  wsiiSfx() {}, Math, Number, String, Object, Array, JSON
};
const ctx = vm.createContext(new Proxy(base, { has: () => true, get: (t, k) => (k in t ? t[k] : (k === Symbol.unscopables ? undefined : function () { return {}; })), set: (t, k, v) => { t[k] = v; return true; } }));
vm.runInContext(panelSrc + '\nthis.WarRoomPanel=WarRoomPanel;', ctx);
const s = { saveScopeKey: 'city', uiActivePage: 0, savePreferencesReady: true, uiScalePercent: 100 };
const page = () => hooks[3];
function render() {
  hookIndex = 0; pendingEffects = [];
  base.WarRoomPanel({ s, onClose: () => closed++, onOpenDebug() {}, newsRequest: 0 });
  const effects = pendingEffects; pendingEffects = [];
  effects.forEach(([i, f]) => { if (cleanups[i]) cleanups[i](); const c = f(); cleanups[i] = typeof c === 'function' ? c : null; });
}
rerender = render;
base.WSII_NAV_PENDING = 2;
render();
check(page() === 2 && base.WSII_NAV_PENDING === null, 'War Room opened by a jump lands on the asked page');
check(closed === 0, 'Opening the War Room does not close it');
check(base.WSII_NAV_LISTENERS.size === 1, 'One navigation listener while open');
Array.from(base.WSII_NAV_LISTENERS).forEach(f => f(4));
check(page() === 4, 'Jump while open switches the page');
check(base.WSII_NAV_LISTENERS.size === 1, 'Listener is not duplicated after re-render');
escapeCount = 1; render();
check(closed === 1, 'Esc on a normal page closes the War Room');
closed = 0; hooks = []; cleanups = {}; base.WSII_NAV_LISTENERS.clear(); escapeCount = 5; render();
hooks[3] = 6; render();
escapeCount = 6; render();
check(page() === 0 && closed === 0, 'Esc on the World Map returns to the War Room');
escapeCount = 7; render();
check(closed === 1, 'Second Esc closes the War Room');

const pass = results.filter(Boolean).length;
console.log(pass + ' passed, ' + (results.length - pass) + ' failed');
process.exitCode = pass === results.length ? 0 : 1;
