const PLAYER_ARMOR_UNITS=Object.freeze([
  Object.freeze({id:'btr82a_player',model:'BTR82A',name:'BTR-82A',match:'BTR',kind:4,bit:268435456,requires:0,requiresName:'None',cost:45000,acqCost:90000,hours:4,description:'Wheeled armored carrier with its 30 mm autocannon. A lower-cost defender against light armor.'}),
  Object.freeze({id:'t90a_player',model:'T90A',name:'T-90A',match:'T-90',kind:5,bit:536870912,requires:268435456,requiresName:'BTR-82A',cost:110000,acqCost:220000,hours:8,description:'Main battle tank with its existing cannon, guided rounds and armor profile.'}),
  Object.freeze({id:'m1a2_player',model:'M1A2Abrams',name:'M1A2 Abrams',match:'Abrams',kind:6,bit:1073741824,requires:536870912,requiresName:'T-90A',cost:150000,acqCost:300000,hours:10,description:'Heavy main battle tank using the same cannon and armor as the invading Abrams.'})
]);
function playerArmorUnitState(s,g,u){
  const mask=Number(s.acquisitionMask||0),owned=!!(mask&u.bit),pending=Number(s.defenseResearchBit||0)===u.bit;
  const prerequisites=(mask&u.requires)===u.requires,unlimited=String(s.economyMode||'Integrated')==='Unlimited';
  const funds=Math.max(0,Number(s.militaryFunds||0)),researchCost=acquisitionDisplayCost(s,u),defenders=Array.isArray(g.defenders)?g.defenders:[];
  const active=defenders.filter(d=>Number(d.health)>0),armored=active.filter(d=>PLAYER_ARMOR_UNITS.some(e=>String(d.name||'').includes(e.match))).length;
  const same=active.filter(d=>String(d.name||'').includes(u.match)).length,capacity=active.length<12&&armored<6&&same<3,ready=!!s.savePreferencesReady&&!!g.ready;
  return {owned,pending,prerequisites,researchCost,same,capacity,ready,research:ready&&Number(s.researchNow)>0&&!owned&&!pending&&prerequisites&&!s.defenseResearchBit&&(unlimited||funds>=researchCost),place:ready&&owned&&capacity&&(unlimited||funds>=u.cost)};
}
const OFFENSE_AT_UNITS=Object.freeze([
  {id:'m1167_tow',kind:2,fallbackName:'M1167 TOW',placement:'canPlaceM1167',reason:'m1167Reason',cost:95000},
  {id:'m1134_atgm',kind:3,fallbackName:'M1134 Stryker ATGM',placement:'canPlaceM1134',reason:'m1134Reason',cost:145000}
]);
function offenseATState(s,g,u){
  const node=acquisitionNodeDef(u.id),asset=DEFENSE_UNITS[u.id];
  const status=acquisitionRuntimeState(s,node),cost=acquisitionDisplayCost(s,asset);
  const prerequisites=(node.deps||[]).map(id=>acquisitionName(acquisitionNodeDef(id)));
  const ready=!!s.savePreferencesReady&&!!g.ready;
  const affordable=s.economyMode==='Unlimited'||Number(s.militaryFunds||0)>=cost;
  return {node,asset,status,cost,prerequisites,ready,place:ready&&status==='acquired'&&!!g[u.placement],
    research:ready&&status==='available'&&Number(s.researchNow)>0&&!s.defenseResearchBit&&affordable};
}
function PlayerArmorAcquisitions({s}){
  const g=parse(api.useValue(groundBinding));
  const button=(label,name,value,enabled)=>React.createElement('button',{type:'button',disabled:!enabled,onClick:()=>{if(enabled)api.trigger(NS,name,value);},style:{width:'100%',minHeight:'32rem',marginTop:'8rem',padding:'7rem 10rem',border:'1rem solid '+(enabled?C.borderStrong:C.border),background:enabled?'#3b4935':'#242b20',color:enabled?C.text:C.dim,cursor:enabled?'pointer':'not-allowed',fontWeight:800,fontSize:'10rem'}},label);
  const art=(src,name)=>src?React.createElement('img',{src,alt:name,style:{width:'100%',height:'91rem',objectFit:'contain',borderRadius:'4rem',background:'rgba(0,0,0,.26)',marginTop:'8rem'}}):null;
  const grid={display:'grid',gridTemplateColumns:'repeat(auto-fit,minmax(180rem,1fr))',gap:'14rem',marginTop:'16rem'};
  return React.createElement('div',{'data-player-armor':'work-order-5',className:'wsii-scrollbars',style:{position:'absolute',top:'44rem',bottom:'27rem',left:0,right:0,overflow:'auto',padding:'22rem',color:C.text}},
    React.createElement('h2',{style:{margin:'0 0 8rem',fontSize:'19rem'}},'ARMORED UNIT BRANCH'),
    React.createElement('p',{style:{color:C.muted,fontSize:'11rem',lineHeight:1.5}},'Research and deploy mobile armor and anti-tank carriers.'),
    React.createElement('div',{style:grid},PLAYER_ARMOR_UNITS.map(u=>{
      const state=playerArmorUnitState(s,g,u),status=state.owned?'RESEARCHED':state.pending?'RESEARCHING':state.prerequisites?'AVAILABLE':'LOCKED';
      return React.createElement('article',{key:u.id,'data-armor-id':u.id,style:{padding:'17rem',border:'1rem solid '+(state.owned?C.borderStrong:C.border),background:'rgba(25,32,21,.92)',display:'flex',flexDirection:'column'}},
        React.createElement('div',{style:{fontSize:'9rem',color:C.muted,letterSpacing:'1rem'}},status),
        React.createElement('h3',{style:{fontSize:'17rem',margin:'10rem 0'}},u.name),
        art(OFFENSE_PREVIEWS[u.model],u.name),
        React.createElement('p',{style:{fontSize:'11rem',lineHeight:1.5,color:C.muted,minHeight:'66rem'}},u.description),
        React.createElement('div',{style:{fontSize:'10rem',lineHeight:1.8}},'Requires: '+u.requiresName,React.createElement('br'), 'Research: '+state.researchCost.toLocaleString()+' · '+researchDurationLabel(u.hours,s),React.createElement('br'),'Placement: '+u.cost.toLocaleString(),React.createElement('br'),'Deployed: '+state.same+' / 3'),
        button(state.owned?'RESEARCH COMPLETE':state.pending?'RESEARCHING · '+researchRemainingLabel(s.defenseResearchDue,s.researchNow):s.defenseResearchBit?'RESEARCH BUSY':'RESEARCH','AcquireDefense',u.id,state.research),
        button(!state.capacity?'UNIT LIMIT REACHED':'PLACE '+u.name.toUpperCase(),'GroundDefense',u.kind,state.place));
    })),
    React.createElement('h2',{style:{margin:'18rem 0 0',fontSize:'16rem'}},'ANTI-TANK CARRIERS'),
    React.createElement('div',{style:grid},OFFENSE_AT_UNITS.map(u=>{
      const st=offenseATState(s,g,u),name=st.asset.name||u.fallbackName;
      const label=st.status==='acquired'?'RESEARCH COMPLETE':st.status==='researching'?'RESEARCHING · '+researchRemainingLabel(s.defenseResearchDue,s.researchNow):st.status==='locked'?'LOCKED':s.defenseResearchBit?'RESEARCH BUSY':'RESEARCH';
      return React.createElement('article',{key:u.id,'data-armor-id':u.id,style:{padding:'17rem',border:'1rem solid '+C.border,background:'rgba(25,32,21,.92)'}},
        React.createElement('div',{style:{fontSize:'9rem',color:C.muted}},st.status.toUpperCase()),
        React.createElement('h3',{style:{fontSize:'17rem',margin:'10rem 0'}},name),
        art(acquisitionArt(st.node),name),
        React.createElement('p',{style:{fontSize:'11rem',lineHeight:1.5,color:C.muted}},st.node.description),
        React.createElement('div',{style:{fontSize:'10rem',lineHeight:1.8}},'Requires '+(st.prerequisites.join(', ')||'none'),React.createElement('br'),
          'Research '+st.cost.toLocaleString()+' · '+researchDurationLabel(researchHours(u.id),s),React.createElement('br'),'Placement '+u.cost.toLocaleString()),
        button(label,'AcquireDefense',u.id,st.research),
        button('PLACE '+name.toUpperCase(),'GroundDefense',u.kind,st.place),
        st.status==='acquired'&&!st.place?React.createElement('div',{style:{fontSize:'10rem',color:C.dim}},g[u.reason]||'Placement unavailable'):null);
    })),
    React.createElement('p',{style:{marginTop:'17rem',fontSize:'11rem',lineHeight:1.5,color:C.muted}},'Use command mode to move tanks and APCs or order them to engage a formation. M1167 and M1134 defend their placed positions. Maximum 6 mobile armored units, 3 of each type, within the shared 12 ground-unit slots. R rotates; right-click or Escape cancels placement.'),
    React.createElement('div',{role:'status',style:{fontSize:'11rem',minHeight:'24rem',color:C.text}},g.placementMessage||g.message||''),
    React.createElement(GroundCommandControls,{g,compact:true}),
    React.createElement('div',{style:{maxWidth:'230rem'}},button('REMOVE GROUND UNIT','GroundDefense',0,!!g.ready)),
    React.createElement('p',{style:{fontSize:'10rem',color:C.muted}},'Removal gives no refund. Positions and condition are saved with this city.')
  );
}

