import bpy,os
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
for n,size in dict(ginkgo_seed=.42,cone=.5,fruit=.42,beetle=.55,grub=.45,fungus=1.6).items():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f"{R}/SourceArt/Meshy/{n}/model.glb"); ob=[o for o in bpy.data.objects if o.type=='MESH'][0]; m=ob.matrix_world.copy(); ob.parent=None; ob.matrix_world=m
    for o in list(bpy.data.objects):
        if o!=ob: bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active=ob; ob.select_set(True); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); k=size/max(ob.dimensions); zs=min(v.co.z for v in ob.data.vertices)
    for v in ob.data.vertices: v.co.z-=zs; v.co*=k
    d=f"{R}/Assets/_Project/Art/Food/{n}"; os.makedirs(d,exist_ok=True); bpy.ops.export_scene.fbx(filepath=f"{d}/{n}.fbx",use_selection=True,bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP'); print("FOOD",n)
