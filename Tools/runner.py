"""Northline • winter courier. Metres, Blender 4.3.2. Mesh and motion generated without add-ons."""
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
# Weatherproof shell with articulated raglan shoulders, high collar and pack.
loft([(z,0,y,a,b) for z,y,a,b in [(.906,0,.197,.144),(.932,.002,.197,.143),(.961,.007,.194,.144),(1.014,.006,.184,.136),(1.053,0,.173,.128),(1.108,-.004,.177,.138),(1.178,0,.17,.125),(1.249,0,.189,.137),(1.34,0,.211,.143),(1.404,.005,.221,.132),(1.455,.007,.218,.122),(1.49,.004,.157,.102),(1.516,0,.071,.09)]],'shell',body,44,.85,.009,5)
band((.918,.943),0,0,.199,.144,'shadow','Hips')
band((1.005,1.057),0,0,.195,.145,'webbing','Hips')
block(0,-.147,1.035,.083,.019,.049,'rubber','Hips')
block(0,-.158,1.035,.057,.013,.037,'clip','Hips')
block(0,-.166,1.035,.022,.004,.024,'dark','Hips')
loft([(z,0,y,a,b) for z,y,a,b in [(1.362,.082,.168,.128),(1.43,.09,.192,.131),(1.488,.066,.181,.144),(1.515,.058,.144,.14),(1.54,.052,.11,.104)]],'shadow','Chest',40,.9,.009,4)
band((1.437,1.533),0,0,.123,.119,'shell','Chest')
curve([(0,-y,z) for z,y in [(.95,.151),(1.055,.145),(1.119,.15),(1.192,.133),(1.291,.153),(1.35,.157),(1.42,.143),(1.526,.13)]],.009,'rubber',body,9)
for j in range(69):
 z=.957+.008*j;d=.15+.008*sin(17*z)-.015*(z>1.42)
 block(0,-d-.007,z,.009,.004,.004,'clip',body,r=.0006)
block(.008,-.15,1.48,.015,.012,.065,'dark','Chest',tilt=-.27)
block(.015,-.156,1.459,.013,.009,.029,'stripe','Chest')
block(0,.184,1.28,.306,.135,.406,'trim',body,.037)
block(0,.236,1.303,.286,.094,.34,'shadow',body,.032)
block(0,.272,1.273,.253,.047,.225,'shell',body,.026)
for j in range(4):
 block(0,.299,1.209+j*.041,.225,.014,.024,'webbing',body)
 for i in range(5):block(-.096+i*.048,.307,1.209+j*.041,.005,.006,.026,'trim',body)
block(0,.288,1.428,.185,.016,.045,'stripe','Chest')
for i in (-1,0,1):block(i*.024,.299,1.429,.01,.007,.03,'mark','Chest',tilt=-.34)
block(0,-.174,1.357,.254,.023,.027,'webbing','Chest')
block(.029,-.189,1.357,.055,.018,.033,'rubber','Chest')
block(.029,-.20,1.357,.026,.006,.021,'clip','Chest')
for k in [-1,1]:
 s='L' if k<0 else 'R'
 upper='Arm'+s;fore='Forearm'+s;hand='Hand'+s;thigh='Thigh'+s;shin='Shin'+s;foot='Foot'+s
 # Contoured straps, buckles and reflective fabrics
 for i in range(5):
  curve([(k*(x+(i-2)*.01),y,z) for x,y,z in [(.166,-.074,1.038),(.139,-.128,1.18),(.117,-.156,1.297),(.112,-.154,1.396),(.129,-.11,1.47),(.14,-.047,1.507),(.147,.056,1.52),(.139,.186,1.469),(.118,.219,1.365)]],.0084,'trim' if i in (0,4) else 'webbing',body)
 block(k*.119,-.159,1.289,.068,.037,.077,'rubber','Chest',tilt=-k*.115)
 block(k*.119,-.18,1.289,.047,.01,.048,'clip','Chest')
 block(k*.119,-.187,1.289,.038,.006,.025,'webbing','Chest')
 block(k*.111,-.163,1.413,.043,.012,.05,'stripe','Chest')
 block(k*.091,-.133,1.13,.127,.06,.124,'shadow',body,.017)
 block(k*.091,-.166,1.161,.129,.011,.044,'shell',body,.004)
 block(k*.091,-.168,1.123,.028,.012,.07,'webbing',body)
 block(k*.091,-.175,1.129,.021,.012,.022,'clip',body)
 block(k*.187,.042,1.026,.061,.111,.124,'pocket','Hips',.014)
 # Trousers and shin folds
 def leg(p):return blend(p[2],shin,thigh,.433,.581) if p[2]<.823 else blend(p[2],thigh,'Hips',.826,.955)
 loft([(z,k*x,y,a,b) for z,x,y,a,b in [(.119,.136,.015,.059,.067),(.166,.136,.012,.071,.073),(.205,.136,0,.079,.078),(.245,.132,.006,.068,.073),(.323,.13,.005,.078,.087),(.397,.127,.002,.076,.082),(.443,.124,-.009,.072,.071),(.497,.124,-.019,.075,.084),(.552,.122,-.017,.08,.082),(.61,.118,-.009,.088,.101),(.702,.11,0,.095,.106),(.812,.105,.006,.106,.124),(.873,.098,.008,.108,.133),(.926,.09,.007,.081,.109),(.98,.081,.01,.069,.104)]],'chino',leg,28,.882,.009,5)
 block(k*.194,.003,.697,.051,.163,.172,'pocket',thigh,.019)
 block(k*.215,.001,.736,.031,.17,.062,'chino',thigh,.01)
 block(k*.234,.002,.725,.007,.111,.021,'webbing',thigh,.002)
 for j in (-1,1):
  block(k*.241,j*.052,.724,.005,.013,.017,'clip',thigh)
 band((.426,.459),k*.124,-.009,.079,.08,'trim',shin)
 band((.572,.609),k*.119,-.013,.09,.103,'webbing',thigh)
 block(k*.125,-.092,.503,.132,.043,.181,'rubber',leg,.019)
 block(k*.125,-.114,.508,.11,.026,.146,'clip',leg,.012)
 for h in [-.045,-.02,.026,.049]:block(k*.125,-.128,.508+h,.074,.006,.007,'dark',leg,.001)
 # Hiking boots with heel caps, split tread and crossed laces
 x=k*.136
 for z,d,h,c in [(.023,.151,.04,'rubber'),(.049,.153,.026,'shoe'),(.073,.146,.047,'leather')]:
  block(x,-.045,z,.144,d*2,h,c,foot,.011)
 for i in range(8):block(x,-.176+i*.036,.012,.148,.018,.022,'dark',foot,.004)
 loft([(z,x,y,a,b) for z,y,a,b in [(.071,-.046,.071,.148),(.09,-.04,.069,.141),(.114,-.008,.067,.105),(.15,.008,.066,.083),(.198,.014,.072,.083)]],'shoe',foot,24,.78,.002,2)
 band((.162,.197),x,.013,.074,.083,'leather',foot)
 block(x,-.125,.082,.132,.136,.037,'rubber',foot,.014)
 for j in range(5):
  for d in [-1,1]:
   curve([(x+d*.038,-.137+.012*j,.111+.014*j),(x,-.137+.012*j,.121+.014*j),(x-d*.038,-.125+.012*j,.125+.014*j)],.0027,'seam',foot,5)
 # Articulated sleeves, arm bands, pockets
 def arm(p):return blend(p[2],fore,upper,1.086,1.21)
 loft([(z,k*x,y,a,b) for z,x,y,a,b in [(.912,.292,-.078,.048,.051),(.948,.291,-.066,.058,.056),(.983,.288,-.049,.071,.074),(1.056,.282,-.023,.071,.071),(1.126,.275,.01,.071,.078),(1.165,.272,.019,.074,.082),(1.216,.258,.008,.072,.079),(1.251,.25,.002,.081,.081),(1.311,.241,0,.084,.092),(1.381,.23,0,.083,.094),(1.429,.212,.002,.078,.095),(1.463,.2,.005,.069,.081),(1.475,.18,.01,.046,.05)]],'shell',arm,26,.935,.008,4)
 band((1.226,1.286),k*.251,0,.088,.094,'stripe',upper)
 band((1.23,1.24),k*.251,0,.089,.095,'reflect',upper)
 block(k*.301,.001,1.365,.039,.123,.135,'shadow',upper,.011)
 block(k*.322,.001,1.365,.011,.085,.088,'trim',upper,.004)
 for j in range(-1,2):block(k*.329,j*.017,1.367,.004,.009,.048,'stripe' if j==1 else 'mark',upper,.001)
 band((.899,.96),k*.293,-.071,.064,.067,'trim',fore)
 band((.927,.945),k*.293,-.071,.066,.069,'webbing',fore)
 if k>0:
  block(.328,-.092,.997,.053,.108,.143,'rubber',fore,.014)
  block(.349,-.099,1.003,.021,.082,.111,'clip',fore,.007)
  block(.361,-.099,1.003,.009,.071,.093,'lens',fore,.003)
  for j in range(4):block(.366,-.095,.975+j*.011,.005,.049,.003,'glint',fore)
 # Full gloves incl articulated fingertips
 x=.296*k
 loft([(z,x,y,a,b) for z,y,a,b in [(.823,-.102,.038,.048),(.852,-.098,.041,.06),(.889,-.09,.037,.051),(.929,-.075,.039,.042)]],'leather',hand,20,.81,.002,3)
 block(x+.029*k,-.099,.852,.023,.098,.051,'rubber',hand)
 for j in range(4):
  y=-.14+.025*j
  curve([(x,y,.847),(x+.009*k,y-.01,.808),(x-.003*k,y-.013,.782+j*.006),(x-.026*k,y-.018,.773+j*.006),(x-.04*k,y-.02,.789+j*.006)],.013,'leather',hand,9)
  block(x+.043*k,y,.848,.013,.018,.027,'clip',hand)
 curve([(x-.016*k,-.119,.897),(x-.03*k,-.15,.85),(x-.039*k,-.147,.818)],.019,'leather',hand,10)
# CC0 anatomical face. Buff, ear cups, helmet shell, curved snow goggles.
head=json.loads(Path(__file__).with_name('head.json').read_text());start=len(V)
for x,y,z in head['vertices']:vertex((x,y,z),'Head',(x*4,z*4))
for f in head['faces']:face([i+start for i in f],'knit')
loft([(z,0,y,a,b) for z,y,a,b in [(1.485,0,.102,.111),(1.543,0,.101,.118),(1.577,-.025,.083,.114),(1.608,-.036,.079,.109),(1.644,-.037,.077,.107),(1.658,-.032,.084,.117)]],'knit','Head',44,.93,.0034,5)
for j in (-1,1):
 curve([(0,-.147,1.652),(j*.037,-.142,1.616),(j*.064,-.112,1.587),(j*.088,-.078,1.537)],.0024,'trim','Head',6)
 curve([(j*.088,-.028,1.688),(j*.09,-.043,1.614),(j*.061,-.068,1.567),(j*.012,-.103,1.548)],.008,'trim','Head',6)
 block(j*.091,.005,1.658,.047,.093,.122,'rubber','Head',.021)
 block(j*.108,.003,1.657,.028,.077,.102,'clip','Head',.012)
 block(j*.123,.003,1.661,.006,.064,.069,'shadow','Head',.002)
 for i in (-1,0,1):block(j*.127,.004,1.658+.012*i,.004,.043,.005,'rubber','Head')
loft([(z,0,y,a,b) for z,y,a,b in [(1.689,0,.101,.125),(1.716,0,.112,.137),(1.746,.002,.107,.126),(1.772,.003,.097,.113),(1.799,.004,.075,.087),(1.813,.008,.041,.055),(1.817,.009,.022,.025)]],'trim','Head',48,.91)
band((1.703,1.72),0,0,.113,.139,'rubber','Head')
for k in [-1,1]:
 curve([(k*.045,-.12,1.73),(k*.047,-.107,1.766),(k*.042,-.073,1.79),(k*.038,.001,1.814),(k*.044,.071,1.793),(k*.052,.11,1.754),(k*.045,.123,1.709)],.004,'clip','Head')
 for j in [-1,0,1]:
  block(.109*k,.024*j,1.739,.008,.012,.022,'rubber','Head',.003)
# Visor brow seal and layered bucket trim. Sewn webbing and bartacks.
for j in range(85):
 t=j*pi*2/85
 block(.1132*cos(t),.1392*sin(t),1.709,.003,.003,.002,'seam','Head',.0005)
for k in [-1,1]:
 for j in range(16):
  t=j/15
  block(k*(.143-.008*t),-.165,1.328+.106*t,.0025,.0025,.003,'seam','Chest',.0005)
  block(k*(.091-.008*t),-.162,1.328+.106*t,.0025,.0025,.003,'seam','Chest',.0005)
 for h in range(4):
  curve([(k*.008,-.146,1.634-.012*h),(k*.042,-.14,1.614-.012*h),(k*.067,-.108,1.596-.012*h)],.0016,'rubber','Head',5)
 for j in range(9):
  block(k*(.028+.013*j),-.165,1.18,.005,.003,.0025,'seam','Spine',.0006)
for j in range(7):
 block(0,-.153,1.637-j*.009,.023+.004*j,.006,.005,'trim','Head',.001)
block(0,.13,1.727,.075,.016,.034,'stripe','Head')
for j in [-1,0,1]:block(.017*j,.139,1.729,.009,.005,.023,'mark','Head',.002,tilt=-.3)
def visor(t,u,d):
 a=t*1.32
 x=(.1+d)*sin(a)
 z=1.675+u*(.034-.011*exp(-t*t/.012) if u<0 else .033)+.005*t*t
 return (x,-.036-(.117+d)*cos(a)+.006*u*u,z)
prev=None
for i in range(43):
 t=i/21-1
 ring=[vertex(visor(t,j/6,0),'Head',(t,j/6)) for j in range(-6,7)]
 if prev:
  for j in range(12):face((prev[j],ring[j],ring[j+1],prev[j+1]),'lens')
 prev=ring
for k in [-1,1]:
 curve([visor(i/24,k,0) for i in range(-24,25)],.006,'rubber','Head')
 curve([visor(k,j/6,0) for j in range(-6,7)],.006,'trim','Head')
curve([(-.115,-.025,1.645),(-.099,-.077,1.623),(-.073,-.138,1.607),(-.041,-.157,1.605)],.003,'clip','Head')
block(-.046,-.157,1.604,.036,.016,.014,'rubber','Head')
# Single skinned surface with a small set of shared fabric and hard-surface finishes.
mesh=bpy.data.meshes.new('Courier');mesh.from_pydata(V,[],F);mesh.update()
ob=bpy.data.objects.new('WinterRunner',mesh);bpy.context.collection.objects.link(ob)
for k,h in pal.items():
 m=bpy.data.materials.new(k);m.use_nodes=True
 node=m.node_tree.nodes.get('Principled BSDF')
 rgb=tuple((int(h[i:i+2],16)/255.)**2.2 for i in (0,2,4))+(1.,)
 node.inputs['Base Color'].default_value=rgb;m.diffuse_color=rgb
 node.inputs['Roughness'].default_value=.11 if k=='lens' else .41 if k in ['clip','brass','rubber','glint'] else .72
 node.inputs['Metallic'].default_value=.67 if k in ['clip','lens','brass'] else 0
 mesh.materials.append(m)
mat_names=list(pal)
uv=mesh.uv_layers.new()
for i,p in enumerate(mesh.polygons):
 p.material_index=mat_names.index(C[i]);p.use_smooth=(len(F[i])<=4)
 for li in p.loop_indices:uv.data[li].uv=UV[mesh.loops[li].vertex_index]
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
for f in bm.faces:
 if mat_names[f.material_index]=='lens' and f.normal.y>0:f.normal_flip()
bm.to_mesh(mesh);bm.free()
for key in bones:ob.vertex_groups.new(name=key)
for i,ws in enumerate(W):
 for k,v in ws.items():
  if v>0.:ob.vertex_groups[k].add([i],v,'REPLACE')
rig=bpy.data.armatures.new('RunnerRig')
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
 z=-.016+.003*b if idle else (-.023-.037*cos(2*t) if run else -.032-.018*cos(2*t))
 state={'Hips':(0,1.4*a,-5.7*a*S,.012*a,0,z),'Spine':(3+S*6,0,5*a*S),'Chest':(1.21*b+2*S,1.15*a,6*a*S),'Head':(-3-6*S,0,-4*a+2*b)}
 for i in [-1,1]:
  s='L' if i<0 else 'R';k=i*a
  f=max(0.,-i*b)
  if idle:thigh=-7+2*k;knee=11;arm=-5+3*k;elbow=-21+4*a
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
bpy.ops.export_scene.gltf(filepath=str(root/'Client/art/Courier.glb'),export_format='GLB',export_animation_mode='ACTIONS',export_frame_range=False,export_yup=True)
bpy.ops.export_scene.fbx(filepath=str(root/'UE/Import/Characters/Courier.fbx'),add_leaf_bones=False,bake_anim=True,bake_anim_simplify_factor=0.0,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,axis_forward='-Y',axis_up='Z')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'World/Courier.blend'),compress=True)
print('Runner',len(mesh.vertices),sum(len(p.vertices)-2 for p in mesh.polygons),'triangles',len(bones),'bones')
