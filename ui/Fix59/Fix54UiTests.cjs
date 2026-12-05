// Fix54 UI checks: battalion placement buttons, multi-select and drawn-route controls.
const fs=require('fs'),vm=require('vm'),crypto=require('crypto'),results=[];function check(ok,name){results.push({name,passed:!!ok});console.log((ok?'PASS ':'FAIL ')+name);}
let calls=[];const ctx={api:{trigger:(...a)=>calls.push(a)},NS:'WarSkylinesII',C:{},React:{createElement:(type,props,...children)=>({type,props:props||{},children:children.flat(Infinity)})}};vm.createContext(ctx);
vm.runInContext(fs.readFileSync('UI/GroundCommands.js','utf8')+'\nthis.view=groundCommandView;this.controls=GroundCommandControls;this.card=GroundBattalionCard;',ctx);
function nodes(n){return !n||typeof n!=='object'?[]:[n,...(n.children||[]).flatMap(nodes)];}
function buttons(tree){return nodes(tree).filter(x=>x.type==='button');}
const battalions=[{kind:11,name:'Eastern armored battalion',cost:365000,place:true,reason:''},{kind:12,name:'Western armored battalion',cost:485000,place:false,reason:'Research the M1A2 Abrams in Acquisitions > Offense first.'}];
let g={ready:true,commands:{mode:false,formations:[],orders:[],battalions}};
let b=buttons(ctx.card({g}));check(b.length===2,'Battalion card shows one place button per battalion');
b.forEach(x=>x.props.onClick());check(calls.length===1&&calls[0][1]==='GroundDefense'&&calls[0][2]===11,'Unlocked battalion dispatches its placement kind; locked one does nothing');
check(nodes(ctx.card({g})).some(n=>n.children.some(c=>typeof c==='string'&&c.includes('Research the M1A2 Abrams'))),'Locked battalion shows why');
calls=[];b=buttons(ctx.card({g:{ready:false,commands:{battalions}}}));b.forEach(x=>x.props.onClick());check(calls.length===0,'No battalion placement before the city is ready');
calls=[];g={ready:true,commands:{mode:true,selectedUnitId:3,selectedIds:[1,2,3,4,5],routePoints:0,formations:[],orders:[{unitId:3,formationId:'0',move:true,revision:9,status:'Following your route (point 1 of 2)'},{unitId:4,formationId:'0',move:true,revision:10,status:'Moving'}]}};
let tree=ctx.controls({g});let text=nodes(tree).flatMap(x=>x.children.filter(y=>typeof y==='string')).join(' ');
check(text.includes('SELECTED: 5 VEHICLES')&&text.includes('2 vehicles ordered'),'Selection title and order count cover the whole selection');
check(text.includes('Shift+click')&&text.includes('Ctrl+click'),'Controls explain Shift+click and Ctrl+click');
buttons(tree).find(x=>x.children[0]==='SELECT ALL ARMOR').props.onClick();check(calls.length===1&&calls[0][2]===13,'Select all dispatches kind 13');
check(buttons(tree).find(x=>x.children[0]==='CLEAR DRAWN ROUTE').props.disabled,'Clear route is disabled with no drawn route');
calls=[];g.commands.routePoints=2;tree=ctx.controls({g});buttons(tree).find(x=>x.children[0]==='CLEAR DRAWN ROUTE').props.onClick();check(calls.length===1&&calls[0][2]===14,'Clear route dispatches kind 14');
check(nodes(tree).some(n=>n.props&&n.props['data-route-points']===2),'Drawn route point count is shown');
calls=[];buttons(tree).find(x=>x.children[0]==='CANCEL SELECTED ORDER').props.onClick();check(calls.length===1&&calls[0][2]===8,'Cancel covers the selection');
const source=fs.readFileSync('Candidate/WarSkylinesII.mjs','utf8');
check((source.match(/React\.createElement\(GroundBattalionCard,\{g\}\)/g)||[]).length===2,'Battalion card is on the Ground Invasion page and in Acquisitions > Offense');
check(source.includes('capacity=active.length<12,')&&!source.includes('armored<6&&same<3'),'Single-unit placement only uses the shared 12-slot limit');
check(!source.includes('Planning a safe'),'No route-planning wording left in the controls');
fs.mkdirSync('Investigation',{recursive:true});
fs.writeFileSync('Investigation/fix54-ui-results.json',JSON.stringify({sha256:crypto.createHash('sha256').update(source).digest('hex').toUpperCase(),checks:results.length,allPassed:results.every(r=>r.passed),results},null,2));process.exitCode=results.every(r=>r.passed)?0:1;
