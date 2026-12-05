// Fix61 UI, applied on top of the Fix60 bundle:
//  - Offense tab becomes Ground Forces: deploy cards for Armor/Formations/Artillery, battalions, waves, enemy list.
//    Defense keeps radars, air defense, anti-tank and buildings.
//  - Jump buttons between Defense, Ground Forces, Acquisitions and Settings (wsiiGo).
//  - War Room hotkey (backend picks a key the game does not use; WarSkylinesII.WarRoomToggle / WarRoomHotkey).
//  - Ground line on the War Room page, Ground War quick panel (launcher bit 32).
//  - One in-world mode bar for placing, removing and commanding; enemy alert in the mod palette, collapsible.
//  - Defense page: anti-tank figures on the Anti-Tank category, one metric row, visible Statistics/Wave History buttons.
//  - Ground War card in Settings > Gameplay; first-battle checklist on the Ground Forces page.
// Usage: node Build_Fix61_UI.js FIX60_MJS OUTPUT_MJS
const fs = require('fs'), path = require('path');
const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node Build_Fix61_UI.js FIX60_MJS OUTPUT_MJS');
let s = fs.readFileSync(src, 'utf8');
if (!s.includes('Fix60 UI:')) throw new Error('input is not the Fix60 bundle');
if (s.includes('Fix61 UI:')) throw new Error('input already has Fix61');

function replace(oldText, newText, count = 1) {
  const n = s.split(oldText).length - 1;
  if (n !== count) throw new Error('expected ' + count + ' match(es), found ' + n + ': ' + oldText.slice(0, 140));
  s = s.split(oldText).join(newText);
}
function replaceSpan(start, end, newText) {
  const n = s.split(start).length - 1;
  if (n !== 1) throw new Error('span start found ' + n + ': ' + start.slice(0, 140));
  const i = s.indexOf(start), j = s.indexOf(end, i);
  if (j < 0) throw new Error('span end not found: ' + end.slice(0, 140));
  s = s.slice(0, i) + newText + s.slice(j + end.length);
}

// 1. New components, before the War Room panel's session state.
const code = fs.readFileSync(path.join(__dirname, 'UI', 'Fix61Ground.js'), 'utf8');
replace('let WSII_SESSION_PAGE_SCOPE="";\n', code + '\nlet WSII_SESSION_PAGE_SCOPE="";\n');

// 2. Bindings from the backend.
replace('const warRoomEscapeBinding = api.bindValue(NS,"WarRoomEscape",0);\n',
  'const warRoomEscapeBinding = api.bindValue(NS,"WarRoomEscape",0);\n' +
  '// Fix61 UI: War Room hotkey presses and the key the backend chose.\n' +
  'const warRoomToggleBinding = api.bindValue(NS,"WarRoomToggle",0);\n' +
  'const warRoomHotkeyBinding = api.bindValue(NS,"WarRoomHotkey","");\n');

// 3. Tab name and page.
replace('const WSII_PAGES = ["War Room","Defense","Offense",', 'const WSII_PAGES = ["War Room","Defense","Ground Forces",');
replace('React.createElement(GroundOperationsPage,{s,onClose});', 'React.createElement(GroundForcesPage,{s,onClose});');

// 4. War Room panel: follow navigation requests (also the one that opened it).
replace(`  const resetPosition=()=>{currentPosRef.current=null;setPosition(null);api.trigger(NS,"ResetUiWindowPosition",0);};`,
  `  React.useEffect(()=>{const f=p=>{WSII_NAV_PENDING=null;if(p!==activePage)changePage(p);};WSII_NAV_LISTENERS.add(f);return()=>{WSII_NAV_LISTENERS.delete(f);};});
  React.useEffect(()=>{if(WSII_NAV_PENDING!==null){const p=WSII_NAV_PENDING;WSII_NAV_PENDING=null;changePage(p);}},[]);
  const resetPosition=()=>{currentPosRef.current=null;setPosition(null);api.trigger(NS,"ResetUiWindowPosition",0);};`);
// Close button shows the hotkey.
replace(`React.createElement("button",{type:"button",onClick:onClose,style:{width:"32rem",height:"32rem"`,
  `React.createElement("button",{type:"button",onClick:onClose,title:"Close (Esc"+(WSII_HOTKEY_LABEL?" or "+WSII_HOTKEY_LABEL:"")+")",style:{width:"32rem",height:"32rem"`);

// 5. Root: hotkey toggles the War Room; navigation opens it when closed.
replace('const [warOpen,setWarOpen] = React.useState(false);\n',
  `const [warOpen,setWarOpen] = React.useState(false);
  // Fix61 UI: hotkey and jump buttons.
  const warToggleCount=Number(api.useValue(warRoomToggleBinding))||0;
  WSII_HOTKEY_LABEL=String(api.useValue(warRoomHotkeyBinding)||"");
  const warToggleSeenRef=React.useRef(warToggleCount);
  React.useEffect(()=>{if(warToggleCount===warToggleSeenRef.current)return;warToggleSeenRef.current=warToggleCount;setDebugOpen(false);setWarOpen(v=>{wsiiSfx(v?"wm_close":"wm_open");return !v;});},[warToggleCount]);
  React.useEffect(()=>{const f=()=>{setDebugOpen(false);setWarOpen(true);};WSII_NAV_LISTENERS.add(f);return()=>{WSII_NAV_LISTENERS.delete(f);};},[]);
`);
replace(`title:"Click to open; drag to move"`, `title:"Click to open"+(WSII_HOTKEY_LABEL?" ("+WSII_HOTKEY_LABEL+")":"")+"; drag to move"`);

// 6. Defense page: no ground categories, anti-tank figures, one metric row, visible drawer buttons, jump links.
replace(`const [category,setCategory]=React.useState(()=>WSII_DEFENSE_LAST_CATEGORY||"guns");`,
  `const [category,setCategory]=React.useState(()=>{const c=WSII_DEFENSE_LAST_CATEGORY||"guns";return GROUND_CATEGORY_IDS.includes(c)?"guns":c;});`);
replace('DEFENSE_CATEGORIES.map(c=>{const active=category===c.id;', 'DEFENSE_CATEGORIES.filter(c=>!GROUND_CATEGORY_IDS.includes(c.id)).map(c=>{const active=category===c.id;');
{
  // First metric row: anti-tank figures on the Anti-Tank category; Resupply Now joins the air-defense row.
  const rowStart = '  React.createElement("div",{style:{height:"58rem",flex:"0 0 58rem",display:"flex",border:`1rem solid ${C.border}`,borderRadius:"5rem",background:"rgba(7,13,8,.34)",overflow:"hidden"}},\n   React.createElement(DefenseSummaryMetric,{label:"Deployed Defenses"';
  replace(rowStart, rowStart.replace('overflow:"hidden"}},\n   React.createElement(DefenseSummaryMetric,{label:"Deployed Defenses"',
    'overflow:"hidden"}},\n   ...(category==="antitank"?AntiTankSummaryRow({g:groundDefenseState}):[\n   React.createElement(DefenseSummaryMetric,{label:"Deployed Defenses"'));
  replaceSpan('onClick:()=>api.trigger(NS,"SetAutoResupplyEnabled",s.autoResupply?0:1)})\n  ),\n  React.createElement("div",{style:{height:"48rem",flex:"0 0 48rem"',
    'onClick:()=>api.trigger(NS,"ResupplyAll",0)})\n  ),\n',
    'onClick:()=>api.trigger(NS,"SetAutoResupplyEnabled",s.autoResupply?0:1)}),\n' +
    '   React.createElement(DefenseSummaryMetric,{label:"Resupply Now",value:"START",sub:"All eligible AA",glyph:"resupply",color:C.bright,onClick:()=>api.trigger(NS,"ResupplyAll",0)})])\n  ),\n' +
    '  React.createElement(DefenseToolsRow,{statsOpen,wavesOpen,onStats:()=>{setStatsOpen(v=>!v);setWavesOpen(false);},onWaves:()=>{setWavesOpen(v=>!v);setStatsOpen(false);}}),\n');
}
replace('function DefenseSideDrawer({open,title,onToggle,top,icon,children}){', 'function DefenseSideDrawer({open,title,onToggle,top,icon,children,hideTab=true}){');
replace('return React.createElement(React.Fragment,null,tab,tip,panel);', 'return React.createElement(React.Fragment,null,hideTab?null:tab,hideTab?null:tip,panel);');
replace(`fontSize:"8rem",color:C.dim,textAlign:"center",padding:"8rem",boxSizing:"border-box"}},"MORE UNITS\\nCOMING SOON")`,
  `fontSize:"8rem",color:C.dim,textAlign:"center",padding:"8rem",boxSizing:"border-box",flexDirection:"column",gap:"6rem"}},"MORE UNITS IN RESEARCH",React.createElement(WsiiJumpButton,{label:"RESEARCH",page:WSII_PAGE_ACQ,opts:{acqType:"defense"}}))`);
replace(`textAlign:"center",padding:"8rem"}},"NO ACQUIRED SYSTEMS\\nUNLOCK IN ACQUISITIONS")`,
  `textAlign:"center",padding:"8rem",flexDirection:"column",gap:"6rem"}},"NO ACQUIRED SYSTEMS",React.createElement(WsiiJumpButton,{label:"RESEARCH",page:WSII_PAGE_ACQ,opts:{acqType:"defense"},primary:true}))`);
replace(`lineHeight:1.5}},"No acquired systems in this category. Unlock defenses in Acquisitions.")`,
  `lineHeight:1.5,flexDirection:"column",gap:"8rem"}},"No acquired systems in this category.",React.createElement(WsiiJumpButton,{label:"OPEN RESEARCH",page:WSII_PAGE_ACQ,opts:{acqType:"defense"},primary:true}))`);

// 7. Acquisitions: open on the tree and node a jump asked for; remember the last tree.
replace(`const [acqType,setAcqType]=React.useState('defense'),[selected,setSelected]=React.useState('')`,
  `const [acqType,setAcqType]=React.useState(()=>wsiiTakeNav('acqType')||WSII_ACQ_LAST_TYPE||'defense'),[selected,setSelected]=React.useState(()=>wsiiTakeNav('node')||'')`);
replace('const switchType=id=>{setAcqType(id);', 'const switchType=id=>{WSII_ACQ_LAST_TYPE=id;setAcqType(id);');
replace(`{id:'offense',label:'Offense'}`, `{id:'offense',label:'Ground Forces'}`);
replace(`'Researching unlocks this unit for every placement in this city. Place it from Defense > '+where+'; the unit cost is charged when it is placed.')`,
  `state==='acquired'?'Ready to place. The unit cost is charged when it is placed.':'Researching unlocks this unit for every placement in this city. Place it from Ground Forces > '+where+'; the unit cost is charged when it is placed.'),
    state==='acquired'?React.createElement(WsiiJumpButton,{label:'PLACE IN GROUND FORCES',page:WSII_PAGE_GROUND,opts:{groundCategory:node.category,unit:node.id},primary:true,style:{marginTop:'6rem',width:'100%'}}):null`);

// 8. War Room page: ground line between the top row and the radar row.
replace('React.createElement("div",{style:{height:"340rem",flex:"0 0 340rem",display:"flex",minWidth:0,minHeight:0,marginTop:"8rem"}},',
  'React.createElement(GroundWarStrip,null),\n    React.createElement("div",{style:{height:"292rem",flex:"0 0 292rem",display:"flex",minWidth:0,minHeight:0,marginTop:"8rem"}},');

// 9. Quick panels: Ground War panel on bit 32 (mask widened from 5 to 6 bits).
replace('quickPanelMask||0)&31', 'quickPanelMask||0)&63', 8);
replace('(mask^bit)&31', '(mask^bit)&63');
replace('(Number(previous||0)^Number(bit||0))&31', '(Number(previous||0)^Number(bit||0))&63');
replace('mask&15', 'mask&47', 2);
replace('id==="upkeep"?"quickUpkeep":"quickAttack"', 'id==="upkeep"?"quickUpkeep":id==="ground"?"quickGround":"quickAttack"');
replace(`(mask&8)!==0?React.createElement(FloatingQuickPanel,{id:"attack",s,hidden,defaultW:242,defaultH:96,defaultY:602},React.createElement(QuickNextAttackPanel,null)):null,\n`,
  `(mask&8)!==0?React.createElement(FloatingQuickPanel,{id:"attack",s,hidden,defaultW:242,defaultH:96,defaultY:602},React.createElement(QuickNextAttackPanel,null)):null,\n` +
  `    (mask&32)!==0?React.createElement(FloatingQuickPanel,{id:"ground",s,hidden,defaultW:242,defaultH:150,defaultY:250},React.createElement(QuickGroundPanel,null)):null,\n`);
replace(`React.createElement("path",{d:"M12 7v5l3 2",fill:"none",stroke:"currentColor",strokeWidth:"1.8",strokeLinecap:"round"})))\n      )\n    )\n  );\n}`,
  `React.createElement("path",{d:"M12 7v5l3 2",fill:"none",stroke:"currentColor",strokeWidth:"1.8",strokeLinecap:"round"}))),\n` +
  `        React.createElement(QuickIconButton,{active:(mask&32)!==0,title:"Toggle Ground War",onClick:()=>toggle(32)},React.createElement(GroundQuickIcon,{size:8,color:(mask&32)!==0?C.bright:C.muted}))\n      )\n    )\n  );\n}`);

// 10. In-world: one mode bar, new enemy alert.
replace(`if(!g.placing)return React.createElement(GroundEnemyAlert,{g});\n  if(g.placementKind===7)return React.createElement('div',{style:{pointerEvents:'none'}},React.createElement(GroundEnemyAlert,{g}),React.createElement(GroundSelectionBar,{g}));`,
  `if(!g.placing)return React.createElement(GroundEnemyAlertFix61,{g});\n  if(g.placementKind===7)return React.createElement('div',{style:{pointerEvents:'none'}},React.createElement(GroundEnemyAlertFix61,{g}),React.createElement(GroundModeBar,{g}));`);
replace('  return React.createElement(GroundPlacementPanel,{g});\n}', '  return React.createElement(GroundModeBar,{g});\n}');

// 11. Settings > Gameplay: Ground War card under Campaign.
replace('React.createElement(DirectionSelector,{mask:s.attackDirectionMask})\n        )\n      ),',
  'React.createElement(DirectionSelector,{mask:s.attackDirectionMask})\n        ),\n        React.createElement(GroundWarSettings,null)\n      ),');

s = s.replace('// Fix60 UI: Esc presses counted', '// Fix61 UI: navigation, Ground Forces page, hotkey, mode bar.\n// Fix60 UI: Esc presses counted');
fs.writeFileSync(out, s);
console.log('FIX61 UI written ' + out + ' bytes=' + Buffer.byteLength(s));
