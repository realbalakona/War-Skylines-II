// Fix61 UI: navigation between pages, the Ground Forces page, the in-world mode bar, ground status on the
// War Room page and as a quick panel, the Ground War settings card and the first-battle checklist.

// ---- Navigation: any page can send the player to another page, sub-tab and card ----
let WSII_NAV_OPTS={};
let WSII_NAV_PENDING=null;
const WSII_NAV_LISTENERS=new Set();
let WSII_GROUND_LAST_CATEGORY='armor';
let WSII_GROUND_LAST_UNIT='';
let WSII_ACQ_LAST_TYPE='defense';
let WSII_HOTKEY_LABEL='';
let WSII_CHECKLIST_DISMISSED=false;
let WSII_COMMAND_USED=false;
const WSII_PAGE_GROUND=2,WSII_PAGE_ACQ=4,WSII_PAGE_SETTINGS=5;
function wsiiGo(page,opts){
  const o=Object.assign({},opts||{});
  WSII_NAV_OPTS=o;
  if(o.groundCategory){WSII_GROUND_LAST_CATEGORY=o.groundCategory;if(o.unit)WSII_GROUND_LAST_UNIT=o.unit;}
  if(o.defenseCategory&&typeof WSII_DEFENSE_LAST_CATEGORY!=='undefined'){WSII_DEFENSE_LAST_CATEGORY=o.defenseCategory;}
  if(o.acqType)WSII_ACQ_LAST_TYPE=o.acqType;
  WSII_NAV_PENDING=Number(page);
  Array.from(WSII_NAV_LISTENERS).forEach(f=>{try{f(Number(page));}catch(_){}});
}
function wsiiTakeNav(key){const v=WSII_NAV_OPTS[key];delete WSII_NAV_OPTS[key];return v;}
function WsiiJumpButton({label,page,opts,title,primary=false,style}){
  return React.createElement('button',{type:'button','data-jump':String(page)+(opts&&opts.acqType?':'+opts.acqType:'')+(opts&&opts.groundCategory?':'+opts.groundCategory:''),title:title||label,
    onMouseDown:e=>{if(e&&e.stopPropagation)e.stopPropagation();},
    onClick:e=>{if(e&&e.stopPropagation)e.stopPropagation();wsiiSfx('tab_switch');wsiiGo(page,opts);},
    style:Object.assign({height:'25rem',padding:'0 9rem',borderRadius:'3rem',border:'1rem solid '+(primary?C.bright:C.borderStrong),background:primary?'rgba(80,92,62,.9)':'rgba(42,50,41,.82)',color:C.text,fontSize:'8rem',fontWeight:850,letterSpacing:'.3rem',cursor:'pointer',pointerEvents:'auto',whiteSpace:'nowrap'},style||{})},label+' →');
}

// ---- Shared ground figures ----
function groundSummary(g){
  const c=groundCommandView(g);
  const slotsTotal=Number(c.slotsTotal||12),slotsUsed=Number(c.slotsUsed!=null?c.slotsUsed:groundSlotsUsed(g));
  return {wave:Number(g&&g.wave||0),active:!!(g&&g.active),next:Number(g&&g.nextWave||0),enemies:Number(g&&g.units||0),slotsUsed,slotsTotal,
    breaches:Number(g&&g.breaches||0),lost:Number(g&&g.defensesLost||0),groups:c.groups.length,
    status:g&&g.active?'Wave in progress':Number(g&&g.nextWave||0)>0?'Next wave in '+Math.ceil(Number(g.nextWave))+'s':g&&g.ready?'Ready':'Waiting for a city'};
}
function groundOwnsAny(s){return GROUND_UNIT_DEFS.some(u=>groundUnitOwned(s,u));}

// ---- Ground Forces page (War Room tab 3) ----
function GroundChecklist({s,g}){
  const [, setTick]=groundUiState(0);
  const c=groundCommandView(g);
  if(c.mode)WSII_COMMAND_USED=true;
  const steps=[
    {id:'research',label:'Research a ground unit',done:groundOwnsAny(s),action:React.createElement(WsiiJumpButton,{key:'r',label:'RESEARCH',page:WSII_PAGE_ACQ,opts:{acqType:'offense'}})},
    {id:'place',label:'Place it from the cards below',done:groundSummary(g).slotsUsed>0,action:null},
    {id:'select',label:'Select your units and give an order',done:WSII_COMMAND_USED||c.groups.some(b=>b.selected),action:groundSmallButton('COMMAND MODE',7,!!(g&&g.ready)&&groundSummary(g).slotsUsed>0)},
    {id:'wave',label:'Launch an enemy wave',done:Number(g&&g.wave||0)>0,action:null}
  ];
  if(WSII_CHECKLIST_DISMISSED||steps.every(x=>x.done))return null;
  return React.createElement(WarRoomCard,{title:'First battle',style:{flex:'0 0 auto'}},
    React.createElement('button',{type:'button','aria-label':'Hide checklist',onClick:()=>{WSII_CHECKLIST_DISMISSED=true;setTick(t=>t+1);},style:{position:'absolute',right:'8rem',top:'6rem',width:'20rem',height:'20rem',border:'1rem solid '+C.border,background:'transparent',color:C.muted,cursor:'pointer',pointerEvents:'auto'}},'×'),
    React.createElement('div',{'data-checklist':steps.filter(x=>x.done).length+'/'+steps.length,style:{display:'flex',gap:'6rem'}},
      steps.map((x,i)=>React.createElement('div',{key:x.id,'data-step':x.id,'data-done':x.done?'1':'0',style:{flex:'1 1 0',minWidth:0,padding:'6rem 7rem',border:'1rem solid '+(x.done?C.border:C.borderStrong),borderRadius:'4rem',background:x.done?'rgba(0,0,0,.12)':'rgba(60,70,52,.35)',opacity:x.done?.6:1}},
        React.createElement('div',{style:{fontSize:'8rem',fontWeight:900,color:x.done?C.bright:C.text}},(x.done?'✓ ':(i+1)+'. ')+x.label),
        !x.done&&x.action?React.createElement('div',{style:{marginTop:'5rem'}},x.action):null))));
}
function GroundDeployCard({s,g,onClose}){
  const [category,setCategory]=groundUiState(()=>WSII_GROUND_LAST_CATEGORY||'armor');
  const [selectedId,setSelectedId]=groundUiState(()=>WSII_GROUND_LAST_UNIT||'');
  const units=GROUND_UNIT_DEFS.filter(u=>u.category===category);
  const selected=GROUND_UNITS_BY_ID[selectedId]&&GROUND_UNITS_BY_ID[selectedId].category===category?GROUND_UNITS_BY_ID[selectedId]:(units.find(u=>groundUnitOwned(s,u))||units[0]);
  const card=selected?DEFENSE_UNITS[selected.id]:null;
  const owned=selected&&groundUnitOwned(s,selected);
  const place=selected?groundUnitPlaceState(g,selected):{place:false,label:'PLACE UNIT'};
  const unlimited=String(s.economyMode||'Integrated')==='Unlimited';
  const afford=!selected||unlimited||Number(s.militaryFunds||0)>=Number(selected.cost||0);
  const canPlace=!!selected&&owned&&afford&&place.place;
  const label=!owned?'RESEARCH REQUIRED':!afford?'INSUFFICIENT FUNDS':place.label;
  const pick=id=>{WSII_GROUND_LAST_UNIT=id;setSelectedId(id);};
  const pickCategory=id=>{WSII_GROUND_LAST_CATEGORY=id;setCategory(id);const first=GROUND_UNIT_DEFS.find(u=>u.category===id&&groundUnitOwned(s,u))||GROUND_UNIT_DEFS.find(u=>u.category===id);if(first)pick(first.id);};
  const cats=[{id:'armor',label:'Armor',glyph:'tank'},{id:'formations',label:'Formations',glyph:'formation'},{id:'artillery',label:'Artillery',glyph:'artillery'}];
  return React.createElement('div',{'data-ground-deploy':category,style:{height:'262rem',flex:'0 0 262rem',display:'flex',gap:'7rem'}},
    React.createElement(WarRoomCard,{title:'Deploy',style:{width:'20%',height:'100%',padding:'8rem',overflow:'hidden'}},
      cats.map(c=>{const active=c.id===category,count=groundCategoryCount(g,c.id);return React.createElement('button',{key:c.id,type:'button','data-ground-category':c.id,'aria-pressed':active,onClick:()=>pickCategory(c.id),style:{width:'100%',height:'40rem',marginBottom:'6rem',display:'flex',alignItems:'center',gap:'8rem',padding:'0 8rem',borderRadius:'4rem',border:'1rem solid '+(active?C.bright:C.border),background:active?'rgba(80,95,75,.6)':'rgba(0,0,0,.18)',color:C.text,cursor:'pointer',pointerEvents:'auto'}},
        React.createElement(DefenseGlyph,{kind:c.glyph,size:16,color:active?C.bright:C.muted}),
        React.createElement('span',{style:{flex:1,textAlign:'left',fontSize:'9.4rem',fontWeight:800}},c.label),
        React.createElement('span',{style:{fontSize:'9rem',fontWeight:850,color:count?C.bright:C.dim}},String(count)));}),
      React.createElement('div',{style:{marginTop:'6rem',fontSize:'7.6rem',lineHeight:1.45,color:C.dim}},'Air defense and anti-tank emplacements are on the Defense tab.'),
      React.createElement(WsiiJumpButton,{label:'DEFENSE',page:1,opts:{defenseCategory:'antitank'},style:{marginTop:'6rem'}})),
    React.createElement(WarRoomCard,{title:'Deployed',style:{width:'26%',height:'100%',padding:'8rem',overflow:'hidden'}},
      React.createElement(GroundForcesOverview,{g,category,selected:card,onClose:()=>{WSII_COMMAND_USED=true;if(onClose)onClose();}})),
    React.createElement('div',{style:{flex:'1 1 auto',minWidth:0,height:'100%',display:'flex',flexDirection:'column',gap:'7rem'}},
      React.createElement('div',{className:'wsii-scrollbars','data-wsii-scroll':'1',onWheel:scrollDefenseModelStrip,style:{height:'96rem',flex:'0 0 96rem',display:'flex',gap:'7rem',overflowX:'scroll',overflowY:'hidden',pointerEvents:'auto'}},
        units.map(u=>{const has=groundUnitOwned(s,u);return React.createElement('div',{key:u.id,'data-ground-card':u.id,'data-owned':has?'1':'0',style:{position:'relative',flex:'0 0 140rem',width:'140rem',opacity:has?1:.55}},
          React.createElement(DefenseUnitCard,{unit:DEFENSE_UNITS[u.id],selected:selected&&selected.id===u.id,onSelect:pick}),
          has?null:React.createElement('div',{style:{position:'absolute',left:'6rem',top:'22rem',padding:'1rem 5rem',borderRadius:'2rem',background:'rgba(0,0,0,.7)',fontSize:'7rem',fontWeight:900,color:C.detected,pointerEvents:'none'}},offenseNodeState(s,u)==='researching'?'RESEARCHING':'LOCKED'));})),
      selected?React.createElement(WarRoomCard,{style:{flex:'1 1 auto',minHeight:0,padding:'8rem',overflow:'hidden',display:'flex',flexDirection:'column'}},
        React.createElement('div',{className:'wsii-scrollbars','data-wsii-scroll':'1',onWheel:consumeDropdownWheel,onWheelCapture:consumeDropdownWheel,style:{flex:'1 1 auto',minHeight:0,overflowY:'scroll',pointerEvents:'auto'}},
          React.createElement('div',{style:{fontSize:'12rem',fontWeight:900,color:C.bright,letterSpacing:'.5rem'}},selected.name.toUpperCase()),
          React.createElement('div',{style:{fontSize:'8.2rem',fontWeight:800,color:C.text,marginTop:'2rem'}},selected.type),
          selected.description?React.createElement('div',{style:{fontSize:'8.2rem',lineHeight:1.4,color:C.muted,marginTop:'5rem'}},selected.description):null,
          React.createElement(GroundUnitStats,{unit:selected})),
        React.createElement('div',{style:{display:'flex',gap:'6rem',marginTop:'6rem',alignItems:'center'}},
          owned?React.createElement('button',{type:'button','data-ground-place':selected.id,disabled:!canPlace,onClick:()=>{if(!canPlace){wsiiSfx('insufficient_resources');return;}api.trigger(NS,'GroundDefense',selected.kind);if(onClose)onClose();},style:{flex:1,height:'31rem',borderRadius:'4rem',border:'1rem solid '+(canPlace?C.bright:C.border),background:canPlace?'rgba(80,95,62,.92)':'rgba(40,40,36,.7)',color:C.text,fontSize:'9.5rem',fontWeight:900,letterSpacing:'.6rem',cursor:canPlace?'pointer':'default',pointerEvents:'auto'}},canPlace?'PLACE UNIT · '+currency(selected.cost):label)
            :React.createElement(WsiiJumpButton,{label:'RESEARCH IN ACQUISITIONS',page:WSII_PAGE_ACQ,opts:{acqType:'offense',node:selected.id},primary:true,style:{flex:1,height:'31rem'}})),
        owned&&!canPlace&&place.reason?React.createElement('div',{'data-place-reason':'1',style:{marginTop:'4rem',fontSize:'7.6rem',color:C.detected}},place.reason):null
      ):null));
}
function GroundForcesPage({s,onClose}={}){
  const g=parse(api.useValue(groundBinding)),enemies=Array.isArray(g.vehicles)?g.vehicles:[];
  const sum=groundSummary(g),ready=!!g.ready;
  const waveReady=ready&&g.assetsReady&&!g.active&&!g.searching&&!(Number(g.nextWave)>0);
  const action=(label,trigger,value,enabled,key)=>React.createElement('button',{key:key||label,type:'button',className:'wsii-period-control','data-wave-action':trigger,disabled:!enabled,onClick:()=>{if(enabled)api.trigger(NS,trigger,value);},style:{flex:'1 1 0',minWidth:0,height:'28rem',border:'1rem solid '+(enabled?C.borderStrong:C.border),borderRadius:'3rem',background:enabled?'rgba(58,69,56,.78)':'rgba(0,0,0,.18)',color:enabled?C.text:C.dim,fontSize:'8.2rem',fontWeight:850,cursor:enabled?'pointer':'default',pointerEvents:'auto'}},label);
  return React.createElement('div',{'data-ground-page':'fix61',className:'wsii-scrollbars','data-wsii-scroll':'1',style:{height:'100%',overflowY:'auto',boxSizing:'border-box',padding:'7rem 8rem 8rem',display:'flex',flexDirection:'column',gap:'7rem',color:C.text,pointerEvents:'auto'}},
    React.createElement('div',{style:{height:'58rem',flex:'0 0 58rem',display:'flex',border:'1rem solid '+C.border,borderRadius:'5rem',background:'rgba(7,13,8,.34)',overflow:'hidden'}},
      React.createElement(DefenseSummaryMetric,{label:'Wave',value:String(sum.wave),sub:sum.status,glyph:'warning',color:sum.active?C.danger:C.bright}),
      React.createElement(DefenseSummaryMetric,{label:'Enemy vehicles',value:String(sum.enemies),sub:'On the map',glyph:'tank',color:sum.enemies?C.danger:C.dim}),
      React.createElement(DefenseSummaryMetric,{label:'Your ground units',value:sum.slotsUsed+' / '+sum.slotsTotal,sub:'Slots used',glyph:'formation',color:C.text}),
      React.createElement(DefenseSummaryMetric,{label:'City breaches',value:String(sum.breaches),sub:'All waves',glyph:'building',color:sum.breaches?C.danger:C.dim}),
      React.createElement(DefenseSummaryMetric,{label:'Units lost',value:String(sum.lost),sub:'All waves',glyph:'shield',color:sum.lost?C.detected:C.dim})),
    React.createElement(GroundChecklist,{s,g}),
    React.createElement(GroundDeployCard,{s,g,onClose}),
    React.createElement('div',{style:{display:'flex',gap:'7rem',alignItems:'stretch',flex:'0 0 auto'}},
      React.createElement(WarRoomCard,{title:'Enemy waves',style:{width:'38%',flex:'0 0 38%'}},
        React.createElement('div',{style:{fontSize:'8.8rem',lineHeight:1.45,color:C.muted,marginBottom:'7rem',minHeight:'26rem'}},g.message||'Waiting for the ground system...'),
        React.createElement('div',{style:{display:'flex',gap:'5rem',marginBottom:'5rem'}},action('LAUNCH WAVE','GroundStartWave',0,waveReady),action(g.paused?'RESUME':'PAUSE','GroundPause',g.paused?0:1,ready)),
        React.createElement('div',{style:{display:'flex',gap:'5rem'}},action('GO TO ENEMY','GroundFocus',0,!!g.active),action('CLEAR WAVE','GroundClear',0,ready)),
        React.createElement('div',{style:{marginTop:'7rem',display:'flex',alignItems:'center',gap:'6rem',fontSize:'7.8rem',color:C.dim}},
          React.createElement('span',{style:{flex:1}},'Automatic waves: '+(g.automatic?'on':'off')+'. Animated models: '+(g.animatedModels?'on':'off')+'.'),
          React.createElement(WsiiJumpButton,{label:'SETTINGS',page:WSII_PAGE_SETTINGS,opts:{settingsSection:'gameplay'}}))),
      React.createElement(WarRoomCard,{title:'Your battalions and batteries',style:{flex:'1 1 auto',minWidth:0}},
        React.createElement('div',{style:{display:'flex',gap:'5rem',marginBottom:'4rem'}},
          groundSmallButton('COMMAND MODE',7,ready&&sum.slotsUsed>0,{onDone:()=>{WSII_COMMAND_USED=true;if(onClose)onClose();}}),
          groundSmallButton('SELECT ALL ARMOR',13,ready&&sum.slotsUsed>0,{onDone:()=>{WSII_COMMAND_USED=true;if(onClose)onClose();}}),
          groundSmallButton('REMOVE A UNIT',0,ready&&sum.slotsUsed>0,{onDone:onClose})),
        React.createElement('div',{style:{fontSize:'7.8rem',color:C.dim,marginBottom:'3rem'}},'Alt+1 to Alt+9 select a group on the map. Click ground to move, an enemy circle to attack, Ctrl+click to draw a route.'),
        React.createElement(GroundBattalionList,{g,ready,onClose}))),
    React.createElement(WarRoomCard,{title:'Enemy vehicles',style:{flex:'0 0 auto'}},
      enemies.length===0?React.createElement('div',{style:{fontSize:'9rem',color:C.dim,padding:'6rem 0'}},'No enemy vehicles on the map.'):
      enemies.map(v=>{const h=Math.max(0,Math.min(100,Number(v.health||0)));return React.createElement('div',{key:v.id,'data-enemy-row':String(v.id),style:{display:'flex',alignItems:'center',gap:'8rem',padding:'5rem 0',borderBottom:'1rem solid rgba(255,255,255,.055)',fontSize:'9rem'}},
        React.createElement('strong',{style:{width:'120rem',flex:'0 0 120rem',whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},String(v.name||'Vehicle')),
        React.createElement('span',{style:{flex:1,minWidth:0,color:C.muted,whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},String(v.state||'')),
        React.createElement('span',{style:{width:'56rem',textAlign:'right',color:C.dim}},Math.round(Number(v.speed||0)*3.6)+' km/h'),
        React.createElement('div',{style:{width:'80rem',height:'5rem',background:'rgba(255,255,255,.10)',borderRadius:'3rem',overflow:'hidden'}},React.createElement('div',{style:{height:'100%',width:h+'%',background:C.danger,opacity:.85}})),
        React.createElement('span',{style:{width:'34rem',textAlign:'right',fontWeight:800}},Math.round(h)+'%'));})),
    React.createElement('div',{style:{flex:'0 0 auto',fontSize:'7.8rem',lineHeight:1.5,color:C.dim}},'Placed units, their damage and reload are saved with the city. A wave in progress restarts after loading.')
  );
}

// ---- Defense page: anti-tank figures instead of air-defense figures ----
function AntiTankSummaryRow({g}){
  const at=(Array.isArray(g&&g.defenders)?g.defenders:[]).filter(d=>/TOW|M1134/.test(String(d.name||'')));
  const alive=at.filter(d=>Number(d.health)>0),damaged=alive.filter(d=>Number(d.health)<100);
  const sum=groundSummary(g);
  return [
    React.createElement(DefenseSummaryMetric,{key:'at',label:'Anti-tank placed',value:String(alive.length),sub:'Emplacements',glyph:'gun',color:alive.length?C.bright:C.dim}),
    React.createElement(DefenseSummaryMetric,{key:'dmg',label:'Damaged',value:String(damaged.length),sub:'Below full health',glyph:'warning',color:damaged.length?C.detected:C.dim}),
    React.createElement(DefenseSummaryMetric,{key:'slots',label:'Ground slots',value:sum.slotsUsed+' / '+sum.slotsTotal,sub:'Shared with ground forces',glyph:'formation',color:C.text}),
    React.createElement(DefenseSummaryMetric,{key:'enemy',label:'Enemy vehicles',value:String(sum.enemies),sub:sum.status,glyph:'tank',color:sum.enemies?C.danger:C.dim}),
    React.createElement(DefenseSummaryMetric,{key:'go',label:'Ground forces',value:'OPEN',sub:'Tanks, battalions, artillery',glyph:'formation',color:C.bright,onClick:()=>wsiiGo(WSII_PAGE_GROUND,{})})
  ];
}
function DefenseToolsRow({statsOpen,wavesOpen,onStats,onWaves}){
  const b=(label,active,onClick,key)=>React.createElement('button',{key,type:'button','data-defense-tool':key,'aria-pressed':active,onClick,style:{height:'24rem',padding:'0 10rem',borderRadius:'3rem',border:'1rem solid '+(active?C.bright:C.border),background:active?'rgba(80,95,75,.7)':'rgba(0,0,0,.2)',color:active?C.text:C.muted,fontSize:'8rem',fontWeight:850,letterSpacing:'.3rem',cursor:'pointer',pointerEvents:'auto'}},label);
  return React.createElement('div',{style:{height:'26rem',flex:'0 0 26rem',display:'flex',alignItems:'center',gap:'6rem'}},
    b('STATISTICS',statsOpen,onStats,'stats'),b('WAVE HISTORY',wavesOpen,onWaves,'waves'),
    React.createElement('div',{style:{flex:1}}),
    React.createElement(WsiiJumpButton,{label:'RESEARCH',page:WSII_PAGE_ACQ,opts:{acqType:'defense'}}),
    React.createElement(WsiiJumpButton,{label:'GROUND FORCES',page:WSII_PAGE_GROUND,opts:{}}));
}

// ---- War Room page: one ground line ----
function GroundWarStrip(){
  const g=parse(api.useValue(groundBinding)),sum=groundSummary(g);
  const item=(label,value,color)=>React.createElement('div',{key:label,style:{display:'flex',flexDirection:'column',minWidth:0,paddingRight:'12rem'}},React.createElement('span',{style:{fontSize:'7rem',fontWeight:850,letterSpacing:'.5rem',color:C.dim}},label.toUpperCase()),React.createElement('span',{style:{fontSize:'10.5rem',fontWeight:900,color:color||C.text,whiteSpace:'nowrap'}},value));
  return React.createElement('div',{'data-ground-strip':'1',style:{height:'40rem',flex:'0 0 40rem',marginTop:'8rem',display:'flex',alignItems:'center',gap:'6rem',padding:'0 10rem',boxSizing:'border-box',border:'1rem solid '+(sum.active?C.danger:C.border),borderRadius:'5rem',background:sum.active?'rgba(70,24,18,.45)':'rgba(7,13,8,.34)'}},
    React.createElement(DefenseGlyph,{kind:'tank',size:16,color:sum.active?C.danger:C.bright}),
    item('Ground war',sum.status,sum.active?C.danger:C.bright),item('Wave',String(sum.wave)),item('Enemy vehicles',String(sum.enemies),sum.enemies?C.danger:C.text),
    item('Your units',sum.slotsUsed+' / '+sum.slotsTotal),item('Lost',String(sum.lost),sum.lost?C.detected:C.text),
    React.createElement('div',{style:{flex:1}}),
    sum.active?groundSmallButton('GO TO ENEMY',GROUND_CMD.focusEnemy,!!g.ready):null,
    React.createElement(WsiiJumpButton,{label:'GROUND FORCES',page:WSII_PAGE_GROUND,opts:{},primary:true}));
}

// ---- Quick panel (launcher toggle, bit 32) ----
function QuickGroundPanel({onTitleMouseDown}){
  const g=parse(api.useValue(groundBinding)),sum=groundSummary(g);
  return React.createElement(QuickPanelShell,{title:'Ground War',onTitleMouseDown},
    React.createElement('div',{'data-quick-ground':'1',style:{height:'100%',display:'flex',flexDirection:'column'}},
      React.createElement('div',{style:{fontSize:'12rem',fontWeight:900,color:sum.active?C.danger:C.bright}},sum.status),
      React.createElement(WarRoomMetric,{label:'Wave',value:String(sum.wave)}),
      React.createElement(WarRoomMetric,{label:'Enemy vehicles',value:String(sum.enemies),accent:sum.enemies?C.danger:C.text}),
      React.createElement(WarRoomMetric,{label:'Your units',value:sum.slotsUsed+' / '+sum.slotsTotal}),
      React.createElement('div',{style:{display:'flex',gap:'4rem',marginTop:'4rem'}},
        groundSmallButton('GO TO ENEMY',GROUND_CMD.focusEnemy,!!g.ready&&sum.active),
        React.createElement(WsiiJumpButton,{label:'OPEN',page:WSII_PAGE_GROUND,opts:{},style:{height:'21rem'}}))));
}
function GroundQuickIcon({size=8,color}){return React.createElement(DefenseGlyph,{kind:'tank',size:size+5,color:color||C.muted});}

// ---- Settings: Ground War card ----
function GroundWarSettings(){
  const g=parse(api.useValue(groundBinding)),ready=!!g.ready;
  return React.createElement(WarRoomCard,{title:'Ground War'},
    React.createElement(SettingToggle,{label:'Automatic Waves',description:ready?'Enemy ground waves start by themselves 90 simulation seconds after the last one ends.':'Load a city to change this.',value:!!g.automatic,onChange:v=>{if(ready&&g.assetsReady)api.trigger(NS,'GroundAutomatic',v?1:0);}}),
    React.createElement(SettingToggle,{label:'Animated Vehicle Models',description:g.active?'Cannot be changed while a wave is on the map.':'Turn off to use simple models on slower PCs.',value:!!g.animatedModels,onChange:v=>{if(ready&&!g.active)api.trigger(NS,'GroundAnimated',v?1:0);}}));
}

// ---- In-world mode bar: placing, removing and commanding share one bar at the bottom ----
function WsiiKeyChip(k,t){
  return React.createElement('span',{key:k+t,'data-key':k,style:{display:'inline-flex',alignItems:'center',marginRight:'9rem',fontSize:'8rem',color:C.muted,whiteSpace:'nowrap'}},
    React.createElement('span',{style:{display:'inline-block',minWidth:'15rem',padding:'1rem 4rem',marginRight:'4rem',border:'1rem solid '+C.borderStrong,borderRadius:'2rem',background:'rgba(0,0,0,.35)',color:C.text,fontSize:'7.6rem',fontWeight:850,textAlign:'center'}},k),t);
}
function GroundModeBar({g}){
  const kind=Number(g&&g.placementKind),command=kind===7,removing=kind===0;
  const c=groundCommandView(g);
  if(command)WSII_COMMAND_USED=true;
  let heading,title,detail,keys,img=null,blocked=false;
  if(command){
    const picked=c.groups.filter(b=>b.selected),n=c.selectedIds.length;
    heading='COMMAND';
    title=picked.length===1?String(picked[0].name||'Group'):picked.length>1?picked.length+' groups':n?String(c.selectedName||'Vehicle'):'Nothing selected';
    detail=c.routePoints>0?'Route: '+c.routePoints+' point'+(c.routePoints===1?'':'s')+' · click the destination or an enemy circle':c.order?String(c.order.status||'Queued'):n?n+' vehicle'+(n===1?'':'s')+' selected':'Click a vehicle or press Alt+1 to Alt+9';
    keys=n?[WsiiKeyChip('LMB','move / attack'),WsiiKeyChip('Ctrl+LMB','route point'),WsiiKeyChip('⌫','undo point'),WsiiKeyChip('Shift+LMB','add group'),WsiiKeyChip('Esc','exit')]:[WsiiKeyChip('LMB','select'),WsiiKeyChip('Alt+1-9','select group'),WsiiKeyChip('Alt+A','all armor'),WsiiKeyChip('Esc','exit')];
  }else{
    img=removing?null:groundPlacementArt(kind);
    heading=removing?'REMOVE':'PLACING';
    title=removing?'Click one of your units to remove it':(GROUND_PLACEMENT_TITLES[kind]||'GROUND UNIT');
    const msg=String(g&&g.placementMessage||'');
    blocked=/block|not |cannot|keep |occup|insufficient|need|research|too /i.test(msg)&&!/valid/i.test(msg);
    detail=msg||(removing?'No refund for removed units.':'Facing '+Math.round(Number(g&&g.placementYaw||0))+'°');
    keys=removing?[WsiiKeyChip('LMB','remove'),WsiiKeyChip('Esc','cancel')]:[WsiiKeyChip('LMB','place'),WsiiKeyChip('R','rotate'),WsiiKeyChip('Shift+R','back'),WsiiKeyChip('Esc','cancel')];
  }
  return React.createElement('div',{className:'wsii-root','data-mode-bar':command?'command':removing?'remove':'place','data-ground-placement':String(kind),style:{position:'fixed',left:'50%',transform:'translateX(-50%)',bottom:'110rem',zIndex:1500,width:'640rem',display:'flex',alignItems:'center',gap:'10rem',padding:'7rem 9rem',boxSizing:'border-box',borderRadius:'6rem',border:'1.2rem solid '+(blocked?C.danger:C.borderStrong),backgroundColor:'rgba(24,27,22,.96)',boxShadow:'0 6rem 20rem rgba(0,0,0,.5)',color:C.text,fontFamily:wsiiFontFamily(),pointerEvents:'auto'}},
    img?React.createElement('div',{style:{width:'72rem',height:'42rem',flex:'0 0 72rem',borderRadius:'3rem',border:'1rem solid '+C.border,backgroundImage:'url('+img+')',backgroundSize:'cover',backgroundPosition:'center'}}):
      React.createElement('div',{style:{width:'42rem',height:'42rem',flex:'0 0 42rem',display:'flex',alignItems:'center',justifyContent:'center',border:'1rem solid '+C.border,borderRadius:'3rem'}},React.createElement(DefenseGlyph,{kind:command?'formation':'warning',size:20,color:C.bright})),
    React.createElement('div',{style:{flex:'1 1 auto',minWidth:0}},
      React.createElement('div',{style:{display:'flex',alignItems:'baseline',gap:'7rem',whiteSpace:'nowrap',overflow:'hidden'}},
        React.createElement('span',{style:{fontSize:'7.4rem',fontWeight:900,letterSpacing:'.7rem',color:C.dim}},heading),
        React.createElement('span',{'data-mode-title':'1',style:{fontSize:'11rem',fontWeight:900,overflow:'hidden',textOverflow:'ellipsis'}},title)),
      React.createElement('div',{'data-mode-detail':'1','data-placement-message':blocked?'blocked':'1',style:{marginTop:'2rem',fontSize:'8.4rem',color:blocked?C.danger:C.muted,whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},detail),
      React.createElement('div',{style:{marginTop:'4rem',whiteSpace:'nowrap',overflow:'hidden'}},keys)),
    React.createElement('button',{type:'button','data-mode-cancel':'1',onClick:()=>api.trigger(NS,'GroundPlacementCancel',0),style:{flex:'0 0 auto',height:'30rem',padding:'0 12rem',borderRadius:'4rem',border:'1rem solid '+C.borderStrong,background:'rgba(58,69,56,.78)',color:C.text,fontSize:'8.6rem',fontWeight:900,letterSpacing:'.5rem',cursor:'pointer'}},command?'EXIT':'CANCEL'));
}

// ---- Enemy alert: mod palette, collapses to a small pill instead of disappearing ----
let WSII_ALERT_STATE={};
function GroundEnemyAlertFix61({g}){
  const c=groundCommandView(g),[, setTick]=groundUiState(0);
  if(!c.alert||!(g&&g.ready))return null;
  const a=c.alert,id=String(a.formationId),state=WSII_ALERT_STATE[id]||'open';
  const set=v=>{WSII_ALERT_STATE={[id]:v};setTick(t=>t+1);};
  if(state==='hidden')return null;
  const hasArmor=c.groups.some(b=>!b.battery),distance=Number(a.distance);
  const base={position:'fixed',left:'50%',transform:'translateX(-50%)',top:'12rem',zIndex:1600,boxSizing:'border-box',border:'1.2rem solid '+C.danger,background:'rgba(52,22,17,.95)',color:C.text,fontFamily:wsiiFontFamily(),boxShadow:'0 5rem 18rem rgba(0,0,0,.45)',pointerEvents:'auto'};
  if(state==='pill')return React.createElement('div',{className:'wsii-root','data-enemy-alert':id,'data-alert-state':'pill',style:Object.assign({},base,{display:'flex',alignItems:'center',gap:'7rem',padding:'4rem 6rem 4rem 10rem',borderRadius:'14rem'})},
    React.createElement('button',{type:'button','data-alert-expand':'1',onClick:()=>set('open'),style:{border:'none',background:'transparent',color:C.text,fontSize:'9rem',fontWeight:900,cursor:'pointer'}},'⚠ '+String(a.name||'Enemy formation')+' · '+Number(a.count||0)),
    React.createElement('button',{type:'button','aria-label':'Hide alert',onClick:()=>set('hidden'),style:{border:'none',background:'transparent',color:C.muted,fontSize:'11rem',cursor:'pointer'}},'×'));
  return React.createElement('div',{className:'wsii-root','data-enemy-alert':id,'data-alert-state':'open',style:Object.assign({},base,{minWidth:'360rem',maxWidth:'560rem',padding:'8rem 11rem',borderRadius:'6rem'})},
    React.createElement('div',{style:{display:'flex',justifyContent:'space-between',alignItems:'center',gap:'8rem'}},
      React.createElement('span',{style:{fontSize:'10.5rem',fontWeight:900,color:C.danger}},'⚠ '+String(a.name||'Enemy formation').toUpperCase()+' · '+Number(a.count||0)+' vehicles'),
      React.createElement('button',{type:'button','data-alert-collapse':'1',title:'Make smaller',onClick:()=>set('pill'),style:{border:'1rem solid '+C.border,background:'transparent',color:C.muted,fontSize:'9rem',padding:'1rem 6rem',cursor:'pointer'}},'–')),
    React.createElement('div',{style:{fontSize:'9rem',margin:'4rem 0',color:C.muted}},distance>=0?'Nearest of your units: '+String(a.nearest||'')+', '+distance.toLocaleString()+' m away.':'You have no battalions placed.'),
    groundButtonRow(
      groundSmallButton('GO TO ENEMY',GROUND_CMD.focusEnemy),
      groundSmallButton('SEND NEAREST BATTALION',GROUND_CMD.sendNearest,hasArmor),
      c.selectedIds.length>0&&groundSmallButton('SEND SELECTED ('+c.selectedIds.length+')',GROUND_CMD.sendSelected,hasArmor),
      !hasArmor&&React.createElement(WsiiJumpButton,{key:'gf',label:'GROUND FORCES',page:WSII_PAGE_GROUND,opts:{}})));
}
