# Bake flat material base colors into one reusable vertex color material for game engines.
import bpy,os
from pathlib import Path
path=Path(bpy.data.filepath).parent
m=bpy.data.materials.new('CampusPalette')
m.use_nodes=True;nodes=m.node_tree.nodes
vc=nodes.new('ShaderNodeVertexColor');vc.layer_name='Col'
m.node_tree.links.new(vc.outputs[0],nodes.get('Principled BSDF').inputs['Base Color'])
nodes.get('Principled BSDF').inputs['Roughness'].default_value=.73
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.hide_render:continue
 d=o.data; cols=[mat.diffuse_color[:] for mat in d.materials]
 values=d.color_attributes.new(name='Col',type='BYTE_COLOR',domain='CORNER')
 for p in d.polygons:
  color=cols[p.material_index]
  for i in p.loop_indices:values.data[i].color=color
 d.color_attributes.active_color=values
 d.materials.clear();d.materials.append(m)
 o.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(path/'Campus_Game.glb'),export_format='GLB',use_selection=True,export_animations=False,export_yup=True,export_vertex_color='MATERIAL')
