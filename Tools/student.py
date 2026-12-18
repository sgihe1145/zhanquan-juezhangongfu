"""Northline • Varsity. See Client/legal/Library.txt for asset attribution. Metres, Blender 4.3.2. Mesh and motion generated without add-ons."""
import bpy,math,json,random,bmesh
from math import sin,cos,pi,radians,exp
from mathutils import Vector,Euler
from pathlib import Path
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(22)
V=[];F=[];C=[];W=[];UV=[]
bones={'Root':((0,0,0),None),'Hips':((0,0,.925),'Root'),'Spine':((0,0,1.046),'Hips'),'Chest':((0,0,1.23),'Spine'),'Neck':((0,0,1.49),'Chest'),'Head':((0,0,1.55),'Neck')}
for k in [-1,1]:
 s='L' if k<0 else 'R'
 bones.update({'Arm'+s:((k*.209,0,1.434),'Chest'),'Forearm'+s:((k*.27,.015,1.147),'Arm'+s),'Hand'+s:((k*.295,-.075,.925),'Forearm'+s),'Thigh'+s:((k*.102,0,.932),'Hips'),'Shin'+s:((k*.126,-.016,.503),'Thigh'+s),'Foot'+s:((k*.136,.014,.093),'Shin'+s)})
pal=dict(shell='536975',shadow='293d49',trim='1e292f',seam='72828a',webbing='30383a',stripe='349ccb',reflect='c4d2c4',shoe='2c2c2a',leather='292d2f',dark='151819',clip='585f5e',brass='90805a',rubber='161d20',skin='af7052',lens='395669',mark='ece3d1',chino='50534c',pocket='414842',knit='262d30',glint='92b0ba')
def vertex(p,w,uv):
 V.append(tuple(p));W.append(({w:1} if isinstance(w,str) else w) if not callable(w) else w(p));UV.append(uv);return len(V)-1
def face(ids,c):
 F.append(tuple(ids));C.append(c)
def blend(z,one,two,a,b):
 f=max(0.,min(1.,(z-a)/(b-a)))
 return {one:1-f,two:f}
def body(p):
 z=p[2]
 return blend(z,'Hips','Spine',.977,1.11) if z<1.16 else blend(z,'Spine','Chest',1.16,1.3)
def curve(pts,r,c,w,n=6):
 old=None;up=None;u=0.
 for j,p in enumerate(pts):
  v=Vector(p)
  t=(Vector(pts[min(j+1,len(pts)-1)])-Vector(pts[max(0,j-1)])).normalized()
  if up is None:up=Vector((0,0,1)) if abs(t.z)<.92 else Vector((0,1,0))
  l=t.cross(up).normalized();up=l.cross(t).normalized()
  if j:u+=(v-Vector(pts[j-1])).length
  ring=[vertex(v+(l*cos(a*2*pi/n)+up*sin(a*2*pi/n))*r,w,(u*4,a/n)) for a in range(n)]
  if old:
   for i in range(n):face((old[i-1],old[i],ring[i],ring[i-1]),c)
  else:face(reversed(ring),c)
  old=ring
 face(ring,c)
def power(x,f):return math.copysign(abs(x)**f,x)
def loft(rows,c,w,n=28,f=1.,wr=0,steps=1):
 # Rows give bottom to top ellipses. Cloth folds accumulate at the cuffs.
 arcs=[];phase=rng.random()*pi;prev=None
 for i,row in enumerate(rows):
  if i==0:arcs.append(row);continue
  for j in range(1,steps+1):arcs.append([a+(b-a)*j/steps for a,b in zip(rows[i-1],row)])
 for j,(z,x,y,rx,ry) in enumerate(arcs):
  ring=[]
  for i in range(n):
   a=2*pi*i/n;h=z
   flex=(sin(z*108+phase+1.95*sin(3*a+z*12))*.47+sin(z*67+4*a+.63*sin(5*a-z*11))*.43+sin(8*a+z*18)*.33+sin(a*17-z*38)*.16)
   d=wr*flex
   h+=wr*.56*sin(2*a+z*37)
   ring.append(vertex((x+(rx+d)*power(cos(a),f),y+(ry+d)*power(sin(a),f),h),w,(i*2*pi*(rx+ry)*2/n,h*4)))
  if prev:
   for k in range(n):face((prev[k-1],prev[k],ring[k],ring[k-1]),c)
  else:face(reversed(ring),c)
  prev=ring
 face(ring,c)
def block(x,y,z,a,b,h,c,w,r=.004,tilt=0):
 r=min(r,.46*min(a,b,h));i=len(V)
 loft([(z+h*dz/2,x,y,a/2-m,b/2-m) for dz,m in ((-1,r),(-1+2*r/h,0),(1-2*r/h,0),(1,r))],c,w,12,.24)
 if tilt:
  for j in range(i,len(V)):
   xx,yy,zz=V[j];V[j]=(x+cos(tilt)*(xx-x)+sin(tilt)*(zz-z),yy,z-sin(tilt)*(xx-x)+cos(tilt)*(zz-z))
def ellipse(x,y,z,rx,ry,rz,c,w,n=16):
 loft([(z+rz*sin(t),x,y,rx*cos(t),ry*cos(t)) for t in [i*pi/16 for i in range(-7,8,2)]],c,w,n)
def band(zs,x,y,r,d,c,w,f=.82):
 loft([(zz,x,y,r+dt,d+dt) for zz,dt in [(zs[0],-.003),(zs[0]+.003,0),(zs[1]-.003,0),(zs[1],-.003)]],c,w,28,f)
# Skinned kit from two licensed professional meshes. Preserve their original face UVs.
authored={}
pairs=[]
for asset in ['15d5c','237d3']:
 bpy.ops.import_scene.gltf(filepath=str(root/'Tools/Library'/(asset+'.glb')))
 for ob in list(bpy.context.scene.objects):
  if ob.type=='MESH':
   mat=ob.data.materials[0];key=mat.name
   if asset=='237d3':key='Warmup'
   if key in ['Body','Hair','Shoes','Warmup']:
    mat.name=key
    authored[key]=mat
    for n in mat.node_tree.nodes:
     if n.type=='TEX_IMAGE' and not n.image.name.startswith('Kit_'):n.image.name='Kit_'+key+'_'+n.image.name
    pairs.append((key,ob.data,ob.matrix_world.copy()))
 for ob in list(bpy.context.scene.objects):bpy.data.objects.remove(ob,do_unlink=True)
pal={'Trouser':'22345b','Rib':'202e49','Line':'e7e5df','Fastener':'aaaaaa'}
def saturate(x):return min(1,max(0,x))
def adapt(q,k):
 x,y,z=q;sign=1 if x>0 else -1;s='R' if x>0 else 'L'
 if k=='Warmup':
  # Turn the A pose down to match the runner's bind pose.
  u=abs(x)*.231;h=z*.22
  arm=saturate((u-.173)/.128)*saturate((h-1.044)/.128+(u-.195)*1.52)
  if u>.256:arm=1.
  if u<.196 and h<1.295:arm=0.
  angle=.633*arm
  xx=.209+cos(angle)*(u-.209)+sin(angle)*(h-1.434)
  zz=1.434-sin(angle)*(u-.209)+cos(angle)*(h-1.434)
  yy=(y-.113)*.24
  w=blend(zz,'Forearm'+s,'Arm'+s,1.079,1.228)
  orig=body((0,0,zz))
  weights={a:b*(1.-arm) for a,b in orig.items()};weights.update({a:b*arm for a,b in w.items()})
  return (xx*sign,yy,zz),weights
 if k=='Shoes':
  return (x*.0103+sign*.027,y*.0103-.016,z*.0103+.012),'Foot'+s
 if k=='Hair' or z>149.:
  neck=.8+.20*saturate((z-149.)/7.)
  return (x*.01012*neck,y*.01012*neck-.002,z*.01012),blend(z,'Neck','Head',148.,157.)
 if abs(x)>59.:
  return (sign*(.304+(z-141)*.008),-.058+(y-5)*.009,.948-(abs(x)-65)*.0094),'Hand'+s
 return None,None
for key,src,world in pairs:
 mapped=[adapt(world@v.co,key) for v in src.vertices]
 lookup={}
 for p in src.polygons:
  if any(mapped[i][0] is None for i in p.vertices):continue
  face_ids=[]
  for li in p.loop_indices:
   uv=tuple(src.uv_layers.active.data[li].uv)
   index=src.loops[li].vertex_index
   if (index,uv) not in lookup:lookup[(index,uv)]=vertex(*mapped[index],uv)
   face_ids.append(lookup[(index,uv)])
  face(face_ids,key)
loft([(.798,0,.007,.182,.118),(.864,0,.012,.194,.135),(.927,0,.009,.183,.128),(.98,0,.004,.155,.103),(1.03,0,.003,.14,.093)],'Trouser','Hips',40,.85,.003,4)
for k in (-1,1):
 s='L' if k<0 else 'R';shin='Shin'+s;thigh='Thigh'+s
 def leg(p):return blend(p[2],shin,thigh,.432,.581) if p[2]<.823 else blend(p[2],thigh,'Hips',.826,.95)
 rows=[(.069,.132,.015,.064,.069),(.105,.135,.018,.064,.066),(.144,.136,.017,.073,.078),(.172,.136,.012,.076,.076),(.23,.132,.008,.07,.073),(.323,.13,.005,.073,.081),(.397,.127,.002,.073,.079),(.443,.124,-.009,.076,.074),(.497,.124,-.019,.075,.081),(.552,.122,-.017,.077,.077),(.61,.118,-.009,.08,.089),(.702,.11,0,.09,.101),(.812,.101,.006,.098,.113),(.866,.095,.008,.1,.129),(.926,.09,.007,.087,.109),(.981,.08,.01,.068,.107)]
 loft([(z,k*x,y,a,b) for z,x,y,a,b in rows],'Trouser',leg,28,.89,.0057,4)
 for v in [-1,1]:
  curve([(k*(x+a+.0023),y+.0083*v,z) for z,x,y,a,b in rows[:-1]],.0042,'Line',leg,5)
 band((.069,.108),k*.132,.011,.068,.073,'Rib','Shin'+s)
# A close-fitting insert bridges the two cloth cuffs and hand roots.
 band((.925,.985),k*.304,-.05,.046,.048,'Rib','Forearm'+s)
loft([(1.417,0,.01,.076,.058),(1.47,0,.012,.076,.06),(1.53,0,.014,.064,.057),(1.58,0,.013,.062,.061)],'Rib','Neck',30,.96)
# Single skinned surface with a small set of shared fabric and hard-surface finishes.
mesh=bpy.data.meshes.new('Varsity');mesh.from_pydata(V,[],F);mesh.update()
ob=bpy.data.objects.new('TeamRunner',mesh);bpy.context.collection.objects.link(ob)
for k,h in pal.items():
 m=bpy.data.materials.new(k);m.use_nodes=True
 node=m.node_tree.nodes.get('Principled BSDF')
 rgb=tuple((int(h[i:i+2],16)/255.)**2.2 for i in (0,2,4))+(1.,)
 node.inputs['Base Color'].default_value=rgb;m.diffuse_color=rgb
 node.inputs['Roughness'].default_value=.11 if k=='lens' else .41 if k in ['clip','brass','rubber','glint'] else .72
 node.inputs['Metallic'].default_value=.67 if k in ['clip','lens','brass'] else 0
 mesh.materials.append(m)
for m in authored.values():mesh.materials.append(m)
mat_names=list(pal)+list(authored)
uv=mesh.uv_layers.new()
for i,p in enumerate(mesh.polygons):
 p.material_index=mat_names.index(C[i]);p.use_smooth=(len(F[i])<=4)
 for li in p.loop_indices:uv.data[li].uv=UV[mesh.loops[li].vertex_index]
rest=mesh.uv_layers.new(name="Cut")
for loop in mesh.loops:
 x,y,z=V[loop.vertex_index];rest.data[loop.index].uv=(x,1-z)
mesh.uv_layers.active_index=0
for key in bones:ob.vertex_groups.new(name=key)
for i,ws in enumerate(W):
 for k,v in ws.items():
  if v>0.:ob.vertex_groups[k].add([i],v,'REPLACE')
rig=bpy.data.armatures.new('TeamRig')
arm=bpy.data.objects.new('RunnerSkeleton',rig);bpy.context.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm;arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for k,(pos,par) in bones.items():
 b=rig.edit_bones.new(k);b.head=pos;b.tail=Vector(pos)+Vector((0,.06,0))
 if par:b.parent=rig.edit_bones[par]
bpy.ops.object.mode_set(mode='OBJECT')
mod=ob.modifiers.new('Skin','ARMATURE');mod.object=arm;ob.parent=arm
arm.animation_data_create()
scene=bpy.context.scene;scene.render.fps=30
def animate(clip,duration,func):
 a=bpy.data.actions.new(clip);a.use_fake_user=True;arm.animation_data.action=a
 for frame in range(duration+1):
  phase=2*pi*frame/duration
  pose=func(phase)
  for b in arm.pose.bones:
   vals=pose.get(b.name,(0,0,0))
   b.rotation_mode='QUATERNION'
   b.rotation_quaternion=Euler([radians(t) for t in vals[:3]],'XYZ').to_quaternion()
   b.keyframe_insert(data_path='rotation_quaternion',frame=frame)
   if b.name=='Hips':
    b.location=vals[3:]
    b.keyframe_insert(data_path='location',frame=frame)
def gait(t,style):
 idle=style=='Rest';jump=style=='Air';run=style=='Run'
 a=sin(t);b=cos(t);S=0 if idle else 1
 z=-.005+.003*b if idle else (-.023-.037*cos(2*t) if run else -.032-.018*cos(2*t))
 state={'Hips':(0,1.4*a,-5.7*a*S,.012*a,0,z),'Spine':(3+S*6,0,5*a*S),'Chest':(1.21*b+2*S,1.15*a,6*a*S),'Head':(-3-6*S,0,-4*a+2*b)}
 for i in [-1,1]:
  s='L' if i<0 else 'R';k=i*a
  f=max(0.,-i*b)
  if idle:thigh=-7+2*k;knee=11;arm=-.8+3*k;elbow=-15+4*a
  elif jump:thigh=-37+21*i;knee=76-11*i;arm=28*i;elbow=-57
  else:
   thigh=(-36 if run else -21)*k-9
   knee=11+(72 if run else 37)*f
   arm=(41 if run else 26)*k+3
   elbow=-54-19*S+17*k
  state['Arm'+s]=(arm,-i*(10 if jump else 2),-i*4)
  state['Forearm'+s]=(elbow,0,-i*8)
  state['Hand'+s]=(8,0,0)
  state['Thigh'+s]=(thigh,-i*1.7,2*i)
  state['Shin'+s]=(knee,0,0)
  state['Foot'+s]=(-thigh-knee+(28*f if not idle else 0),0,i*3)
 return state
for k,n in [('Rest',90),('Walk',28),('Run',21),('Air',24)]:animate(k,n,lambda phase:gait(phase,k))
arm.animation_data.action=bpy.data.actions['Rest'];scene.frame_start=0;scene.frame_end=90;scene.frame_set(0)
bpy.ops.export_scene.gltf(filepath=str(root/'Client/art/Varsity.glb'),export_format='GLB',export_animation_mode='ACTIONS',export_frame_range=False,export_yup=True)
bpy.ops.export_scene.fbx(filepath=str(root/'UE/Import/Characters/Varsity.fbx'),add_leaf_bones=False,bake_anim=True,bake_anim_simplify_factor=0.0,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,path_mode="COPY",embed_textures=True,axis_forward='-Y',axis_up='Z')
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(root/'World/Varsity.blend'),compress=True)
print('Runner',len(mesh.vertices),sum(len(p.vertices)-2 for p in mesh.polygons),'triangles',len(bones),'bones')
