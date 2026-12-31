# The two giants without a backbone.  blender -b -P Tools/Blender/swamp.py  -> Assets/_Project/Art/Animals/arthropleura, griffinfly
# arthropleura: a chain of bones b0..b15 from head to tail, and for every piece a left and a right foot bone (fL0, fR0 ...); griffinfly: body, abdomen, six legs, four wings of see-through skin (second material).
import bpy, os, math
from mathutils import Vector
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
def load(n):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f"{R}/SourceArt/Meshy/{n}/model.glb"); ob=[o for o in bpy.data.objects if o.type=='MESH'][0]; bpy.context.view_layer.objects.active=ob; ob.select_set(True); m=ob.matrix_world.copy(); ob.parent=None; ob.matrix_world=m; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for o in list(bpy.data.objects):
        if o!=ob: bpy.data.objects.remove(o)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.customdata_custom_splitnormals_clear(); bpy.ops.object.mode_set(mode='OBJECT'); ob.data.use_auto_smooth=False
    for p in ob.data.polygons: p.use_smooth=True
    return ob
def rig(ob,n,bones,weight,length):
    ad=bpy.data.armatures.new(n); ar=bpy.data.objects.new(n,ad); bpy.context.collection.objects.link(ar); bpy.context.view_layer.objects.active=ar; bpy.ops.object.mode_set(mode='EDIT')
    for name,par,h,t in bones: b=ad.edit_bones.new(name); b.head=h; b.tail=t; b.parent=ad.edit_bones.get(par) if par else None
    bpy.ops.object.mode_set(mode='OBJECT'); g={name:ob.vertex_groups.new(name=name) for name,*_ in bones}
    for v in ob.data.vertices:
        for name,w in weight(v.co,v.index): 
            if w>.001: g[name].add([v.index],w,'ADD')
    ob.parent=ar; m=ob.modifiers.new('Armature','ARMATURE'); m.object=ar; k=length/1.9; ar.scale=(k,k,k); bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active=ar; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); ob.name=n+'_mesh'
    out=f"{R}/Assets/_Project/Art/Animals/{n}"; os.makedirs(out,exist_ok=True); bpy.ops.export_scene.fbx(filepath=f"{out}/{n}.fbx",use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP'); print('RIGGED',n,len(ob.data.vertices),len(bones))
# ---------------------------------------------------------------- the giant millipede
ob=load('c_arthropleura'); N=16; Y=[-.90+1.80*i/N for i in range(N+1)]; B=[]
for i in range(N):
    B.append((f'b{i}',f'b{i-1}' if i else None,(0,Y[i],.01),(0,Y[i+1],.01)))
for i in range(N):
    for s,k in (('L',1),('R',-1)): B.append((f'f{s}{i}',f'b{i}',(.12*k,(Y[i]+Y[i+1])/2,-.012),(.22*k,(Y[i]+Y[i+1])/2,-.085)))
def wa(c,_):
    f=(c.y+.90)/1.80*N-.5; i=max(0,min(N-1,math.floor(f))); j=min(N-1,i+1); t=max(0,min(1,f-i)) if f>0 else 0; leg=max(0,min(1,(-.018-c.z)/.02)) if abs(c.x)>.07 and c.y>-.86 else 0; s='L' if c.x>0 else 'R'; o=[]
    q=int(max(0,min(N-1,math.floor((c.y+.90)/1.80*N))))
    if leg: o.append((f'f{s}{q}',leg))
    return o+[(f'b{i}',(1-t)*(1-leg)),(f'b{j}',t*(1-leg))]
rig(ob,'arthropleura',B,wa,22)
# ---------------------------------------------------------------- the griffinfly
ob=load('c_griffinfly'); me=ob.data; n0=len(me.vertices); import bmesh; b=bmesh.new(); b.from_mesh(me); uv=b.loops.layers.uv.active; wing=bpy.data.materials.new('wing'); me.materials.append(wing); wi={}
# wings.png holds the front wing above and the hind wing below, root at the left, tip at the right (make_wings.py)
for name,root,ln,wd,sweep,v0 in (('wingA',(.115,-.275,.105),1.36,.36,-.06,.5),('wingB',(.075,-.20,.10),1.36,.40,.12,0)):
    for s,k in (('L',1),('R',-1)):
        rows=[]
        for i in range(7):
            t=i/6; r=[]
            for j in range(3):
                q=(j/2-.5)*wd; co=Vector(((root[0]+ln*t)*k,root[1]+sweep*t+q,root[2]+.02*math.sin(t*3)+(.012 if j==1 else 0)*(1-t))); x=b.verts.new(co); r.append((x,(t,v0+.5*(1-j/2)))); wi[id(x)]=name+s
            rows.append(r)
        for i in range(6):
            for j in range(2):
                l=[rows[i][j],rows[i+1][j],rows[i+1][j+1],rows[i][j+1]]; 
                if k<0: l.reverse()
                f=b.faces.new([a[0] for a in l]); f.material_index=len(me.materials)-1; f.smooth=True
                for lp,a in zip(f.loops,l): lp[uv].uv=a[1]
W={}; b.verts.index_update()
for v in b.verts:
    if id(v) in wi: W[v.index]=wi[id(v)]
b.to_mesh(me); b.free(); B=[('body',None,(0,-.20,.02),(0,-.55,.02)),('head','body',(0,-.60,.03),(0,-.80,.02)),('ab1','body',(0,-.16,.02),(0,.10,.0)),('ab2','ab1',(0,.10,.0),(0,.45,-.01)),('ab3','ab2',(0,.45,-.01),(0,.90,-.02))]
for name,root,tip in (('wingA',(.115,-.275,.105),(1.4,-.33,.105)),('wingB',(.075,-.20,.10),(1.4,-.08,.10))):
    for s,k in (('L',1),('R',-1)): B.append((name+s,'body',(root[0]*k,root[1],root[2]),(tip[0]*k,tip[1],tip[2])))
LEG=[(-.62,(.10,-.62,-.04),(.33,-.90,-.16)),(-.50,(.11,-.50,-.04),(.48,-.66,-.16)),(-.40,(.12,-.42,-.04),(.54,-.41,-.16))]
for i,(_,h,t) in enumerate(LEG):
    for s,k in (('L',1),('R',-1)): B.append((f'leg{i}{s}','body',(h[0]*k,h[1],h[2]),(t[0]*k,t[1],t[2])))
def wf(c,i):
    if i in W: return [(W[i],1)]
    if abs(c.x)>.125 and c.z<.09 or c.z<-.10 and abs(c.x)>.11 and c.y<-.3:
        s='L' if c.x>0 else 'R'; p=Vector((abs(c.x),c.y,c.z)); d=[]
        for q,(_,h,t) in enumerate(LEG): h,t=Vector(h),Vector(t); u=max(0,min(1,(p-h).dot(t-h)/(t-h).length_squared)); d.append(((p-(h+(t-h)*u)).length,q))
        m=min(d); 
        if m[0]<.10 and c.y<-.3 and not (c.y<-.60 and abs(c.x)<.15 and c.z>-.06): return [(f'leg{m[1]}{s}',max(0,min(1,(abs(c.x)-.11)/.04)) if c.z>-.10 else 1),('body',1-max(0,min(1,(abs(c.x)-.11)/.04)) if c.z>-.10 else 0)]
    y=c.y
    if y<-.66: return [('head',1)]
    if y<-.60: t=(-.60-y)/.06; return [('head',t),('body',1-t)]
    def sm(a,b,x): t=max(0,min(1,(x-a)/(b-a))); return t*t*(3-2*t)
    a,b_,d=sm(-.2,-.1,y),sm(.02,.2,y),sm(.36,.54,y); return [('body',1-a),('ab1',a*(1-b_)),('ab2',b_*(1-d)),('ab3',d)]
rig(ob,'griffinfly',B,wf,4.4)
