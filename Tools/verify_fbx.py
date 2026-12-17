import json,bpy
from pathlib import Path
p=Path(__file__).resolve().parent.parent /'UE/Import'
data=json.loads((p/'manifest.json').read_text())
n=0
for record in data['geometry']:
 f=p/'Meshes'/(record['name']+'.fbx')
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(f),colors_type='SRGB')
 o=bpy.context.selected_objects[0]
 m=o.data
 assert m.uv_layers and m.color_attributes.active_color and len(m.polygons)==record['triangles']
 assert [x.name for x in m.materials]==record['slots'],([x.name for x in m.materials],record['slots'])
 if record['name'].endswith('Foundation'):
  print('bounds',tuple(o.dimensions))
  assert abs(o.dimensions.x-127.08)<.05
 assert set(record['slots']) <= set(data['finishes'])|{'Acrylic','Twig'}
 n+=len(m.polygons)
for r in data['finishes'].values():
 for t in ['diff','nor_gl']:assert (p/'Textures'/(r[0]+'_'+t+'.jpg')).is_file()
print('All FBX meshes reloaded',n)
