// Fix55c/55d UI checks: R-key rotation (no buttons); slim selection bar instead of a panel over the map; small inline
// buttons; battery hotkey labels and attach/detach; selecting from the list closes the War Skylines window.
const fs=require('fs'),vm=require('vm');const results=[];function check(ok,name){results.push({name,passed:!!ok});console.log((ok?'PASS ':'FAIL ')+name);}
const source=fs.readFileSync('Candidate/WarSkylinesII.mjs','utf8');
// Fix57: the generic placement view is GroundPlacementPanel (Fix57Ground.js); check both.
const toolbar=source.slice(source.indexOf('function GroundPlacementToolbar'),source.indexOf('function OffenseComingSoonPage'))+(source.includes('function GroundPlacementPanel(')?source.slice(source.indexOf('function GroundPlacementPanel('),source.indexOf('function GroundPlacementPanel(')+6000):'');
check(toolbar.length>0&&!toolbar.includes("'GroundPlacementRotate'"),'Placement toolbar has no rotate buttons');
check(toolbar.includes("'data-rotate-hint'")&&toolbar.includes('R: rotate 45°')&&toolbar.includes('Shift+R')||toolbar.includes("hint('R','rotate')")&&toolbar.includes("hint('⇧R','back')"),'Placement toolbar shows the R / Shift+R rotate hint');
check(toolbar.includes("action('Cancel','GroundPlacementCancel',0)")||toolbar.includes("action('CANCEL','GroundPlacementCancel',0)"),'Cancel button is kept');
// Fix55d
check(toolbar.includes('React.createElement(GroundSelectionBar,{g})')&&!toolbar.includes('GroundCommandControls,{g,compact:true}'),'Fix55d: selection mode shows only the slim bar, no command panel over the map');
let calls=[];const ctx={api:{trigger:(...a)=>calls.push(a)},NS:'WarSkylinesII',C:{},React:{createElement:(type,props,...children)=>(typeof type==='function'?type(props||{}):{type,props:props||{},children:children.flat(Infinity)})}};vm.createContext(ctx);
vm.runInContext(fs.readFileSync('UI/GroundCommands.js','utf8')+'\nthis.controls=GroundCommandControls;this.list=GroundBattalionList;this.bar=GroundSelectionBar;',ctx);
function nodes(n){return !n||typeof n!=='object'?[]:[n,...(n.children||[]).flatMap(nodes)];}
function text(t){return nodes(t).flatMap(x=>(x.children||[]).filter(y=>typeof y==='string')).join(' ');}
const groups=[{id:3,name:'Battalion 3 · Eastern',alive:5,size:5,selected:true,guard:true,hotkey:1,vehicles:['T-90A 100%','2S19 Msta-S 100% (Battery 4)']},{id:4,name:'Battery 4 · Eastern',alive:2,size:2,battery:true,hotkey:2,attached:3,vehicles:[]}];
const g={ready:true,commands:{mode:true,selectedIds:[1,2,3,4,5,6,7],groups,routePoints:0,orders:[],formations:[]}};
const bar=ctx.bar({g});
check(bar.props['data-selection-bar']&&bar.props.style.position==='fixed'&&bar.props.style.bottom&&!bar.props.style.top&&parseInt(bar.props.style.maxWidth)<=640,'Fix55d: the bar sits at the bottom centre, at most 640rem wide');
check(text(bar).includes('Battalion 3')&&text(bar).includes('7 vehicles')&&text(bar).includes('Click ground: move')&&text(bar).includes('Esc: exit')&&!nodes(bar).some(n=>n.props&&n.props['data-selection-detail']),'Fix55d: one line names the group, the vehicle count and the controls; no second line without a route');
g.commands.routePoints=2;check(nodes(ctx.bar({g})).some(n=>n.props&&n.props['data-selection-detail']),'Fix55d: a second line appears while a route is drawn');g.commands.routePoints=0;
calls=[];nodes(bar).find(n=>n.props&&n.props['data-selection-exit']).props.onClick();check(calls.length===1&&calls[0][1]==='GroundPlacementCancel','Fix55d: × exits selection');
let closed=0;const list=ctx.list({g,ready:true,onClose:()=>closed++});const rows=nodes(list).filter(n=>n.props&&n.props['data-group-id']);
check(text(rows[1]).includes('Alt+2')&&text(rows[1]).includes('Attached to Battalion 3')&&nodes(rows[1]).some(n=>n.type==='button'&&n.children[0]==='DETACH'),'Fix55d: battery row shows Alt+2, its battalion and DETACH');
check(text(rows[0]).includes('(Battery 4)'),'Fix55d: battalion row lists its attached howitzers');
calls=[];nodes(rows[1]).find(n=>n.type==='button'&&n.children[0]==='SELECT').props.onClick();check(calls[0][2]===1004&&closed===1,'Fix55d: SELECT on a battery selects it and closes the War Skylines window');
calls=[];nodes(rows[1]).find(n=>n.type==='button'&&n.children[0]==='DETACH').props.onClick();check(calls[0][2]===6004,'Fix55d: DETACH dispatches 6000+battery');
const panel=ctx.controls({g});const rowsOfButtons=nodes(panel).filter(n=>n.props&&n.props['data-button-row']);
check(rowsOfButtons.length>=3&&nodes(panel).filter(n=>n.type==='button'&&n.props['data-small-button']).every(b=>b.props.style.width==='auto'&&b.props.style.flex==='0 0 auto'),'Fix55d: command and card buttons are small inline buttons in rows, not full-width bars');
process.exitCode=results.every(r=>r.passed)?0:1;
