// Work order 7 executes orders through the shared native planner.

function groundCommandView(g){

  const c=g&&g.commands||{},formations=Array.isArray(c.formations)?c.formations:[],orders=Array.isArray(c.orders)?c.orders:[],selected=Number(c.selectedUnitId||0);

  return {available:c.available!==false,mode:!!c.mode,selected,selectedName:String(c.selectedName||''),message:String(c.message||''),formations,orders,order:orders.find(o=>Number(o.unitId)===selected)||null};

}

function GroundCommandControls({g,compact=false,onClose}){

  const c=groundCommandView(g),ready=!!(g&&g.ready)&&c.available;

  const button=(label,name,value,enabled=true)=>React.createElement('button',{type:'button',disabled:!enabled,onClick:()=>{if(!enabled)return;api.trigger(NS,name,value);if(value===7&&name==='GroundDefense'&&onClose)onClose();},style:{padding:'7rem 10rem',margin:'5rem 7rem 5rem 0',border:'1rem solid '+C.borderStrong,background:'#36452e',color:C.text,fontSize:'10rem',cursor:enabled?'pointer':'not-allowed',opacity:enabled?1:.45}},label);

  return React.createElement('section',{'data-ground-command-controls':'work-order-6',style:{padding:compact?'8rem':'12rem',marginTop:'12rem',border:'1rem solid '+C.border,color:C.text,background:'rgba(21,30,17,.94)'}},

    React.createElement('strong',{style:{fontSize:'12rem'}},c.selectedName?'SELECTED: '+c.selectedName:'ARMORED UNIT SELECTION'),

    !compact&&React.createElement('p',{style:{fontSize:'10rem',lineHeight:1.5,color:C.muted}},'Select a placed tank or APC, then click open terrain to move or an enemy circle to engage. Blue marks your selection and amber shows your order.'),

    React.createElement('div',{style:{fontSize:'10rem',lineHeight:1.5,marginTop:'6rem'}},c.message||'Select an armored unit to issue an order.'),

    React.createElement('div',{style:{fontSize:'10rem',margin:'5rem 0',color:C.muted}},c.order?(c.order.move?'Move order':'Recorded formation: '+c.order.formationId):'No recorded order for the current selection.'),

    c.order&&React.createElement('div',{'data-attack-status':true,style:{fontSize:'10rem',color:C.text}},String(c.order.status||'Queued')+(c.order.targetId?' · enemy #'+c.order.targetId:'')),

    !compact&&React.createElement('div',{style:{fontSize:'10rem'}},c.formations.length?c.formations.map(f=>React.createElement('div',{key:String(f.id)},f.name+' #'+f.id+' · '+Number(f.count||0)+' surviving vehicles')):'No active enemy formation.'),

    !c.mode&&button('SELECT ARMORED UNIT','GroundDefense',7,ready),

    button('CANCEL SELECTED ORDER','GroundDefense',8,ready&&!!c.order),

    c.mode&&button('EXIT SELECTION','GroundPlacementCancel',0,ready),

    React.createElement('div',{style:{fontSize:'10rem',lineHeight:1.4,marginTop:'5rem',color:C.muted}},'Attack orders plan a safe approach and engage surviving enemies. Move orders end at the destination. Escape or right-click exits selection. Issued orders remain until cancelled or completed.')

  );

}

