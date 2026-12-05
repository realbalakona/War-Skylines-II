// Fix57 UI checks: offense research tree state, ground cards on the Defense page, placement panel.
const fs=require('fs'),vm=require('vm'),path=require('path'),results=[];function check(ok,name){results.push({name,passed:!!ok});console.log((ok?'PASS ':'FAIL ')+name);}
let calls=[];const h=(type,props,...children)=>(typeof type==='function'?type(props||{}):{type,props:props||{},children:children.flat(Infinity)});
const ctx={api:{trigger:(...a)=>calls.push(a)},NS:'WarSkylinesII',C:{},React:{createElement:h},DEFENSE_UNITS:{stationary_tow:{image:'tow.png'}},OFFENSE_PREVIEWS:{T90A:'t90.jpg'},CAMO_URI:'camo',
  currency:v=>'₡'+v,acquisitionDisplayCost:(s,u)=>u.acqCost,researchDurationLabel:h=>h+'h',researchRemainingLabel:()=>'1h 0m',wsiiSfx:()=>{},WarRoomMetric:p=>h('div',p,p.label,String(p.value)),Stat:p=>h('div',p,p.label,String(p.value)),
  DefenseGlyph:()=>h('svg'),CommandEmblem:()=>h('svg'),DefenseProgress:p=>h('div',{},p.label,String(p.current)),WarRoomCard:p=>h('section',p,p.title,p.children),DefenseSummaryMetric:p=>h('div',p,p.label,p.value),parse:x=>x};
vm.createContext(ctx);
vm.runInContext(fs.readFileSync(path.join(__dirname,'Fix57Ground.js'),'utf8').replace('{/*FIX57_ART*/}','{"eastern_battalion":"eb.jpg"}')+
 '\nthis.defs=GROUND_UNIT_DEFS;this.byId=GROUND_UNITS_BY_ID;this.state=offenseNodeState;this.key=groundResearchKey;this.place=groundUnitPlaceState;this.count=groundCategoryCount;this.detail=OffenseResearchDetail;this.panel=GroundPlacementPanel;this.art=groundArt;this.req=offenseRequirements;',ctx);
function nodes(n){return !n||typeof n!=='object'?[]:[n,...(n.children||[]).flatMap(nodes)];}
function text(t){return nodes(t).flatMap(x=>(x.children||[]).filter(y=>typeof y==='string')).join(' ');}
const T90=536870912,BTR=268435456,ABR=1073741824;
check(ctx.defs.length===9&&new Set(ctx.defs.map(u=>u.id)).size===9,'Nine ground units, unique ids');
check(ctx.defs.every(u=>(u.deps||[]).every(d=>ctx.byId[d])),'Every prerequisite is a node of the tree');
check(ctx.defs.filter(u=>u.groundBit).map(u=>u.groundBit).reduce((a,b)=>a|b,0)===63,'Ground research bits match the C# mask (63)');
check(JSON.stringify(ctx.defs.map(u=>[u.id,u.kind]))===JSON.stringify([['btr82a_player',4],['bmp3_player',9],['m2a3_player',10],['t90a_player',5],['m1a2_player',6],['eastern_battalion',11],['western_battalion',12],['eastern_battery',16],['western_battery',15]]),'Placement kinds match the C# catalog');
check(ctx.key(ctx.byId.m2a3_player)===-2147483646&&ctx.key(ctx.byId.t90a_player)===T90,'Running ground research matches int.MinValue | bit');
let s={acquisitionMask:BTR|T90,groundResearchMask:1,defenseResearchBit:-2147483646};
check(ctx.state(s,ctx.byId.bmp3_player)==='acquired'&&ctx.state(s,ctx.byId.m2a3_player)==='researching'&&ctx.state(s,ctx.byId.m1a2_player)==='available'&&ctx.state(s,ctx.byId.eastern_battalion)==='available'&&ctx.state(s,ctx.byId.western_battalion)==='locked','Tree states follow both masks');
check(ctx.req(ctx.byId.western_battery).join('|')==='BTR-82A|T-90A|M1A2 Abrams|2S19 Msta-S battery','Requirements list every ancestor once');
calls=[];s={acquisitionMask:BTR|T90,groundResearchMask:1,defenseResearchBit:0,researchNow:5,militaryFunds:1e7,economyMode:'Integrated'};
let d=ctx.detail({node:ctx.byId.eastern_battalion,s,selected:true});
let btn=nodes(d).find(n=>n.props&&n.props['data-offense-research']);
check(btn&&!btn.props.disabled&&String(btn.children[0]).startsWith('RESEARCH'),'Available node offers RESEARCH');
btn.props.onClick({});check(calls.length===1&&calls[0][1]==='AcquireDefense'&&calls[0][2]==='eastern_battalion','RESEARCH sends AcquireDefense with the unit id');
d=ctx.detail({node:ctx.byId.western_battalion,s,selected:true});btn=nodes(d).find(n=>n.props&&n.props['data-offense-research']);
check(btn.props.disabled&&btn.children[0]==='LOCKED','Locked node cannot be researched');
check(text(d).includes('2 × M1A2 Abrams, 3 × M2A3 Bradley'),'Formation detail lists its vehicles');
const g={ready:true,armorKinds:[{kind:9,place:false,reason:'Research BMP-3 in Acquisitions first.'},{kind:4,place:true}],commands:{battalions:[{kind:11,place:false,reason:'A battalion needs 5 free ground-unit slots (3 of 12 free).'},{kind:16,place:true}],groups:[{id:1,alive:5},{id:2,battery:true,alive:2}]},defenders:[{name:'T-90A',health:50},{name:'BTR-82A',health:0},{name:'Stationary TOW',health:100}]};
check(ctx.place(g,ctx.byId.btr82a_player).place&&ctx.place(g,ctx.byId.eastern_battery).place,'Placeable cards read the ground status');
check(ctx.place(g,ctx.byId.eastern_battalion).label==='NO FREE SLOTS'&&ctx.place(g,ctx.byId.bmp3_player).label==='RESEARCH REQUIRED','Blocked cards say why');
check(ctx.place({ready:false},ctx.byId.t90a_player).label==='LOAD A CITY','No city: cards wait');
check(ctx.count(g,'armor')===1&&ctx.count(g,'formations')===1&&ctx.count(g,'artillery')===1,'Category counts: live armor, battalions, batteries');
check(ctx.art(ctx.byId.eastern_battalion)==='eb.jpg'&&ctx.art(ctx.byId.t90a_player)==='t90.jpg','Pictures: rendered art first, old preview as fallback');
check(ctx.DEFENSE_UNITS.eastern_battalion&&ctx.DEFENSE_UNITS.eastern_battalion.trigger==='GroundDefense'&&ctx.DEFENSE_UNITS.eastern_battalion.placementKind===11&&ctx.DEFENSE_UNITS.eastern_battalion.ground,'Defense-page card places through GroundDefense with its kind');
calls=[];const p=ctx.panel({g:{placementKind:11,placementYaw:90,placementMessage:'Blocked: too steep.'}});
check(text(p).includes('EASTERN ARMORED BATTALION')&&text(p).includes('Facing 90°'),'Placement panel names the unit and heading');
nodes(p).filter(n=>n.type==='button').forEach(b=>b.props.onClick());
check(JSON.stringify(calls.map(c=>[c[1],c[2]]))===JSON.stringify([['GroundPlacementCancel',0]])&&text(p).includes('rotate'),'Panel: R key rotates (no rotate buttons), CANCEL button');
const pass=results.filter(r=>r.passed).length;console.log(pass+' passed, '+(results.length-pass)+' failed');process.exitCode=pass===results.length?0:1;
