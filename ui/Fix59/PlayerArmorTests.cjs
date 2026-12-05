const fs=require('fs'),vm=require('vm'),crypto=require('crypto');const records=[];function check(ok,name){records.push({name,passed:!!ok});console.log((ok?'PASS ':'FAIL ')+name);}
const bundle=fs.readFileSync('Candidate/WarSkylinesII.mjs','utf8'),component=fs.readFileSync('UI/PlayerArmor.js','utf8');
function sourceFunction(name){const start=bundle.indexOf('function '+name+'(');let a=bundle.indexOf('{',start),depth=1,i=a+1;for(;depth&&i<bundle.length;i++){if(bundle[i]==='{')depth++;if(bundle[i]==='}')depth--;}return bundle.slice(start,i);}
let calls=[];let ground={ready:true,defenders:[]};const context={api:{useValue:()=>JSON.stringify(ground),trigger:(...args)=>calls.push(args)},groundBinding:{},NS:'WarSkylinesII',parse:JSON.parse,C:{},React:{createElement:(type,props,...children)=>({type,props:props||{},children:children.flat(Infinity)})},researchDurationLabel:h=>h+' hours',researchRemainingLabel:()=> 'remaining'};
Object.assign(context,{OFFENSE_PREVIEWS:Object.fromEntries(['BTR82A','T90A','M1A2Abrams'].map(n=>[n,'preview-'+n])),
  DEFENSE_UNITS:{m1167_tow:{name:'M1167 TOW',acqCost:125000},m1134_atgm:{name:'M1134 Stryker ATGM',acqCost:200000}},
  acquisitionNodeDef:id=>({id,assetId:id,deps:id==='m1167_tow'?['stationary_tow']:['m1167_tow'],description:'Existing Defense dossier'}),
  acquisitionRuntimeState:(s,node)=>s.atState||'locked',acquisitionName:node=>node.id,acquisitionArt:node=>'defense-art-'+node.id,
  researchHours:()=>6,GroundCommandControls:()=>null});
vm.createContext(context);vm.runInContext(sourceFunction('acquisitionDifficultyMultiplier')+'\n'+sourceFunction('acquisitionDisplayCost')+'\n'+component+'\nthis.units=PLAYER_ARMOR_UNITS;this.ats=OFFENSE_AT_UNITS;this.atState=offenseATState;this.state=playerArmorUnitState;this.render=PlayerArmorAcquisitions;',context);
const s={savePreferencesReady:true,acquisitionMask:0,defenseResearchBit:0,militaryFunds:1e6,difficulty:2,researchNow:100,economyMode:'Integrated'};const [btr,t90,abrams]=context.units;
check(context.units.length===3&&context.units.map(u=>u.model).join(',')==='BTR82A,T90A,M1A2Abrams','Offense branch uses exactly the requested enemy variants');
check(context.state(s,ground,btr).research&&!context.state(s,ground,btr).place,'Root research available; locked placement disabled');check(!context.state(s,ground,t90).research&&!context.state(s,ground,abrams).research,'Research prerequisites enforced in UI');
check(context.state({...s,acquisitionMask:btr.bit},ground,t90).research,'BTR research unlocks T-90 research');check(context.state({...s,acquisitionMask:t90.bit},ground,abrams).research,'T-90 research unlocks Abrams research');
check(!context.state({...s,defenseResearchBit:btr.bit},ground,btr).research&&!context.state({...s,defenseResearchBit:btr.bit},ground,t90).research,'Shared city research slot blocks duplicate/overlapping research');
check(context.state({...s,militaryFunds:0,economyMode:'Unlimited'},ground,btr).research,'Unlimited economy researches without funds');check(!context.state({...s,militaryFunds:0,economyMode:'Unlimited'},ground,btr).place,'Unlimited economy does not bypass unlock');
check(context.state({...s,acquisitionMask:btr.bit},ground,btr).place,'Researched unit can start placement');check(!context.state({...s,acquisitionMask:btr.bit,militaryFunds:44999},ground,btr).place,'Purchase affordability shown independently of research cost');
check(!context.state({...s,savePreferencesReady:false},ground,btr).research&&!context.state(s,{ready:false},btr).research,'Unready city disables actions');check(!context.state({...s,researchNow:0},ground,btr).research,'Unready research clock cannot start research');
check(context.state({...s,difficulty:0},ground,btr).researchCost===45000&&context.state({...s,commandResearchMask:1},ground,btr).researchCost===87300,'Existing difficulty and procurement discount calculation reused');
check(!context.state({...s,acquisitionMask:btr.bit},{ready:true,defenders:Array.from({length:3},()=>({name:'BTR-82A',health:100}))},btr).place,'Per-type cap reflected in placement button');
check(!context.state({...s,acquisitionMask:abrams.bit},{ready:true,defenders:Array.from({length:6},(_,i)=>({name:i%2?'BTR-82A':'T-90A',health:100}))},abrams).place,'Six-unit armored cap reflected in placement button');
check(!context.state({...s,acquisitionMask:btr.bit},{ready:true,defenders:Array.from({length:12},()=>({name:'Stationary TOW',health:100}))},btr).place,'Shared twelve-slot cap reflected in placement button');
function walk(n){return !n||typeof n!=='object'?[]:[n,...(n.children||[]).flatMap(walk)];}
let tree=context.render({s});let buttons=walk(tree).filter(n=>n.type==='button');buttons.find(n=>n.children[0]==='RESEARCH').props.onClick();check(calls.length===1&&calls[0][1]==='AcquireDefense'&&calls[0][2]===btr.id,'Research click sends one existing research request');calls=[];buttons.find(n=>String(n.children[0]).startsWith('PLACE')).props.onClick();check(calls.length===0,'Disabled placement handler sends no purchase request');
tree=context.render({s:{...s,acquisitionMask:btr.bit}});buttons=walk(tree).filter(n=>n.type==='button');buttons.find(n=>n.children[0]==='PLACE BTR-82A').props.onClick();check(calls.length===1&&calls[0][1]==='GroundDefense'&&calls[0][2]===btr.kind,'Placement click selects native preview rather than spawning immediately');calls=[];buttons.find(n=>n.children[0]==='REMOVE GROUND UNIT').props.onClick();check(calls.length===1&&calls[0][1]==='GroundDefense'&&calls[0][2]===0,'Removal enters the shared deletion tool');
check((bundle.includes('React.createElement(PlayerArmorAcquisitions,{s})')||bundle.includes('React.createElement(OffenseResearchNode,'))&&!bundle.includes('Offense acquisitions â€” coming soon.'),'New branch is wired into the actual shipped UI candidate');
check(bundle.includes("6:'M1A2 ABRAMS'")&&bundle.includes("3:'M1134 STRYKER ATGM'"),'Shared toolbar names all old and new placement kinds correctly');
const backend=JSON.parse(fs.readFileSync('player-armor-results.json','utf8'));check(context.units.every(u=>backend.catalog.some(e=>e.id===u.id&&e.kind===u.kind&&e.model===u.model&&e.bit===u.bit&&e.prerequisite===u.requires&&e.purchase===u.cost&&e.research===u.acqCost&&e.hours===u.hours)),'Actual DLL catalog and UI costs, research bits, dependencies and models agree');
check(walk(context.render({s})).filter(n=>n.type==='img').length===5,'All five Offense cards render preview images');
const [humvee,stryker]=context.ats;
check(!context.atState(s,ground,humvee).research&&context.atState({...s,atState:'available'},ground,humvee).research,'M1167 uses Defense research availability');
check(!context.atState({...s,atState:'researching'},ground,stryker).research,'Research in progress cannot be purchased again from Offense');
check(!context.atState({...s,atState:'acquired'},ground,stryker).place&&context.atState({...s,atState:'acquired'},{...ground,canPlaceM1134:true},stryker).place,'Existing M1134 native placement gate controls Offense action');
ground={...ground,canPlaceM1167:true,canPlaceM1134:true};
calls=[];
for(const card of walk(context.render({s:{...s,atState:'acquired'}})).filter(n=>n.props['data-armor-id']==='m1167_tow'||n.props['data-armor-id']==='m1134_atgm'))
  walk(card).find(n=>n.type==='button'&&String(n.children[0]).startsWith('PLACE')).props.onClick();
check(calls.map(x=>x[2]).join(',')==='2,3'&&calls.every(x=>x[1]==='GroundDefense'),'AT placement uses the existing native kinds');
fs.writeFileSync('Investigation/player-armor-ui-results.json',JSON.stringify({sha256:crypto.createHash('sha256').update(bundle).digest('hex').toUpperCase(),checks:records.length,allPassed:records.every(r=>r.passed),results:records},null,2));process.exitCode=records.every(r=>r.passed)?0:1;
