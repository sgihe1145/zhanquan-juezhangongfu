"""Build the portable Blender Cycles scene from the game's metre-scale GLB."""
import bpy,json,os,math
from pathlib import Path
from mathutils import Vector, Euler
base=Path(__file__).resolve().parent.parent
out=Path(os.getenv('ART_OUT',base/'World'))
out.mkdir(exist_ok=True,parents=True)
assets=base/'Client'/'world'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(assets/'District.glb'))
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.use_denoising=False
scene.cycles.samples=24
scene.cycles.max_bounces=4
scene.cycles.diffuse_bounces=2
scene.cycles.glossy_bounces=2
scene.cycles.transparent_max_bounces=8
scene.cycles.sample_clamp_indirect=3.25
scene.cycles.blur_glossy=1.1
scene.render.resolution_x=1600
scene.render.resolution_y=1200
scene.render.image_settings.file_format='PNG'
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=-.10
scene.world=bpy.data.worlds.new('Winter sky')
scene.world.use_nodes=True
def link(a,b):tree.links.new(a,b)
def node(k,x,y):
 n=tree.nodes.new('ShaderNode'+k);n.location=(x,y);return n
tree=scene.world.node_tree
env=node('TexEnvironment',-510,205)
env.image=bpy.data.images.load(str(assets/'winter_light.hdr'))
bg=tree.nodes.get('Background')
link(env.outputs[0],bg.inputs[0])
bg.inputs[1].default_value=2.08
data=bpy.data.lights.new('Late winter',type='SUN')
data.energy=2.13
data.color=(1.,.868,.695)
data.angle=math.radians(10)
sun=bpy.data.objects.new('Late winter',data)
scene.collection.objects.link(sun)
sun.rotation_euler=Vector((.385,-.864,-.326)).to_track_quat('-Z','Y').to_euler()
def vec(op,x,y,a,b):
 v=node('VectorMath',x,y);v.operation=op
 link(a,v.inputs[0])
 if isinstance(b,(tuple,float,int)):v.inputs[3 if op=='SCALE' else 1].default_value=b
 else:link(b,v.inputs[1])
 return v.outputs[0]
def tex(name,uv,x,y):
 t=node('TexImage',x,y)
 t.image=bpy.data.images.load(str((assets if not name.startswith('painted_brick_') else base/'Client'/'surfaces')/(name+'.jpg')),check_existing=True)
 t.image.colorspace_settings.name='Non-Color'
 link(uv,t.inputs[0])
 return t.outputs[0]
params=json.loads(Path(__file__).with_name('materials.json').read_text())
for m in list(bpy.data.materials):
 if not m.users:continue
 m.use_nodes=True
 tree=m.node_tree
 tree.nodes.clear()
 vc=node('VertexColor',-500,880);vc.layer_name='Color'
 color=vc.outputs[0]
 output=node('OutputMaterial',1350,415)
 if m.name=='Acrylic':
  glass=node('BsdfTransparent',1000,180)
  glass.inputs[0].default_value=(.877,.945,.937,1.)
  link(glass.outputs[0],output.inputs['Surface'])
  continue
 bs=node('BsdfPrincipled',570,450)
 bs.inputs['Roughness'].default_value=.89
 if m.name in params:
  texture,scale,grey,var,rough,dep,finish=params[m.name]
  coords=node('TexCoord',-1570,315).outputs['UV']
  uv=vec('SCALE',-1370,220,coords,1./scale)
  gray=node('RGBToBW',-860,524)
  link(tex(texture+'_diff',uv,-1150,510),gray.inputs[0])
  signed=node('Math',-647,530);signed.operation='MULTIPLY_ADD'
  link(gray.outputs[0],signed.inputs[0])
  signed.inputs[1].default_value=var
  signed.inputs[2].default_value=1.-var*grey
  color=vec('MULTIPLY',-290,604,color,signed.outputs[0])
  nm=node('NormalMap',-730,27)
  link(tex(texture+'_nor_gl',uv,-1040,12),nm.inputs['Color'])
  nm.inputs['Strength'].default_value=dep
  link(nm.outputs[0],bs.inputs['Normal'])
  bs.inputs['Roughness'].default_value=rough
  if finish in (3,4,5,10):
   bs.inputs['Metallic'].default_value=.30 if finish in (5,10) else .49
   if finish in (3,4):
    bs.inputs['Coat Weight'].default_value=.21
    bs.inputs['Coat Roughness'].default_value=.135
  if finish==2:
   geo=node('NewGeometry',-1310,-440)
   height=node('SeparateXYZ',-1070,-427)
   link(geo.outputs[0],height.inputs[0])
   ramp=node('MapRange',-750,-399)
   ramp.inputs[2].default_value=1.53
   ramp.inputs[3].default_value=.63
   link(height.outputs['Z'],ramp.inputs[0])
   color=vec('MULTIPLY',-40,480,color,ramp.outputs[0])
  if finish in (1,2,7,0):
   patina=tex('dirty_concrete_diff',vec('SCALE',-597,-850,coords,.126),-381,-850)
   faded=vec('ADD',118,-730,vec('SCALE',-70,-727,patina,.532),(.729,)*3)
   color=vec('MULTIPLY',170,345,color,faded)
  if finish==7:
   brick=node('TexBrick',-462,-373)
   link(coords,brick.inputs[0]);brick.offset=0.;brick.offset_frequency=1
   for k,v in {'Color1':(.98,.993,.995,1.),'Color2':(1.,1.,1.,1.),'Mortar':(.53,.55,.55,1.),'Scale':1.,'Mortar Size':.00125,'Mortar Smooth':.77,'Brick Width':.32,'Row Height':.32}.items():brick.inputs[k].default_value=v
   color=vec('MULTIPLY',366,497,color,brick.outputs[0])
 link(color,bs.inputs['Base Color'])
 camera=node('CameraData',180,1095)
 amount=node('MapRange',413,1065)
 amount.inputs[1].default_value=5.
 amount.inputs[2].default_value=399.
 amount.inputs[4].default_value=.81
 link(camera.outputs['View Distance'],amount.inputs[0])
 rays=node('LightPath',390,1470)
 opacity=node('Math',715,1214);opacity.operation='MULTIPLY'
 link(rays.outputs['Is Camera Ray'],opacity.inputs[0])
 link(amount.outputs[0],opacity.inputs[1])
 fog=node('Emission',766,790)
 fog.inputs[0].default_value=(.61,.689,.75,1.)
 mix=node('MixShader',1077,509)
 link(opacity.outputs[0],mix.inputs[0])
 link(bs.outputs[0],mix.inputs[1])
 link(fog.outputs[0],mix.inputs[2])
 link(mix.outputs[0],output.inputs[0])
def shot(name,pos,tar,fov):
 data=bpy.data.cameras.new(name)
 obj=bpy.data.objects.new(name,data)
 obj.location=pos
 obj.rotation_euler=(Vector(tar)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
 data.lens=18/math.tan(math.radians(fov/2)); data.clip_end=1200.
 scene.collection.objects.link(obj)
 return obj
cameras=[
 shot('01 Track',(5.4,36.6,3.98),(20.3,-31,3.5),52),
 shot('02 Assembly hall',(5.4,36.6,3.98),(36,5.04,3.49),52),
 shot('03 Court level',(-31,84,1.69),(5,127,4),80),
 shot('04 Steps',(27.12,-21.04,1.68),(37,5,3.85),68),
 shot('05 Aerial',(-88,165,125),(-5,51,0),72),
 shot('06 Winter facade',(50.,87.3,1.72),(35.97249,94.9923,1.95999),89.91),
 shot('07 Gate and lodge',(-52.4,72.7,1.67),(-63.1,68.8,2.),81),
 shot('08 Raised garden',(-5,82,26),(-51,86,1),76)]
cameras[5].rotation_euler = (cameras[5].rotation_euler.to_matrix() @ Euler((0.,0.,-.115)).to_matrix()).to_euler()
scene.camera=cameras[0]
for j,cam in enumerate(cameras):scene.timeline_markers.new(cam.name,frame=1+50*j).camera=cam
scene.frame_end=50*len(cameras)
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.ops.object.select_all(action='DESELECT')
if os.environ.get('SAVE','1')=='1':
 bpy.ops.file.pack_all()
 bpy.ops.wm.save_as_mainfile(filepath=str(out/'Northline.blend'),compress=True)
scene.render.resolution_percentage=int(os.environ.get('SIZE','100'))
scene.cycles.samples=int(os.environ.get('SPP','16'))
for i in os.environ.get('VIEWS','12'):
 scene.frame_set(1+(int(i)-1)*50)
 scene.camera=cameras[int(i)-1]
 scene.render.filepath=str(out/f'Photo_{i}.png')
 bpy.ops.render.render(write_still=True)
