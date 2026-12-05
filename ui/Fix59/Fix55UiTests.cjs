// Fix55 UI checks (Fix55d: batteries are selectable): battalion list, guard toggle, reinforcement, batteries, free slots, enemy alert, folding help.
const fs=require('fs'),vm=require('vm'),crypto=require('crypto'),results=[];function check(ok,name){results.push({name,passed:!!ok});console.log((ok?'PASS ':'FAIL ')+name);}
let calls=[];const ctx={api:{trigger:(...a)=>calls.push(a)},NS:'WarSkylinesII',C:{},React:{createElement:(type,props,...children)=>(typeof type==='function'?type(props||{}):{type,props:props||{},children:children.flat(Infinity)})}};vm.createContext(ctx);
vm.runInContext(fs.readFileSync('UI/GroundCommands.js','utf8')+'\nthis.controls=GroundCommandControls;this.card=GroundBattalionCard;this.alert=GroundEnemyAlert;this.list=GroundBattalionList;',ctx);
function nodes(n){return !n||typeof n!=='object'?[]:[n,...(n.children||[]).flatMap(nodes)];}
function buttons(tree){return nodes(tree).filter(x=>x.type==='button');}
function text(tree){return nodes(tree).flatMap(x=>(x.children||[]).filter(y=>typeof y==='string')).join(' ');}
function press(tree,label){const b=buttons(tree).find(x=>String(x.children[0]).startsWith(label));if(!b)return null;b.props.onClick();return b;}
const groups=[
  {id:1,name:'Battalion 1 · Eastern',alive:4,size:5,missing:1,reinforce:true,reinforceCost:51000,status:'Stopped by building ahead. Ctrl+click a route around it.',guard:true,selected:false,battery:false,hotkey:1,vehicles:['T-90A 100%']},
  {id:2,name:'Battalion 2 · Western',alive:5,size:5,missing:0,reinforce:false,reinforceReason:'Full strength.',status:'Guarding',guard:false,selected:true,battery:false,hotkey:2,vehicles:[]},
  {id:3,name:'Battery 3 · Western',alive:1,size:2,missing:1,reinforce:false,reinforceCost:133000,reinforceReason:'Insufficient military funds.',status:'Battery: counter-battery fire on enemy howitzer #41 · 22 rounds',guard:true,battery:true,vehicles:[]}];
let g={ready:true,commands:{mode:true,selectedIds:[6,7],formations:[],orders:[],groups,slotsUsed:11,slotsTotal:12,battalions:[]}};
let tree=ctx.list({g,ready:true});
check(nodes(tree).filter(n=>n.props&&n.props['data-group-id']).length===3,'One row per battalion and battery');
check(text(tree).includes('4/5 alive')&&text(tree).includes('Alt+1'),'Row shows strength and its Alt hotkey');
check(nodes(tree).some(n=>n.props&&n.props['data-group-status']&&n.children.join('').startsWith('Stopped')),'Stopped status is shown on the row');
calls=[];press(tree,'SELECT');check(calls.length===1&&calls[0][2]===1001,'SELECT dispatches 1000+group');
calls=[];const rows=nodes(tree).filter(n=>n.props&&n.props['data-group-id']);
press(rows[1],'− REMOVE');check(calls.length===1&&calls[0][2]===1102,'Selected battalion offers REMOVE (1100+group)');
calls=[];press(rows[0],'GO TO');check(calls[0][2]===2001,'GO TO dispatches 2000+group');
calls=[];press(rows[0],'GUARD: ON');check(calls[0][2]===4001,'Guard toggle dispatches 4000+group');
check(text(rows[1]).includes('HOLD POSITION'),'Held battalion shows HOLD POSITION');
calls=[];press(rows[0],'REINFORCE 1');check(calls[0][2]===3001,'REINFORCE dispatches 3000+group with its price');
check(!buttons(rows[1]).some(b=>String(b.children[0]).startsWith('REINFORCE')),'Full-strength battalion has no reinforce button');
calls=[];const r3=press(rows[2],'REINFORCE 1');check(r3&&r3.props.disabled&&calls.length===0&&text(rows[2]).includes('Insufficient'),'Unaffordable reinforcement is disabled and says why');
check(buttons(rows[2]).some(b=>b.children[0]==='SELECT')&&buttons(rows[2]).some(b=>/^(DETACH|ATTACH)$/.test(String(b.children[0])))&&!buttons(rows[2]).some(b=>String(b.children[0]).startsWith('GUARD')),'Fix55d: battery rows can be selected and attached/detached but have no stance');
check(text(ctx.list({g:{ready:true,commands:{groups:[]}},ready:true})).includes('No battalions'),'Empty list explains itself');
tree=ctx.controls({g});
check(nodes(tree).some(n=>n.props&&n.props['data-help-toggle']==='closed')&&!nodes(tree).some(n=>n.props&&n.props['data-help']),'Long help is folded behind ?');
calls=[];g.commands.routePoints=2;tree=ctx.controls({g});press(tree,'UNDO ROUTE POINT');check(calls.length===1&&calls[0][2]===5003,'Undo route point dispatches 5003');
g.commands.routePoints=0;tree=ctx.controls({g});check(buttons(tree).find(b=>b.children[0]==='UNDO ROUTE POINT').props.disabled,'Undo is disabled without route points');
check(ctx.alert({g})===null,'No alert without an enemy formation');
g.commands.alert={active:true,name:'Artillery formation',formationId:'7',count:6,distance:820,nearest:'battalion 1'};
tree=ctx.alert({g});
check(tree&&text(tree).includes('ARTILLERY FORMATION')&&text(tree).includes('820'),'Alert names the formation and the distance to your nearest unit');
calls=[];press(tree,'GO TO ENEMY');press(tree,'SEND NEAREST');press(tree,'SEND SELECTED (2)');check(calls.map(c=>c[2]).join()==='5000,5001,5002','Alert buttons dispatch jump, send nearest and send selected');
check(ctx.alert({g:{ready:false,commands:g.commands}})===null,'No alert before the city is ready');
tree=ctx.card({g});
check(nodes(tree).some(n=>n.props&&n.props['data-slots']==='11/12')&&text(tree).includes('room for 0 more battalions'),'Card shows used slots and remaining room');
g.commands.battalions=[{kind:15,name:'Western artillery battery',cost:380000,place:true},{kind:11,name:'Eastern armored battalion',cost:365000,place:true}];
tree=ctx.card({g});calls=[];press(tree,'PLACE BATTERY');press(tree,'PLACE BATTALION');check(calls.map(c=>c[2]).join()==='15,11','Battery and battalion place buttons dispatch their kinds');
const source=fs.readFileSync('Candidate/WarSkylinesII.mjs','utf8');
check((source.match(/React\.createElement\(GroundEnemyAlert,\{g\}\)/g)||[]).length===2,'Alert is mounted over the map and in selection mode');
check((source.includes("15:'WESTERN ARTILLERY BATTERY'")||source.includes("15:'PZH 2000 BATTERY'"))&&source.includes("11:'EASTERN ARMORED BATTALION'"),'Placement toolbar names battalions and batteries');
check(source.includes('function GroundBattalionList'),'Battalion list is in the module');
fs.mkdirSync('Investigation',{recursive:true});
fs.writeFileSync('Investigation/fix55-ui-results.json',JSON.stringify({sha256:crypto.createHash('sha256').update(source).digest('hex').toUpperCase(),checks:results.length,allPassed:results.every(r=>r.passed),results},null,2));process.exitCode=results.every(r=>r.passed)?0:1;
