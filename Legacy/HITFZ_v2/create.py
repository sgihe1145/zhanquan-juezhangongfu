# Harbin school, stylized exterior study. Run: blender --background --factory-startup --python create.py
import bpy, os, math, random, json, sys
from math import cos, sin, pi, sqrt, radians, atan2, tan
from mathutils import Vector, Matrix
from collections import defaultdict
from pathlib import Path
OUT=Path(os.getenv('SCHOOL_OUT',Path(__file__).resolve().parent))
OUT.mkdir(parents=True,exist_ok=True)
rng=random.Random(326)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1.0
# Materials use sRGB codes. Geometry uses metres and Z up.
colors=dict(
 ochre='ce8945',sunny='df9e51',amber='e8aa5a',darkgold='a86636',buff='efc488',perf='925329',
 cream='fff5df',chalk='fdfbf1',ivory='eee4cb',base='655f61',limestone='b2a595',slate='686b73',
 glass='233c4d',glint='486477',deep='182f3d',smoke='334854',wood='693e2a',lintel='254b4a',
 tile='6988a4',tlight='84a1b7',tdark='526e89',seam='97b5ca',turq='276471',cap='285568',
 red='ba3b37',flag='dc3c2d',yellow='ffcd50',road='606775',pave='878a8c',walk='a5a4a2',lines='f7eee0',
 green='128878',edge='116961',court='20a38b',key='b42c40',outer='a93441',track='933843',track2='b64c4c',
 stripe='f6dabd',blue='357abe',board='f4f4df',steel='547771',mint='79c4b0',grass='82955e',grass2='728b61',
 bronze='493d3b',bark='685040',twig='806352',bark2='52433b',seat='b1613b',navy='2b507d',skyroof='3789c6',
 sand='c8bda5',paper='eae2ce',plinth='495668',soil='796550',terra='bb6646',ice='cadae2',black='242d34',
 clay='aa674e',lime='d6aa57',white='ffffff',peach='d99162',burgundy='7e3933',pine='487464',spruce='396258')
mats={}
def rgb(s):
 def lin(x): return x/12.92 if x<.04045 else ((x+.055)/1.055)**2.4
 return tuple(lin(int(s[i:i+2],16)/255) for i in (0,2,4))
for name,col in colors.items():
 mat=bpy.data.materials.new(name.title())
 mat.use_nodes=True
 p=mat.node_tree.nodes.get('Principled BSDF')
 val=(*rgb(col),1)
 p.inputs['Base Color'].default_value=val;mat.diffuse_color=val
 p.inputs['Roughness'].default_value=.32 if name in ('glass','glint','deep','smoke','turq') else .76
 mat.use_backface_culling=True
 mats[name]=mat
meshes={}; categories={}; cat=''; name=''
offset=(0,0,0)
def group(a,b):
 global cat,name
 cat=a;name=b
 categories[name]=cat
 if name not in meshes:meshes[name]=[[],[],[]]
def poly(vs,faces,m):
 v,f,c=meshes[name];b=len(v)
 v.extend(vs);f.extend([tuple(i+b for i in face) for face in faces]);c.extend([m]*len(faces) if type(m)==str else m)
quad=[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
colliders=[]
def box(x,y,z,w,d,h,m,a=0,hit=False):
 # Center x,y; z is bottom
 ca=cos(a)*.5;sa=sin(a)*.5
 vs=[(x+sx*w*ca-sy*d*sa,y+sy*d*ca+sx*w*sa,z+sz*h) for sz in [0,1] for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))]
 poly(vs,quad,m)
 if hit: colliders.append([name,x,y,z,w,d,h,a])
def rect(x0,y0,x1,y1,z,h,m,hit=False):
 assert x1>x0 and y1>y0,(x0,y0,x1,y1)
 box((x0+x1)/2,(y0+y1)/2,z,x1-x0,y1-y0,h,m,hit=hit)
def plane(x,y,z,w,d,m,a=0):
 ca=cos(a)*.5;sa=sin(a)*.5
 poly([(x+sx*w*ca-sy*d*sa,y+sy*d*ca+sx*w*sa,z) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))],[(0,1,2,3)],m)
def line(x1,y1,x2,y2,z,w,m):
 dx=x2-x1; dy=y2-y1
 plane((x1+x2)*.5,(y1+y2)*.5,z,math.hypot(dx,dy)+w*.1,w,m,atan2(dy,dx))
def arc(x,y,r,z,w,m,start=0,end=2*pi,n=48):
 vs=[];faces=[]
 for j in range(n+1):
  a=start+(end-start)*j/n
  for rr in (r+w/2,r-w/2):vs.append((x+rr*cos(a),y+rr*sin(a),z))
  if j:faces.append((j*2-2,j*2,j*2+1,j*2-1))
 poly(vs,faces,m)
def pipe(start,end,r,m,n=8,r2=None,closed=True):
 if r2==None:r2=r
 a=Vector(start);b=Vector(end);vec=(b-a).normalized()
 u=vec.cross(Vector((0,0,1)) if abs(vec.z)<.95 else Vector((0,1,0))).normalized();v=vec.cross(u)
 ring=[cos(2*pi*i/n)*u+sin(2*pi*i/n)*v for i in range(n)]
 vs=[tuple(a+r*i) for i in ring]+[tuple(b+r2*i) for i in ring]
 fs=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
 if closed:fs.extend([tuple(reversed(range(n))),tuple(range(n,2*n))])
 poly(vs,fs,m)
def cyl(x,y,z,r,h,m,n=10,r2=None):
 pipe((x,y,z),(x,y,z+h),r,m,n,r2)
def beam(x1,y1,x2,y2,z,w,h,m,hit=False):
 box((x1+x2)*.5,(y1+y2)*.5,z,math.hypot(x2-x1,y2-y1),w,h,m,atan2(y2-y1,x2-x1),hit)
def row(lo,hi,n):
 return [lo+(hi-lo)*j/(n-1) for j in range(n)] if n>1 else [(hi+lo)*.5]
def hip(x,y,w,d,z,h,material='tile',rib=True):
 if d>w: w,d=d,w; rot=True
 else: rot=False
 def pos(u,v,a): return (x-v,y+u,z+a) if rot else (x+u,y+v,z+a)
 W=w*.5;D=d*.5;L=max(.05,W-D*.83)
 poly([pos(u,v,a) for u,v,a in ((-W,-D,0),(W,-D,0),(W,D,0),(-W,D,0),(-L,0,h),(L,0,h))],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)],material)
 pipe(pos(-L,0,h),pos(L,0,h),.092,'seam',6)
 for i in [-1,1]:
  for j in [-1,1]:
   pipe(pos(i*W,j*D,.01),pos(i*L,0,h+.01),.071,'seam',6)
 if rib:
  for u in row(-W+.14,W-.14,math.ceil(w/.61)):
   k=max(.01,min(1,(W-abs(u))/(W-L)))
   for j in [-1,1]:
    pipe(pos(u,D*j,0),pos(u,D*j*(1-k),h*k),.025,'tlight',4,closed=False)
# Walls and trim. Frame's positive local Y always points out from the wall.
class Face:
 def __init__(s,x,y,a):
  s.x=x;s.y=y;s.a=a;s.C=cos(a);s.S=sin(a)
 def pt(s,u,v,z):return (s.x+u*s.C-v*s.S,s.y+u*s.S+v*s.C,z)
 def b(s,u,v,z,w,d,h,m,hit=False):box(*s.pt(u,v,z),w,d,h,m,s.a,hit)
 def ped(s,u,z,w,h,m):
  vs=[s.pt(u+i,v,z+k) for v in [.1,.52] for i,k in ((-w/2,0),(w/2,0),(0,h))]
  poly(vs,[(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)],m)
  for k in (-1,1):
   pipe(s.pt(u+k*w*.52,.51,z),s.pt(u,.51,z+h),.1,'cream',5)
  s.b(u,.35,z-.13,w+.32,.51,.16,'cream')
 def steps(s,u,w,n=4,cover=1.2):
  for j in range(n):
   d=(n-j)*.31+cover
   s.b(u,d/2,.01+.153*j,w-j*.11,d,.157,'limestone',True)
   s.b(u,d,.124+.153*j,w-j*.11,.06,.049,'ivory')
 def window(s,u,z,w,h,detail=True,bars=2,frame='chalk'):
  s.b(u,.046,z,w+.31,.148,h+.29,frame)
  s.b(u,.132,z+.12,w+.048,.071,h+.055,'darkgold')
  s.b(u,.181,z+.15,w,.049,h,rng.choice(['glass','glass','smoke','deep']))
  if detail:
   s.b(u,.213,z+h*.79,w,.047,.06,'black')
   s.b(u,.21,z+h*.79+.035,w-.06,.012,h*.21+.07,'glint')
   for j in range(1,bars):
    s.b(u-w/2+w*j/bars,.224,z+.14,.053,.048,h,'black')
   s.b(u,.14,z-.025,w+.45,.31,.096,'ivory')
 def entrance(s,u,style):
  if style=='plain':
   s.steps(u,2.85,3,.44)
   s.b(u,.13,.45,2.1,.27,2.65,'cream')
   s.b(u,.285,.47,1.84,.08,2.52,'deep')
   s.b(u,.34,.47,.06,.055,2.48,'bronze')
   for i in [-1,1]:s.b(u+i*.44,.339,1.07,.71,.04,1.61,'smoke')
   return
  paired=style=='twin';W=8.1 if paired else 6.4
  s.steps(u,W+1,4,2.45)
  for v in ([-1.66,1.66] if paired else [0]):
   s.b(u+v,.52,.62,3.16,1.12,3.09,'buff')
   s.b(u+v,1.105,.62,2.47,.12,2.87,'wood')
   for a in [-.58,.58]:
    s.b(u+v+a,1.18,1.27,.92,.053,1.88,'deep')
    s.b(u+v+a*.32,1.23,1.48,.055,.05,.55,'yellow')
  for j in ([-1,0,1] if paired else [-1,1]):
   for t in [-1,1]:
    pos=u+j*(W*.5-.64)+t*.24
    s.b(pos,.71,.62,.43,1.5,3.1,'cream')
    s.b(pos,.74,.62,.48,1.6,.31,'ivory')
    s.b(pos,.75,3.33,.48,1.62,.34,'ivory')
  s.b(u,1,3.6,W,2.12,.33,'ivory')
  s.b(u,1,3.94,W+.22,2.2,.48,'burgundy' if paired else 'tdark')
  s.b(u,1,4.42,W+.34,2.35,.14,'lintel')
  if style!='twin':s.ped(u,9.37,4.5,.88,'buff')
 def bays(s,L,N,h=11.4,entry=-1,kind='plain',detail=True,pair=False,skip=()):
  step=L/N;sc=h/11.4
  for j in range(N):
   if j in skip:continue
   u=step*(j+.5)-L/2;w=min(step*(.61 if pair else .55),2.56)
   if j!=0 and j-1 not in skip:
    s.b(u-step*.5,.047,.44,step*.235,.136,8.42*sc,'cream')
   for level in (0,1):
    base=(1.06+4.38*level)*sc
    if level==0 and entry==j:
     s.entrance(u,kind);continue
    if pair:
     for k in [-1,1]:s.window(u+k*.252*w,base,w*.41,2.87*sc,detail,1)
    else:s.window(u,base,w,2.89*sc,detail)
   s.b(u,.071,8.81*sc,w+.38,.18,.65*sc,'chalk')
   if detail and j!=entry:
    s.b(u,.042,4.46*sc,w+.27,.125,.71*sc,'ivory')
    s.b(u,.126,4.67*sc,.36*w,.15,.72*sc,'sunny')
    for k in row(-w/2,w/2,5):s.b(u+k,.085,5.215*sc,.14,.16,.148,'chalk')
  if detail:
   for k in range(1,N):
    if k%4==0 and k not in skip and k-1 not in skip:
     u=step*k-L/2
     pipe(s.pt(u,.24,.43),s.pt(u,.24,h-.84),.088,'base',6)
     s.b(u,.21,h-1.46,.38,.4,.29,'limestone')
 def crown(s,L,h):
  n=round(L/.39)
  for i in range(n):s.b(-L/2+(i+.5)*L/n,.065,h-.51,.12,.155,.24,'ivory')
  for k in row(-L/2,L/2,max(3,round(L/10)+1))[1:-1]:
   s.b(k,.02,h-.68,.45,.49,.84,'sunny')
   s.b(k,.03,h+.13,.58,.56,.12,'buff')
def shell(x0,y0,x1,y1,h=11.4,m='ochre',style='classic',side=True,rh=1.19):
 x=(x0+x1)/2;y=(y0+y1)/2;w=x1-x0;d=y1-y0
 rect(x0,y0,x1,y1,.015,h-.035,m,True)
 box(x,y,.041,w+.38,d+.38,.27,'base')
 box(x,y,.31,w+.27,d+.27,.16,'limestone')
 walls=[Face(x,y0,pi),Face(x,y1,0),Face(x0,y,pi/2),Face(x1,y,-pi/2)]
 if style=='classic':
  for zz,b,hh,col in [(-1.34,.34,.2,'darkgold'),(-1.17,.53,.21,'lintel'),(-.97,.38,.10,'turq'),(-.84,.23,.12,'amber'),(-.175,.33,.165,'buff')]:
   box(x,y,h+zz,w+b,d+b,hh,col)
  for i in range(4):
   if i<2 and w>d or i>=2 and w<d:walls[i].crown(w if i<2 else d,h)
  for X in [x0+.17,x1-.17]:
   for Y in [y0+.17,y1-.17]:
    box(X,Y,.32,.59,.59,h-.02,'sunny')
    box(X,Y,h+.27,.71,.71,.19,'ivory')
    box(X,Y,h+.46,.54,.54,.29,'chalk')
    box(X,Y,h+.74,.75,.75,.14,'cream')
    hip(X,Y,.76,.76,h+.88,.3,'ivory',False)
  hip(x,y,w-.1,d-.1,h,rh)
  if side:
   for t in row(-.32,.32,round(max(w,d)/13)+1):
    X=x+(w*t if w>d else .62);Y=y+(d*t if w<d else .65)
    box(X,Y,h+.04,.56,.59,1.54,'buff')
    box(X,Y,h+1.55,.7,.69,.13,'cream')
    box(X,Y,h+1.68,.65,.64,.27,'bronze')
    box(X,Y,h+1.95,.87,.85,.12,'base')
 else:
  box(x,y,h-.56,w+.32,d+.32,.29,'ivory')
  box(x,y,h-.28,w+.47,d+.47,.16,'buff')
  box(x,y,h-.1,w+.1,d+.1,.13,'limestone')
  if style=='pitched':hip(x,y,w+.54,d+.54,h+.03,rh,'tile')
 return walls
# Ground, model edge and forecourts.
group('01 Site','Foundation')
box(-6.5,44,-2.06,127,232,1.53,'plinth')
box(-6.5,44,-.56,127,232,.56,'road',hit=True)
box(-6.5,44,-.4,127.08,232.08,.13,'limestone')
group('01 Site','Paving')
for X in [-67.6,54.7]:plane(X,44,.008,4.55,231.9,'walk')
for Y in [-69.4,157.4]:plane(-6.5,Y,.009,118,4.9,'walk')
plane(-30,-53,.014,59,27,'edge')
plane(-31,-54,.021,34,19,'court')
plane(-33,-59,.029,27,13,'blue')
for x in [-44,-22]:plane(x,-59,.034,5,5,'key')
plane(-5.2,-1,.012,82.2,69.4,'edge')
plane(-5.1,.5,.016,81.6,64.99,'green')
plane(18.7,34.1,.015,29.8,25,'green')
plane(19,27.7,.021,14.4,4.9,'key')
plane(19,27.7,.024,1.1,5.12,'green')
for x in [7,31]:line(x,22,x,36,.032,.07,'stripe')
line(7,22,31,22,.032,.07,'stripe')
# Main teaching wings.
group('02 Teaching buildings','Cupola wing')
a,b,c,d=shell(-41,33,4,44)
a.bays(45,15,entry=3,skip=[0,1,2]); b.bays(45,15,entry=11,kind='twin',skip=[14])
d.bays(11,3)
for i in range(4):box(-3.01+1.94*i,32.93,.55,1.25,.19,8.3,'chalk')
for i in range(22):
 for j in range(4):box(-3.69+i*.339,32.91,9.17+j*.26,.119,.1,.125,'perf')
box(-.41,33.03,9.76,8.76,.54,1.8,'ochre')
# Gabled end of the lantern wing, sloping down to the corner.
poly([(u,y,z) for y in (32.74,33.29) for u,z in ((-7.18,11.42),(3.82,11.42),(3.82,11.81),(-1.36,13.47),(-7.18,13.47))],[(0,1,2,3,4),(9,8,7,6,5),(4,3,8,9),(3,2,7,8),(2,1,6,7),(0,4,9,5)],'ochre')
pipe((-7.18,32.77,13.44),(-1.36,32.77,13.44),.128,'buff',6)
pipe((-1.36,32.77,13.44),(3.82,32.77,11.81),.128,'buff',6)
for xx in [-7.15,3.72]:
 box(xx,33.06,9.35,.5,.88,2.82,'sunny')
 box(xx,33.06,12.13,.68,.91,.28,'chalk')
 hip(xx,33.06,.81,.95,12.4,.45,'cream',False)
for xx in [-30.4,-18.1,-6.9]:
 for y0,y1,z0,z1 in [(33.3,38.5,11.45,12.64),(38.5,43.7,12.64,11.45)]:
  pipe((xx,y0,z0),(xx,y1,z1),.14,'buff',6)
box(-5.8,32.94,10.6,2.68,.54,1.82,'sunny')
box(-5.8,32.6,11.06,1.75,.13,1.31,'chalk')
box(-5.8,32.51,11.17,1.49,.09,1.04,'glass')
# Raised octagonal lantern flanked by ridge finials.
group('02 Teaching buildings','Teal lantern')
tx,ty=-1.75,39.1
box(tx,ty,11.47,4.82,4.77,1.38,'sunny')
box(tx,ty,12.84,4.99,4.96,.27,'buff')
cyl(tx,ty,13.1,1.97,2.43,'amber',8)
for j in range(8):
 t=pi/8+j*pi/4
 s=Face(tx+1.79*cos(t),ty+1.79*sin(t),t-pi/2)
 s.b(0,.03,13.39,.83,.14,1.91,'darkgold')
 s.b(0,.12,13.48,.62,.1,1.77,'deep')
 s.b(0,.18,13.49,.048,.05,1.74,'base')
cyl(tx,ty,15.46,2.21,.18,'buff',16)
cyl(tx,ty,15.64,2.28,.15,'lintel',24)
for j in range(8):
 t=j*pi/16;u=(j+1)*pi/16
 cyl(tx,ty,15.79+1.65*sin(t),2.02*cos(t),1.65*(sin(u)-sin(t)),'cap' if j<2 else 'turq',24,max(.04,2.02*cos(u)))
cyl(tx,ty,17.43,.16,.22,'buff')
group('02 Teaching buildings','North connector')
a,b,c,d=shell(-3.5,44,9.9,52,10.8,'darkgold','pitched',rh=1.38)
for v in (c,d):
 for k in [-2.5,0,2.5]:
  for j in range(3):v.window(k,1.21+2.89*j+(k==0)*1.04,1.12,.92,False)
group('02 Teaching buildings','North hall')
a,b,c,d=shell(-.4,52,13.3,91.6,11.35,'ochre')
c.bays(39.6,9,entry=4,kind='hall',pair=True)
d.bays(39.6,10,detail=False,skip=[3,4,5,6],pair=True)
a.bays(13.7,5,detail=True,skip=[1,2,3,4]);b.bays(13.7,4,pair=True)
c.b(0,.11,10.19,9.66,.76,1.83,'sunny')
c.b(0,.14,11.95,9.99,.89,.17,'buff')
for j in row(-4.17,4.17,17):
 c.b(j,.51,10.88,.3,.07,.31,'perf')
for j in [-4.7,4.7]:
 c.b(j,.14,.38,.59,.58,11.84,'sunny')
 c.b(j,.14,12.17,.77,.74,.27,'chalk')
group('02 Teaching buildings','East return')
a,b,c,d=shell(13.3,65,34,78.8)
a.bays(20.7,6,detail=False);b.bays(20.7,6,entry=2);d.bays(13.8,4,detail=False)
group('02 Teaching buildings','South wing')
a,b,c,d=shell(-41,-42,4,-30.6,11.35)
b.bays(45,15,entry=12,skip=[13,14]);a.bays(45,15,entry=7,kind='twin')
for j in [-1.1,1.1,3.1]:box(j,-30.54,.52,1.33,.17,8.1,'cream')
d.bays(11.4,3,detail=False)
group('02 Teaching buildings','South return')
a,b,c,d=shell(-.4,-67,13.3,-42,11.36)
c.bays(25,7,entry=3,kind='hall',pair=True);d.bays(25,7,detail=False,pair=True);a.bays(13.7,4)
group('02 Teaching buildings','South connector')
a,b,c,d=shell(4,-42,11,-34,5.95,'sunny','flat')
b.window(0,1,2,2.5)
for sg,nm in ((1,'Civic facade'),(-1,'South frontage')):
 group('02 Teaching buildings',nm)
 y0,y1=(8,53) if sg==1 else (-53,-8)
 a,b,c,d=shell(-55,y0,-41,y1,11.42)
 c.bays(45,15,entry=7,kind='hall')
 d.bays(45,12,detail=True,skip=([2,3,4,5] if sg==1 else [6,7,8,9]))
 (b if sg==1 else a).bays(14,4,detail=True)
 (a if sg==1 else b).bays(14,4,detail=False)
 for k in [-10.7,10.7]:
  c.ped(k,9.4,4,.78,'buff')
  for j in [-1,1]:c.b(k+1.85*j,.19,.63,.33,.45,8.74,'cream')
group('02 Teaching buildings','Gallery')
a,b,c,d=shell(-52,-8,-41,8,4.96,'sunny','flat')
for v in [c,d]:
 v.entrance(0,'plain')
 for i in [-5.7,-3.3,3.3,5.7]:v.window(i,1.05,1.66,2.29)
# Track and a geometric wordmark read from the drone footage.
group('03 Athletics','Six lane oval')
R=16.4;L=9.2;lane=1.15;R2=R+6*lane
for k in [-1,1]:
 st=-pi/2 if k==1 else pi/2
 arc(k*L,0,R+lane*3,.042,lane*6,'track',st,st+pi,68)
 plane(.3,k*(R+lane*3),.039,65.6,lane*6,'track')
for j in range(7):
 r=R+j*lane
 for k in [-1,1]:
  st=-pi/2 if k==1 else pi/2
  arc(k*L,0,r,.058,.071,'stripe',st,st+pi,68)
  line(-32.48,k*r,33.12,k*r,.055,.071,'stripe')
for j in (-1,1):
 for x in (-32,-9.2,9.2,32.6):
  line(x,j*R,x,j*R2,.057,.095,'lines')
 for i in range(6):
  x=-32+.5;y=j*(R+lane*(i+.5))
  for n in ['bc','abged','abgcd','fgbc','afgcd','afgecd'][i]:
   p,q,a,b=dict(a=(-1,2,1,2),b=(1,2,1,0),c=(1,0,1,-2),d=(1,-2,-1,-2),e=(-1,-2,-1,0),f=(-1,0,-1,2),g=(-1,0,1,0))[n]
   line(x+.143*p,y+.144*q,x+.143*a,y+.144*b,.061,.067,'lines')
for j in [-1,1]:
 line(-L-10,j*11.7,L+10,j*11.7,.04,.064,'stripe')
 line(j*(L+10),-11.7,j*(L+10),11.7,.04,.064,'stripe')
 arc(j*19.2,0,4.6,.043,.07,'stripe',pi*.5 if j==1 else -pi*.5,1.5*pi if j==1 else .5*pi,32)
line(0,-11.7,0,11.7,.042,.07,'stripe')
arc(0,0,3.55,.044,.067,'stripe')
group('03 Athletics','Infield letters HITFZ')
for i,letter in enumerate('HITFZ'):
 strokes={'H':[(0,0,0,4),(2.4,0,2.4,4),(0,2,2.4,2)],'I':[(.65,0,1.75,0),(1.2,0,1.2,4),(.65,4,1.75,4)],'T':[(0,4,2.4,4),(1.2,0,1.2,4)],'F':[(0,0,0,4),(0,4,2.4,4),(0,2.1,1.9,2.1)],'Z':[(0,4,2.4,4),(2.4,4,0,0),(0,0,2.4,0)]}[letter]
 for nr,(x,y,u,v) in enumerate(strokes):
  a=atan2(v-y,u-x)
  plane(-9.2+i*4+(x+u)/2,(y+v)/2-2,.052+nr*.003,.55+math.hypot(u-x,v-y),.76,'key',a)
group('03 Athletics','Jump strip and table tennis')
plane(-23,27.56,.057,27.1,2.65,'track')
for y in [26.25,27.56,28.87]:line(-36.5,y,-9.55,y,.066,.09,'stripe')
plane(-36.5,27.6,.064,4.2,2.98,'navy')
plane(-37.8,0,.052,6.21,47.2,'outer')
plane(-39.4,0,.065,3.16,47.2,'track')
for j in range(6):line(-40.9+.56*j,-23.5,-40.9+.56*j,23.5,.07,.05,'stripe')
def table(x,y,a=0):
 s=Face(x,y,a)
 s.b(0,0,.77,2.74,1.525,.1,'navy',True)
 s.b(0,0,.87,2.71,1.49,.022,'blue')
 s.b(0,0,.89,2.7,.032,.005,'chalk')
 s.b(0,0,.89,.036,1.73,.154,'cream')
 for i in [-1,1]:
  s.b(i*1.29,0,.886,.028,1.48,.013,'chalk')
  s.b(i*.9,0,.083,.098,1.28,.69,'steel')
  s.b(i*.9,0,.055,.36,1.38,.06,'lintel')
for y in [-21,-17.7,-14.4,-6.6,-3.3,.1,7.8,11.1,14.4,20.1]:table(-36.28,y)
table(3,-14.5)
for p in [(-39.5,18),(-39.5,-19)]:
 for j in range(4):cyl(p[0]+(j%2)*.94,p[1]+(j//2)*.94,.02,.055,1.54,'steel',6)
 for j in range(2):pipe((p[0]+j*.94,p[1],1.56),(p[0]+j*.94,p[1]+.94,1.56),.053,'steel')
def flag(x,y,H):
 box(x,y,.025,4.85,3.93,.23,'slate',hit=True)
 box(x,y,.255,4.59,3.72,.23,'limestone',hit=True)
 box(x,y,.485,4.24,3.4,.17,'walk',hit=True)
 cyl(x,y,.65,.18,.61,'steel')
 cyl(x,y,1.25,.072,H-1.25,'ice',10,.05)
 cyl(x,y,H,.095,.12,'yellow')
 vs=[];fs=[]
 for j in range(10):
  t=j/9;X=x-t*2.76;Y=y+sin(t*8)*.26
  z=H-.3-.48*t*t+.1*sin(t*9)
  vs.extend([(X,Y,z),(X,Y,z-1.69+.07*sin(9*t))])
  if j:
   v=j*2;fs.append((v-2,v-1,v+1,v))
 poly(vs,fs,'flag')
 poly([(a,b+.008,c) for a,b,c in vs],[tuple(reversed(face)) for face in fs],'flag')
group('03 Athletics','Flag terraces')
flag(-9,30.81,11.45)
flag(1.45,97.4,11.2)
for x in [-.07,2.97]:cyl(x,97.4,.65,.07,9.7,'ice')
def hoop(x,y,sign):
 # The post is just behind the baseline.
 s=Face(x,y,0 if sign>0 else pi)
 s.b(-1.02,0,.05,.51,.6,.16,'steel',True)
 s.b(-1,0,.21,.18,.18,3.49,'mint',True)
 s.b(0,0,3.42,2.27,.14,.14,'mint')
 s.b(1.18,0,2.95,.09,1.8,1.05,'ice')
 for j in [-.84,.84]:
  s.b(1.24,j,2.95,.05,.07,1.07,'cream')
  pipe(s.pt(-1,0,2.13),s.pt(.97,j*.46,3.44),.06,'mint',6)
  pipe(s.pt(-1,0,3.68),s.pt(1.14,j*.76,3.84),.045,'mint',6)
 for j in [-.285,.285]:s.b(1.236,j,3.1,.043,.042,.49,'red')
 for z in [3.1,3.56]:s.b(1.243,0,z,.04,.62,.041,'red')
 s.b(1.31,0,3.083,.26,.14,.056,'red')
 xx,yy,_=s.pt(1.63,0,3.1)
 for j in range(12):
  a=j*pi/6;b=(j+1)*pi/6
  pipe((xx+.233*cos(a),yy+.233*sin(a),3.1),(xx+.233*cos(b),yy+.233*sin(b),3.1),.023,'red',5,closed=False)
  pipe((xx+.23*cos(a),yy+.23*sin(a),3.08),(xx+.152*cos(b),yy+.152*sin(b),2.735),.011,'ivory',4,closed=False)
group('03 Athletics','Practice goals')
hoop(19.9,27.7,-1);hoop(18.1,27.7,1)
group('03 Athletics','Three courts')
def court(x,y):
 plane(x,y,.042,28,15,'court')
 for i in [-1,1]:
  line(x-14,y+i*7.5,x+14,y+i*7.5,.061,.077,'lines')
  line(x+i*14,y-7.5,x+i*14,y+7.5,.061,.077,'lines')
  plane(x+11.1*i,y,.049,5.8,4.9,'key')
  line(x+i*8.2,y-2.45,x+i*8.2,y+2.45,.061,.07,'lines')
  for j in [-1,1]:
   line(x+i*8.2,y+j*2.45,x+i*14,y+j*2.45,.061,.07,'lines')
   line(x+i*11.03,y+j*6.6,x+i*14,y+j*6.6,.061,.07,'lines')
  st=pi if i==1 else 0
  arc(x+i*8.2,y,1.8,.062,.069,'lines',st-pi/2,st+pi/2,20)
  arc(x+i*12.42,y,1.26,.062,.067,'stripe',st-pi/2,st+pi/2,20)
  arc(x+i*12.42,y,6.75,.063,.072,'lines',st-1.36,st+1.36,42)
  hoop(x+14*i,y,-i)
 line(x,y-7.5,x,y+7.5,.06,.078,'lines')
 arc(x,y,1.8,.062,.07,'lines')
# Extend the unmarked rubber surface into the space vacated by the hall.
# Keep this paving in the ground mesh so the Three courts bounds remain 40 x 64.
group('01 Site','Paving')
plane(13.7,121.5,.033,32,39,'green')
group('03 Athletics','Three courts')
court_center=(-22.30,109.0)
plane(*court_center,.035,40,64,'outer')
for delta in (-20.5,0,20.5):court(court_center[0],court_center[1]+delta)
# Lower outbuildings. Use simpler massing along the edge of the shot.
group('04 Ancillary buildings','Activity hall')
a,b,c,d=shell(36,-26,49.6,45,7.22,'peach','flat')
for v in [a,b]:v.bays(13.6,4,7.22,detail=False)
d.bays(71,21,7.22,detail=False)
for u in [-32,-28,-24,-20,-16,-12,-8,-4,0,4,8,12,16,20,24,28,32]:
 if u in [-12,-8,-4]:c.window(u,.85,1.93,5.3,True,3)
 elif u in [-16,8,28]:c.entrance(u,'plain')
 elif u not in (-24,-20,12):
  for z in (1,4.24):c.window(u,z,2.04,1.54,False)
for t in [-12,-8,-4,0,4]:c.ped(t,6.76,3.43,.62,'peach')
for j in [12,20,28,32]:c.b(j,.13,.21,.39,.59,6.88,'cream')
for j in [-17,-2,15,29]:box(44,9+j,7.24,1.56,1.3,1.02,'buff')
a,b,c,d=shell(33.5,11.1,36,16.1,8.22,'peach','pitched',rh=1.41)
c.entrance(0,'plain')
c.window(0,4.1,2.68,2.21,True,3)
c.ped(0,7.29,4.4,1.38,'ivory')
group('04 Ancillary buildings','Clock pavilion')
a,b,c,d=shell(31.45,-10.8,36,-5.6,9.55,'peach','flat')
for s in [a,c,b]:
 for k in [-1.38,0,1.38]:
  for z in (1,4.13):s.window(k,z,.54,1.98,False)
 s.b(0,.09,6.95,4.52,.23,2.06,'ivory')
pipe((31.41,-8.2,8),(31.17,-8.2,8),.992,'buff',24)
pipe((31.15,-8.2,8),(31.08,-8.2,8),.83,'chalk',24)
for j in range(12):
 t=j*pi/6;box(31.055,-8.2+.716*cos(t),7.961+.716*sin(t),.052,.061,.079,'darkgold')
for y,z in [(-8.5,8.4),(-7.61,8.17)]:pipe((31.027,-8.2,8),(31.027,y,z),.04,'bronze',5)
for x in [31.72,35.72]:
 for y in [-10.45,-5.95]:
  box(x,y,9.5,.62,.62,1.21,'amber')
  box(x,y,10.67,.76,.76,.17,'buff')
  hip(x,y,.72,.72,10.84,.46,'buff',False)
group('04 Ancillary buildings','Gymnasium')
a,b,c,d=shell(11,-45.9,49.6,-31.3,7.33,'sunny','pitched',rh=3.22)
for v in (a,b):
 for u in row(-17.6,17.6,11):
  if abs(u)<1:v.entrance(u,'plain')
  else:
   v.window(u,1.04,1.15,1.91,False)
   v.window(u,4.26,1.22,1.89,False)
d.bays(14.6,5,7.33,detail=False)
group('04 Ancillary buildings','Blue roof hall')
# Place both rear corners of the blue hall parallel to the outside boundary.
w,d=15.0,54.0
setback=2.4
x,y=52-setback-w*.5,155-setback-d*.5
theta=0.
box(x,y,.035,w,d,5.215,'ivory',theta,True)
box(x,y,.054,w+.18,d+.18,.38,'base',theta)
for j in [-1,1]:
 F=Face(x+j*w/2*cos(theta),y+j*w/2*sin(theta),theta-j*pi/2)
 for k in row(-24.6,24.6,15):
  if abs(k)<.01:F.entrance(k,'plain')
  else:F.window(k,.96,1.54,3.02,True,1)
  F.b(k-1.69,.04,.4,.30,.18,4.76,'cream')
 G=Face(x-j*d/2*sin(theta),y+j*d/2*cos(theta),theta+(0 if j>0 else pi))
 for k in [-4.5,-1.5,1.5,4.5]:G.window(k,1,1.46,2.76,False)
n=len(meshes[name][0])
hip(0,0,w+.71,d+.72,5.25,2.50,'skyroof')
V=meshes[name][0]
for j in range(n,len(V)):
 u,v,h=V[j];V[j]=(x+u*cos(theta)-v*sin(theta),y+u*sin(theta)+v*cos(theta),h)
# Landscape. Seasonal bare crowns and patches of evergreen.
def tree(x,y,H,seed,planter=False):
 g=random.Random(seed)
 if planter:
  box(x,y,.026,2.32,2.32,.135,'limestone')
  box(x,y,.161,2.08,2.08,.048,'soil')
  for j in range(7):box(x-.9+.3*j,y,.21,.033,2,.033,'base')
  for j in range(7):box(x,y-.9+.3*j,.22,2,.033,.033,'base')
 drift=g.uniform(-.62,.62);start=(x+drift,y+.14,H*.35)
 pipe((x,y,.05),start,.04*H,'bark2',8,.021*H)
 colliders.append([name,x,y,.05,.55,.55,H*.32,0])
 for i in range(5):
  t=2*pi*i/5+g.random()
  vx,vy=cos(t),sin(t);r=g.uniform(.072,.185)*H
  if i==0:r=.012*H
  center=(start[0]+r*vx,start[1]+r*vy,H*g.uniform(.53,.67))
  pipe(start,center,H*.017,'bark',6,.012*H,False)
  for j in [-1,1]:
   angle=t+g.uniform(.26,.95)*j
   ll=H*g.uniform(.09,.23)
   end=(center[0]+ll*cos(angle),center[1]+ll*sin(angle),H*g.uniform(.79,1.04))
   pipe(center,end,.011*H,'bark',5,.004*H,False)
   for k in [-1,1]:
    a=angle+g.uniform(.3,1.6)*k;ll=H*g.uniform(.063,.15)
    point=tuple(.32*b+.68*c for b,c in zip(center,end))
    tip=(point[0]+ll*cos(a),point[1]+ll*sin(a),end[2]+H*g.uniform(-.064,.114))
    pipe(point,tip,H*.005,'twig',4,.009,False)
def fir(x,y,h):
 cyl(x,y,.04,.16,1.55,'bark')
 for j in range(3):cyl(x,y,(.17+.19*j)*h,h*(.23-.036*j),h*.44,'spruce' if j%2==0 else 'pine',9,.04)
def seat(x,y,t):
 s=Face(x,y,t)
 for u in [-.93,.93]:
  s.b(u,0,.04,.11,.56,.51,'bronze')
  s.b(u,.24,.45,.09,.08,.68,'bronze')
 for j in range(3):s.b(0,-.19+.193*j,.54,2.48,.178,.081,'seat')
 for j in range(2):s.b(0,.26,.77+.21*j,2.48,.087,.18,'terra')
 colliders.append([name,x,y,.05,2.4,.63,1,t])
group('05 Landscape','Garden')
plane(-53.3,108,.027,21.95,91.56,'grass2')
for j in range(7):
 y=68+j*12.8
 plane(-53.5,y,.032,20.8,11.75,'grass')
 line(-52+(-1)**j*3.45,y-6.6,-52-(-1)**j*3.45,y+6.68,.046,1.55,'sand')
 for k in (-1,1):tree(-54+6*k+rng.random()*3,y+rng.uniform(-4,4),rng.uniform(7.2,11.6),452+2*j+k)
 cyl(-52-(-1)**j*3.45,y+6.53,.041,2.36,.035,'sand',16)
 seat(-44.25,y,pi/2)
 if j in [2,4]:table(-46.9,y+3.9,pi/2)
 if j in [0,3,5]:fir(-61.4,y+3.2,6.18)
for j in range(6):
 x=-29.5+j*3.63;y=147+2.75*math.sin(j*.8)
 tree(x,y,8.3+rng.random()*2,90+j,True)
group('05 Landscape','Courtyard trees')
for j,(x,y) in enumerate([(-36,25),(-36,-10.55),(-36,4.4),(10,39),(14,39),(21,37),(25,39),(31,41),(-10,62),(-22,64),(-36,62),(-47,60),(-14,73.5),(-25,73),(-35,73.5),(-59,-12),(-59,8),(-59,27),(-59,-35),(-59,-49),(-39,-49),(-30,-49),(-25,-47),(-9,-51),(-52,-63),(-12,-64),(39,-22)]):
 tree(x,y,rng.uniform(7.1,11.13),44+j,True)
for j in range(7):seat(-61.4,-41+j*14,pi/2)
seat(17,38,0);seat(27,38,0);seat(-30,64,pi)
for j in range(10):fir(51,-54+12*j,4.66+rng.random()*3)
for j in range(7):fir(-63,-55+16*j,4.85+rng.random()*2)
group('05 Landscape','Path lighting')
for x,y,k in [(-42.78,90,1),(-42.78,126,1),(-1.69,87,-1),(-1.69,126,-1),(-61,55,1),(-61,-24,1),(31,48,-1),(-41,-65,1)]:
 cyl(x,y,.03,.17,.81,'base')
 cyl(x,y,.84,.095,6.18,'steel',8,.063)
 for i in [-1,1]:
  pipe((x,y,6.89),(x+i*1.14,y,7.39),.048,'steel')
  box(x+i*1.11,y,7.36,.91,.35,.12,'ivory')
  box(x+i*1.11,y,7.47,1,.41,.09,'steel')
group('05 Landscape','Boundary coping')
for x0,y0,x1,y1 in [(-65,-67,-65,155),(-65,155,52,155),(52,155,52,-67),(52,-67,-65,-67)]:
 beam(x0,y0,x1,y1,.025,.42,.42,'sand',True)
 beam(x0,y0,x1,y1,.44,.47,.12,'ivory')
 for zz in [.84,1.24]:beam(x0,y0,x1,y1,zz,.095,.095,'steel')
 for t in row(0,1,round(math.hypot(x1-x0,y1-y0)/4.6)+1):
  x=x0+t*(x1-x0);y=y0+t*(y1-y0)
  box(x,y,.49,.37,.37,1.08,'ochre')
  box(x,y,1.56,.5,.5,.17,'cream')
# Save editable grouped meshes and an optional set of simple collision boxes.
cols={}
def collection(title):
 if title not in cols:
  cols[title]=bpy.data.collections.new(title)
  scene.collection.children.link(cols[title])
 return cols[title]
def make_obj(n,geom,category,vis=True):
 vs,fs,ms=geom
 data=bpy.data.meshes.new(n)
 # Set local pivots at the foot of each group while keeping one shared world frame.
 pivot=Vector(((max(v[0] for v in vs)+min(v[0] for v in vs))*.5,(max(v[1] for v in vs)+min(v[1] for v in vs))*.5,min(v[2] for v in vs)))
 if n in ('Foundation','Paving'):pivot=Vector((0,0,0))
 rot=0
 if not vis:
  rot=colliders[int(n.split('_')[-1])][-1]
  pivot.z+=colliders[int(n.split('_')[-1])][6]*.5
 back=Matrix.Rotation(-rot,3,'Z')
 data.from_pydata([tuple(back@(Vector(v)-pivot)) for v in vs],[],fs)
 if data.validate():print('Validated geometry',n)
 data.update()
 names=list(dict.fromkeys(ms));ind={k:j for j,k in enumerate(names)}
 for key in names:data.materials.append(mats[key])
 if len(names)>1:data.polygons.foreach_set('material_index',[ind[k] for k in ms])
 ob=bpy.data.objects.new(n,data)
 collection(category).objects.link(ob)
 ob.location=pivot;ob.rotation_euler.z=rot
 if not vis:
  ob.display_type='WIRE';ob.hide_render=True
 return ob
visuals=[make_obj(n,g,categories[n]) for n,g in meshes.items()]
print('OBJECTS',len(visuals),'TRIS',sum(len(o.data.loop_triangles) for o in visuals),flush=True)
scene.world=bpy.data.worlds.new('Winter sky')
world=scene.world;world.use_nodes=True
w=world.node_tree;bg=w.nodes.get('Background')
bg.inputs[0].default_value=(.76,.849,1.,1);bg.inputs[1].default_value=0.89
def sun():
 dat=bpy.data.lights.new('Late afternoon','SUN')
 dat.energy=3.25;dat.angle=.125;dat.color=(1,.845,.686)
 ob=bpy.data.objects.new('Sun',dat)
 collection('06 Presentation').objects.link(ob)
 ob.location=(-55,-75,106)
 ob.rotation_euler=Vector((55,75,-106)).to_track_quat('-Z','Y').to_euler()
sun()
def camera(n,pos,to,scale=0,lens=45):
 data=bpy.data.cameras.new(n);ob=bpy.data.objects.new(n,data)
 collection('06 Presentation').objects.link(ob);ob.location=pos
 ob.rotation_euler=(Vector(to)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
 data.clip_end=1600
 if scale:
  data.type='ORTHO';data.ortho_scale=scale
 data.lens=lens
 return ob
cam1=camera('Axonometry',(-255,-110,264),(-7,44,3),291)
cam2=camera('Courtyard',(33,-38,32),(-12,25,.13),lens=37)
cam3=camera('Basketball',(-103,59,86),(-2,110,3),lens=33)
cam4=camera('Plan',(-6.5,44,310),(-6.5,44,0),252)
cam5=camera('Aerial',(-137,0,70),(-5,33,3),lens=29)
scene.camera=cam1
scene.render.engine='CYCLES'
scene.cycles.samples=8;scene.cycles.use_denoising=False
scene.cycles.max_bounces=3;scene.cycles.diffuse_bounces=2
scene.render.image_settings.file_format='PNG'
scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.2
scene.render.resolution_x=2000;scene.render.resolution_y=1450
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   space=area.spaces.active
   space.region_3d.view_location=(-7,44,1)
   space.region_3d.view_distance=228
   space.region_3d.view_rotation=cam1.rotation_euler.to_quaternion()
   space.region_3d.view_perspective='ORTHO'
   space.clip_end=2000;space.overlay.show_overlays=False;space.shading.color_type='MATERIAL';space.shading.show_cavity=True
def render(cam,n,w,h,s):
 scene.camera=cam;scene.render.resolution_x=w;scene.render.resolution_y=h
 scene.cycles.samples=s;scene.render.filepath=str(OUT/(n+'.png'))
 bpy.ops.render.render(write_still=True)
if os.getenv('DRAFT'):
 render(cam1,'draft',1190,850,3)
 render(cam2,'close',1140,740,3)
 render(cam5,'west',1140,740,3)
else:
 for ob in visuals:ob.select_set(True)
 bpy.context.view_layer.objects.active=visuals[0]
 def glb(fn):
  bpy.ops.export_scene.gltf(filepath=str(OUT/(fn+'.glb')),export_format='GLB',use_selection=True,export_animations=False,export_yup=True,export_extras=True)
 glb('Campus')
 bpy.ops.export_scene.fbx(filepath=str(OUT/'Campus.fbx'),use_selection=True,global_scale=1.0,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},bake_anim=False,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False)
 for ob in visuals:ob.select_set(False)
 data=[]
 for i,(key,x,y,z,w,d,h,a) in enumerate(colliders):
  n='Box_%03d'%i
  group('07 Collision - optional',n);box(x,y,z,w,d,h,'slate',a)
  ob=make_obj(n,meshes[n],categories[n],False);ob['source']=key
  ob.select_set(True);data.append([round(v,4) for v in (x,y,z,w,d,h,a)])
 (OUT/'boxes.json').write_text(json.dumps(data,separators=(',',':')))
 glb('Collision')
 bpy.ops.object.select_all(action='DESELECT')
 cols['07 Collision - optional'].hide_viewport=True;cols['07 Collision - optional'].hide_render=True
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Campus.blend'),compress=True)
 if os.getenv('RENDER'):
  render(cam1,'Overview',2140,1540,10)
  render(cam2,'Courtyard',1800,1160,10)
  render(cam3,'Basketball',1600,1060,8)
  render(cam4,'Plan',1360,2440,7)
