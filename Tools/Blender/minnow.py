# The little prey fish: the big lobe-fin's own shape, thinned out to a few hundred triangles.  blender -b -P Tools/Blender/minnow.py
import bpy, os
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f"{R}/SourceArt/Meshy/c_hyneria/model.glb")
ob=[o for o in bpy.data.objects if o.type=='MESH'][0]; m=ob.matrix_world.copy(); ob.parent=None; ob.matrix_world=m; bpy.context.view_layer.objects.active=ob; ob.select_set(True); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.customdata_custom_splitnormals_clear(); bpy.ops.object.mode_set(mode='OBJECT'); ob.data.use_auto_smooth=False
d=ob.modifiers.new('d','DECIMATE'); d.ratio=1600/len(ob.data.polygons); bpy.ops.object.modifier_apply(modifier='d')
for v in ob.data.vertices:   # a stubbier, deeper little fish with a bigger eye end
    v.co.z*=1.25; v.co.y*=.86
for p in ob.data.polygons: p.use_smooth=True
o=f"{R}/Assets/_Project/Art/Food/minnow"; os.makedirs(o,exist_ok=True); ob.name='minnow'; bpy.ops.export_scene.fbx(filepath=o+"/minnow.fbx",use_selection=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP'); print("MINNOW",len(ob.data.polygons))
