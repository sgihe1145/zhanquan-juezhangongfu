# Northline • architectural exterior and fictional city ring. Run: blender --background --factory-startup --python create.py
import bpy, os, math, random, json, sys
from math import cos, sin, pi, sqrt, radians, atan2, tan
from mathutils import Vector, Matrix
from collections import defaultdict
from pathlib import Path
OUT=Path(os.getenv('SCHOOL_OUT',Path(__file__).resolve().parent.parent/'Client/world'))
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
colors.update(dict(mid='b49d84',con='999692',rust='935f50',clad='646672',frost='9cabae',pale='d9caa9',grit='77715f',cityglass='364354',darkglass='182932',skyglass='657986',lightglass='9eafba',cream='f0ede1',chalk='efeee9',ochre='bc874d',sunny='d6a15d',green='16786a',court='17826e',track='88444a',outer='99303b',key='b3343c',bark2='493a30',twig='4a403b',twig2='443b34',road='555558',tile='6e8798',skyroof='167bc6',chalkrim='dcdad1',lines='e0ddd1',stripe='e4ddca',brickwall='975748',salt='e2dfd6',charcoal='35363a',jade='4c7274',wblack='191a1e',taxi='627880',maroon='613e39'))
colors.update(dict(butter='eabd5b',honey='e8c77d',goldbrick='dc9f4d',ochre='cc944e',sunny='dcac64',amber='e5b168',ivory='ece4cd',cream='f6eed6',tile='67747d',seam='808a8c',tlight='818c8f',tdark='515965',glass='334045',smoke='454948',deep='242a2a',glint='586467',curtain='787768',linen='64675c',shade='55574e',reveal='58432f',iron='302f28',charcoalglass='343432',coping='95897a',green='338a77',court='368e79',track='a0584e',stripe='e6cfb5',lines='e6dcc0',key='b94543',outer='a24138',hoopgreen='297851',mint='739f82',net='cabea7',clear='ccdad6',bark2='483f38',twig='49423e',twig2='504a48'))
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
  for u in row(-W+.14,W-.14,math.ceil(w/.367)):
   k=max(.01,min(1,(W-abs(u))/(W-L)))
   for j in [-1,1]:
    pipe(pos(u,D*j,0),pos(u,D*j*(1-k),h*k),.011,'tlight',4,closed=False)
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
  # Sash and a few irregular partially lowered blinds
  blinds=random.Random(round(s.x*500+s.y*171+u*121+z*78))
  if blinds.random()<.4:
   depth=blinds.uniform(.2,.59)*h
   s.b(u,.209,z+h+.143-depth,w-.053,.005,depth,blinds.choice(['glint','glint','slate','grit']))
   s.b(u,.212,z+h+.143-depth,w-.053,.009,.032,'slate')
  for side in [-1,1]:
   s.b(u+side*(w*.5-.032),.22,z+.148,.061,.052,h,'bronze')
   s.b(u,.223,z+.15+(.5+.486*side)*h,w,.045,.067,'bronze')
   s.b(u+side*(w*.5+.086),.155,z+.086,.064,.076,h+.146,'ivory')
  s.b(u,.23,z+h+.209,w+.332,.13,.096,'cream')
  s.b(u,.221,z+.079,w+.243,.19,.07,'slate')
  if detail:
   s.b(u,.213,z+h*.79,w,.047,.06,'black')
   s.b(u,.21,z+h*.79+.035,w-.06,.012,h*.21+.07,'glint')
   for j in range(1,bars):
    s.b(u-w/2+w*j/bars,.224,z+.14,.053,.048,h,'black')
   s.b(u,.14,z-.025,w+.45,.31,.096,'ivory')
  if detail:
   for v in [-1,1]:
    s.b(u+v*(w/2-.12),.238,z+.137,.044,.048,h,'iron')
    s.b(u+v*.067,.251,z+.47*h,.019,.043,.163,'coping')
   s.b(u,.268,z+.081,w+.196,.092,.025,'coping')
 def entrance(s,u,style):
  if style=='plain':
   s.steps(u,2.85,3,.44)
   if name=='Blue roof hall':
    for side in [-1,1]:
     s.b(u+side*1.42,.84,.48,.32,1.58,2.83,'cream')
     s.b(u+side*1.42,1.54,.48,.42,.37,.25,'ivory')
    s.b(u,.91,3.31,3.59,2,.2,'cream')
    s.b(u,.91,3.53,3.84,2.2,.12,'seam')
   s.b(u,.13,.45,2.1,.27,2.65,'cream')
   s.b(u,.285,.47,1.84,.08,2.52,'deep')
   s.b(u,.34,.47,.06,.055,2.48,'bronze')
   for i in [-1,1]:s.b(u+i*.44,.339,1.07,.71,.04,1.61,'smoke')
   for v in [-1,1]:s.b(u+.084*v,.381,1.14,.033,.067,.48,'coping')
   s.b(u,.372,2.39,1.95,.04,.052,'bronze')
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
     for z in (1.2,3.15,5.4,8.1,9.2):
      cyl(*s.pt(u,.24,z),.104,.062,'bronze',9)
     pipe(s.pt(u,.24,.46),s.pt(u,.5,.2),.09,'base',9)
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
b.bays(45,15,entry=10,skip=[11,12,13,14]);a.bays(45,15,entry=7,kind='twin')
box(-1.3,-30.41,.22,10.69,.44,11.21,'goldbrick')
for j in [-5.1,-2.56,-.02,2.52]:box(j,-30.165,.61,1.523,.09,8.21,'cream')
for j in range(29):
 for i in range(5):
  box(-6.066+j*.324,-30.186,9.124+i*.248,.135,.032,.103,'darkgold')
poly([(x,y,z) for y in (-30.22,-30.6) for x,z in ((-6.67,11.37),(3.82,11.37),(3.82,11.77),(-1.49,13.32),(-6.67,13.32))],[(4,3,2,1,0),(5,6,7,8,9),(3,4,9,8),(2,3,8,7),(1,2,7,6)],'goldbrick')
for j in [-6.55,3.75]:
 box(j,-30.29,9.41,.64,.56,2.68,'sunny')
 box(j,-30.29,12.04,.71,.68,.28,'ivory')
 hip(j,-30.29,.79,.77,12.31,.267,'cream',False)
pipe((-6.66,-30.22,13.32),(-1.49,-30.22,13.32),.094,'buff',5)
pipe((-1.49,-30.22,13.32),(3.82,-30.22,11.77),.094,'buff',5)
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
  arc(k*L,0,r,.058,.044,'stripe',st,st+pi,68)
  line(-32.48,k*r,33.12,k*r,.055,.044,'stripe')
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
def winter_dais():
 # The low stepped terrace sits in the space between the three courts and the near gable.
 f=Face(26.21,98.53,1.06)
 for j in range(5):
  f.b(0,.191*j-.382,.007+j*.136,6.35,3.53-.382*j,.136,'slate')
  for k in range(7):
   f.b((k-3)*.901,-2.002+.382*j,.121+j*.136,.894,.421,.033,'limestone')
 # The step treads remain individually modelled, but a capsule can walk up a single grade.
 pitch=atan2(.706,1.803)
 colliders.append([name,*f.pt(0,-1.47+.06*sin(pitch),.359-.06*cos(pitch)-.06),
                   6.12,math.hypot(1.803,.706),.12,f.a,pitch])
 colliders.append([name,*f.pt(0,.407,.0),6.35,1.956,.712,f.a])
 for k in range(7):f.b((k-3)*.901,.515,.676,.893,1.74,.036,'walk')
 for k in [-1,1]:
  f.b(k*3.186,.015,.026,.19,2.86,.634,'brickwall')
  f.b(k*3.186,.015,.655,.215,2.89,.042,'limestone')
  for j in range(5):
   f.b(k*3.186,-1.942+.372*j,.01,.208,.372,.105+j*.099,'brickwall')
 for k in [-1,0,1]:
  pos=f.pt(1.878*k,0,0)
  colliders.append([name,*pos,.286,.286,2.85,f.a])
  xx,yy=pos[:2]
  top=10.02 if k==0 else 9.76
  for z,r,h in [(.702,.224,.073),(.775,.148,.21),(.985,.124,.049)]:cyl(xx,yy,z,r,h,'pole',16)
  cyl(xx,yy,1.034,.087,top-1.034,'pole',12,.038)
  for z in [top*.45,top*.72,top-.054]:cyl(xx,yy,z,.074,.055,'milled',10)
  cyl(xx,yy,top,.092,.097,'pole',16,.062)
  cyl(xx,yy,top+.093,.066,.042,'pole',12,.026)
  pipe((xx+.084,yy,1.56),(xx+.052,yy,top),.009,'halyard',5)
 def cloth(u,v,offset=0.):
  wave=.162*sin(5.1*u+1.71*v)+.05*sin(10*u-4*v)
  return f.pt(.054+.787*u,-.012+wave*min(u*3.,1.)+offset,9.733-.916*v-.132*u*u+.146*sin(4.7*u+.55*v)*u)
 nx,ny=36,24
 vs=[cloth(1.92*i/nx,1.28*j/ny) for j in range(ny+1) for i in range(nx+1)]
 fs=[]
 for j in range(ny):
  for i in range(nx):
   a=j*(nx+1)+i
   fs.append((a,a+1,a+nx+2,a+nx+1))
 poly(vs,fs,'china')
 for i,(u,v,r) in enumerate([(.32,.32,.192),(.64,.128,.064),(.768,.256,.064),(.768,.448,.064),(.64,.576,.064)]):
  phi=-pi/2 if i==0 else atan2(.32-v,.32-u)
  for side in [-1,1]:
   verts=[cloth(u,v,.012*side)]
   for j in range(10):
    t=phi+j*pi/5
    s=r*(.382 if j%2 else 1)
    verts.append(cloth(u+s*cos(t),v+s*sin(t),.017*side))
   poly(verts,[(0,1+k,1+(k+1)%10) for k in range(10)],'star')
winter_dais()
# Glazed competition boards. The side courts share a central upright.
mounts=[]
def rack(x,y,angles,portable=False):
 if portable:
  f=Face(x,y,angles[0])
  f.b(-.45,0,.095,1.55,1.03,.245,'hoopgreen',True)
  f.b(-.65,0,.33,1.07,.84,.06,'mint')
  for u in [-1,.11]:
   for v in [-.44,.44]:
    pipe(f.pt(u,v-.04,.117),f.pt(u,v+.04,.117),.091,'black',10)
  for t in [-1,1]:pipe(f.pt(-1,.36*t,.36),f.pt(0,.064*t,1.72),.036,'hoopgreen')
 else:
  box(x,y,.04,.5,.54,.12,'hoopgreen',hit=True)
  for t in [-.186,.186]:
   for k in [-.19,.19]:cyl(x+t,y+k,.16,.025,.05,'slate',6)
 box(x,y,.145,.18,.21,3.48,'hoopgreen',hit=True)
 box(x,y,3.61,.202,.232,.059,'mint')
 for a in angles:
  s=Face(x,y,a)
  s.b(.89,0,3.3,1.84,.146,.107,'hoopgreen')
  mounts.append([*s.pt(1.80,0,3.05),a])
  s.b(1.752,0,3.026,.06,.135,.425,'hoopgreen')
  for t in [-1,1]:
   for z,dz in [(3.89,.042),(2.934,-.042)]:
    pipe(s.pt(.04,t*.058,3.53+dz),s.pt(1.767,t*.853,z),.021,'hoopgreen',9)
    s.b(1.766,t*.857,z-.034,.039,.077,.083,'hoopgreen')
    pipe(s.pt(1.74,t*.857,z),s.pt(1.813,t*.857,z),.016,'coping',8)
   pipe(s.pt(.04,0,2.68),s.pt(1.11,t*.05,3.32),.031,'hoopgreen',9)
   pipe(s.pt(.051,t*.066,2.637),s.pt(.084,t*.066,2.737),.044,'mint',8)
   s.b(.029,t*.101,3.278,.203,.023,.307,'hoopgreen')
   for z in [3.308,3.538]:pipe(s.pt(.006,t*.105,z),s.pt(.006,t*.131,z),.016,'coping',6)
group('03 Athletics','Practice goals')
rack(19,27.7,[0,pi])
for j in (-1,1):
 rack(6.4,(4.45 if j==1 else -13.1),[-pi*j/2],True)
 if j==1:continue
 s=Face(6.4,14.3*j,pi if j==1 else 0)
 for v in [-1.5,1.5]:
  pipe(s.pt(v,0,.024),s.pt(v,0,2.08),.045,'chalk',8)
  pipe(s.pt(v,-.89,.048),s.pt(v,0,2.07),.028,'chalk',6)
  pipe(s.pt(v,-.89,.046),s.pt(v,0,.046),.033,'chalk',6)
  s.b(v,0,.04,.1,.1,2.01,'chalk',True)
 for z,v in [(2.055,0),(.058,-.89)]:pipe(s.pt(-1.5,v,z),s.pt(1.5,v,z),.041,'chalk')
 for u in row(-1.48,1.48,33):pipe(s.pt(u,-.89,.045),s.pt(u,0,2.04),.005,'net',3,closed=False)
 for t in row(.04,.96,21):pipe(s.pt(-1.5,-.89*t,2.05-2*t),s.pt(1.5,-.89*t,2.05-2*t),.005,'net',3,closed=False)
for j in [-1,1]:
 line(-.92,j*12.5,13.72,j*12.5,.053,.048,'lines')
 for v in [-1,1]:
  line(6.4+v*7.32,0,6.4+v*7.32,j*12.5,.054,.048,'lines')
  line(6.4+v*2.45,j*6.7,6.4+v*2.45,j*12.5,.054,.048,'lines')
 line(3.95,j*6.7,8.85,j*6.7,.054,.048,'lines')
 arc(6.4,j*6.7,1.8,.054,.051,'lines',-pi if j==1 else 0,0 if j==1 else pi,24)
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
  rack(x+14.602*i,y,[0 if i<0 else pi])
 line(x,y-7.5,x,y+7.5,.06,.078,'lines')
 arc(x,y,1.8,.062,.07,'lines')
court_center=(-22.30,109.0)
plane(*court_center,.035,40,64,'outer')
for delta in (-20.5,0,20.5):court(court_center[0],court_center[1]+delta)
# Lower outbuildings. Use simpler massing along the edge of the shot.
# Recessed sash surrounds, transoms and curtains. Fine variation is stable between exports.
def sash(s,u,z,w,h,tall=False,shade=True):
 g=random.Random(round(421*u+19*z+26*s.x+78*s.y))
 s.b(u,.013,z-.028,w+.064,.066,h+.053,'reveal')
 s.b(u,.043,z,w,.023,h,g.choice(['glass','smoke','charcoalglass','deep']))
 s.b(u,.065,z-.026,w+.143,.19,.052,'coping')
 if shade and (g.random()<.64 or tall):
  r=g.uniform(.19,.64) if not tall else g.uniform(.72,1)
  for j in range(11):
   s.b(u+(j-5)*w/11,.059,z+h*(1-r),w/11+.0003,.008,h*r,g.choice(['curtain','linen','shade','shade']))
 for sign in [-1,1]:
  s.b(u+(w-.032)*.5*sign,.069,z,.039,.047,h,'iron')
  s.b(u,.068,z+(h-.038)*(.5+.5*sign),w,.048,.039,'iron')
 s.b(u,.076,z+h*.535,w,.038,.052,'iron')
 if w>.69:
  s.b(u,.075,z+.54*h,.033,.042,h*.46,'iron')
  if tall or g.random()<.43:s.b(u,.074,z,.029,.04,h*.53,'iron')
 if tall:s.b(u,.076,z+.795*h,w,.042,.051,'iron')
def drain(f,u,h):
 pipe(f.pt(u,.125,.37),f.pt(u,.125,h-.24),.073,'coping',9)
 pipe(f.pt(u,.125,h-.24),f.pt(u,.35,h),.073,'coping',9)
 pipe(f.pt(u,.125,.37),f.pt(u,.363,.23),.073,'coping',9)
 for z in row(.56,h-.5,5):cyl(*f.pt(u,.125,z),.083,.055,'iron',9)
def teeth(f,lo,hi,z):
 for u in row(lo,hi,round((hi-lo)/.38)):
  f.b(u,.135,z,.134,.194,.169,'honey')
def top(x,y,z):
 box(x,y,z,.553,.553,1.32,'butter')
 for h,w in [(0,.63),(.32,.612),(.68,.637),(1.02,.643),(1.31,.71),(1.43,.83)]:
  box(x,y,z+h,w,w,.096,'honey')
 hip(x,y,.85,.85,z+1.53,.183,'ivory',False)
def porch(f,u,w):
 f.b(u,.34,.045,w,.84,2.67,'reveal',True)
 f.b(u,.795,.09,w-.21,.045,2.49,'charcoalglass')
 for off in [-.43,-.25,0,.25,.43]:f.b(u+off*w,.824,.061,.057,.065,2.545,'wood')
 for z in [.054,.28,2.05,2.54]:f.b(u,.83,z,w,.061,.073,'wood')
 for k in (-1,1):
  f.b(u+k*.1,.882,.96,.028,.05,.38,'coping')
  f.b(u+k*(.5*w-.038),.449,0,.105,.87,2.7,'wood')
 f.b(u,.547,2.65,w+.37,1.22,.113,'coping')
 f.b(u,.532,2.76,w+.435,1.26,.062,'slate')
 f.b(u,.24,2.93,.417,.53,.096,'chalk')
group('04 Ancillary buildings','Activity hall')
a,b,c,d=shell(36,-26,49.6,45,7.22,'butter','flat')
for v in [a,b]:
 for u in row(-5,5,4):
  for z in [1,4.16]:sash(v,u,z,1.26,1.86)
for u in row(-33.5,33.5,21):
 for z in (1,4.24):sash(d,u,z,1.51,1.82)
for u in [-33,-30,-27,-23.5,-11.6,9,13,17,21,25,29,33]:
 if u in [-11.6,9,29]:porch(c,u,2.29)
 else:
  for z in (1,4.24):sash(c,u,z,1.53,1.77)
for u in [-7.76,-4.35,-.94]:
 sash(c,u,.73,1.98,4.79,True)
 for k in [-.68,0,.68]:pipe(c.pt(u+k,.046,5.93),c.pt(u+k,.184,5.93),.125,'honey',14)
 c.b(u,.104,5.54,2.35,.256,.116,'honey')
 c.ped(u,6.43,3.15,.693,'butter')
 c.b(u,.196,6.48,2.83,.35,.087,'honey')
for k in [-9.47,-6.055,-2.645,.765,6.46,14.15,20.11,27.8]:
 c.b(k,.015,7.08,.97,.39,.649,'butter')
 c.b(k,.033,7.7,1.11,.52,.111,'honey')
 for j in [-.32,0,.32]:c.b(k+j,.202,7.134,.064,.047,.49,'honey')
for p in [(-35,-23),(7,35.3)]:teeth(c,*p,6.37)
for off in (-33.8,7,19,34.6):drain(c,off,6.81)
hip(43.2,9.5,11.48,68.13,7.24,1.25,'tdark')
for j in [-17,-2,15,29]:box(44,9+j,7.24,1.56,1.3,1.43,'buff')
for j in [-1,1]:
 c.b(-12.7+j*1.55,.52,.18,.32,1.14,2.77,'butter')
c.b(-12.7,.56,2.91,3.66,1.26,.319,'butter')
teeth(c,-14.23,-11.17,2.78)
a,b,c,d=shell(33.5,10.93,36,18.05,7.41,'butter','flat')
porch(c,0,2.4)
sash(c,0,3.58,1.94,2.36,True)
c.ped(0,7.18,7.06,1.93,'ivory')
for u in [-1.37,1.37,-1.92,1.92]:c.b(u,.03,3.46,.246,.131,2.79,'ivory')
for f in [a,b]:teeth(f,-1.2,1.2,6.55)
teeth(c,-3.34,3.34,6.54)
for j in [-1,1]:
 poly([(x,y,z) for x,y,z in [(33.35,14.49,9.13),(33.35,14.49+j*3.73,7.21),(41.25,14.49+j*3.73,7.21),(41.25,14.49,9.13)]][::(-j)],[(0,1,2,3)],'tdark')
group('04 Ancillary buildings','Medallion pavilion')
a,b,c,d=shell(31.45,-10.8,36,-5.6,9.55,'butter','flat')
for s in [a,c,b]:
 for k in [-1.12,0,1.12]:
  for z in (.85,3.94):sash(s,k,z,.44,1.93,shade=False)
 if s==b:continue
 s.b(0,.046,6.64,4.34,.141,2.33,'ivory')
 s.b(0,.064,6.42,4.63,.197,.197,'honey')
 s.b(0,.102,6.32,4.71,.18,.079,'butter')
 for j in [-1.91,1.91]:s.b(j,.078,0,.238,.181,9.18,'butter')
 pipe(s.pt(0,.117,7.8),s.pt(0,.178,7.8),1.039,'honey',48)
 pipe(s.pt(0,.169,7.8),s.pt(0,.189,7.8),.942,'ivory',48)
 for j in row(-1.66,1.66,16):s.b(j,.006,9.41,.078,.105,.48,'ivory')
 s.b(0,0,9.86,3.55,.164,.068,'honey')
for x in [31.72,35.72]:
 for y in [-10.45,-5.95]:top(x,y,9.37)
group('04 Ancillary buildings','Gymnasium')
a,b,c,d=shell(11,-45.9,49.6,-31.3,7.33,'goldbrick','pitched',rh=3.22)
box(30.3,-38.6,6.77,38.99,14.97,.566,'goldbrick')
box(30.3,-38.6,7.254,39.23,15.31,.117,'coping')
for v in (a,b):
 for j,u in enumerate(row(-17.51,17.51,13)):
  sash(v,u,4.212,1.144,2.25)
  if j==6:porch(v,u,3.83)
  else:sash(v,u,.918,1.12,2.238)
 for u in [-18.93,-4.38,10.21]:drain(v,u,7.304)
 for u in [-16.05,-1.46,10.22]:
  v.b(u,.103,6.714,.325,.29,.13,'coping')
  v.b(u,.225,6.688,.231,.115,.069,'chalk')
for v in [c,d]:
 for u in row(-5.35,5.35,4):
  for z in [.94,4.18]:sash(v,u,z,.986,2.25)
for k in [-1,1]:
 x=30.318
 box(x,-34.172,8.21,1.33,1.724,.827,'coping')
 box(x,-33.31,8.257,.914,.048,.676,'iron')
 for j in range(8):box(x,-33.269,8.263+j*.087,.901,.074,.034,'base')
 pipe((x+.832*k,-33.18,9),(x,-33.18,9.29),.068,'seam',6)
 poly([(x,-33.15,9.32),(x+.86*k,-33.15,8.981),(x+.86*k,-35.96,8.981),(x,-35.96,9.32)][::-k],[(0,1,2,3)],'tdark')
cyl(29.63,-30.024,.064,.14,.37,'chalk',12,.066)
cyl(29.63,-30.024,.434,.058,2.58,'chalk')
box(29.63,-30.024,2.991,.28,.22,.134,'chalk')
group('04 Ancillary buildings','Blue roof hall')
# Preserve the slanted footprint. Dimensions describe the visual proxy in metres.
w,d=15.0,54.0
x,y=33.5,123.5
theta=.345
colors.update(dict(china='e1261f', star='ffda36', halyard='b8ad99', pole='b1b6be',
 milk='d7dadb', biscuit='ffda8e', ochretrim='d5a660', darklip='584d40',
 mill='151c25', milled='2a3037', slateblue='4f72aa', slateblue2='6189bd',
 slateblue3='5478ae', folded='193358', ridgeblue='294369', revealgrey='a7acaf',
 shut='192229', drape='5c646c', drape2='50565c', glowbar='dbdcce', ironcap='453732',
 tar='292b32', coveredge='615757', cast='463932', tooth='867568', iceblue='bbccde', snow='f1f2ed'))
# A single simple collision shell. Recesses are cut into the actual surface.
colliders.append([name,x,y,.035,w,d,5.215,theta])
box(x,y,.001,w-.65,d-.65,5.16,'shut',theta)
box(x,y,.006,w+.02,d+.02,.082,'revealgrey',theta)
def school_light(f,u,idx):
 z=1.21;h=2.70;a=1.405
 # Reveal, inner timber and black aluminium profile. The glass is 17 cm behind the plaster.
 f.b(u,-.221,z-.01,a+.012,.064,h+.02,'shut')
 f.b(u,-.181,z+.031,a-.069,.018,h-.06,'deep')
 for k in [-1,1]:
  f.b(u+k*(a/2-.018),-.116,z,.034,.231,h,'revealgrey')
  f.b(u+k*(a/2-.067),-.149,z+.014,.072,.055,h-.02,'mill')
  f.b(u+k*(a/2-.097),-.125,z+.049,.014,.012,h-.098,'milled')
  f.b(u,-.136,z+.019+(h-.076)*(1+k)/2,a-.091,.053,.057,'mill')
 f.b(u,-.08,z-.037,a+.063,.259,.044,'revealgrey')
 f.b(u,.043,z-.048,a+.072,.021,.036,'coping')
 f.b(u,-.07,z+h-.024,a,.137,.022,'darklip')
 f.b(u,-.155,z+1.235,a-.06,.063,.105,'mill')
 f.b(u,-.152,z+1.313,a-.12,.048,.021,'milled')
 f.b(u-.019,-.143,z+.031,.061,.055,h-.054,'mill')
 f.b(u-.015,-.14,z+.822,a-.172,.029,.046,'mill')
 for k in (-1,1):
  f.b(u+.305*k,-.167,z+.053,.562,.012,.737,['deep','glass','shut','charcoalglass'][(idx+int(k))%4])
  f.b(u+.305*k,-.167,z+.854,.562,.012,.351,'shut')
  f.b(u+.305*k,-.171,z+1.335,.562,.014,1.286,['smoke','glass','deep'][(idx+k)%3])
  # Tight pleats, varied widths and a dull edge in the window reflection.
  length=[5,8,2,6,1,3][(idx+int(k))%6]
  for j in range(length):
   u0=u+k*(.592-j*.047)
   f.b(u0,-.156,z+1.35+.013*sin(j*1.41),.047,.013,1.272,'drape' if j%2 else 'drape2')
  if (idx+k)%5==0:
   for dz in [1.647,1.823]:
    f.b(u+k*.26,-.143,z+dz,.285,.005,.021,'glowbar')
 for j in [0,1]:
  f.b(u-.105,-.102,z+1.015+j*.068,.023,.052,.023,'coping')
 f.b(u-.105,-.074,z+1.013,.021,.02,.087,'iron')
def hall_face(f,half,stations,doors,side):
 h=5.18
 foot=1.21
 f.b(0,-.154,.059,half*2,.308,.339,'biscuit')
 f.b(0,.009,.379,half*2,.042,.045,'biscuit')
 f.b(0,-.162,3.91,half*2,.324,h-3.91,'milk')
 left=-half
 for idx,u in enumerate(stations):
  door=doors and abs(u)<.001
  radius=1.21 if door else .7025
  gap=(u-radius)-left
  f.b(left+gap/2,-.161,.404,gap,.322,3.506,'milk')
  if door:
   f.entrance(u,'plain')
   f.b(u,-.155,.405,2.42,.31,3.505,'milk')
  else:
   f.b(u,-.161,.404,1.405,.322,foot-.404,'milk')
   school_light(f,u,idx+side)
  left=u+radius
 f.b((left+half)*.5,-.161,.404,half-left,.322,3.506,'milk')
 for sign in [-1,1]:
  f.b(sign*(half-.169),.014,.064,.353,.054,5.058,'biscuit')
  f.b(sign*(half-.355),.013,.451,.022,.041,4.47,'ochretrim')
  f.b(sign*(half-.173),.022,.029,.378,.069,.154,'ochretrim')
 # Dentils hang below a stepped crown. A dark reglet keeps the edge distinct.
 f.b(0,.051,5.105,half*2+.24,.183,.095,'biscuit')
 f.b(0,.095,5.158,half*2+.42,.232,.048,'ochretrim')
 f.b(0,.145,5.195,half*2+.54,.318,.061,'folded')
 f.b(0,.018,5.064,half*2+.072,.069,.042,'biscuit')
 for k in row(-half+.518,half-.518,round((2*half-1.)/.356)+1):
  f.b(k,.045,4.876,.177,.123,.21,'biscuit')
  f.b(k,.042,4.866,.172,.108,.014,'ochretrim')
 for u in ([-half+.44,half-.44] if doors else [-half+.59,0,half-.59]):
  f.b(u,.027,4.519,.082,.072,.27,'revealgrey')
  f.b(u,.069,4.571,.07,.027,.07,'mill')
  f.b(u,.064,4.734,.095,.078,.029,'coping')
  if doors:drain(f,u,5.207)
for s in [-1,1]:
 face_long=Face(x+s*w/2*cos(theta),y+s*w/2*sin(theta),theta-s*pi/2)
 hall_face(face_long,d/2,row(-24.49,24.49,15),True,s)
 face_end=Face(x-s*d/2*sin(theta),y+s*d/2*cos(theta),theta+(0 if s>0 else pi))
 if s<0:face_south=face_end
 hall_face(face_end,w/2,[-5.87,-2.16,1.56,4.97],False,2*s)
# Standing-seam steel hips. Every pan is trimmed to the hip, including both short slopes.
def sheet_roof():
 scratch=random.Random(507)
 def at(a,b,h):
  return (x+a*cos(theta)-b*sin(theta),y+a*sin(theta)+b*cos(theta),h)
 W=w*.5+.315;D=d*.5+.314;L=D-W*.945;H=4.015;bottom=5.244
 for j in [-1,1]:
  for end in [True,False]:
   B=W if end else D
   def p(u,t,h=0.):
    return at(u,j*(D-(D-L)*t),bottom+H*t+h) if end else at(j*W*(1-t),u,bottom+H*t+h)
   def depth(u):
    return (1.-abs(u)/W) if end else min(1.,(D-abs(u))/(D-L))
   ranges=[(-W,0,15),(0,W,15)] if end else [(-D,-L,15),(-L,L,75),(L,D,15)]
   for lo,hi,n in ranges:
    for i in range(n):
     a,b=lo+(hi-lo)*i/n,lo+(hi-lo)*(i+1)/n
     aa,bb=depth(a),depth(b)
     verts=[p(a,0),p(b,0),p(b,bb),p(a,aa)]
     if aa<.0001:verts.pop()
     if bb<.0001:verts.pop(2)
     if (j>0)==end:verts.reverse()
     poly(verts,[tuple(range(len(verts)))],scratch.choice(['slateblue','slateblue2','slateblue3','slateblue3','slateblue3']))
     if aa>.01:
      verts=[p(a,0),p(a,aa),p(a,aa,.046),p(a,0,.046),p(a+.018,0,.046),p(a+.018,aa,.046)]
      poly(verts,[(0,1,2,3),(3,2,5,4)],['folded','ridgeblue'])
     if scratch.random()<.29 and aa>.09 and bb>.09:
      t=min(aa,bb)*scratch.uniform(.12,.84)
      poly([p(a+.03,t-.01,.005),p(a+.039,t+.02,.005),p(a+.021,t+.034,.005)],[(0,1,2)],'ridgeblue')
   pipe(p(-B,0),p(B,0),.048,'folded',8)
  for k in [-1,1]:
   pipe(at(k*W,j*D,bottom+.026),at(0,j*L,bottom+H+.027),.083,'folded',8)
   pipe(at(k*W,j*D,bottom+.077),at(0,j*L,bottom+H+.08),.043,'ridgeblue',6)
 pipe(at(0,-L,bottom+H),at(0,L,bottom+H),.108,'slateblue2',10)
sheet_roof()
# Thin patches with ragged boundaries. No raised collision above the asphalt.
forecourt=random.Random(19130)
def patch(X,Y,R,T,a,shade='snow',height=.012,sides=17):
 vs=[(X,Y,height)]
 for i in range(sides):
  t=2*pi*i/sides
  j=forecourt.uniform(.49,1.26)
  dx,dy=R*j*cos(t),T*j*sin(t)
  vs.append((X+cos(a)*dx-sin(a)*dy,Y+sin(a)*dx+cos(a)*dy,height+forecourt.uniform(-.002,.003)))
 poly(vs,[(0,i+1,(i+1)%sides+1) for i in range(sides)],shade)
def remnant(xx,yy,r,h,a):
 patch(xx,yy,r*1.17,h*1.38,a,'iceblue',.009)
 patch(xx,yy,r,h,a,'snow',.015)
 for k in range(7):
  dx,dy=forecourt.uniform(-r,r)*1.3,forecourt.uniform(-h,h)*1.6
  patch(xx+dx*cos(a)-dy*sin(a),yy+dx*sin(a)+dy*cos(a),r*.21,h*.24,a,'snow',.011,7)
def manhole(xx,yy,phase):
 R=.35
 cyl(xx,yy,.001,.404,.007,'tar',48)
 for rr,zz,m in [(.379,.013,'coveredge'),(.366,.015,'cast'),(.348,.016,'tar'),(.331,.019,'ironcap')]:
  cyl(xx,yy,.005,rr,zz-.005,m,48)
 arc(xx,yy,R+.02,.016,.006,'tooth',0,2*pi,60)
 arc(xx,yy,R-.037,.021,.007,'coveredge',0,2*pi,60)
 # Diamond embossing, two recessed sockets and dark keyways.
 for a in [phase,phase+pi*.5]:
  for i in range(-8,9):
   u=.035*i;v=sqrt(.304**2-u*u)
   plane(xx+u*cos(a),yy+u*sin(a),.0217,.006,2*v,'coveredge',a)
   plane(xx+(u+.004)*cos(a),yy+(u+.004)*sin(a),.022,.002,2*v,'tooth',a)
 for k in [-1,1]:
  xx2=xx+.265*k*cos(phase);yy2=yy+.265*k*sin(phase)
  cyl(xx2,yy2,.019,.027,.006,'coveredge',14)
  cyl(xx2,yy2,.025,.015,.001,'tar',10)
 for j in range(32):
  a=forecourt.choice([.32,3.81,2.13])+forecourt.uniform(-.52,.52)
  rr=.389+forecourt.uniform(-.02,.058)
  patch(xx+rr*cos(a),yy+rr*sin(a),.048,.012,a+1.57,forecourt.choice(['snow','iceblue','revealgrey']),.012,8)
manhole(47.69,90.58,.32)
manhole(48.17,92.56,.57)
manhole(34.11,91.2,.72)
remnant(47.38,90.68,.216,.065,.93)
for i in range(43):
 xx=forecourt.uniform(32.,50.)
 yy=forecourt.uniform(89.,94.8)
 r=forecourt.uniform(.015,.159)
 remnant(xx,yy,r,r*.315,forecourt.uniform(.6,1.6))
# Thin strips of snow remaining just below the drip line.
for j in range(85):
 u=forecourt.uniform(-7.41,7.41)
 xx,yy,zz=face_south.pt(u,forecourt.uniform(.09,.32),0)
 patch(xx,yy,forecourt.uniform(.08,.63),forecourt.uniform(.06,.15),theta,'snow' if j%3 else 'iceblue',.017+.00008*j,17)
def fracture_line(X,Y,a,count,width,fork=True):
 for n in range(count):
  a+=forecourt.uniform(-.38,.38)
  l=forecourt.uniform(.072,.295)
  x2,y2=X+l*cos(a),Y+l*sin(a)
  w=width*forecourt.uniform(.58,1.07)
  line(X,Y,x2,y2,.005,w*2.7,'coveredge')
  line(X,Y,x2,y2,.006,w,'tar')
  if fork and n%7==2:fracture_line(X,Y,a+forecourt.choice([1.,-1.]),forecourt.randint(2,7),.47*width,False)
  X,Y=x2,y2
fracture_line(49.254,88.12,2.,24,.0092)
fracture_line(47.73,91.01,1.32,17,.0078)
fracture_line(34.74,92.53,-.19,41,.014)
# Landscape. Seasonal bare crowns and patches of evergreen.
# Winter canopy. Tapered branch segments follow a biased random walk towards the light.
def winter(x,y,H,seed,full):
 g=random.Random(seed)
 poplar=1055<=seed<=1060
 def limb(p,q,r,w,m):
  if r>.025:pipe(p,q,r,m,6 if r>.085 else 4,w,False)
  else:
   v=(q-p).normalized()
   side=v.cross(Vector((0,1,0))).normalized()
   side2=side.cross(v)
   vs=[tuple(a+b*c*d) for d in (side,side2) for a,b,c in ((p,-1,r),(q,-1,w),(q,1,w),(p,1,r))]
   poly(vs,[(0,1,2,3),(4,5,6,7)],'twig2')
 def fork(p,az,slope,l,r,dep):
  pitch=max(.18,min(1.42,slope))
  m='bark2' if r>.07 else 'twig'
  mid=p+l*.51*Vector((cos(az)*cos(pitch),sin(az)*cos(pitch),sin(pitch)))
  az+=g.uniform(-.32,.32)
  tilt=min(1.51,pitch+g.uniform(-.12,.28))
  end=mid+l*.49*Vector((cos(az)*cos(tilt),sin(az)*cos(tilt),sin(tilt)))
  if poplar:
   mid+=Vector((g.uniform(-.08,.08),g.uniform(-.08,.08),g.uniform(-.05,.11)))
  limb(p,mid,r,r*.83,m)
  limb(mid,end,r*.83,r*.54,m)
  if dep==0 and full and (seed>2000 or poplar):
   for k in [-1,1]:
    v=end+Vector((cos(az+k)*.375,sin(az+k)*.381,g.uniform(.1,.58)))
    limb(end,v,.013,.004,'twig')
    limb(v,v+Vector((g.uniform(-.25,.25),g.uniform(-.22,.18),.262)),.005,.002,'twig')
  if dep:
   fork(end,az+g.uniform(-.74,.74),tilt+g.uniform(-.4,.36),l*g.uniform(.56,.9),r*.59,dep-1)
   for s in (-1,1):
    fork(mid.lerp(end,g.random()),az+g.uniform(.51,1.95)*s,tilt+g.uniform(-.57,.62),l*g.uniform(.39,.71),r*.46,dep-1)
 start=Vector((x,y,.04))
 for j in range(4):
  top=start+Vector((g.uniform(-.13,.13),g.uniform(-.12,.12),H*(.23 if j==0 else .13)))
  if poplar:
   top+=Vector((g.uniform(-.41,.41),g.uniform(-.4,.4),g.uniform(-.22,.12)))
   limb(start,top,H*(.017-j*.003),H*(.014-j*.003),'bark2')
  else:limb(start,top,H*(.022-j*.004),H*(.017-j*.004),'bark2')
  for i in range(2):
   fork(top,j*2.1+i*3+g.random(),.71+j*.132+g.uniform(-.34,.18),H*(.30-.03*j),H*(.009-.0014*j),3 if full else 2)
  start=top

def tree(x,y,H,seed,planter=False):
 g=random.Random(seed)
 if planter:
  box(x,y,.026,2.32,2.32,.135,'limestone')
  box(x,y,.161,2.08,2.08,.048,'soil')
  for j in range(7):box(x-.9+.3*j,y,.21,.033,2,.033,'base')
  for j in range(7):box(x,y-.9+.3*j,.22,2,.033,.033,'base')
 colliders.append([name,x,y,.05,.55,.55,H*.32,0])
 winter(x,y,H,seed,True)
def fir(x,y,h):
 winter(x,y,h,int((x+y)*65),False)
def seat(x,y,t):
 s=Face(x,y,t)
 for u in [-.93,.93]:
  s.b(u,0,.04,.11,.56,.51,'bronze')
  s.b(u,.24,.45,.09,.08,.68,'bronze')
 for j in range(3):s.b(0,-.19+.193*j,.54,2.48,.178,.081,'seat')
 for j in range(2):s.b(0,.26,.77+.21*j,2.48,.087,.18,'terra')
 colliders.append([name,x,y,.05,2.4,.63,1,t])
# Gate garden. The aerial at 01:24–01:36 shows a chamfer, snow banks, two
# table clearings and a separate low bed on the opposite side of the drive.
group('05 Landscape','Garden')
colors.update(turf='456945',loam='473d36',sod='68764e',reed='97865d',
              kerb='a79891',kerb2='ab9d95',granite='c4b6aa',mortar='726862',
              footing='534946',rimrock='827574',drift='e4e7e6')
garden=random.Random(87926)
deck=.49
edge=-43.65
entrances=(103.5,131.5)
lawn=[(-64.48,77.6),(-51.8,77.6),(edge,86.9),(edge,146.8),(-64.48,146.8)]
island=[(-64.42,54.6),(-57.3,54.6),(-57.3,61.55),(-64.42,61.55)]

def lift(dz,build,*args):
 # Move furniture, roots and their physics together, including table supports.
 vertices=meshes[name][0]; first=len(vertices); start=len(colliders)
 build(*args)
 for i in range(first,len(vertices)):
  x,y,z=vertices[i];vertices[i]=(x,y,z+dz)
 for ob in colliders[start:]:ob[3]+=dz

def raised(points,z):
 poly([(x,y,z) for x,y in points],[tuple(range(len(points)))],'turf')
 for (x,y),(u,v) in zip(points,points[1:]+points[:1]):
  poly([(x,y,.0),(u,v,.0),(u,v,z),(x,y,z)],[(0,1,2,3)],'loam')

def slab(x0,y0,x1,y1,z):
 colliders.append([name,(x0+x1)/2,(y0+y1)/2,0,x1-x0,y1-y0,z,0])

raised(lawn,deck)
raised(island,.21)
slab(*island[0],*island[2],.21)
slab(lawn[0][0],lawn[2][1],*lawn[3],deck)
slab(*lawn[0],lawn[1][0],lawn[2][1],deck)
# One rectangle inset along the hypotenuse fills the remaining triangular
# corner exactly. Its other edges overlap the two level slabs above.
a,b=map(Vector,lawn[1:3])
t=(b-a).normalized()
c=(a+b)*.5+Vector((-t.y,t.x))*3.5
colliders.append([name,c.x,c.y,0,(b-a).length,7,deck,atan2(t.y,t.x)])

def border(p,q,z,drifts=True):
 x,y=p;u,v=q
 l=math.hypot(u-x,v-y); f=Face(x,y,atan2(v-y,u-x))
 n=max(1,round(l/1.18));w=l/n
 # Recessed plinth, sawn granite joints, drip groove and chamfered coping.
 f.b(l/2,.105,.004,l,.262,z-.005,'mortar')
 f.b(l/2,.110,.003,l,.312,.064,'footing')
 f.b(l/2,.110,z-.093,l,.308,.027,'footing')
 for j in range(n):
  s=(j+.5)*w
  f.b(s,.099,.064,w-.009,.277,z-.157,garden.choice(['kerb','kerb2','kerb']))
  section=[(-.081,z-.066),(-.081,z+.019),(-.067,z+.033),(.307,z+.033),(.321,z+.019),(.321,z-.066)]
  vs=[f.pt(s+side*(w-.009)/2,d,h) for side in (-1,1) for d,h in section]
  poly(vs,[(k,6+k,7+k,k+1) for k in range(5)]+[tuple(range(6)),tuple(range(11,5,-1))],
       garden.choice(['granite','granite','limestone']))
 if not drifts:return
 # Contoured strips taper into the ground at either end. Leave the cap visible.
 count=math.ceil(l/.153)
 vs=[];fs=[];ms=[]
 for j in range(count+1):
  s=j*l/count; k=max(.012,min(1.,s*.86,(l-s)*.86))
  depth=.81+.22*sin(s*.65)+garden.uniform(-.18,.17)
  h=(.136+.065*sin(s*.91)+garden.uniform(-.066,.052))*k
  for i,(d,r) in enumerate([(.24,0),(.36,.78),(.53,1.),(.73,.74),(1.03,.27),(1.26,0)]):
   vs.append(f.pt(s,.28+(d-.28)*depth*k,z-.008+h*r))
   if i and j:
    j0=len(vs)-1
    shade='drift' if i in (1,5) else 'snow'
    fs.extend([(j0-7,j0-1,j0),(j0-7,j0,j0-6)])
    ms.extend([shade,shade])
 poly(vs,fs,ms)
 for j in range(int(9*l)):
  s=garden.uniform(.23,l-.23); d=garden.uniform(.46,1.62)
  X,Y,_=f.pt(s,d,z)
  r=garden.uniform(.026,.128)
  patch(X,Y,r,r*.59,f.a,garden.choice(['snow','iceblue','drift']),z+.009+garden.random()*.009,8)

for j in (0,2,3):border(island[j],island[(j+1)%4],.21,False)
border(island[1],(-57.3,55.071),.21,False)
border((-57.3,56.809),island[2],.21,False)
for j in (0,1,3,4):border(lawn[j],lawn[(j+1)%5],deck,j!=4)
for y0,y1 in zip([86.9]+[y+1.48 for y in entrances],[y-1.48 for y in entrances]+[146.8]):
 border((edge,y0),(edge,y1),deck)

def stroll(points,w,h):
 # Smooth, shallow S curves from chained cubic Bezier segments.
 vs=[];faces=[]
 for i in range(0,len(points)-1,3):
  a,b,c,d=map(Vector,points[i:i+4])
  for j in range(1 if i else 0,25):
   t=j/24;u=1-t
   p=u**3*a+3*u*u*t*b+3*u*t*t*c+t**3*d
   tangent=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized()
   right=Vector((tangent.y,-tangent.x))
   for s in (1,-1):
    q=p+right*(s*w*.5)
    vs.append((q.x,q.y,h))
   k=len(vs)
   if k>2:faces.append((k-4,k-2,k-1,k-3))
 poly(vs,faces,'sand')
stroll([(-56,82),(-50,82),(-51,92),(-48.9,94),(-46,97),(-49,104),(-50,108),
        (-52,115),(-47,117),(-48.9,123),(-51,131),(-49,134),(-50,138),
        (-51,141),(-56,144),(-58,141)],1.24,deck+.009)
stroll([(-56,82),(-63,82),(-59,91),(-60,97),(-62,109),(-58,115),(-60,123),
        (-62,130),(-61,139),(-58,141)],1.06,deck+.011)
for i,y in enumerate([94,108,123,138]):
 x=-48.9 if i%2==0 else -50
 stroll([(x,y),(-54,y-3.5),(-56,y+2),(-60,y)],1.06,deck+.013)
 cyl(x,y,deck+.008,1.79,.011,'sand',36)
 cyl(-60,y,deck+.007,1.24,.01,'sand',28)
for x,y in [(-56,82),(-58,141)]:cyl(x,y,deck+.008,1.79,.011,'sand',36)
for y in entrances:
 # Three steps and a continuous grade for capsule movement, like the flag dais.
 run=1.17
 for j in range(3):
  x=edge+run-(j+.5)*run/3
  box(x,y,0,run/3,2.96,(j+1)*deck/3,'kerb')
  for k in (-1,1):box(x+.013,y+k*.74,(j+1)*deck/3-.031,run/3+.026,1.471,.036,'granite')
 pitch=atan2(deck,run)
 colliders.append([name,edge+run/2-.05*sin(pitch),y,deck*.5-.05*cos(pitch)-.05,
                   2.96,math.hypot(run,deck),.10,pi/2,pitch])
 plane(edge-2.75,y,deck+.022,5.5,2.94,'sand')
 plaza=y-4.2
 box(-48.8,plaza,deck+.007,6.9,6.55,.019,'walk')
 for k in (-1,1):
  lift(deck-.029,table,-48.5,plaza+1.08*k,0)
  lift(deck-.014,seat,-51.68,plaza+1.42*k,pi/2)
  lift(deck-.014,seat,-48.6,plaza+3.01*k,pi if k<0 else 0)
for x,y,t in [(-50,95.9,0),(-52,108.7,.65),(-50,121.3,pi),(-51.7,139,.94),(-56.6,80.35,pi)]:
 lift(deck-.025,seat,x,y,t)

# Keep the original random stream for trees elsewhere in the campus.
for j in range(7):
 for k in (-1,1):
  x=-54+6*k+rng.random()*3
  y=68+j*12.8+rng.uniform(-4,4)
  H=rng.uniform(7.2,11.6)
  if j==0: x,y=(-59.55,58.6) if k<0 else (-53.9,79.2)
  elif j==1:x,y=(-62.65,80.48) if k<0 else (-46.9,85.65)
  elif k>0:x,y=-45.48+.54*sin(j),[0,0,91.45,106.85,119.77,134.45,144.81][j]
  else:x,y=x-.21,min(145.45,y)
  lift((.21 if y<70 else deck)-.055,tree,x,y,H,452+2*j+k)
 if j in (0,3,5):lift(deck-.055,fir,-62.8,86.65+j*8,6.18)
for j,(x,y) in enumerate([(-56.7,86.8),(-52,90.6),(-54.8,101.6),(-62.5,111.7),
                          (-55.8,113.5),(-53.3,124),(-62.8,134.5),(-55,136),(-51,145.2)]):
 h=garden.uniform(7.2,11.)
 if j%2==0:
  colliders.append([name,x,y,deck,.55,.55,h*.32,0])
  lift(deck-.055,winter,x,y,h,2210+j,False)
 else:lift(deck-.055,tree,x,y,h,2210+j)
lift(.21-.04,seat,-62.95,58.6,pi/2)

# Broken edges of sod, seed heads and windblown leaves along the snow line.
for a,b in [(lawn[0],lawn[1]),(lawn[1],lawn[2])]+[((edge,y0),(edge,y1)) for y0,y1 in
                                                   [(87,101.9),(105.1,129.9),(133.1,146.6)]]+[(island[1],island[2])]:
 z=.21 if a[1]<70 else deck
 l=math.dist(a,b);f=Face(*a,atan2(b[1]-a[1],b[0]-a[0]))
 for j in range(int(l*8)):
  s=garden.uniform(.35,l-.35);v=garden.uniform(.46,1.46)
  for _ in range(4):
   x,y,_=f.pt(s+garden.uniform(-.11,.11),v+garden.uniform(-.13,.13),z)
   t=garden.random()*pi*2
   r=garden.uniform(.039,.145)
   u=.013*cos(t);w=.013*sin(t)
   poly([(x-u,y-w,z-.002),(x+u,y+w,z-.002),(x-3*w,y+3*u,z+r)],[(0,1,2)],
        garden.choice(['turf','reed','sod','sod']))
  x,y,_=f.pt(s,garden.uniform(-.74,-.095),.0)
  r=garden.uniform(.024,.082)
  patch(x,y,r,r*.52,garden.random()*pi,garden.choice(['twig','loam','wood','soil']),.008,7)
# The 01:26 frontal and 01:35 oblique views show a narrower wicket beside
# the two main leaves, urn-shaped finials and a blue plinth on the white lodge.
group('05 Landscape','Garden entrance')
colors.update(leaf='191d24',gilt='d3a45c',brass='a17d46',plaster='f5f4e9',
              cobalt='225071',sapphire='32618a',sill='969691',bordeaux='832e43',
              wine='6a2437',lip='492534',flute='953a4c',pedestal='857768',postgold='e5c476',postline='e4d8c1')
def post(y):
 x=-65
 box(x,y,.0,1.06,1.06,.18,'pedestal')
 box(x,y,.18,.991,.991,.16,'postline')
 box(x,y,.34,.91,.91,3.45,'postgold',hit=True)
 for i in range(4):
  f=Face(x,y,i*pi/2)
  for k in (-1,1):
   f.b(.411*k,.451,.34,.109,.061,3.44,'postline')
   f.b(.345*k,.461,.43,.026,.029,3.18,'postgold')
  for z in [.41,3.61]:f.b(0,.457,z,.73,.038,.032,'honey')
  f.b(0,.474,3.70,.94,.05,.069,'plaster')
 for z,w,h,m in [(3.78,.99,.125,'plaster'),(3.905,1.105,.1,'postline'),(4.005,1.14,.062,'sill'),
                 (4.067,.97,.09,'plaster'),(4.157,.76,.056,'postline'),(4.213,.54,.081,'plaster')]:
  box(x,y,z,w,w,h,m)
 # Turned stone vase, built as one continuous lathed profile.
 profile=[(.20,0),(.2,.06),(.123,.09),(.1,.138),(.196,.221),(.216,.293),(.216,.36),
          (.133,.401),(.094,.511),(.094,.59),(.16,.632),(.16,.671),(.085,.698),(.008,.716)]
 vs=[];faces=[]
 for j,(r,h) in enumerate(profile):
  for k in range(16):
   a=k*pi/8
   vs.append((x+r*cos(a),y+r*sin(a),4.294+h))
   if j:
    m=16*(j-1)+k;n=16*(j-1)+(k+1)%16
    faces.append((m,n,n+16,m+16))
 poly(vs,faces,'plaster')

for y in [69.,76.]:post(y)
for side in (-1,1):
 f=Face(-65,72.5+side*1.529,pi/2)
 for z in [.105,.294,1.943,2.112]:f.b(0,0,z,3.027,.086,.069,'leaf')
 for s in (-1,1):f.b(1.467*s,0,.086,.092,.118,2.12,'leaf')
 for j in range(19):
  u=(j-9)*.15
  f.b(u,0,.154,.031,.036,2.097,'leaf')
  cyl(*f.pt(u,0,2.212),.029,.052,'milled',6)
  cyl(*f.pt(u,0,2.264),.046,.118,'leaf',5,.003)
 for z in [.357,1.932]:f.b(0,-.045,z,2.89,.032,.017,'brass')
 for j in range(4):
  u=(j-1.5)*.683
  # Forged scrolls and central leaf ornaments. Keep the distant pattern legible.
  for s in (-1,1):
   points=[f.pt(u,-.068,.934),f.pt(u+.128*s,-.068,.967),f.pt(u+.231*s,-.068,1.079)]
   for i in range(18):
    t=i/17
    angle=-.51+t*2.45*pi
    r=.195-.164*t
    points.append(f.pt(u+s*(.144+r*cos(angle)),-.068,1.328+r*sin(angle)))
   for p,q in zip(points,points[1:]):pipe(p,q,.018,'gilt',5,closed=False)
   pipe(points[-2],points[-1],.021,'brass',6,.037)
   pipe(f.pt(u,-.071,1.53),f.pt(u+.078*s,-.071,1.638),.035,'brass',6,.008)
  pipe(f.pt(u,-.068,.861),f.pt(u,-.068,1.71),.025,'gilt',6)
  cyl(*f.pt(u,-.068,1.635),.052,.148,'gilt',6,.002)
  for z in (.91,1.163):pipe(f.pt(u,-.096,z),f.pt(u,-.122,z),.049,'gilt',8,.032)
 for h in [.31,1.93]:
  cyl(*f.pt(side*1.488,-.067,h),.059,.162,'milled',10)
  f.b(side*1.361,-.075,h+.042,.33,.035,.076,'leaf')
for y in [72.46,72.54]:
 box(-65,y,.038,.136,.078,2.86,'leaf')
 cyl(-65,y,2.89,.079,.16,'leaf',6,.014)
# The side opening has its own white lintel and narrow iron leaf.
box(-65,66.89,0,.39,.24,2.61,'plaster')
box(-65,67.72,2.186,.56,1.91,.406,'plaster')
box(-65,67.72,2.592,.68,1.93,.076,'chalk')
for y in [67.061,68.463]:box(-65,y,.04,.09,.078,2.16,'leaf')
for y in row(67.153,68.37,10):box(-65,y,.058,.031,.029,2.08,'leaf')
for z in [.086,.37,1.904,2.101]:box(-65,67.76,z,.079,1.41,.061,'leaf')

# The lodge walls stop at the reveals. Glazing is recessed, with a deep sill,
# powder-coated rails, glazing beads, a transom and two partly drawn curtains.
gx,gy=-61.88,64.77
half=2.39
colliders.append([name,gx,gy,0,half*2,half*2,3.61,0])
for z,w,h,m in [(.0,4.89,.13,'footing'),(.13,4.83,.639,'cobalt'),(.769,4.87,.074,'sapphire'),
                (.843,4.85,.067,'plaster'),(.91,4.83,.048,'cobalt'),(.958,4.78,.234,'plaster'),
                (2.619,4.78,.717,'plaster'),(3.336,4.84,.079,'chalk'),(3.415,4.93,.09,'plaster'),
                (3.505,5.,.074,'cream'),(3.579,5.16,.092,'plaster'),(3.671,5.23,.067,'lip')]:
 box(gx,gy,z,w,w,h,m)
for i in range(4):
 f=Face(gx,gy,i*pi/2)
 w=1.828 if i%2 else 1.94
 d=half
 for s in (-1,1):
  f.b(s*(w/2+d-.104)/2,d-.104,1.192,d-w/2-.104,.208,1.427,'plaster')
  f.b((d-.055)*s,d-.055,1.192,.11,.11,1.427,'plaster')
  f.b((w/2-.042)*s,d-.09,1.192,.084,.117,1.427,'leaf')
  f.b(s*w*.235,d-.203,1.235,w*.462,.03,1.34,'deep')
  f.b(s*(w*.5-.127),d-.176,1.26,.114,.019,1.297,'shade')
  for h in [1.315,2.277]:
   f.b(s*w*.234,d-.13,h,w*.437,.073,.023,'milled')
 for h in [1.192,2.294,2.54]:f.b(0,d-.086,h,w,.103,.079,'leaf')
 f.b(0,d-.096,1.19,.065,.14,1.429,'leaf')
 f.b(.051,d-.067,1.25,.024,.091,1.085,'milled')
 for s in [-1,1]:
  f.b(.078*s,d-.091,1.87,.151,.073,.023,'milled')
  for h in [1.415,2.164]:f.b(s*(w*.5-.095),d-.031,h,.029,.034,.115,'milled')
 f.b(.055,d+.008,1.679,.027,.037,.139,'sill')
 f.b(0,d-.035,1.148,w+.13,.376,.068,'sill')
 f.b(0,d+.131,1.151,w+.175,.054,.047,'milled')
 f.b(0,d+.127,3.573,5.105,.111,.115,'plaster')
 f.b(0,d+.183,3.615,5.19,.035,.045,'sill')
 for u in row(-2.33,2.33,9):f.b(u,d+.125,3.483,.051,.14,.116,'cream')
 if i==2:
  f.b(-1.679,d+.023,.035,1.056,.156,2.673,'milled')
  f.b(-1.679,d+.109,.113,.907,.036,.842,'cobalt')
  f.b(-1.679,d+.112,1.038,.891,.041,1.537,'glass')
  f.b(-1.33,d+.174,.924,.04,.061,.27,'limestone')
  f.b(-1.679,d+.181,.018,1.246,.42,.083,'rimrock')
 # Red folded metal roof, each rib ends at its own hip rather than in mid-air.
 pitch=1.154/2.652
 def roof_pt(u,v,h):return f.pt(u,v,3.74+(2.652-v)*pitch+h)
 poly([roof_pt(0,0,0),roof_pt(-2.652,2.652,0),roof_pt(2.652,2.652,0)],[(0,2,1)],'bordeaux')
 for j,u in enumerate(row(-2.526,2.526,35)):
  k=abs(u)+.036
  coords=[(-.032,.001),(-.017,.031),(.015,.031),(.032,.001)]
  vs=[roof_pt(u+a,v,h) for v in (k,2.652) for a,h in coords]
  poly(vs,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(4,5,6,7)],['wine','flute','wine','lip'])
 pipe(roof_pt(0,0,.016),roof_pt(2.652,2.652,.016),.052,'wine',8)
 f.b(0,2.635,3.68,5.305,.074,.082,'wine')
cyl(gx,gy,4.883,.134,.076,'wine',12,.067)
# Rain leaders turn in under the eaves, with clips and short spouts at grade.
for x,y,s in [(gx+2.483,gy-2.166,1),(gx-2.483,gy+2.166,-1)]:
 pipe((x,y,.24),(x,y,3.364),.043,'slate',10)
 pipe((x,y,3.362),(x+.11*s,y,3.606),.044,'sill',10)
 pipe((x,y,.249),(x+.149*s,y,.111),.046,'slate',10)
 for z in [.364,1.02,2.04,3.24]:
  cyl(x,y,z,.057,.05,'sill',10)
  box(x-.042*s,y,z,.147,.047,.038,'milled')
# Small glazed shelter and its landing at the back of the low bed.
sx,sy=-62.64,55.94
box(sx,sy,.203,2.95,2.36,2.393,'cream',hit=True)
for i in (-1,1):
 for j in (-1,1):box(sx+1.45*i,sy+1.136*j,.21,.135,.149,2.427,'mill')
box(sx,sy,2.59,3.37,2.81,.129,'milled')
hip(sx,sy,3.36,2.79,2.71,.675,'slate',False)
box(-59.26,sy,.208,3.86,1.691,.028,'walk')
for j in range(2):
 box(-56.8125-.325*j,sy,.001,.325,1.738,.109*(j+1),'rimrock')
 box(-56.8-.325*j,sy,.081+.109*j,.35,1.738,.031,'granite')
pitch=atan2(.21,.65)
colliders.append([name,-56.975-.05*sin(pitch),sy,.105-.05*cos(pitch)-.05,
                  1.738,math.hypot(.65,.21),.10,pi/2,pitch])
# Two slender faded paint marks converge visually toward the gate.
for s in (-1,1):
 y=72.5+s*2.95
 for k in range(12):
  x=-62.45+k*1.46
  plane(x,y,.006,1.46,.057,'pave' if k%5==2 else 'revealgrey')
line(-46.01,69.55,-46.01,75.45,.006,.057,'pave')
group('05 Landscape','Garden')
for j in range(6):
 x=-29.5+j*3.63;y=147+2.75*math.sin(j*.8)
 tree(x,y,8.3+rng.random()*2,90+j,True)
group('05 Landscape','Courtyard trees')
for j,(x,y) in enumerate([(-36,25),(-36,-10.55),(-36,4.4),(10,39),(14,39),(21,37),(25,39),(31,41),(-10,62),(-22,64),(-36,62),(-47,60),(-14,73.5),(-25,73),(-35,73.5),(-59,-12),(-59,8),(-59,27),(-59,-35),(-59,-49),(-39,-49),(-30,-49),(-25,-47),(-9,-51),(-52,-63),(-12,-64),(39,-22)]):
 tree(x,y,rng.uniform(7.1,11.13),44+j,True)
# Winter poplars along the existing light strip, off the red playing surface.
for j,(ty,h) in enumerate([(92.11,11.45),(97.38,13.16),(103.67,11.21),(110.31,12.78),(115.74,13.56),(121.72,11.98)]):
 tree(-1.27+.258*sin(ty),ty,h,1055+j)
for j in range(7):seat(-61.4,-41+j*14,pi/2)
seat(17,38,0);seat(27,38,0);seat(-30,64,pi)
for j in range(10):fir(51,-54+12*j,4.66+rng.random()*3)
for j in range(7):fir(-63,-55+16*j,4.85+rng.random()*2)
group('05 Landscape','South grove')
for j,(x,y,h) in enumerate([(39.91,-29.61,9.21),(8.54,-30.17,10.34),(13.23,-48,13.68),(19.11,-49,13.2),(46.05,-48.8,12.83),(43.25,23,14.14),(48.29,16,12.42),(14,43.45,8.2)]):
 if j<2:
  tree(x,y,h,2001+j)
  cyl(x,y,.034,.229,1.24,'ivory',8,.182)
 else:winter(x,y,h,2001+j,True)
group('05 Landscape','Path lighting')
for x,y,k in [(-44.74,88.15,1),(-44.74,128.15,1),(-1.69,87,-1),(-1.69,126,-1),(-49.81,81.28,1),(-61,-24,1),(31,48,-1),(-41,-65,1)]:
 z=deck-.03 if x<-43 and y>77 else 0
 cyl(x,y,z+.03,.17,.81,'base')
 cyl(x,y,z+.84,.095,6.18,'steel',8,.063)
 for i in [-1,1]:
  pipe((x,y,z+6.89),(x+i*1.14,y,z+7.39),.048,'steel')
  box(x+i*1.11,y,z+7.36,.91,.35,.12,'ivory')
  box(x+i*1.11,y,z+7.47,1,.41,.09,'steel')
group('05 Landscape','Boundary coping')
colliders.append([name,-65,71.44,0,.36,9.16,2.48,0])
for x0,y0,x1,y1 in [(-65,-67,-65,66.89),(-65,76.,-65,155),(-65,155,52,155),(52,155,52,-67),(52,-67,-65,-67)]:
 beam(x0,y0,x1,y1,.025,.42,.42,'sand',True)
 beam(x0,y0,x1,y1,.44,.47,.12,'ivory')
 for zz in [.84,1.24]:beam(x0,y0,x1,y1,zz,.05,.054,'steel')
 for t in row(0,1,round(math.hypot(x1-x0,y1-y0)/.20)):
  box(x0+t*(x1-x0),y0+t*(y1-y0),.56,.021,.021,.971,'charcoal')
 for t in row(0,1,round(math.hypot(x1-x0,y1-y0)/4.6)+1):
  x=x0+t*(x1-x0);y=y0+t*(y1-y0)
  box(x,y,.49,.37,.37,1.08,'ochre')
  box(x,y,1.56,.5,.5,.17,'cream')
# Outer district is scenic and fictional. No play-area collision outside the existing perimeter.
cityrng=random.Random(8808)
R=cityrng
group('06 Horizon','Roads')
plane(-6,44,-.13,1550,1550,'road')
for a,l,X,Y in [(0,213,-5,169),(0,213,-5,-81),(pi/2,235,-80,43),(pi/2,235,66,43)]:
 f=Face(X,Y,a)
 for j in (-1,1):
  f.b(0,11.6*j,-.14,l,4,.202,'walk')
  f.b(0,9.7*j,-.06,l,.26,.201,'ivory')
  for c in row(-l/2,l/2,round(l/6)):
   for y in (3.4,6.7):f.b(c,y*j,-.121,2.63,.124,.01,'stripe')
 for j in (-1,1):f.b(0,.14*j,-.115,l,.094,.009,'amber')
 for k in range(17):
  u=R.uniform(-l*.46,l*.46)
  v=R.choice([-1,1])*R.choice([1.89,5.07,8.39])
  c=R.choice(['chalkrim','taxi','clad','black','mid','white','maroon'])
  f.b(u,v,.18,4.3,1.84,.64,c)
  f.b(u,v,.82,2.58,1.74,.55,'darkglass')
  f.b(u,v,1.34,2.41,1.78,.106,c)
  for side in (-1,1):
   f.b(u+.23,v+.88*side,.83,.138,.05,.57,c)
   for side2 in (-1,1):
    f.b(u+side*2.16,v+.61*side2,.51,.025,.44,.15,'white' if side>0 else 'flag')
    pipe(f.pt(u+side*1.36,v+side2*.69,.23),f.pt(u+side*1.36,v+side2*.979,.23),.331,'wblack',10)
    pipe(f.pt(u+side*1.36,v+side2*.98,.23),f.pt(u+side*1.36,v+side2*.99,.23),.187,'slate',9)
 for u in row(-l*.45,l*.45,10):
  t=-10.7
  cyl(*f.pt(u,t,0),.102,7.68,'slate',7,.065)
  pipe(f.pt(u,t,7.68),f.pt(u,t+2.4,8.11),.065,'slate',6)
  f.b(u,t+2.66,8.04,.45,1.18,.16,'base')
  winter(*f.pt(u+6,11.44,0)[:2],R.uniform(7,14),R.randint(0,10000),False)
def block(x,y,w,d,h,c,a=0,style=0):
 f=Face(x,y,a)
 f.b(0,0,-.26,w,d,h+.22,c)
 f.b(0,0,.02,w+.31,d+.31,.66,'base')
 f.b(0,0,3.023,w+.77,d+.77,.29,'slate')
 f.b(0,0,h-.42,w+.71,d+.71,.54,'slate')
 f.b(0,0,h+.13,w+.36,d+.36,.31,'con')
 for j in range(4):
  f.b(R.uniform(-w*.39,w*.39),R.uniform(-d*.37,d*.37),h+.36,1 if j else w*.25,1.2 if j else 5,R.uniform(.44,2.1),'slate' if j else c)
 for k in range(4):
  W,D=(w,d) if k%2==0 else (d,w)
  b=Face(x,y,a+k*pi*.5)
  if b.pt(0,1,0)[0]*x+b.pt(0,1,0)[1]*(y-44)>x*x+y*(y-44)+20:continue
  n=round(W/2.91)
  for floor in range(int(h//3.08)):
   z=.62+floor*3.08
   if style==1:
    b.b(0,D/2+.04,z,W-.76,.138,1.95,'cityglass' if floor%4 else 'skyglass')
   else:
    for i in range(n):
     u=(i+.5)*W/n-W/2
     bay=i%5 in (0,1) and style==0
     off=.64 if bay else .064
     glass=R.choice(['cityglass','darkglass','darkglass','skyglass','cityglass'])
     if bay:b.b(u,D*.5+.29,z-.55,W/n-.015,.66,3.08,'con' if floor%3 else c)
     b.b(u,D/2+off,z,2.62 if bay else 1.65,.16,1.81,'chalkrim' if style==0 else 'grit')
     b.b(u,D/2+off+.09,z+.089,2.45 if bay else 1.49,.07,1.61,glass)
     b.b(u,D/2+off+.13,z+.068,.071,.031,1.68,'chalkrim' if style==0 else 'slate')
     if bay:b.b(u,D/2+off+.092,z-.23,2.77,.135,.28,'lightglass')
     if R.random()<.19:b.b(u+.45,D/2+off+.095,z-.51,.76,.55,.46,'pale')
 if style==1:
  for i in range(round(w/2.5)):f.b(-w/2+1+i*2.5,d/2+.085,0,.091,.121,h,'slate')
group('06 Horizon','Apartment district')
for x in (96,-115):
 for j in range(6):
  y=-61+40*j
  if x==96 and j==1:
   block(x+32,y-5,16.9,17.1,37.7,'mid',pi*.57)
   continue
  block(x+R.uniform(-8,5),y,36,15,3.08*R.randint(3,5)+1,R.choice(['mid','rust','pale','con','brickwall']),pi*.5+R.uniform(-.12,.12))
for y in (202,-110):
 for j in range(5):block(-92+j*44,y+R.uniform(-6,9),39,16,3.08*R.randint(3,5)+1,R.choice(['con','mid','rust','pale']),R.uniform(-.14,.14))
group('06 Horizon','Civic spire')
block(-127,65,105,20,22.1,'mid',pi/2,2)
block(-114,65,19,12,34.2,'mid',pi/2,2)
for j in range(3):
 b=13-j*3.21
 box(-114,65,34+j*3.7,b,b,3.7,'mid')
 box(-114,65,37.45+j*3.7,b+1.9,b+1.9,.48,'slate')
 for k in range(4):
  f=Face(-114,65,k*pi/2)
  for u in row(-b*.39,b*.39,5):f.b(u,b*.5,34.35+3.7*j,.71,.25,2.76,'cityglass')
cyl(-114,65,45,.58,13,'slate',10,.09)
block(31,251,35,23,76,'con',.033,1)
group('06 Horizon','City silhouette')
for ring,cnt in ((257,34),(382,53),(553,74)):
 for j in range(cnt):
  t=j*pi*2/cnt
  rad=ring+R.uniform(-23,28)
  x,y=cos(t)*rad-5,sin(t)*rad+44
  if abs(x-31)<45 and abs(y-251)<40:continue
  w,d=R.uniform(15,34),R.uniform(16,29)
  h=R.uniform(21,59) if ring==257 else (R.uniform(28,75) if ring==382 else R.uniform(38,110))
  if x>0 and y<38:h*=.553
  c=R.choice(['mid','con','frost','clad','grit','pale'])
  box(x,y,-.31,w,d,h,c)
  box(x,y,h-.45,w*.56,d*.45,3.3,c)
  box(x,y,h-.51,w+.5,d+.5,.41,'grit')
  if j%4 in (0,1):
   box(x+2,y,h+2.5,w*.26,d*.26,1.92,'con')
   cyl(x+3,y,h+4.2,.21,5.1,'grit',6,.04)
  for i in range(1,int(h//3.54)):
   box(x,y,i*3.54,w+.09,d+.09,1.39,'cityglass' if ring==257 else 'slate')
  for side in (-1,1):
   for i in row(-.48,.48,7):
    box(x+i*w,y+side*d*.5,0,1.2,.55,h,c)
    box(x+side*w*.5,y+i*d,0,.55,1.2,h,c)
# A thin trim strip, flashing and hardware catch raking light at eye level.
group('07 Conservation','Courtyard joinery')
detail_rng=random.Random(671)
def service(s,half,h,kind=0):
 g=detail_rng
 # Two linked rainwater channels, stone thresholds, individual cast-iron gratings.
 count=int(2*half/1.27)
 s.b(0,.39,.024,half*2,.76,.039,'limestone')
 s.b(0,.81,.022,half*2,.125,.037,'iron')
 for i in range(count):
  u=half*((i+.5)*2/count-1)
  s.b(u,.385,.05,2*half/count-.009,.749,.019,g.choice(['coping','limestone','chalkrim','walk','walk']))
  if i%4:
   s.b(u,.817,.054,half*2/count-.009,.097,.012,'coping')
  else:
   for j in range(19):s.b(u+((j+.5)/19-.5)*2*half/count,.818,.059,.025,.128,.012,'slate')
 # Cable conduit with periodic straps and covered boxes.
 z=3.606 if kind==0 else h-.777
 pipe(s.pt(-half,.074,z),s.pt(half,.074,z),.022,'coping',6)
 for u in row(-half+.17,half-.17,round(half*1.16)):
  s.b(u,.05,z-.051,.031,.108,.103,'bronze')
 for sign in [-1,1]:
  u=(half-.278)*sign
  pipe(s.pt(u,.064,.43),s.pt(u,.064,z),.017,'iron',6)
  s.b(u,.093,1.26,.263,.148,.367,'coping')
  s.b(u,.17,1.277,.236,.011,.34,'limestone')
  for j in range(5):s.b(u,.185,1.308+.019*j,.166,.015,.009,'base')
  for j in range(5):
   s.b(u,.074,.65+j*.59,.063,.094,.032,'bronze')
 for u in row(-half+1.44,half-1.44,round(half/3.8)):
  s.b(u,.204,.12,.628,.095,.223,'iron')
  for j in range(5):s.b(u,.251,.138+j*.038,.578,.037,.014,'coping')
 # Small dry leaves in irregular eddies along the pavement, away from the playing area.
 for j in range(int(half*1.63)):
  a=g.uniform(-half,half)
  for i in range(g.randint(3,12)):
   u=a+g.gauss(0,.32);v=.29+abs(g.gauss(0,.69));r=g.uniform(.032,.082);ang=g.uniform(-pi,pi)
   vs=[]
   for p,q,dz in [(-1,0,.005),(-.36,.38,.009),(.28,.57,.011),(1,0,.002),(.26,-.5,.016),(-.59,-.38,.004),(0,0,.001)]:
    vs.append(s.pt(u+(p*cos(ang)+q*sin(ang))*r,v+(q*cos(ang)-p*sin(ang))*r,(.071 if v<.9 else .032)+dz+(j%6)*.0008))
   poly(vs,[(6,(k+1)%6,k) for k in range(6)],g.choice(['soil','wood','bark','darkgold','bronze','buff','twig']))
for f,hh,h,kind in [(Face(30.3,-31.3,0),19.22,7.3,0),(Face(36,-18.7,pi/2),7.2,7.22,1),(Face(36,2.66,pi/2),8.21,7.22,1),(Face(36,31.55,pi/2),13.3,7.22,1),(Face(31.45,-8.2,pi/2),2.55,9.55,1),(Face(-18.5,33,pi),22.35,11.4,1),(Face(-18.5,-30.6,0),22.35,11.4,1),(Face(-.4,71.8,pi/2),19.6,11.35,1),(Face(-41,30.5,-pi/2),22.4,11.4,1),(Face(-41,-30.5,-pi/2),22.4,11.4,1),(Face(33.5-7.5*cos(.345),123.5-7.5*sin(.345),.345+pi/2),26.91,5.23,1)]:
 service(f,hh,h,kind)
# Hinges, glazing, lock plate, kick strips and push bars on the three glazed doors.
for f,w in [(Face(30.3,-31.3,0),3.83),(Face(33.5,14.49,pi/2),2.4),(Face(36,-2.1,pi/2),2.29),(Face(36,18.5,pi/2),2.29),(Face(36,38.5,pi/2),2.29)]:
 f.b(0,.49,.025,w+.18,1.72,.071,'slate')
 f.b(0,1.44,.055,w*.87,.915,.044,'iron')
 for i in range(23):f.b(0,1.05+i*.036,.099,w*.84,.02,.004,'base')
 for k in [-1,1]:
  x=k*.25*w
  for z in [.359,.69,1.791,1.965]:f.b(x,.871,z,.065,.03,.109,'coping')
  f.b(k*w*.128,.874,.115,w*.218,.014,.194,'coping')
  f.b(k*w*.128,.88,.814,w*.23,.012,.035,'ivory')
  f.b(k*w*.128,.88,1.61,w*.23,.012,.035,'ivory')
  for z in [1.016,1.394]:
   pipe(f.pt(k*.12,.839,z),f.pt(k*.12,.989,z),.018,'iron')
  pipe(f.pt(k*.12,.989,1.011),f.pt(k*.12,.989,1.4),.016,'coping')
 f.b(.039,.889,1.196,.044,.032,.099,'base')
 pipe(f.pt(.039,.891,1.191),f.pt(.039,.911,1.191),.01,'iron')
# Deep jambs, individual glazing beads and operable vent details facing the courtyard.
def tooling(f,u,z,w,h):
 for t in (-1,1):
  f.b(u+t*(w/2+.034),.085,z-.031,.047,.197,h+.098,'honey')
  f.b(u+t*(w/2-.056),.085,z+.018,.012,.065,h-.045,'coping')
  for dz in (.193,h-.265):
   f.b(u+t*(w*.5-.028),.112,z+dz,.024,.041,.083,'iron')
 f.b(u,.121,z-.056,w+.18,.231,.056,'coping')
 f.b(u,.23,z-.068,w+.188,.032,.04,'base')
 f.b(u,.062,z+h+.054,w+.21,.206,.107,'honey')
 f.b(u,.111,z+.488*h,.087,.056,.023,'iron')
for j,u in enumerate(row(-17.51,17.51,13)):
 f=Face(30.3,-31.3,0)
 tooling(f,u,4.212,1.144,2.25)
 if j!=6:tooling(f,u,.918,1.12,2.238)
for u in [-7.76,-4.35,-.94]:tooling(Face(36,9.5,pi/2),u,.73,1.98,4.79)
# Snow guards on ridge, gabled vent and split metal roof seams.
for j in range(74):
 x=16.99+j*.357
 pipe((x,-31.02,7.383),(x,-38.578,10.582),.014,'coping',5,closed=False)

group('03 Athletics','Competition board')
parts=json.loads((Path(__file__).parent/'Library'/'HeadAssembly.json').read_text())
poly(*parts)
for i in range(6):
 a=pi*(i+.5)/3
 x,y=.399+.232*cos(a),.232*sin(a)
 pipe((x,y,-.006),(x,y,-.026),.0045,'red',7)
 pipe((x-.009*sin(a),y+.009*cos(a),-.023),(x+.009*sin(a),y-.009*cos(a),-.023),.0045,'net',7)
# Keep existing static-mesh identifiers stable in the matching FBX export.
meshes['Garden entrance']=meshes.pop('Garden entrance')
# Write packed glTF. One material per finish, planar UVs in metres. Normals are flat on the architectural surfaces.
import struct
from array import array
from collections import defaultdict
buckets={}
for cat,names in {
 'Powder':'iceblue snow drift',
 'Gable':'milk plaster postgold postline',
 'Roof':'slateblue slateblue2 slateblue3 folded ridgeblue',
 'Sport':'green edge court key outer blue',
 'Track':'track track2 lines stripe',
 'Brick':'goldbrick butter ochre sunny amber peach',
 'Acrylic':'clear',
 'Curtain':'drape drape2 shade linen curtain',
 'Render':'honey darkgold buff perf cream chalk ivory pale rust mid grit con brickwall',
 'Asphalt':'road pave',
 'Pavers':'walk sand',
 'Winter':'grass grass2 soil turf sod loam reed',
 'Timber':'bark twig bark2 wood seat',
 'Twig':'twig2',
 'Metal':'leaf gilt brass cobalt sapphire bordeaux wine lip flute pole mill milled ironcap cast coveredge tooth coping iron hoopgreen tile tlight tdark seam skyroof black steel mint charcoal bronze teal cap turq navy',
 'Window':'charcoalglass glass glint smoke deep',
 'CityGlass':'darkglass cityglass lightglass skyglass',
 'Stone':'pedestal sill limestone plinth base slate kerb kerb2 rimrock mortar footing granite'
}.items():
 for nm in names.split():buckets[nm]=cat
G={'asset':{'version':'2.0','generator':'Northline geometry tools'},'scene':0,'scenes':[{'nodes':[]}],'nodes':[],'meshes':[],'materials':[],'bufferViews':[],'accessors':[]}
binbuf=bytearray()
def acc(data,N,kind,tp=5126,bounds=None):
 v={'buffer':0,'byteOffset':len(binbuf),'byteLength':len(data)*data.itemsize}
 idx=len(G['bufferViews'])
 G['bufferViews'].append(v)
 a={'bufferView':idx,'componentType':tp,'type':kind,'count':N}
 if bounds:a.update(bounds)
 G['accessors'].append(a)
 binbuf.extend(data.tobytes())
 binbuf.extend(b'\0'*(-len(binbuf)%4))
 return idx
nmats={}
def material(mat):
 if mat in nmats:return nmats[mat]
 nmats[mat]=len(G['materials'])
 G['materials'].append({'name':mat,'doubleSided':mat=='Twig','pbrMetallicRoughness':{'metallicFactor':0,'roughnessFactor':.7}})
 return nmats[mat]
palette={k:rgb(c) for k,c in colors.items()}
tris=0
for n,(vs,fs,ms) in meshes.items():
 sub=defaultdict(list)
 for face,k in zip(fs,ms):sub[buckets.get(k,'Plain')].append((face,k))
 item={'name':n,'primitives':[]}
 for mat,data in sub.items():
  pos=array('f'); normals=array('f'); uvs=array('f'); cols=array('f');indices=array('I')
  for face,k in data:
   a,b,c=[Vector(vs[i]) for i in face[:3]]
   normal=(b-a).cross(c-a).normalized()
   axis=max(range(3),key=lambda i:abs(normal[i]))
   i0=len(pos)//3
   col=palette[k]
   for i in face:
    x,y,z=vs[i]
    pos.extend((x,z,-y));normals.extend((normal.x,normal.z,-normal.y))
    uvs.extend((y if axis==0 else x,-(y if axis==2 else z)))
    cols.extend(col)
   for j in range(1,len(face)-1):indices.extend((i0,i0+j,i0+j+1))
  N=len(pos)//3
  bounds={f.__name__:[f(pos[i::3]) for i in range(3)] for f in [min,max]}
  vi=acc(pos,N,'VEC3',bounds=bounds)
  index={'POSITION':vi,'NORMAL':acc(normals,N,'VEC3'),'COLOR_0':acc(cols,N,'VEC3'),'TEXCOORD_0':acc(uvs,N,'VEC2')}
  if N<=65535:indices=array('H',indices)
  item['primitives'].append({'attributes':index,'indices':acc(indices,len(indices),'SCALAR',5123 if N<=65535 else 5125),'material':material(mat)})
  tris+=len(indices)//3
 if n=='Competition board':
  assert len(mounts)==10
  for idx,(x,y,z,angle) in enumerate(mounts):
   G['scenes'][0]['nodes'].append(len(G['nodes']))
   G['nodes'].append(dict(name=n+' %02d'%(idx+1),mesh=len(G['meshes']),translation=[x,z,-y],rotation=[0,sin(angle/2),0,cos(angle/2)]))
 else:
  G['scenes'][0]['nodes'].append(len(G['nodes']))
  G['nodes'].append({'name':n,'mesh':len(G['meshes'])})
 G['meshes'].append(item)
G['buffers']=[{'byteLength':len(binbuf)}]
js=json.dumps(G,separators=(',',':')).encode()
js+=b' '*((-len(js))%4)
with (OUT/'District.glb').open('wb') as out:
 out.write(struct.pack('<4sIIII',b'glTF',2,len(js)+len(binbuf)+28,len(js),0x4e4f534a));out.write(js)
 out.write(struct.pack('<II',len(binbuf),0x004e4942));out.write(binbuf)
print('Final',tris,'triangles',len(G['meshes']),'objects',len(colliders),'static colliders')

# Both the physics scene and the editor-neutral manifest derive from the same volumes.
boxes=[[round(e,5) for e in b[1:]] for b in colliders]
(OUT/'boxes.json').write_text(json.dumps(boxes,separators=(',',':')))
def xyz(x,y,z):return 'Vector3(%g, %g, %g)'%(x,y,z)
content=['[gd_scene load_steps=%s format=3]'%(len(boxes)+3),'[ext_resource type="PackedScene" path="res://world/District.glb" id="1_map"]\n[ext_resource type="Script" path="res://CampusPalette.gd" id="2_palette"]']
for i,(_,_,_,w,d,h,_,*_) in enumerate(boxes):
 content.append(f'[sub_resource type="BoxShape3D" id="BoxShape3D_{i}"]\nsize = {xyz(w,h,d)}')
content.extend(['[node name="Campus" type="Node3D"]\nscript = ExtResource("2_palette")','[node name="Exterior" parent="." instance=ExtResource("1_map")]','[node name="Collision" type="StaticBody3D" parent="."]'])
for i,(x,y,z,w,d,h,a,*pitch) in enumerate(boxes):
 content.append(f'[node name="Box_{i:03d}" type="CollisionShape3D" parent="Collision"]\nposition = {xyz(x,z+h/2,-y)}\nrotation = {xyz(pitch[0] if pitch else 0,a,0)}\nshape = SubResource("BoxShape3D_{i}")')
(OUT.parent/'Campus.tscn').write_text('\n\n'.join(content)+'\n')
