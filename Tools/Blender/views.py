# side / top / front pictures of a model with its own coordinates on the edges, for placing bones.  blender -b -P views.py -- name...
import bpy, sys, os, math
from mathutils import Vector
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
for n in sys.argv[sys.argv.index('--')+1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f"{R}/SourceArt/Meshy/{n}/model.glb")
    ob=[o for o in bpy.data.objects if o.type=='MESH']; P=[o.matrix_world@v.co for o in ob for v in o.data.vertices]
    mn=Vector([min(p[i] for p in P) for i in range(3)]); mx=Vector([max(p[i] for p in P) for i in range(3)]); c=(mn+mx)/2; s=max(mx-mn)*1.05
    print("VIEW",n,"min",[round(x,3) for x in mn],"max",[round(x,3) for x in mx],"centre",[round(x,3) for x in c],"span",round(s,3),"verts",len(P))
    sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sc.display.shading.color_type='TEXTURE'; sc.render.resolution_x=sc.render.resolution_y=700; sc.render.image_settings.file_format='JPEG'
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=s
    for v,loc,rot in(('side',(s*2,0,0),(90,0,90)),('top',(0,0,s*2),(0,0,0)),('front',(0,-s*2,0),(90,0,0))):
        cam.location=c+Vector(loc); cam.rotation_euler=[math.radians(a) for a in rot]; sc.render.filepath=f"{R}/local/views/{n}_{v}.jpg"; bpy.ops.render.render(write_still=True)
