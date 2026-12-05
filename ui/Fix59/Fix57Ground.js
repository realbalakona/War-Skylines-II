// Fix57 UI: every ground unit has its own research node, picture and Defense-page card, the Offense
// research page uses the same tree as Defense, and the ground panels use the War Room styling.
const GROUND_ART=Object.freeze({/*FIX57_ART*/});
const GROUND_UNIT_DEFS=Object.freeze([
  {id:'btr82a_player',category:'armor',kind:4,model:'BTR82A',name:'BTR-82A',type:'WHEELED ARMORED CARRIER',cost:45000,acqCost:90000,acqBit:268435456,hours:4,crew:3,slots:1,ammoLabel:'30 mm',range:'300 m',armament:'30 mm 2A72 autocannon in bursts, 7.62 mm machine gun',armor:'Light steel hull. Stops rifle and machine-gun fire; 25 mm rounds and anything heavier go through.',best:'Light armor and carriers',deps:[],x:75,y:140,description:'Fast wheeled carrier with a 30 mm autocannon. It screens the tanks, keeps behind them in contact and finishes off light vehicles.'},
  {id:'bmp3_player',category:'armor',kind:9,model:'BMP3',name:'BMP-3',type:'INFANTRY FIGHTING VEHICLE',cost:70000,acqCost:140000,groundBit:1,hours:6,crew:3,slots:1,ammoLabel:'100 + 30 mm',range:'360 m gun, 500 m missile',armament:'100 mm gun-launcher firing Arkan guided missiles, coaxial 30 mm autocannon',armor:'Aluminium hull with a steel front. Ammunition and fuel sit beside the crew, so a penetration often starts a fire.',best:'Light armor; Arkan missiles against tanks',deps:['btr82a_player'],x:75,y:300,description:'Tracked fighting vehicle whose 100 mm launcher fires Arkan guided missiles, giving a light unit a real anti-tank punch.'},
  {id:'m2a3_player',category:'armor',kind:10,model:'M2A3Bradley',name:'M2A3 Bradley',type:'INFANTRY FIGHTING VEHICLE',cost:85000,acqCost:170000,groundBit:2,hours:7,crew:3,slots:1,ammoLabel:'25 mm + TOW',range:'340 m gun, 550 m missile',armament:'25 mm Bushmaster chain gun, twin TOW-2 launcher',armor:'Spaced steel and aluminium with add-on tiles. Stops autocannon fire from the front.',best:'Light armor; TOW missiles against tanks',deps:['bmp3_player'],x:75,y:460,description:'Tracked fighting vehicle with a 25 mm chain gun and two ready TOW missiles. Tougher than the BMP-3 and accurate on the move.'},
  {id:'t90a_player',category:'armor',kind:5,model:'T90A',name:'T-90A',type:'MAIN BATTLE TANK',cost:110000,acqCost:220000,acqBit:536870912,hours:8,crew:3,slots:1,ammoLabel:'125 mm',range:'500 m gun, 550 m missile',armament:'125 mm 2A46M-5 gun with autoloader, Invar-M gun-launched missiles',armor:'Composite front under Kontakt-5 reactive tiles. The carousel autoloader can detonate if a round gets inside.',best:'Tanks and fighting vehicles',deps:['btr82a_player'],x:375,y:300,description:'Main battle tank with a 125 mm gun and Invar-M missiles. Its reactive armor defeats many hits to the front; the sides and roof are much weaker.'},
  {id:'m1a2_player',category:'armor',kind:6,model:'M1A2Abrams',name:'M1A2 Abrams',type:'MAIN BATTLE TANK',cost:150000,acqCost:300000,acqBit:1073741824,hours:10,crew:4,slots:1,ammoLabel:'120 mm',range:'500 m',armament:'120 mm M256 smoothbore gun, 12.7 mm and 7.62 mm machine guns',armor:'Composite armor with depleted-uranium inserts. Ready rounds sit in a bustle that vents an explosion away from the crew.',best:'Tanks',deps:['t90a_player'],x:375,y:460,description:'Heavy main battle tank with the strongest front armor and the fastest reload. It usually survives an ammunition fire.'},
  {id:'eastern_battalion',category:'formations',kind:11,name:'Eastern armored battalion',type:'ARMORED BATTALION',cost:365000,acqCost:260000,groundBit:4,hours:8,crew:15,slots:5,ammoLabel:'5 vehicles',range:'300-550 m',members:'2 × T-90A, 2 × BMP-3, 1 × BTR-82A',armament:'2 × 125 mm gun and missiles, 2 × 100 mm launcher, 3 × 30 mm cannon',armor:'Two tanks lead; the three carriers follow and keep behind them in contact.',best:'Meeting an enemy formation head on',deps:['t90a_player','bmp3_player'],x:675,y:460,description:'Two T-90A tanks, two BMP-3 and one BTR-82A placed together and commanded as one group. Select it with Alt and its number.'},
  {id:'western_battalion',category:'formations',kind:12,name:'Western armored battalion',type:'ARMORED BATTALION',cost:485000,acqCost:340000,groundBit:8,hours:10,crew:17,slots:5,ammoLabel:'5 vehicles',range:'340-550 m',members:'2 × M1A2 Abrams, 3 × M2A3 Bradley',armament:'2 × 120 mm gun, 3 × 25 mm cannon with TOW missiles',armor:'Two tanks lead; the three Bradleys follow and keep behind them in contact.',best:'Meeting an enemy formation head on',deps:['m1a2_player','m2a3_player'],x:675,y:620,description:'Two M1A2 Abrams and three M2A3 Bradley placed together and commanded as one group. Select it with Alt and its number.'},
  {id:'eastern_battery',category:'artillery',kind:16,name:'2S19 Msta-S battery',type:'ARTILLERY BATTERY',cost:300000,acqCost:240000,groundBit:16,hours:8,crew:10,slots:2,ammoLabel:'152 mm',range:'3.6 km',members:'2 × 2S19 Msta-S',armament:'152 mm 2A64 howitzer',armor:'Light armor. Keep it behind your tanks.',best:'Enemy howitzers, then formations',deps:['t90a_player'],x:975,y:460,description:'Two self-propelled howitzers that shell enemy formations up to 3.6 km away, enemy howitzers first. Attach the battery to a battalion to move it with the group.'},
  {id:'western_battery',category:'artillery',kind:15,name:'PzH 2000 battery',type:'ARTILLERY BATTERY',cost:380000,acqCost:320000,groundBit:32,hours:10,crew:10,slots:2,ammoLabel:'155 mm',range:'3.6 km',members:'2 × PzH 2000',armament:'155 mm L52 howitzer',armor:'Light armor. Keep it behind your tanks.',best:'Enemy howitzers, then formations',deps:['m1a2_player','eastern_battery'],x:975,y:620,description:'Two fast-firing PzH 2000 howitzers that shell enemy formations up to 3.6 km away, enemy howitzers first. Attach the battery to a battalion to move it with the group.'}
]);
const GROUND_UNITS_BY_ID=Object.freeze(GROUND_UNIT_DEFS.reduce((m,u)=>{m[u.id]=u;return m;},{}));
const GROUND_CATEGORY_IDS=Object.freeze(['armor','formations','artillery']);
const OFFENSE_TREE_COLUMNS=Object.freeze([
  {name:'Armored Carriers',x:10,width:300,summary:'Wheeled and tracked carriers that screen the tanks and hunt light armor.'},
  {name:'Main Battle Tanks',x:310,width:300,summary:'Heavy armor that wins the gun duel and leads every assault.'},
  {name:'Formations',x:610,width:300,summary:'Tanks and carriers placed and commanded together as one battalion.'},
  {name:'Artillery',x:910,width:300,summary:'Self-propelled howitzers that strike enemy formations from 3.6 km.'}
]);
const OFFENSE_TREE_SIZE=Object.freeze({width:1220,height:780});
function groundArt(u){
  if(!u)return null;
  if(GROUND_ART[u.id])return GROUND_ART[u.id];
  return u.model&&typeof OFFENSE_PREVIEWS!=='undefined'&&OFFENSE_PREVIEWS[u.model]||null;
}
function groundUnitOwned(s,u){
  if(!u)return false;
  if(u.groundBit)return !!(Number(s&&s.groundResearchMask||0)&u.groundBit);
  return !!(Number(s&&s.acquisitionMask||0)&Number(u.acqBit||0));
}
// The C# side reports a running ground project as int.MinValue | bit in defenseResearchBit.
function groundResearchKey(u){return u?(u.groundBit?(-2147483648|u.groundBit):Number(u.acqBit||0)):0;}
function offenseNodeState(s,u){
  if(!u)return 'locked';
  if(groundUnitOwned(s,u))return 'acquired';
  if(Number(s&&s.defenseResearchBit||0)===groundResearchKey(u))return 'researching';
  return (u.deps||[]).every(id=>groundUnitOwned(s,GROUND_UNITS_BY_ID[id]))?'available':'locked';
}
function offenseRequirements(u){
  const seen=new Set(),out=[];
  const walk=id=>{const p=GROUND_UNITS_BY_ID[id];if(!p||seen.has(id))return;seen.add(id);(p.deps||[]).forEach(walk);out.push(p.name);};
  (u&&u.deps||[]).forEach(walk);
  return out;
}
function groundSlotsUsed(g){return (Array.isArray(g&&g.defenders)?g.defenders:[]).filter(d=>Number(d.health)>0).length;}
function groundUnitPlaceState(g,u){
  if(!u)return {place:false,label:'PLACE UNIT',reason:''};
  if(!g||!g.ready)return {place:false,label:'LOAD A CITY',reason:'Ground units can be placed once a city is loaded.'};
  let info=null;
  if(u.category==='formations'||u.category==='artillery'){
    const list=g.commands&&Array.isArray(g.commands.battalions)?g.commands.battalions:[];
    const b=list.find(x=>Number(x.kind)===u.kind);
    info=b?{place:!!b.place,reason:String(b.reason||'')}:null;
  }else{
    const list=Array.isArray(g.armorKinds)?g.armorKinds:[];
    const k=list.find(x=>Number(x.kind)===u.kind);
    info=k?{place:!!k.place,reason:String(k.reason||'')}:null;
  }
  if(!info)return {place:false,label:'NOT READY',reason:'Waiting for the ground system.'};
  if(info.place)return {place:true,label:'PLACE UNIT',reason:''};
  const r=info.reason;
  const label=/slot|maximum|limit/i.test(r)?'NO FREE SLOTS':/fund/i.test(r)?'INSUFFICIENT FUNDS':/research/i.test(r)?'RESEARCH REQUIRED':/model|package/i.test(r)?'MODEL MISSING':'NOT READY';
  return {place:false,label,reason:r};
}
function groundCategoryCount(g,id){
  const groups=g&&g.commands&&Array.isArray(g.commands.groups)?g.commands.groups:[];
  if(id==='formations')return groups.filter(b=>!b.battery).length;
  if(id==='artillery')return groups.filter(b=>!!b.battery).length;
  const names=GROUND_UNIT_DEFS.filter(u=>u.category==='armor').map(u=>u.name);
  return (Array.isArray(g&&g.defenders)?g.defenders:[]).filter(d=>Number(d.health)>0&&names.some(n=>String(d.name||'').startsWith(n))).length;
}
// Defense-page cards for the ground units (same card, picture and PLACE flow as the air defenses).
GROUND_UNIT_DEFS.forEach(u=>{
  DEFENSE_UNITS[u.id]=Object.assign({},u,{glyph:u.category==='armor'?'tank':u.category==='artillery'?'artillery':'formation',trigger:'GroundDefense',placementKind:u.kind,ground:true,image:groundArt(u),resupply:0,resupplyTime:0});
});

function GroundTreeNodeArt({img,locked,glyph}){
  return img?React.createElement('div',{style:{position:'absolute',left:'6rem',right:'28rem',top:0,bottom:0,backgroundImage:'url('+img+')',backgroundPosition:'center',backgroundSize:'contain',backgroundRepeat:'no-repeat',opacity:locked?.75:1,pointerEvents:'none'}}):
    React.createElement('div',{style:{position:'absolute',left:'50%',top:'50%',transform:'translate(-50%,-50%)'}},React.createElement(DefenseGlyph,{kind:glyph,size:26,color:C.dim}));
}
function OffenseResearchNode({node,s,selected,onSelect,onHover}){
  const state=offenseNodeState(s,node),img=groundArt(node),shown=state==='researching'?'available':state;
  return React.createElement('button',{type:'button',className:'wsii-equipment-node','data-acq-node':'1','data-offense-id':node.id,'data-acq-state':shown,onClick:()=>onSelect(node.id),onMouseEnter:()=>onHover(node.id),onMouseLeave:()=>onHover(''),style:{position:'absolute',left:node.x+'rem',top:node.y+'rem',width:'170rem',height:'100rem',padding:0,border:'2rem solid '+(selected?'#f0cd77':state==='acquired'?'#81936b':'#827e63'),backgroundColor:'#3b4531',color:C.text,display:'flex',flexDirection:'column',textAlign:'left',overflow:'hidden',cursor:'pointer'}},
    React.createElement('div',{style:{height:'24rem',padding:'5rem 7rem 2rem',fontSize:'9.5rem',fontWeight:850,whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis',width:'100%'}},React.createElement('span',null,node.name)),
    React.createElement('div',{style:{height:'49rem',width:'100%',position:'relative'}},
      React.createElement(GroundTreeNodeArt,{img,locked:state==='locked',glyph:DEFENSE_UNITS[node.id]?DEFENSE_UNITS[node.id].glyph:'tank'}),
      React.createElement('div',{style:{position:'absolute',right:'4rem',top:0,width:'20rem',height:'46rem',display:'flex',flexDirection:'column',gap:'2rem'}},['defense','industry','administration'].map(kind=>React.createElement('div',{key:kind,style:{height:'14rem',border:'1rem solid #79755c',background:'linear-gradient(#626850,#282e22)',display:'flex',alignItems:'center',justifyContent:'center'}},React.createElement(CommandEmblem,{kind,size:11}))))
    ),
    React.createElement('div',{style:{display:'flex',width:'100%',padding:'5rem 7rem 3rem',justifyContent:'space-between',alignItems:'center',fontSize:'7.5rem',fontWeight:800}},React.createElement('span',null,currency(acquisitionDisplayCost(s,node))),React.createElement('span',null,state==='acquired'?'✓ ACQUIRED':state==='researching'?'RESEARCHING':state==='available'?'AVAILABLE':'LOCKED'))
  );
}
function OffenseResearchDetail({node,s,selected=false,onClose}){
  if(!node)return null;
  const state=offenseNodeState(s,node),img=groundArt(node),requirements=offenseRequirements(node);
  const unlimited=String(s.economyMode||'Integrated')==='Unlimited',funds=Math.max(0,Number(s.militaryFunds||0)),cost=acquisitionDisplayCost(s,node);
  const resourcesOkay=unlimited||funds>=cost,busy=!!Number(s.defenseResearchBit||0),clock=Number(s.researchNow||0)>0;
  const enabled=!!clock&&state==='available'&&resourcesOkay&&!busy;
  const label=state==='acquired'?'ACQUIRED':state==='researching'?'RESEARCHING - '+researchRemainingLabel(s.defenseResearchDue,s.researchNow):busy?'RESEARCH BUSY':state==='locked'?'LOCKED':!resourcesOkay?'INSUFFICIENT FUNDS':!clock?'CITY CLOCK NOT READY':'RESEARCH - '+researchDurationLabel(node.hours,s);
  const where=node.category==='armor'?'Armor':node.category==='artillery'?'Artillery':'Formations';
  const row=(k,v,accent)=>React.createElement(WarRoomMetric,{key:k,label:k,value:v,accent});
  const block=(k,v)=>React.createElement('div',{key:k,style:{padding:'5.2rem 7rem 6.5rem',borderBottom:'1rem solid rgba(255,255,255,.055)'}},React.createElement('div',{style:{fontSize:'8.6rem',color:C.muted,marginBottom:'3rem'}},k),React.createElement('div',{style:{fontSize:'9rem',fontWeight:800,color:C.text,lineHeight:1.3}},v));
  return React.createElement('div',{'data-acq-detail':'1','data-offense-detail':node.id,className:'wsii-dossier',onMouseDown:e=>{if(selected&&e&&e.stopPropagation)e.stopPropagation();},style:{position:'absolute',right:'12rem',top:'56rem',zIndex:18,width:'262rem',maxHeight:'85%',overflowY:'auto',padding:'10rem',boxSizing:'border-box',borderRadius:'6rem',border:'1.2rem solid '+(selected?'#e79a42':C.borderStrong),pointerEvents:selected?'auto':'none'}},
    onClose?React.createElement('button',{type:'button','aria-label':'Close unit details',onClick:onClose,style:{float:'right',width:'22rem',height:'22rem',marginLeft:'6rem',border:'1rem solid #7d704e',padding:0,fontSize:'16rem'}},'×'):null,
    React.createElement('div',{style:{display:'flex',alignItems:'center',justifyContent:'space-between',gap:'8rem'}},
      React.createElement('div',{style:{fontSize:'11.5rem',fontWeight:900,minWidth:0,overflow:'hidden',textOverflow:'ellipsis',whiteSpace:'nowrap'}},node.name),
      React.createElement('div',{style:{fontSize:'6.8rem',fontWeight:900,letterSpacing:'.5rem',flex:'0 0 auto'}},state.toUpperCase())),
    React.createElement('div',{style:{marginTop:'3rem',fontSize:'7.2rem',fontWeight:850,letterSpacing:'.5rem'}},node.type),
    img?React.createElement('div',{style:{height:'92rem',marginTop:'7rem',position:'relative',borderRadius:'4rem',background:'rgba(0,0,0,.13)',overflow:'hidden'}},React.createElement('div',{style:{position:'absolute',left:'4rem',right:'4rem',top:'3rem',bottom:'3rem',backgroundImage:'url('+img+')',backgroundSize:'contain',backgroundPosition:'center center',backgroundRepeat:'no-repeat',opacity:state==='locked'?.5:1}})):null,
    React.createElement('div',{style:{marginTop:'7rem',fontSize:'7.7rem',lineHeight:1.42}},node.description),
    React.createElement('div',{style:{marginTop:'8rem',paddingTop:'7rem',borderTop:'1rem solid rgba(255,255,255,.08)'}},
      row('Research cost',currency(cost),resourcesOkay?C.bright:C.danger),
      row('Research time',researchDurationLabel(node.hours,s)),
      row('Unit cost',currency(node.cost)),
      row('Ground-unit slots',String(node.slots)+' of 12'),
      row('Crew',String(node.crew)),
      row('Game range',node.range),
      node.members?block('Vehicles',node.members):null,
      block('Armament',node.armament),
      block('Armor',node.armor),
      block('Best against',node.best)),
    React.createElement('div',{style:{marginTop:'8rem',fontSize:'7rem',fontWeight:850,letterSpacing:'.55rem'}},'REQUIRES'),
    React.createElement('div',{style:{marginTop:'4rem',fontSize:'7.5rem',lineHeight:1.4}},requirements.length?requirements.join('  •  '):'No prerequisite'),
    React.createElement('button',{type:'button','data-offense-research':node.id,disabled:!enabled,onMouseDown:e=>{if(e&&e.stopPropagation)e.stopPropagation();},onClick:e=>{if(e&&e.stopPropagation)e.stopPropagation();if(enabled){wsiiSfx('purchase');api.trigger(NS,'AcquireDefense',node.id);}else wsiiSfx('insufficient_resources');},style:{width:'100%',height:'31rem',marginTop:'10rem',borderRadius:'4rem',border:'1rem solid '+(enabled?C.borderStrong:C.border),fontSize:'7.6rem',fontWeight:900,letterSpacing:'.55rem',display:'flex',alignItems:'center',justifyContent:'center',cursor:enabled?'pointer':'not-allowed',pointerEvents:selected?'auto':'none'}},label),
    React.createElement('div',{style:{marginTop:'5rem',fontSize:'6.5rem',lineHeight:1.35}},'Researching unlocks this unit for every placement in this city. Place it from Defense > '+where+'; the unit cost is charged when it is placed.')
  );
}

// Defense page: what is deployed in a ground category and what the selected card needs.
function GroundForcesOverview({g,category,selected,onClose}){
  const used=groundSlotsUsed(g),ready=!!(g&&g.ready);
  const groups=g&&g.commands&&Array.isArray(g.commands.groups)?g.commands.groups:[];
  const place=selected&&selected.ground?groundUnitPlaceState(g,selected):null;
  const action=(label,value,enabled,key)=>React.createElement('button',{key,type:'button',className:'wsii-period-control',disabled:!enabled,onClick:()=>{if(!enabled)return;api.trigger(NS,'GroundDefense',value);if(onClose)onClose();},style:{flex:1,height:'27rem',border:'1rem solid '+(enabled?C.borderStrong:C.border),background:enabled?'rgba(58,69,56,.74)':'rgba(20,25,20,.55)',color:enabled?C.text:C.dim,fontSize:'7.6rem',fontWeight:850,letterSpacing:'.45rem',cursor:enabled?'pointer':'not-allowed',pointerEvents:'auto'}},label);
  let rows;
  if(category==='armor'){
    const names=GROUND_UNIT_DEFS.filter(u=>u.category==='armor').map(u=>u.name);
    const list=(Array.isArray(g&&g.defenders)?g.defenders:[]).filter(d=>Number(d.health)>0&&names.some(n=>String(d.name||'').startsWith(n)));
    rows=list.map(d=>{const h=Math.max(0,Math.min(100,Number(d.health||0)));return React.createElement('div',{key:String(d.id),'data-ground-row':String(d.id),style:{padding:'4rem 0',borderBottom:'1rem solid rgba(255,255,255,.055)'}},
      React.createElement('div',{style:{display:'flex',justifyContent:'space-between',gap:'6rem',fontSize:'8.4rem'}},React.createElement('span',{style:{fontWeight:800,color:C.text}},String(d.name||'Vehicle')),React.createElement('span',{style:{color:h<40?C.danger:h<75?C.detected:C.bright,fontWeight:800}},Math.round(h)+'%')),
      React.createElement('div',{style:{height:'4rem',marginTop:'3rem',background:'rgba(255,255,255,.10)',borderRadius:'3rem',overflow:'hidden'}},React.createElement('div',{style:{height:'100%',width:h+'%',background:h<40?C.danger:h<75?C.detected:C.bright}})),
      d.detail?React.createElement('div',{style:{marginTop:'2rem',fontSize:'7.4rem',color:C.dim}},String(d.detail)):null);});
  }else{
    rows=groups.filter(b=>category==='artillery'?!!b.battery:!b.battery).map(b=>{const alive=Number(b.alive||0),size=Number(b.size||alive);return React.createElement('div',{key:String(b.id),'data-ground-row':'group-'+b.id,style:{padding:'4rem 0',borderBottom:'1rem solid rgba(255,255,255,.055)'}},
      React.createElement('div',{style:{display:'flex',justifyContent:'space-between',gap:'6rem',fontSize:'8.4rem'}},React.createElement('span',{style:{fontWeight:800,color:C.text}},String(b.name||('Group '+b.id))+(b.hotkey?' · Alt+'+b.hotkey:'')),React.createElement('span',{style:{color:alive<size?C.detected:C.bright,fontWeight:800}},alive+'/'+size)),
      b.status?React.createElement('div',{style:{marginTop:'2rem',fontSize:'7.4rem',color:C.dim}},String(b.status)):null);});
  }
  return React.createElement('div',{'data-ground-overview':category,style:{display:'flex',flexDirection:'column',height:'100%',minHeight:0}},
    React.createElement(DefenseProgress,{label:'Ground-unit slots',icon:category==='armor'?'tank':category==='artillery'?'artillery':'formation',current:used,capacity:12,unit:'slots used'}),
    place&&!place.place&&place.reason?React.createElement('div',{'data-ground-reason':'1',style:{margin:'6rem 0',padding:'6rem 7rem',border:'1rem solid '+C.border,borderRadius:'3rem',fontSize:'8rem',lineHeight:1.4,color:C.detected}},selected.name+': '+place.reason):null,
    React.createElement('div',{className:'wsii-scrollbars','data-wsii-scroll':'1',style:{flex:'1 1 auto',minHeight:0,overflowY:'auto',marginTop:'4rem',pointerEvents:'auto'}},
      rows.length?rows:React.createElement('div',{style:{padding:'14rem 4rem',fontSize:'8.4rem',color:C.dim,textAlign:'center',lineHeight:1.45}},category==='armor'?'No tanks or carriers deployed.':category==='artillery'?'No batteries deployed.':'No battalions deployed.')),
    React.createElement('div',{style:{display:'flex',gap:'5rem',marginTop:'6rem'}},action('COMMAND',7,ready,'cmd'),action('REMOVE UNIT',0,ready&&used>0,'rm')),
    React.createElement('div',{style:{marginTop:'5rem',fontSize:'7.2rem',lineHeight:1.4,color:C.dim}},'While placing: R rotates, Shift+R turns back, right-click or Esc cancels.')
  );
}
function GroundStatBlock({label,value}){
  return React.createElement('div',{style:{padding:'5rem 0',borderBottom:'1rem solid rgba(255,255,255,.055)'}},React.createElement('div',{style:{fontSize:'9.4rem',color:C.muted}},label),React.createElement('div',{style:{marginTop:'2rem',fontSize:'10rem',fontWeight:700,lineHeight:1.35,color:C.text}},value));
}
function GroundUnitStats({unit}){
  const rows=[['Cost',currency(unit.cost),C.bright],['Crew',String(unit.crew)],['Ground-unit slots',String(unit.slots)+' of 12'],['Game range',unit.range]];
  return React.createElement('div',{style:{marginTop:'5rem'}},
    ...rows.map(([label,value,accent])=>React.createElement(Stat,{key:label,label,value,accent})),
    unit.members?React.createElement(GroundStatBlock,{label:'Vehicles',value:unit.members}):null,
    React.createElement(GroundStatBlock,{label:'Armament',value:unit.armament}),
    React.createElement(GroundStatBlock,{label:'Armor',value:unit.armor}),
    React.createElement(Stat,{label:'Best Against',value:unit.best,accent:C.bright}));
}

// In-world placement panel, styled like the selected-defense panel.
const GROUND_PLACEMENT_TITLES=Object.freeze({0:'REMOVE GROUND UNIT',1:'STATIONARY TOW',2:'M1167 TOW',3:'M1134 STRYKER ATGM',4:'BTR-82A',5:'T-90A',6:'M1A2 ABRAMS',9:'BMP-3',10:'M2A3 BRADLEY',11:'EASTERN ARMORED BATTALION',12:'WESTERN ARMORED BATTALION',15:'PZH 2000 BATTERY',16:'2S19 MSTA-S BATTERY'});
function groundPlacementArt(kind){
  const u=GROUND_UNIT_DEFS.find(x=>x.kind===kind);
  if(u)return groundArt(u);
  const id={1:'stationary_tow',2:'m1167_tow',3:'m1134_atgm'}[kind];
  return id&&DEFENSE_UNITS[id]?DEFENSE_UNITS[id].image:null;
}
function GroundPlacementPanel({g}){
  const kind=Number(g&&g.placementKind),img=groundPlacementArt(kind),removing=kind===0;
  const msg=String(g&&g.placementMessage||''),blocked=/block|not |cannot|keep |occup|insufficient|need|research|too /i.test(msg)&&!/valid/i.test(msg);
  const key=k=>React.createElement('span',{style:{display:'inline-block',minWidth:'15rem',padding:'1rem 4rem',marginRight:'4rem',border:'1rem solid '+C.borderStrong,borderRadius:'2rem',background:'rgba(0,0,0,.35)',color:C.text,fontSize:'7.6rem',fontWeight:850,textAlign:'center'}},k);
  const hint=(k,t)=>React.createElement('span',{key:t,style:{display:'inline-flex',alignItems:'center',marginRight:'10rem',fontSize:'8rem',color:C.muted}},key(k),t);
  const action=(label,name,value)=>React.createElement('button',{key:label,type:'button',className:'wsii-period-control',onClick:()=>api.trigger(NS,name,value),style:{flex:1,height:'27rem',border:'1rem solid '+C.borderStrong,background:'rgba(58,69,56,.74)',color:C.text,fontSize:'8rem',fontWeight:850,letterSpacing:'.45rem',cursor:'pointer',pointerEvents:'auto'}},label);
  return React.createElement('div',{className:'wsii-root','data-ground-placement':String(kind),style:{position:'fixed',left:'50%',transform:'translateX(-50%)',top:'62rem',zIndex:1500,width:'380rem',padding:'9rem 10rem',borderRadius:'6rem',border:'1.2rem solid '+C.borderStrong,backgroundColor:C.green,backgroundImage:'linear-gradient(rgba(20,23,20,.36),rgba(20,23,20,.36)),url('+CAMO_URI+')',backgroundSize:'147rem 147rem',boxShadow:'-8rem 9rem 25rem rgba(0,0,0,.55)',color:C.text,pointerEvents:'auto'}},
    React.createElement('div',{style:{display:'flex',gap:'9rem',alignItems:'center'}},
      img?React.createElement('div',{style:{width:'84rem',height:'48rem',flex:'0 0 84rem',borderRadius:'3rem',border:'1rem solid '+C.border,backgroundColor:'rgba(0,0,0,.25)',backgroundImage:'url('+img+')',backgroundSize:'cover',backgroundPosition:'center'}}):null,
      React.createElement('div',{style:{flex:1,minWidth:0}},
        React.createElement('div',{style:{fontSize:'7.4rem',fontWeight:850,letterSpacing:'.7rem',color:C.dim}},removing?'SELECT A UNIT TO REMOVE':'PLACING'),
        React.createElement('div',{style:{fontSize:'11.5rem',fontWeight:900,letterSpacing:'.4rem',whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},GROUND_PLACEMENT_TITLES[kind]||'GROUND UNIT'),
        !removing?React.createElement('div',{style:{fontSize:'8.4rem',color:C.muted,marginTop:'2rem'}},'Facing '+Math.round(Number(g&&g.placementYaw||0))+'°'):null)),
    msg?React.createElement('div',{'data-placement-message':'1',style:{marginTop:'7rem',padding:'5rem 7rem',borderRadius:'3rem',border:'1rem solid '+(blocked?'rgba(207,129,113,.6)':C.border),background:blocked?'rgba(90,30,24,.35)':'rgba(0,0,0,.22)',fontSize:'8.6rem',lineHeight:1.35,color:blocked?C.danger:C.text}},msg):null,
    React.createElement('div',{style:{marginTop:'7rem'}},removing?[hint('LMB','remove (no refund)'),hint('Esc','cancel')]:[hint('LMB','place'),hint('R','rotate'),hint('⇧R','back'),hint('Esc','cancel')]),
    React.createElement('div',{style:{display:'flex',gap:'5rem',marginTop:'7rem'}},[action('CANCEL','GroundPlacementCancel',0)])
  );
}

// Ground Invasion page in the War Room layout: summary strip, wave control, forces and the enemy list.
function GroundOperationsPage({s,onClose}={}){
  const g=parse(api.useValue(groundBinding)),enemies=Array.isArray(g.vehicles)?g.vehicles:[];
  const used=groundSlotsUsed(g),ready=!!g.ready;
  const action=(label,trigger,value,enabled,key)=>React.createElement('button',{key:key||label,type:'button',className:'wsii-period-control',disabled:!enabled,onClick:()=>{if(!enabled)return;api.trigger(NS,trigger,value);if(trigger==='GroundDefense'&&onClose)onClose();},style:{height:'28rem',padding:'0 11rem',margin:'0 6rem 6rem 0',border:'1rem solid '+(enabled?C.borderStrong:C.border),background:enabled?'linear-gradient(180deg,rgba(67,78,65,.96),rgba(43,51,43,.98))':'rgba(20,25,20,.55)',color:enabled?C.text:C.dim,fontSize:'8.4rem',fontWeight:850,letterSpacing:'.45rem',cursor:enabled?'pointer':'not-allowed',pointerEvents:'auto'}},label);
  const waveReady=ready&&g.assetsReady&&!g.active&&!g.searching&&!(Number(g.nextWave)>0);
  return React.createElement('div',{'data-ground-page':'fix57',className:'wsii-scrollbars','data-wsii-scroll':'1',style:{height:'100%',overflowY:'auto',boxSizing:'border-box',padding:'7rem 8rem 8rem',display:'flex',flexDirection:'column',gap:'7rem',color:C.text}},
    React.createElement('div',{style:{height:'58rem',flex:'0 0 58rem',display:'flex',border:'1rem solid '+C.border,borderRadius:'5rem',background:'rgba(7,13,8,.34)',overflow:'hidden'}},
      React.createElement(DefenseSummaryMetric,{label:'Wave',value:String(Number(g.wave||0)),sub:g.active?'In progress':Number(g.nextWave)>0?'Next in '+Math.ceil(Number(g.nextWave))+'s':'Ready',glyph:'warning',color:g.active?C.danger:C.bright}),
      React.createElement(DefenseSummaryMetric,{label:'Enemy vehicles',value:String(Number(g.units||0)),sub:'On the map',glyph:'tank',color:Number(g.units||0)?C.danger:C.dim}),
      React.createElement(DefenseSummaryMetric,{label:'Your ground units',value:used+' / 12',sub:'Slots used',glyph:'formation',color:C.text}),
      React.createElement(DefenseSummaryMetric,{label:'City breaches',value:String(Number(g.breaches||0)),sub:'All waves',glyph:'building',color:Number(g.breaches||0)?C.danger:C.dim}),
      React.createElement(DefenseSummaryMetric,{label:'Units lost',value:String(Number(g.defensesLost||0)),sub:'All waves',glyph:'shield',color:Number(g.defensesLost||0)?C.detected:C.dim})),
    React.createElement('div',{style:{display:'flex',gap:'7rem',alignItems:'flex-start',flex:'0 0 auto'}},
      React.createElement(WarRoomCard,{title:'Wave control',style:{flex:'1 1 0',minWidth:0,alignSelf:'stretch'}},
        React.createElement('div',{style:{fontSize:'9.4rem',lineHeight:1.5,color:C.muted,marginBottom:'8rem'}},g.message||'Waiting for the ground system...'),
        action('LAUNCH WAVE','GroundStartWave',0,waveReady),
        action(g.automatic?'AUTO WAVES: ON':'AUTO WAVES: OFF','GroundAutomatic',g.automatic?0:1,ready&&g.assetsReady),
        action(g.paused?'RESUME BATTLE':'PAUSE BATTLE','GroundPause',g.paused?0:1,ready),
        action('GO TO ENEMY','GroundFocus',0,!!g.active),
        action('CLEAR WAVE','GroundClear',0,ready),
        action(g.animatedModels?'ANIMATED MODELS: ON':'ANIMATED MODELS: OFF','GroundAnimated',g.animatedModels?0:1,ready&&!g.active),
        React.createElement('div',{style:{fontSize:'8rem',lineHeight:1.45,color:C.dim}},'Enemy waves follow roads toward the city, halt to fire, flank light units around your tanks and pop smoke when missiles fly. Automatic waves wait 90 simulation seconds.')),
      React.createElement(WarRoomCard,{title:'Your forces',style:{flex:'1 1 0',minWidth:0,alignSelf:'stretch'}},
        React.createElement('div',{style:{fontSize:'9.4rem',lineHeight:1.5,color:C.muted,marginBottom:'8rem'}},'Research units in Acquisitions > Offense and place them from Defense > Armor, Formations or Artillery. Alt+1-9 selects a battalion; right-click orders it.'),
        action('COMMAND MODE','GroundDefense',7,ready,'cmd'),
        action('REMOVE A UNIT','GroundDefense',0,ready&&used>0,'rm'),
        typeof GroundBattalionList==='function'?React.createElement(GroundBattalionList,{g,ready}):typeof GroundCommandControls==='function'?React.createElement(GroundCommandControls,{g,onClose}):null)),
    React.createElement(WarRoomCard,{title:'Enemy vehicles',style:{flex:'0 0 auto'}},
      enemies.length===0?React.createElement('div',{style:{fontSize:'9rem',color:C.dim,padding:'6rem 0'}},'No enemy vehicles on the map.'):
      enemies.map(v=>{const h=Math.max(0,Math.min(100,Number(v.health||0)));return React.createElement('div',{key:v.id,'data-enemy-row':String(v.id),style:{display:'flex',alignItems:'center',gap:'8rem',padding:'5rem 0',borderBottom:'1rem solid rgba(255,255,255,.055)',fontSize:'9rem'}},
        React.createElement('strong',{style:{width:'120rem',flex:'0 0 120rem',whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},String(v.name||'Vehicle')),
        React.createElement('span',{style:{flex:1,minWidth:0,color:C.muted,whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},String(v.state||'')),
        React.createElement('span',{style:{width:'56rem',textAlign:'right',color:C.dim}},Math.round(Number(v.speed||0)*3.6)+' km/h'),
        React.createElement('div',{style:{width:'80rem',height:'5rem',background:'rgba(255,255,255,.10)',borderRadius:'3rem',overflow:'hidden'}},React.createElement('div',{style:{height:'100%',width:h+'%',background:C.danger,opacity:.85}})),
        React.createElement('span',{style:{width:'34rem',textAlign:'right',fontWeight:800}},Math.round(h)+'%'));})),
    React.createElement('div',{style:{flex:'0 0 auto',fontSize:'8rem',lineHeight:1.5,color:C.dim}},'Placed units, their damage and reload are saved with the city. A wave in progress restarts after loading. Road samples: '+Number(g.roadNodes||0)+'.')
  );
}
