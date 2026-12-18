"""Adapt Visual Vertigo's CC BY 4.0 Basketball Hoop V01 to a 1.80 m outdoor board."""
import bpy,math,json
from pathlib import Path
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
root=Path(__file__).resolve().parent
bpy.ops.import_scene.gltf(filepath=str(root/'Library/25201.glb'))
vs=[];fs=[];ms=[]
for ob in list(bpy.context.scene.objects):
 if ob.type!='MESH':continue
 j=int(ob.name.split('_')[1])
 if j in [5,22]:continue
 material={2:'clear',3:'chalk',4:'hoopgreen',8:'chalk',9:'net',10:'net',11:'hoopgreen',12:'red',13:'red',23:'iron'}.get(j,'coping')
 bpy.ops.object.select_all(action='DESELECT')
 ob.select_set(True);bpy.context.view_layer.objects.active=ob
 n=len(ob.data.polygons)
 budget={9:9600,10:1450,12:2100,13:1500,4:820,7:440}.get(j,240)
 if n>budget:
  d=ob.modifiers.new('Game resolution','DECIMATE')
  d.ratio=budget/n
  bpy.ops.object.modifier_apply(modifier=d.name)
 start=len(vs)
 for v in ob.data.vertices:
  x,y,z=ob.matrix_world@v.co
  # Backboard, target rectangle, rim net and hardware have different physical dimensions.
  if j in (2,3,4,8):
   p=x*1.80/609.6
   h=(z+189.071)*1.05/400-.15
   d=-y*.002
   if j==2:d=-.0025
   if j==3:d=.002
   if j==8:
    p=(x-2.95)*.59/315.895;h=(z+111.444)*.45/207.28;d=.005
  else:
   p=x*.00178
   h=(z+99.985)*(.002 if j in [9,10] else .00175)
   d=-y*.001895
   if j in (9,10):
    # Seat the six upper loops at the rim hooks and retain the tapered net.
    f=max(0.,1.+(h+.035)/.16)
    p*=1+.042*f
    d+=(.016+(d-.385)*.05)*f
    h+=.018*f
  vs.append((round(d,6),round(p,6),round(h,6)))
 for face in ob.data.polygons:
  fs.append([start+i for i in face.vertices]);ms.append(material)
print('Board and net',len(vs),len(fs))
(root/'Library/HeadAssembly.json').write_text(json.dumps([vs,fs,ms],separators=(',',':')))
