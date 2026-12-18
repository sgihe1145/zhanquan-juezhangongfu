"""Split the shared GLB into standard FBX 7.4 static meshes using metres, UV0 and sRGB vertex colors."""
from pathlib import Path
import bpy, json, re, shutil
root=Path(__file__).resolve().parent.parent
world=root/'Client'/'world'
assets=root/'UE'/'Import'
meshes=assets/'Meshes'
tex=assets/'Textures'
meshes.mkdir(exist_ok=True,parents=True)
tex.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1.0
bpy.ops.import_scene.gltf(filepath=str(world/'District.glb'))
bpy.ops.object.select_all(action='DESELECT')
mats=json.loads(Path(__file__).with_name('materials.json').read_text())
for name in sorted(set(k[0] for k in mats.values())):
 for end in ['diff','nor_gl']:
  path=world/(name+'_'+end+'.jpg')
  if not path.exists():path=root/'Client'/'surfaces'/path.name
  shutil.copy2(path,tex/path.name)
manifest=dict(geometry=[],finishes=mats)
for j,obj in enumerate(list(scene.objects)):
 key="NL_%02d_"%j+re.sub('[^A-Za-z0-9_]+','_',obj.name)
 mesh=obj.data
 assert mesh.color_attributes['Color'] and mesh.uv_layers
 record=dict(name=key,slots=[m.name for m in mesh.materials],triangles=len(mesh.polygons))
 manifest['geometry'].append(record)
 bpy.context.view_layer.objects.active=obj
 obj.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(meshes/(key+'.fbx')),use_selection=True,global_scale=1.,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',object_types={'MESH'},mesh_smooth_type='FACE',colors_type='SRGB',prioritize_active_color=True,axis_forward='-Y',axis_up='Z',bake_anim=False,add_leaf_bones=False,path_mode='STRIP',use_custom_props=False)
 obj.select_set(False)
(assets/'manifest.json').write_text(json.dumps(manifest,indent=2))
print('Total',sum(m['triangles'] for m in manifest['geometry']))
