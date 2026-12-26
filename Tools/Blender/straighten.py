# A model made in mid-turn is laid straight along y before it gets bones.  blender -b -P Tools/Blender/straighten.py -- c_didelphodon   (writes <name>_s/model.glb beside it)
import bpy, sys, os, shutil, numpy as np
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# a model that stands across: its middle line seen from above, nose first (from views.py)
LINE={'c_ekembo':[(.30,-.95),(.31,-.75),(.27,-.52),(.19,-.30),(.08,-.05),(-.03,.17),(-.14,.40),(-.24,.63),(-.32,.82),(-.38,.95)],'c_hyainailouros':[(.15,-.95),(.12,-.80),(.06,-.62),(.0,-.45),(-.02,-.2),(-.03,.05),(-.02,.3),(0,.5),(.06,.65),(.14,.80),(.22,.95)],
  'c_elephant':[(.46,.90),(.28,.68),(.14,.47),(.05,.25),(-.05,.02),(-.14,-.17),(-.19,-.33),(-.205,-.55),(-.21,-.95)][::-1],'c_theropithecus':[(-.03,-.95),(.005,-.57),(0,0),(-.02,.43),(-.057,.63),(-.14,.78),(-.257,.88)],
  'c_mammoth':[(-.30,-.97),(-.31,-.85),(-.344,-.63),(-.322,-.29),(-.267,-.01),(-.11,.236),(.105,.484),(.32,.716),(.47,.88),(.56,.97)],'c_cave_lion':[(-.39,-.97),(-.397,-.68),(-.39,-.465),(-.335,-.248),(-.158,.062),(-.003,.31),(.105,.48),(.20,.62),(.353,.775),(.60,.93)],
  'c_dinofelis':[(-.71,-.80),(-.715,-.55),(-.715,-.30),(-.64,-.04),(-.47,.14),(-.22,.29),(.05,.42),(.25,.51),(.42,.57),(.68,.625),(.94,.67),(1.1,.70)]}
# only the head is turned: everything above z0..z1 turns back about an upright axis (x, y) by so many degrees
TWIST={'c_antelope':(.15,.36,-.01,-.43,35)}
for n in sys.argv[sys.argv.index('--')+1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f"{R}/SourceArt/Meshy/{n}/model.glb"); ob=[o for o in bpy.data.objects if o.type=='MESH'][0]
    m=ob.matrix_world.copy(); ob.parent=None; ob.matrix_world=m; bpy.context.view_layer.objects.active=ob; ob.select_set(True); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    if n in TWIST:
        z0,z1,ax,ay,deg=TWIST[n]
        for v in ob.data.vertices:
            k=min(1,max(0,(v.co.z-z0)/(z1-z0))); k=k*k*(3-2*k)*np.radians(deg); x,y=v.co.x-ax,v.co.y-ay; v.co.x=ax*(1-k/np.radians(deg))+x*np.cos(k)-y*np.sin(k); v.co.y=ay+x*np.sin(k)+y*np.cos(k)
        ob.data.use_auto_smooth=False; o=f"{R}/SourceArt/Meshy/{n}_s"; os.makedirs(o,exist_ok=True); bpy.ops.export_scene.gltf(filepath=o+"/model.glb",use_selection=True); print("TURNED",n); continue
    p=np.array([v.co for v in ob.data.vertices]); ys=np.linspace(p[:,1].min(),p[:,1].max(),24); cx=[]; cy=[]
    for a,b in zip(ys[:-1],ys[1:]):
        c=(a+b)/2; q=p[(p[:,1]>=a)&(p[:,1]<b)]; top=np.percentile(q[:,2],97); q=q[q[:,2]>(top-.12)]   # the back only: legs and whiskers do not count
        cx.append((np.percentile(q[:,0],6)+np.percentile(q[:,0],94))/2); cy.append(c)
    k=np.polyfit(cy,cx,5); Y=np.linspace(-1.2,1.2,1200); X=np.polyval(k,np.clip(Y,cy[0],cy[-1])); sl=np.polyval(np.polyder(k),np.array([cy[0],cy[-1]])); X+=np.where(Y<cy[0],(Y-cy[0])*sl[0],0)+np.where(Y>cy[-1],(Y-cy[-1])*sl[1],0)
    if n in LINE:
        c=np.array(LINE[n]); t=np.concatenate([[0],np.cumsum(np.hypot(*np.diff(c,axis=0).T))]); u=np.linspace(0,t[-1],1600); X=np.interp(u,t,c[:,0]); Y=np.interp(u,t,c[:,1]); w=np.hanning(181); w/=w.sum()
        for _ in range(2): X=np.convolve(np.pad(X,90,mode='reflect',reflect_type='odd'),w,'valid'); Y=np.convolve(np.pad(Y,90,mode='reflect',reflect_type='odd'),w,'valid')
    s=np.concatenate([[0],np.cumsum(np.hypot(np.diff(X),np.diff(Y)))]); T=np.stack([np.gradient(X,s),np.gradient(Y,s)],1); mid=len(X)//2 if n in LINE else np.argmin(abs(Y)); s-=s[mid]
    i=np.argmin((p[:,None,0]-X[None])**2+(p[:,None,1]-Y[None])**2,1); d=(p[:,0]-X[i])*T[i,1]-(p[:,1]-Y[i])*T[i,0]; along=(p[:,0]-X[i])*T[i,0]+(p[:,1]-Y[i])*T[i,1]
    for v,x,y in zip(ob.data.vertices,d,s[i]+along): v.co.x=x; v.co.y=y
    ob.data.use_auto_smooth=False; o=f"{R}/SourceArt/Meshy/{n}_s"; os.makedirs(o,exist_ok=True); bpy.ops.export_scene.gltf(filepath=o+"/model.glb",use_selection=True); print("STRAIGHT",n,[round(x,2) for x in cx])
