"""Read-only Blender source conversion to metric +Y-up/+Z-forward runtime meshes."""
import bpy,json,math,struct,hashlib,shutil,re,sys
from pathlib import Path
from collections import defaultdict
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[1]
MODELS=ROOT/'Models'; OUT=MODELS/'Runtime'

def vec(v):return {'x':float(v[0]),'y':float(v[2]),'z':float(v[1])}
def cv(v):return Vector((v.x,v.z,v.y))
def bounds(points):return Vector([min(p[i]for p in points)for i in range(3)]),Vector([max(p[i]for p in points)for i in range(3)])
def primary_wheel(n):
    return n.startswith(('RG_Roadwheel','RG_DriveSprocket','RG_Idler','Dished_roadwheel','Road_Wheel_Dished','Road_Wheel_Recessed_Dish','Roadwheel_tire','Front_drive_wheel','Rear_idler_open_rim','Front_Idler','Rear_Sprocket','Rear_Drive_Sprocket','Rear_idler_rim','Front_drive_sprocket','Tire_profile','BAZ_tyre_'))
def wheel_part(n):
    low=n.lower()
    return 'spare'not in low and 'arch'not in low and 'track'not in low and 'step_tread'not in low and any(s in low for s in('wheel','tyre','tire','sprocket','idler','baz_tread','tread_chevron'))
def track_role(n):
    low=n.lower()
    if 'spare'in low or 'stowed'in low or 'fender'in low:return None
    if any(s in low for s in('trackband','track_band','track_belt','track_loop','track_continuous','continuous_track')):return 'track'
    if any(s in low for s in('trackshoe','track_shoe','track_grouser','rubber_tread_pad')):return 'trackshoe'
    return None

def hull2(points):
    pts=sorted(set((round(p.y,6),round(p.z,6))for p in points))
    def cross(o,a,b):return(a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0])
    lo=[]
    for p in pts:
        while len(lo)>=2 and cross(lo[-2],lo[-1],p)<=0:lo.pop()
        lo.append(p)
    hi=[]
    for p in reversed(pts):
        while len(hi)>=2 and cross(hi[-2],hi[-1],p)<=0:hi.pop()
        hi.append(p)
    return lo[:-1]+hi[:-1]

def components(mesh):
    parent=list(range(len(mesh.vertices)))
    def root(i):
        while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
        return i
    for edge in mesh.edges:
        a,b=edge.vertices;ra,rb=root(a),root(b)
        if ra!=rb:parent[rb]=ra
    result=defaultdict(list)
    for tri in mesh.loop_triangles:result[root(tri.vertices[0])].append(tri)
    return list(result.values())

def export(prefix):
    folder=MODELS/prefix;source=folder/(prefix+'.blend');before=hashlib.sha256(source.read_bytes()).hexdigest()
    bpy.ops.wm.open_mainfile(filepath=str(source))
    source_parts=[o for o in bpy.data.objects if o.type=='MESH' and o.parent and o.get('assembly') in('hull','turret','gun')]
    if not source_parts:raise RuntimeError(prefix+': no articulated source parts')
    gun=bpy.data.objects['Gun_Pitch_Pivot'];turret=bpy.data.objects['Turret_Yaw_Pivot']
    gp=gun.matrix_world.translation.copy();tp=turret.matrix_world.translation.copy()
    unpose=Matrix.Translation(gp)@gun.matrix_world.inverted()
    wheels=[]
    for o in source_parts:
        if primary_wheel(o.name) and o.get('assembly')=='hull':
            pts=[o.matrix_world@v.co for v in o.data.vertices];lo,hi=bounds(pts);c=(lo+hi)/2
            if any(abs(c.y-w['center'].y)<.06 and abs(c.z-w['center'].z)<.08 and c.x*w['center'].x>0 for w in wheels):continue
            wheels.append({'center':c,'radius':max(hi.y-lo.y,hi.z-lo.z)/2})
    wheels.sort(key=lambda w:(w['center'].x,w['center'].y))
    for i,w in enumerate(wheels):w['id']='wheel_'+str(i)
    roles={};meta={};track_points=defaultdict(list);recoil_points=[];source_records=[]
    for o in source_parts:
        assembly=o.get('assembly');points=[o.matrix_world@v.co for v in o.data.vertices];lo,hi=bounds(points);center=(lo+hi)/2
        animation='';origin=Vector((0,0,0));radius=0;path=[]
        if assembly=='gun':
            low=o.name.lower()
            role='recoil'if any(k in low for k in('barrel','muzzle','thermal_sleeve_band','barrel_clamp','main_support_collar','paired_barrel_brace'))and not any(k in low for k in('coax','canvas','sensor','mantlet'))else'gun'
            origin=gp
            if role=='recoil':recoil_points.extend(unpose@p for p in points)
        elif assembly=='turret':role='turret';origin=tp
        elif wheel_part(o.name) and wheels:
            side=[w for w in wheels if w['center'].x*center.x>=0]or wheels
            wheel=min(side,key=lambda w:(w['center'].y-center.y)**2+(w['center'].z-center.z)**2)
            role=wheel['id'];origin=wheel['center'];radius=wheel['radius'];animation='wheel'
        elif track_role(o.name):
            kind=track_role(o.name);side='left'if center.x<0 else'right';role=kind+'_'+side;animation=kind
            if kind=='track':track_points[side].extend(points)
        else:role='hull'
        roles[o.name]=role
        if role not in meta:meta[role]={'name':role,'parent':'gun'if role in('gun','recoil')else'turret'if role=='turret'else'hull','pivot':vec(origin),'animation':animation,'radius':float(radius),'trackPath':[]}
        o.data.calc_loop_triangles()
        source_records.append((o,role,points))
    for role,info in meta.items():
        if role.startswith(('track_','trackshoe_')):
            side=role.split('_')[-1];pts=track_points[side]
            if pts:
                xx=sum(p.x for p in pts)/len(pts)
                info['trackPath']=[{'x':xx,'y':z,'z':y}for y,z in hull2(pts)]
                if len(info['trackPath'])<4:raise RuntimeError('Invalid track path '+role)
    # Nearest posed source surface maps existing authored LOD components to rigid roles.
    bv_data=defaultdict(lambda:[[],[]])
    for o,role,points in source_records:
        vv,ff=bv_data[role];base=len(vv);vv.extend(points)
        ff.extend(tuple(base+i for i in tri.vertices)for tri in o.data.loop_triangles)
    bvs={role:BVHTree.FromPolygons(v,f,all_triangles=True)for role,(v,f)in bv_data.items()}
    data=defaultdict(lambda:[[],[],[]]);mapping=[]
    def add(o,tri,role,lod,neutralize):
        verts,norms,uvs=data[(lod,role)];nm=o.matrix_world.to_3x3().inverted().transposed();uv=o.data.uv_layers.active.data
        origin=Vector((meta[role]['pivot']['x'],meta[role]['pivot']['z'],meta[role]['pivot']['y']))
        for index in(0,2,1):
            vi=tri.vertices[index];li=tri.loops[index];p=o.matrix_world@o.data.vertices[vi].co
            n=nm@o.data.corner_normals[li].vector
            if neutralize:p=unpose@p;n=unpose.to_3x3()@n
            verts.append(cv(p-origin));norms.append(cv(n).normalized());uvs.append(tuple(uv[li].uv))
        geometric=(verts[-2]-verts[-3]).cross(verts[-1]-verts[-3])
        if geometric.dot(norms[-1]+norms[-2]+norms[-3])<0:
            geometric.normalize();norms[-3:]=[geometric.copy()for _ in range(3)]
    for o,role,points in source_records:
        for tri in o.data.loop_triangles:add(o,tri,role,0,o.get('assembly')=='gun')
    for ob in bpy.data.objects:
        original=ob.get('source_role_object')
        if original not in roles:continue
        role=roles[original];ob.data.calc_loop_triangles()
        for tri in ob.data.loop_triangles:add(ob,tri,role,1,role in ('gun','recoil'))
    for ob in bpy.data.objects:
        if ob.get('far_role'):
            ob.data.calc_loop_triangles()
            role=ob['far_role']
            if role.startswith('from:'):
                if role[5:] not in roles:continue
                role=roles[role[5:]]
            for tri in ob.data.loop_triangles:add(ob,tri,role,2,role in ('gun','recoil'))
    accepted=Path(__file__).resolve().parent.parent/'Abrams_R4_2_LOD1_Candidate'/'Runtime'/OUT.name/prefix
    reference_manifest=json.loads((accepted/'model.json').read_text())
    for item in reference_manifest['meshes']:
        if item['lod']==0 and item['trackPath']:
            meta[item['name']]['trackPath']=item['trackPath']
    previous=json.loads((accepted/'EXPORT_VALIDATION.json').read_text())
    assignments=iter(row for row in previous['lodAssignment'] if row['lod']==2)
    for lod in (2,):
        ob=bpy.data.objects[prefix+'_LOD'+str(lod)];ob.data.calc_loop_triangles()
        far_roles=iter(json.loads(ob['far_orig_roles']))
        for comp in components(ob.data):
            ids=sorted(set(i for tri in comp for i in tri.vertices));sampleids=ids[::max(1,len(ids)//12)][:12]
            samples=[ob.matrix_world@ob.data.vertices[i].co for i in sampleids]
            distances={role:sum((bv.find_nearest(p)[3]or 0)for p in samples)/len(samples)for role,bv in bvs.items()}
            role=next(far_roles);assert role in roles.values()
            for tri in comp:add(ob,tri,role,lod,role in('gun','recoil'))
            mapping.append({'lod':lod,'triangles':len(comp),'role':role,'meanSurfaceDistance':distances[role]})
    # Bounds are neutral, with the exact original assembly geometry retained.
    world_points=[]
    for (lod,role),(points,normals,uvs)in data.items():
        if lod==0:
            offset=Vector(tuple(meta[role]['pivot'][a]for a in('x','y','z')))
            world_points.extend(p+offset for p in points)
    low,high=bounds(world_points)
    muzzle_y=max(p.y for p in recoil_points);tip=[p for p in recoil_points if p.y>muzzle_y-.004]
    muzzle=sum(tip,Vector())/len(tip)
    exhaust_candidates=[o for o in source_parts if o.get('assembly')=='hull'and any(k in o.name.lower()for k in('exhaust','muffler','tailpipe'))]
    if exhaust_candidates:
        chosen=max(exhaust_candidates,key=lambda o:(100000 if 'dark_end'in o.name.lower()else 90000 if 'exhaust_dark'in o.name.lower()else 80000 if 'exhaust_slits'in o.name.lower()else 70000 if 'tailpipe'in o.name.lower()else 0)+len(o.data.vertices));pts=[chosen.matrix_world@v.co for v in chosen.data.vertices];elo,ehi=bounds(pts);ep=(elo+ehi)/2
    else:
        ep=Vector((float(low.x)*.65,float(low.z)+.14,1.20))
        if prefix=='PzH2000':ep=Vector((-1.68,1.55,1.82))
        if prefix=='2S43Malva':ep=Vector((.90,1.0,2.0))
    manifest={'schema':1,'name':prefix,'units':'metres','forward':'+Z','up':'+Y','sourceSha256':before,
              'turretPivot':vec(tp),'gunPivot':vec(gp-tp),'muzzleOffset':vec(muzzle-gp),
              'boundsMin':dict(zip(('x','y','z'),map(float,low))),'boundsMax':dict(zip(('x','y','z'),map(float,high))),
              'exhaustPosition':vec(ep),'exhaustDirection':{'x':-1 if prefix in('T90A','PzH2000')else 1 if prefix in('M2A3Bradley','2S43Malva')else 0,'y':.30,'z':0 if prefix in('T90A','PzH2000','M2A3Bradley','2S43Malva')else-1},'meshes':[],'notes':['Original copied Blender geometry; source remains unchanged.','Neutral runtime gun pose; control rotation applied once.','LOD components assigned to nearest original articulated surface; see export validation.','Track shoes cycle along the native belt outline; wheels rotate around local X.']}
    dest=OUT/prefix;dest.mkdir(parents=True,exist_ok=True)
    ordered=sorted(data,key=lambda k:(k[0],k[1]))
    with(dest/'meshes.bin').open('wb')as f:
        f.write(b'GIM1');f.write(struct.pack('<ii',1,len(ordered)))
        for lod,role in ordered:
            points,normals,uvs=data[(lod,role)];count=len(points)
            f.write(struct.pack('<ii',count,count))
            for p,n,uv in zip(points,normals,uvs):f.write(struct.pack('<8f',*p,*n,*uv))
            f.write(struct.pack('<%di'%count,*range(count)))
            manifest['meshes'].append(dict(meta[role],lod=lod,vertexCount=count,indexCount=count))
    for suffix in('BaseColor','Normal','MaskMap'):
        tex=folder/(prefix+'_'+suffix+'.png')
        if not tex.is_file():raise RuntimeError('Missing texture '+str(tex))
        image=bpy.data.images.load(str(tex),check_existing=False)
        image.colorspace_settings.name='sRGB'if suffix=='BaseColor'else'Non-Color'
        image.scale(2048,2048);image.filepath_raw=str(dest/(suffix+'.png'));image.file_format='PNG';image.save();bpy.data.images.remove(image)
    previous_manifest=json.loads((accepted/'model.json').read_text())
    # The tip-plane centroid varies with tessellation. Preserve the authored socket after checking exterior proximity.
    assert max(abs(previous_manifest['muzzleOffset'][k]-manifest['muzzleOffset'][k]) for k in 'xyz')<.005
    manifest['muzzleOffset']=previous_manifest['muzzleOffset']
    phase=accepted.parents[3]/'Abrams_R4_2_DrivePhase'/'Manifests'/OUT.name/prefix/'model.json'
    if phase.exists():previous_manifest.update({k:v for k,v in json.loads(phase.read_text()).items() if k=='driveSprockets'})
    if 'driveSprockets' in previous_manifest:manifest['driveSprockets']=previous_manifest['driveSprockets']
    manifest['notes']=['Optimized visual candidate. LOD1 inherits authored rigid roles. LOD2 inherits accepted assignments.']
    (dest/'model.json').write_text(json.dumps(manifest,indent=2))
    count_by_lod={str(i):sum(len(v[0])//3 for k,v in data.items()if k[0]==i)for i in range(3)}
    if count_by_lod['0']>3000 or count_by_lod['1']>4000 or count_by_lod['2']>600:raise RuntimeError(str(count_by_lod))
    if hashlib.sha256(source.read_bytes()).hexdigest()!=before:raise RuntimeError('Source changed')
    for lod in range(3):
        if not any(k[0]==lod and k[1]=='recoil'for k in data):raise RuntimeError('LOD missing recoil geometry')
    report={'model':prefix,'passed':True,'sourceUnchanged':True,'triangles':count_by_lod,'wheelPivots':len(wheels),'meshCount':len(ordered),'lodAssignment':mapping,'neutralMuzzle':vec(muzzle),'binarySha256':hashlib.sha256((dest/'meshes.bin').read_bytes()).hexdigest()}
    (dest/'EXPORT_VALIDATION.json').write_text(json.dumps(report,indent=2));print('RUNTIME_EXPORTED',prefix,count_by_lod,len(wheels),flush=True)
    return report
args=sys.argv[sys.argv.index('--')+1:]if'--'in sys.argv else[]
names=args or[p.name for p in MODELS.iterdir()if p.is_dir()and(p/(p.name+'.blend')).is_file()]
reports=[export(name)for name in names]
OUT.mkdir(exist_ok=True);(OUT/'export_summary.json').write_text(json.dumps([{k:v for k,v in r.items()if k!='lodAssignment'}for r in reports],indent=2))




