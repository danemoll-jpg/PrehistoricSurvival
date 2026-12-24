# A long many-legged crawler for the river banks, built from rings; bark-brown shell with paler edges.  blender -b -P Tools/Blender/millipede.py
import bpy, os, sys, math
WORM='worm' in sys.argv   # -- worm : no legs, thin, in curves
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); bpy.ops.wm.read_factory_settings(use_empty=True); V=[];F=[];U=[]
N=34 if WORM else 22; SEG=12; L=2.3 if WORM else 1.7
def ring(y,r,z,w=1.0,v=0):
    i=len(V)
    for k in range(SEG+1):
        a=2*math.pi*k/SEG; V.append((math.sin(a)*r*w,y,z+math.cos(a)*r*.82)); U.append((k/SEG*.98+.01,v))
    return i
def join(a,b):
    for k in range(SEG): F.append((a+k,a+k+1,b+k+1,b+k))
def rad(t): return (.075 if WORM else .125)*min(1,(t*9+.35)**.6)*min(1,((1-t)*6+.3)**.7)
prev=None
for s in range(N):   # each segment: a wide plate that overlaps the next, then a groove; the head is at -y
    t=s/N; y=-L/2+L*t; d=L/N; r=rad(t+.5/N); z=.07 if WORM else .15
    for (o,q,vv) in (((0,.93,.10),(.5,1.0,.40)) if WORM else ((0,.80,.02),(.12,1.0,.12),(.62,1.06,.42),(.80,1.02,.49),(.86,.80,.02))):
        i=ring(y+o*d,r*q,z,1.12,vv)
        if prev is not None: join(prev,i)
        prev=i
def cap(i,y): V.append((0,y,.07 if WORM else .15)); U.append((.5,.1)); c=len(V)-1; [F.append((i+k,i+k+1,c) if y>0 else (i+k+1,i+k,c)) for k in range(SEG)]
cap(0,-L/2-.03); cap(prev,L/2)
def tube(pts,r0,r1,v):
    base=[]
    for j,p in enumerate(pts):
        r=r0+(r1-r0)*j/(len(pts)-1); b=len(V); base.append(b)
        for k in range(4): a=k*math.pi/2; V.append((p[0]+math.cos(a)*r*.3,p[1]+math.cos(a)*r,p[2]+math.sin(a)*r)); U.append((k/4*.1+.02,v))
    for a,b in zip(base,base[1:]):
        for k in range(4): F.append((a+k,b+k,b+(k+1)%4,a+(k+1)%4))
for s in range(1,0 if WORM else N-1):
    y=-L/2+L*(s+.5)/N; r=rad((s+.5)/N)
    for sd in (-1,1):
        w=math.sin(s*.9+(0 if sd>0 else .6))*.045; tube([(sd*r*.7,y,.08),(sd*(r+.055),y+w*.5,.105),(sd*(r+.12),y+w,.005)],.014,.006,.75)
for sd in (() if WORM else (-1,1)): tube([(sd*.04,-L/2,.18),(sd*.09,-L/2-.10,.22),(sd*.15,-L/2-.17,.16)],.012,.005,.75)
if WORM: V=[(x+.16*math.sin(y*4.4),y*.9,z) for x,y,z in V]
NAME='worm' if WORM else 'millipede'
m=bpy.data.meshes.new(NAME); m.from_pydata(V,[],F); uv=m.uv_layers.new()
for p in m.polygons:
    p.use_smooth=True
    for li in p.loop_indices: uv.data[li].uv=U[m.loops[li].vertex_index]
ob=bpy.data.objects.new(NAME,m); bpy.context.collection.objects.link(ob); bpy.context.view_layer.objects.active=ob; ob.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
o=f"{R}/Assets/_Project/Art/Food/{NAME}"; os.makedirs(o,exist_ok=True); bpy.ops.export_scene.fbx(filepath=o+f"/{NAME}.fbx",use_selection=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP'); print("MADE",NAME,len(m.polygons))
