# Northline relay transponder, right hand/glove. Camera looks along local +Y in Blender.
import bpy,math,os
from mathutils import Vector
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
M={}
for key,col,r,m in [
 ('powder','252d31',.48,.5),('frame','4a5052',.41,.72),('strap','252924',.86,.03),('textile','443f37',.89,.09),('rubber','171919',.73,.1),('grip','101419',.63,.11),('jacket','373d3b',.95,.04),('canvas','535751',.82,.12),('seam','717162',.73,.06),('screw','929594',.26,.92),('stripe','dc872e',.36,.34),('teal','41dbff',.25,.23),('panel','06151c',.24,.38),('white','dfedee',.21,.2)]:
 mat=bpy.data.materials.new(key)
 mat.use_nodes=True
 sh=mat.node_tree.nodes['Principled BSDF']
 color=tuple((int(col[i:i+2],16)/255.)**2.2 for i in [0,2,4])+(1,)
 sh.inputs['Base Color'].default_value=color
 sh.inputs['Roughness'].default_value=r
 sh.inputs['Metallic'].default_value=m
 if key=='teal':
  sh.inputs['Emission Color'].default_value=color
  sh.inputs['Emission Strength'].default_value=2.3
 M[key]=mat
pieces=[]
def add(m):
 ob=bpy.context.object
 pieces.append(ob)
 ob.data.materials.append(M[m])
 return ob
def box(loc,d,m,b=.002,a=(0,0,0)):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
 ob=add(m)
 ob.dimensions=d
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 ob.rotation_euler=a
 if b:
  mod=ob.modifiers.new('Soft edges','BEVEL')
  mod.width=b;mod.segments=4
  bpy.ops.object.modifier_apply(modifier=mod.name)
  mod=ob.modifiers.new('Smooth','WEIGHTED_NORMAL')
  bpy.ops.object.modifier_apply(modifier=mod.name)
def oval(loc,size,m,a=(0,0,0)):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,location=loc)
 ob=add(m)
 ob.scale=size
 ob.rotation_euler=a
 for p in ob.data.polygons:p.use_smooth=True
def ring(loc,r,w,m,ax=(math.pi/2,0,0),n=24):
 bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=w,location=loc,rotation=ax)
 ob=add(m)
 mod=ob.modifiers.new('Round','BEVEL');mod.width=.001;mod.segments=2
 bpy.ops.object.modifier_apply(modifier=mod.name)
# cuff and glove
oval((0,-.179,-.039),(.084,.22,.081),'canvas',(.215,0,0))
for i in range(6):
 y=-.034-i*.033
 oval((.003,y,y*.21),(.068+i*.004,.031,.069+i*.0035),'jacket' if i%3==0 else 'canvas',(.23,0,(-1)**i*.17))
for i in (0,1):
 ring((0,-.016+i*.023,-.006),.067,.023,'strap')
ring((0,.024,-.002),.062,.022,'rubber')
oval((0,.086,0),(.056,.088,.046),'grip')
for i in range(4):
 x=(i-1.5)*.025
 oval((x,.154,.001),(.0156,.047,.028),'textile',(-.4,0,.02))
 oval((x,.127,.019),(.0159,.038,.021),'strap')
 oval((x,.187,-.018),(.0154,.024,.019),'rubber')
 box((x,.149,.027),(.022,.023,.012),'powder',.005)
oval((-.048,.094,-.008),(.022,.052,.023),'textile',(-.22,0,.28))
oval((-.062,.144,-.025),(.019,.031,.018),'rubber',(-.12,0,-.46))
# sensor body on back of glove
box((0,.041,.052),(.117,.197,.044),'rubber',.014)
box((0,.042,.071),(.112,.193,.037),'frame',.009)
box((0,.047,.082),(.103,.181,.028),'powder',.008)
for j in (-1,1):
 box((j*.053,.035,.074),(.012,.143,.024),'grip',.004)
 for i in range(10):box((j*.055,.094-.0134*i,.076),(.012,.006,.025),'frame',.002)
 box((j*.043,.043,.097),(.005,.144,.006),'frame')
 for y in (-.034,.042,.120):
  ring((j*.043,y,.101),.0048,.0027,'screw',(0,0,0),12)
  ring((j*.043,y,.1025),.0021,.0007,'grip',(0,0,0),6)
box((0,.138,.079),(.106,.025,.045),'grip',.007)
for x in (-.031,0,.031):
 for y,r,w,m in [(.156,.018,.042,'frame'),(.176,.016,.021,'powder'),(.166,.018,.004,'teal'),(.186,.015,.005,'rubber')]:
  ring((x,y,.078),r,w,m)
box((0,-.003,.1),(.077,.078,.014),'rubber',.006)
box((0,-.003,.108),(.067,.064,.004),'panel',.003)
for i in range(16):
 phi=math.pi*2*i/16
 box((.019*math.sin(phi),-.003+.019*math.cos(phi),.1105),(.004,.002,.00065),'teal' if i<13 else 'frame',0,(0,0,-phi))
for i in range(4):box((-.009+i*.006,-.003,.111),(.003,.008,.00075),'white',0)
for i in range(5):box((-.023+i*.011,.024,.1108),(.009,.001,.0008),'teal',0)
for j in (-1,1):
 box((j*.03,.081,.096),(.008,.077,.006),'stripe',.001)
 for i in range(6):box((j*.015,.057+i*.011,.098),(.022,.005,.006),'grip',.001,(0,0,-j*.23))
box((0,-.052,.083),(.065,.01,.007),'teal')
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active=pieces[0]
bpy.ops.object.join()
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.ops.export_scene.gltf(filepath=str(Path(__file__).parent/'../Client/art/Relay.glb'),export_format='GLB')
