// Fix55d: battalions, multi-select, drawn routes, direct driving, battalion list, guard mode, reinforcement, batteries (selectable,
// attached to battalions), the enemy alert, and a slim selection bar instead of a panel over the map.

function groundCommandView(g){
  const c=g&&g.commands||{},formations=Array.isArray(c.formations)?c.formations:[],orders=Array.isArray(c.orders)?c.orders:[],selected=Number(c.selectedUnitId||0);
  const selectedIds=Array.isArray(c.selectedIds)?c.selectedIds.map(Number):(selected?[selected]:[]);
  return {available:c.available!==false,mode:!!c.mode,selected,selectedIds,routePoints:Number(c.routePoints||0),selectedName:String(c.selectedName||''),message:String(c.message||''),formations,orders,order:orders.find(o=>Number(o.unitId)===selected)||null,battalions:Array.isArray(c.battalions)?c.battalions:[],groups:Array.isArray(c.groups)?c.groups:[],alert:c.alert&&c.alert.active?c.alert:null,slotsUsed:Number(c.slotsUsed||0),slotsTotal:Number(c.slotsTotal||12)};
}

// Test harnesses render without hooks; the game UI always has them.
function groundUiState(v){return React.useState?React.useState(v):[v,()=>{}];}

const GROUND_CMD={selectGroup:1000,addGroup:1100,focusGroup:2000,reinforce:3000,stance:4000,focusEnemy:5000,sendNearest:5001,sendSelected:5002,undoPoint:5003,attach:6000};

// Small side-by-side button. extra.onDone runs after the trigger (used to close the War Skylines window).
function groundSmallButton(label,value,enabled=true,extra={}){
  return React.createElement('button',{type:'button',disabled:!enabled,title:extra.title,'data-small-button':true,onClick:()=>{if(!enabled)return;api.trigger(NS,extra.name||'GroundDefense',value);if(typeof extra.onDone==='function')extra.onDone();},style:{flex:'0 0 auto',width:'auto',minWidth:0,padding:'3rem 8rem',margin:0,border:'1rem solid '+(extra.active?'#7dc8ff':C.borderStrong),background:extra.active?'#2c4656':'#36452e',color:C.text,fontSize:'9rem',fontWeight:700,whiteSpace:'nowrap',cursor:enabled?'pointer':'not-allowed',opacity:enabled?1:.45}},label);
}

// A row of small buttons that wraps inside the panel instead of stretching each button to full width.
function groundButtonRow(...children){
  return React.createElement('div',{'data-button-row':true,style:{display:'flex',flexDirection:'row',flexWrap:'wrap',alignItems:'center',gap:'5rem',margin:'4rem 0'}},...children.filter(Boolean));
}

// One card per battalion or battery: header line, one row of small buttons, the vehicle line.
function GroundBattalionList({g,ready,onClose}){
  const c=groundCommandView(g);
  if(!c.groups.length)return React.createElement('div',{'data-group-list':0,style:{fontSize:'10rem',color:C.dim,margin:'6rem 0'}},'No battalions or batteries placed yet.');
  return React.createElement('div',{'data-group-list':c.groups.length,style:{margin:'6rem 0'}},
    ...c.groups.map(b=>{
      const id=Number(b.id),alive=Number(b.alive||0),size=Number(b.size||alive),hurt=alive<size,attached=Number(b.attached||0);
      return React.createElement('div',{key:String(id),'data-group-id':id,style:{padding:'5rem 8rem',margin:'4rem 0',border:'1rem solid '+(b.selected?'#7dc8ff':C.border),background:b.selected?'rgba(40,70,90,.45)':'rgba(0,0,0,.18)'}},
        React.createElement('div',{style:{display:'flex',justifyContent:'space-between',alignItems:'center',fontSize:'10rem',fontWeight:800}},
          React.createElement('span',null,String(b.name||('Group '+id))+(b.hotkey?' · Alt+'+b.hotkey:'')),
          React.createElement('span',{'data-group-strength':alive+'/'+size,style:{color:hurt?'#ffb46b':C.text}},alive+'/'+size+' alive')),
        React.createElement('div',{'data-group-status':true,style:{fontSize:'9rem',color:/^Stopped|Stuck/.test(String(b.status||''))?'#ff9b7d':C.muted,margin:'2rem 0'}},String(b.status||'')+(b.battery?(attached?' · Attached to Battalion '+attached:' · Not attached'):'')),
        groundButtonRow(
          groundSmallButton('SELECT',GROUND_CMD.selectGroup+id,ready,{active:!!b.selected,onDone:onClose}),
          groundSmallButton(b.selected?'− REMOVE':'+ ADD',GROUND_CMD.addGroup+id,ready,{onDone:onClose}),
          groundSmallButton('GO TO',GROUND_CMD.focusGroup+id,ready,{onDone:onClose}),
          !b.battery&&groundSmallButton(b.guard?'GUARD: ON':'HOLD POSITION',GROUND_CMD.stance+id,ready,{active:!!b.guard,title:b.guard?'Engages enemies within 350 m, then returns':'Only fires from where it stands'}),
          b.battery&&groundSmallButton(attached?'DETACH':'ATTACH',GROUND_CMD.attach+id,ready,{title:attached?'Move this battery on its own':'Attach to the nearest battalion without a battery'}),
          Number(b.missing||0)>0&&groundSmallButton('REINFORCE '+Number(b.missing)+' · '+Number(b.reinforceCost||0).toLocaleString(),GROUND_CMD.reinforce+id,ready&&!!b.reinforce,{title:String(b.reinforceReason||'')}),
          Number(b.missing||0)>0&&!b.reinforce&&React.createElement('span',{style:{fontSize:'9rem',color:C.dim}},String(b.reinforceReason||''))),
        Array.isArray(b.vehicles)&&b.vehicles.length>0&&React.createElement('div',{'data-group-vehicles':true,style:{fontSize:'9rem',color:C.dim}},b.vehicles.join(' · ')));
    }));
}

function GroundCommandControls({g,compact=false,onClose}){
  const c=groundCommandView(g),ready=!!(g&&g.ready)&&c.available;
  const [help,setHelp]=groundUiState(false);
  const selectedOrders=c.orders.filter(o=>c.selectedIds.includes(Number(o.unitId)));
  const button=(label,name,value,enabled=true)=>groundSmallButton(label,value,enabled,{name,onDone:()=>{if((value===7||value===13)&&name==='GroundDefense'&&onClose)onClose();}});
  const title=c.selectedIds.length>1?'SELECTED: '+c.selectedIds.length+' VEHICLES':c.selectedName?'SELECTED: '+c.selectedName:'ARMORED UNIT SELECTION';
  return React.createElement('section',{'data-ground-command-controls':'fix55d',style:{padding:compact?'8rem':'10rem 12rem',marginTop:'12rem',border:'1rem solid '+C.border,color:C.text,background:'rgba(21,30,17,.94)'}},
    React.createElement('div',{style:{display:'flex',justifyContent:'space-between',alignItems:'center'}},
      React.createElement('strong',{style:{fontSize:'12rem'}},title),
      React.createElement('button',{type:'button','data-help-toggle':help?'open':'closed',onClick:()=>setHelp(!help),title:'How selection works',style:{flex:'0 0 auto',width:'auto',padding:'2rem 8rem',border:'1rem solid '+C.border,background:'transparent',color:C.text,fontSize:'11rem',fontWeight:800,cursor:'pointer'}},help?'×':'?')),
    help&&React.createElement('div',{'data-help':true,style:{fontSize:'10rem',lineHeight:1.5,color:C.muted,marginTop:'4rem'}},
      React.createElement('p',{style:{margin:'4rem 0'}},'Click a tank or APC to select its whole battalion (with its attached battery); Shift+click adds or removes another. Alt+1 to Alt+9 select the battalion or battery in that place of the list, Alt+A selects all armor. Selecting does not open this window.'),
      React.createElement('p',{style:{margin:'4rem 0'}},'Click open terrain to move or an enemy circle to attack. Ctrl+click terrain first to draw a route; Backspace removes the last route point; Escape exits. Attached howitzers stop about 100 m behind the battalion and shell the formation it attacks.'),
      React.createElement('p',{style:{margin:'4rem 0'}},'A battery selected on its own drives where you click, and an enemy circle gives it a fire mission (it moves within 3.6 km first if needed). Guarding battalions engage enemies within 350 m by themselves and then return. Batteries without orders shell enemy formations by themselves, enemy howitzers first.')),
    !compact&&!help&&React.createElement('div',{'data-help-summary':true,style:{fontSize:'9rem',lineHeight:1.4,color:C.muted,marginTop:'4rem'}},'Alt+1..9 selects a group from the list (Shift+click adds one); click terrain to move or an enemy circle to attack, Ctrl+click to draw a route. Attack orders engage surviving enemies; orders remain until cancelled or completed. Press ? for all controls.'),
    React.createElement('div',{style:{fontSize:'10rem',lineHeight:1.4,marginTop:'5rem'}},c.message||'Select an armored unit to issue an order.'),
    c.routePoints>0&&React.createElement('div',{'data-route-points':c.routePoints,style:{fontSize:'10rem',color:'#7dff8f'}},'Drawn route: '+c.routePoints+' point'+(c.routePoints===1?'':'s')+'. Click the destination or an enemy circle to finish.'),
    c.order&&React.createElement('div',{'data-attack-status':true,style:{fontSize:'10rem',color:C.text}},(c.order.move?'Move order':'Attack order')+(selectedOrders.length>1?' · '+selectedOrders.length+' vehicles ordered':'')+' · '+String(c.order.status||'Queued')+(c.order.targetId?' · enemy #'+c.order.targetId:'')),
    groundButtonRow(
      !c.mode&&button('SELECT ARMORED UNIT','GroundDefense',7,ready),
      button('SELECT ALL ARMOR','GroundDefense',13,ready),
      button('CANCEL SELECTED ORDER','GroundDefense',8,ready&&(!!c.order||selectedOrders.length>0)),
      c.mode&&button('UNDO ROUTE POINT','GroundDefense',GROUND_CMD.undoPoint,ready&&c.routePoints>0),
      c.mode&&button('CLEAR DRAWN ROUTE','GroundDefense',14,ready&&c.routePoints>0),
      c.mode&&button('EXIT SELECTION','GroundPlacementCancel',0,ready)),
    React.createElement('div',{style:{fontSize:'10rem',fontWeight:800,marginTop:'8rem'}},'YOUR BATTALIONS AND BATTERIES'),
    React.createElement(GroundBattalionList,{g,ready,onClose}),
    !compact&&React.createElement('div',{style:{fontSize:'10rem'}},c.formations.length?c.formations.map(f=>React.createElement('div',{key:String(f.id)},f.name+' #'+f.id+' · '+Number(f.count||0)+' surviving vehicles')):'No active enemy formation.')
  );
}

// Fix55d: while selecting, only this slim bar shows (bottom centre, above the game toolbar). The map stays visible
// and clickable; nothing else opens.
function GroundSelectionBar({g}){
  const c=groundCommandView(g);
  const picked=c.groups.filter(b=>b.selected);
  const name=picked.length===1?String(picked[0].name||'Group'):picked.length>1?picked.length+' groups':c.selectedIds.length?String(c.selectedName||'Vehicle'):'Nothing selected';
  const n=c.selectedIds.length;
  const hint=n?' · Click ground: move · Ctrl+click: route · Backspace: undo · Esc: exit':' · Alt+1..9 or click a vehicle to select · Esc: exit';
  const second=c.routePoints>0?'Route: '+c.routePoints+' point'+(c.routePoints===1?'':'s')+' · click the destination or an enemy circle':c.order?String(c.order.status||'Queued'):'';
  return React.createElement('div',{className:'wsii-root','data-selection-bar':true,style:{position:'fixed',left:'50%',transform:'translateX(-50%)',bottom:'110rem',zIndex:1500,maxWidth:'640rem',padding:'5rem 10rem',background:'rgba(16,24,14,.9)',border:'1rem solid #7f8f66',color:'#eee8d4',fontSize:'10rem',pointerEvents:'auto'}},
    React.createElement('div',{style:{display:'flex',alignItems:'center',gap:'8rem',whiteSpace:'nowrap'}},
      React.createElement('span',{'data-selection-line':true,style:{overflow:'hidden',textOverflow:'ellipsis'}},React.createElement('strong',null,name),(n?' · '+n+' vehicle'+(n===1?'':'s'):'')+hint),
      React.createElement('button',{type:'button','data-selection-exit':true,title:'Exit selection (Esc)',onClick:()=>api.trigger(NS,'GroundPlacementCancel',0),style:{flex:'0 0 auto',width:'auto',padding:'0 6rem',border:'none',background:'transparent',color:'#eee8d4',fontSize:'13rem',fontWeight:800,cursor:'pointer'}},'×')),
    second&&React.createElement('div',{'data-selection-detail':true,style:{fontSize:'9rem',color:'#b9c39c',marginTop:'2rem',whiteSpace:'nowrap',overflow:'hidden',textOverflow:'ellipsis'}},second));
}

// Shown over the map while an enemy formation is on the map; dismissed per formation.
function GroundEnemyAlert({g}){
  const c=groundCommandView(g),[hidden,setHidden]=groundUiState('');
  if(!c.alert||!(g&&g.ready)||hidden===String(c.alert.formationId))return null;
  const a=c.alert,hasArmor=c.groups.some(b=>!b.battery),distance=Number(a.distance);
  return React.createElement('div',{className:'wsii-root','data-enemy-alert':String(a.formationId),style:{position:'fixed',left:'50%',transform:'translateX(-50%)',top:'12rem',zIndex:1600,minWidth:'340rem',maxWidth:'560rem',padding:'8rem 12rem',background:'rgba(70,18,14,.94)',border:'1rem solid #ff7b5e',color:'#fff0e8',fontSize:'11rem',pointerEvents:'auto'}},
    React.createElement('div',{style:{display:'flex',justifyContent:'space-between',fontWeight:900}},
      React.createElement('span',null,'⚠ '+String(a.name||'Enemy formation').toUpperCase()+' · '+Number(a.count||0)+' vehicles'),
      React.createElement('button',{type:'button',onClick:()=>setHidden(String(a.formationId)),style:{flex:'0 0 auto',width:'auto',background:'transparent',border:'none',color:'#fff0e8',fontSize:'12rem',cursor:'pointer'}},'×')),
    React.createElement('div',{style:{fontSize:'10rem',margin:'3rem 0'}},distance>=0?'Nearest of your units: '+String(a.nearest||'')+', '+distance.toLocaleString()+' m away.':'You have no battalions placed.'),
    groundButtonRow(
      groundSmallButton('GO TO ENEMY',GROUND_CMD.focusEnemy),
      groundSmallButton('SEND NEAREST BATTALION',GROUND_CMD.sendNearest,hasArmor),
      c.selectedIds.length>0&&groundSmallButton('SEND SELECTED ('+c.selectedIds.length+')',GROUND_CMD.sendSelected,hasArmor)));
}

function GroundBattalionCard({g}){
  const c=groundCommandView(g),ready=!!(g&&g.ready),free=Math.max(0,c.slotsTotal-c.slotsUsed);
  return React.createElement('section',{'data-ground-battalions':'fix55',style:{padding:'12rem',marginTop:'12rem',border:'1rem solid '+C.borderStrong,color:C.text,background:'rgba(25,32,21,.94)'}},
    React.createElement('strong',{style:{fontSize:'12rem'}},'BATTALIONS AND ARTILLERY BATTERIES'),
    React.createElement('div',{'data-slots':c.slotsUsed+'/'+c.slotsTotal,style:{fontSize:'11rem',fontWeight:800,margin:'6rem 0',color:free<5?'#ffb46b':C.text}},'Ground-unit slots: '+c.slotsUsed+' / '+c.slotsTotal+' used · room for '+Math.floor(free/5)+' more battalion'+(Math.floor(free/5)===1?'':'s')+' and '+Math.floor(free/2)+' more batter'+(Math.floor(free/2)===1?'y':'ies')),
    React.createElement('p',{style:{fontSize:'10rem',lineHeight:1.5,color:C.muted}},'A battalion places two tanks and three armored carriers (5 slots) and is selected as one group. A battery places two howitzers (2 slots); it attaches to the nearest battalion without a battery, follows it and shells what it attacks, and otherwise shells enemy formations within 3.6 km by itself.'),
    ...(c.battalions.length?c.battalions:[]).map(b=>React.createElement('div',{key:String(b.kind),'data-battalion-kind':b.kind,style:{margin:'6rem 0'}},
      React.createElement('div',{style:{fontSize:'11rem',fontWeight:700}},String(b.name||'Battalion')),
      React.createElement('div',{style:{fontSize:'10rem',color:C.muted,lineHeight:1.4}},String(b.description||'')),
      groundButtonRow(React.createElement('button',{type:'button',disabled:!(ready&&b.place),onClick:()=>{if(ready&&b.place)api.trigger(NS,'GroundDefense',Number(b.kind));},style:{flex:'0 0 auto',width:'auto',padding:'6rem 10rem',margin:0,border:'1rem solid '+C.borderStrong,background:'#3b4935',color:C.text,fontSize:'10rem',fontWeight:800,cursor:ready&&b.place?'pointer':'not-allowed',opacity:ready&&b.place?1:.45}},(/battery/i.test(String(b.name||''))?'PLACE BATTERY · ':'PLACE BATTALION · ')+Number(b.cost||0).toLocaleString())),
      !b.place&&React.createElement('div',{style:{fontSize:'10rem',color:C.dim}},String(b.reason||('Requires '+(b.requires||'research')))))),
    !c.battalions.length&&React.createElement('div',{style:{fontSize:'10rem',color:C.dim}},'Load a city to place battalions.')
  );
}
