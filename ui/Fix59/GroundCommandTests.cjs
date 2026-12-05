const fs=require('fs'),vm=require('vm'),crypto=require('crypto'),results=[];function check(ok,name){results.push({name,passed:!!ok});console.log((ok?'PASS ':'FAIL ')+name);}
let calls=[],closed=0;const ctx={api:{trigger:(...a)=>calls.push(a)},NS:'WarSkylinesII',C:{},React:{createElement:(type,props,...children)=>({type,props:props||{},children:children.flat(Infinity)})}};vm.createContext(ctx);vm.runInContext(fs.readFileSync('UI/GroundCommands.js','utf8')+'\nthis.view=groundCommandView;this.render=GroundCommandControls;',ctx);
function nodes(n){return !n||typeof n!=='object'?[]:[n,...(n.children||[]).flatMap(nodes)];}function buttons(g){return nodes(ctx.render({g,onClose:()=>closed++})).filter(x=>x.type==='button');}
check(ctx.view({}).formations.length===0&&ctx.view({}).orders.length===0,'Missing command state renders safely');
let g={ready:false};let b=buttons(g).find(x=>x.children[0]==='SELECT ARMORED UNIT');b.props.onClick();check(b.props.disabled&&calls.length===0,'Unready city cannot start command mode');
g={ready:true,commands:{mode:false,formations:[],orders:[]}};b=buttons(g).find(x=>x.children[0]==='SELECT ARMORED UNIT');b.props.onClick();check(calls.length===1&&calls[0][1]==='GroundDefense'&&calls[0][2]===7&&closed===1,'Selection starts existing tool mode and can close panel');
calls=[];b=buttons(g).find(x=>x.children[0]==='CANCEL SELECTED ORDER');b.props.onClick();check(b.props.disabled&&calls.length===0,'No selected order cannot dispatch cancellation');
g={ready:true,commands:{mode:true,selectedUnitId:42,selectedName:'T-90A',message:'Attack order recorded',formations:[{id:'9007199254740999',name:'Artillery formation',count:8}],orders:[{unitId:42,formationId:'9007199254740999',revision:1,status:'Advancing to ordered formation',targetId:123}]}};
check(ctx.view(g).order.formationId==='9007199254740999','Formation identity kept as string without JS precision loss');check(buttons(g).every(x=>x.children[0]!=='SELECT ARMORED UNIT'),'Active mode does not show redundant start button');b=buttons(g).find(x=>x.children[0]==='CANCEL SELECTED ORDER');b.props.onClick();check(calls.length===1&&calls[0][1]==='GroundDefense'&&calls[0][2]===8,'Order cancellation uses scoped existing binding');calls=[];buttons(g).find(x=>x.children[0]==='EXIT SELECTION').props.onClick();check(calls.length===1&&calls[0][1]==='GroundPlacementCancel','Exit uses existing tool cancellation');
const text=nodes(ctx.render({g})).flatMap(x=>x.children.filter(y=>typeof y==='string')).join(' ');check(text.includes('T-90A')&&text.includes('Artillery formation')&&text.includes('8 surviving'),'Controls identify correct selected unit and full formation');check(text.includes('engage surviving enemies')&&text.includes('remain until cancelled'),'Attack execution and cancellation semantics visible');
check(text.includes('Advancing to ordered formation')&&text.includes('enemy #123'),'Execution status and specific enemy displayed for the selected order');
const failed=buttons({ready:true,commands:{available:false}}).find(x=>x.children[0]==='SELECT ARMORED UNIT');check(failed.props.disabled,'Failed native indicators cannot enable invisible command selection');
const source=fs.readFileSync('Candidate/WarSkylinesII.mjs','utf8');
function extract(first,last){const start=source.indexOf(first),end=source.indexOf(last,start+first.length);if(start<0||end<0)throw new Error(first);return source.slice(start,end);}
let telemetry={ready:true,defenders:[]};
Object.assign(ctx,{groundBinding:{},WarRoomCard:'card',parse:JSON.parse});
ctx.api.useValue=()=>JSON.stringify(telemetry);
vm.runInContext(extract('function acquisitionDifficultyMultiplier(','function acquisitionName(')+
  extract('const PLAYER_ARMOR_UNITS=','const OFFENSE_AT_UNITS=')+
  extract('function GroundOperationsPageFix55(','function GroundPlacement')+'\nthis.ops=GroundOperationsPageFix55;',ctx);
const armor={savePreferencesReady:true,economyMode:'Unlimited',acquisitionMask:1879048192,researchNow:10};
function placementButtons(s){return nodes(ctx.ops({s})).filter(n=>n.type==='card'&&n.props.title==='Friendly armor').flatMap(nodes).filter(n=>n.type==='button');}
calls=[];for(const button of placementButtons(armor))button.props.onClick();
check(calls.map(x=>x[2]).join(',')==='4,5,6'&&calls.every(x=>x[1]==='GroundDefense'),'Actual Ground Invasion buttons dispatch BTR, T-90A, and Abrams to native placement');
calls=[];for(const button of placementButtons({...armor,acquisitionMask:0}))button.props.onClick();
check(calls.length===0,'Actual Ground Invasion buttons respect locked research');
telemetry.defenders=Array.from({length:12},()=>({name:'Stationary TOW',health:100}));
for(const button of placementButtons(armor))button.props.onClick();
check(calls.length===0,'Actual Ground Invasion buttons respect shared placement capacity');check(source.includes('React.createElement(GroundCommandControls,{g,onClose})'),'Controls embedded in actual ground operations page');check(source.includes('React.createElement(GroundCommandControls,{g,compact:true})'),'Controls available in armor acquisitions and active toolbar');check(source.includes('if(g.placementKind===7)return React.createElement'),'Command mode bypasses placement rotation toolbar');check(!source.includes('GroundCommandBinding'),'No new command polling binding introduced');
check(source.includes("title:'Friendly armor'")&&source.includes('GroundOperationsPage,{s,onClose}')&&
  source.includes("button(label,'GroundDefense',unit.kind,!state.place)"),'Ground Invasion exposes all three existing armor placement kinds through their research and capacity gate');
check(source.includes('Use command mode to move tanks and APCs or order them to engage a formation.'),'Player acquisition instructions describe current attack commands');
check(!/\u00c3|\u00c2|\ufffd/.test(fs.readFileSync('UI/GroundCommands.js','utf8')),'Command controls preserve readable separators');
check(!source.includes('units hold position in this build')&&!source.includes('Orders are recorded; units hold position'),'Current interface removes stage-six execution placeholder');
fs.writeFileSync('Investigation/ground-command-ui-results.json',JSON.stringify({sha256:crypto.createHash('sha256').update(source).digest('hex').toUpperCase(),checks:results.length,allPassed:results.every(r=>r.passed),results},null,2));process.exitCode=results.every(r=>r.passed)?0:1;
