"""Separate static parts for a Chaos test structure, for manual assembly in UE 5.5."""
import bpy
from math import pi
from pathlib import Path
root = Path(__file__).resolve().parents[1]
dst = root/'UE'/'Import'/'Destruction'
dst.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system='METRIC'
bpy.context.scene.unit_settings.scale_length=1.
def chunk(label, xyz, size, yaw, mat):
    bpy.ops.mesh.primitive_cube_add(location=xyz)
    ob=bpy.context.object
    ob.name=label
    ob.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.rotation_euler.z=yaw
    ob.data.materials.append(mat)
    return ob
masonry=bpy.data.materials.new('Masonry')
masonry.diffuse_color=(.12,.31,.37,1.)
metal=bpy.data.materials.new('Steel')
metal.diffuse_color=(.07,.08,.10,1.)
parts=[]
for side in [-1,1]:
    for j in range(-2,3):
        if j!=-2*side:
            parts.append(((j*3,-side*4.5,1.8),0.))
    for j in [-1,1]:
        parts.append(((side*7.5,-j*3,1.8),side*pi/2))
for n,(xyz,yaw) in enumerate(parts):
    chunk('Wall_%02d'%n,xyz,(2.999,.24,3.6),yaw,masonry)
for j in range(-2,3):
    chunk('Roof_%02d'%(j+2),(j*3.129,0,3.755),(3.128,9.78,.31),0.,metal)
path=dst/'FreightDepot.fbx'
bpy.ops.export_scene.fbx(filepath=str(path),use_selection=False,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Y',axis_up='Z',bake_anim=False)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(path))
obs=bpy.context.scene.objects
assert len(obs)==17 and abs(obs['Wall_07'].location.z-1.8)<.001
assert abs(obs['Roof_02'].dimensions.y-9.78)<.01
print('Verified depot shell',len(obs))
for name in ('Varsity','Courier'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(dst.parent/'Characters'/(name+'.fbx')))
    skeleton=next(ob for ob in bpy.context.scene.objects if ob.type=='ARMATURE')
    print(name,len(skeleton.data.bones),len(bpy.data.actions))
    assert len(skeleton.data.bones)==18 and len(bpy.data.actions)>=4
