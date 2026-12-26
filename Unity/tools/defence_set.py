"""Build the original, self-contained fourth courtyard set for the second chapter.

Run with Python 3, numpy, scipy, pillow and embreex 4.4.0. The shipped GLB and
light map are already baked. No modelling tools or extra packages in the player.
Authoring coordinates are Unity local metres. glTFast reverses X and flips V.
"""
import json
import math as m
import random
import struct
from contextlib import contextmanager
from pathlib import Path

import numpy as np
from PIL import Image
from embreex import rtcore_scene
from embreex.mesh_construction import TriangleMesh
from scipy.ndimage import gaussian_filter

DEST = Path(__file__).resolve().parents[1]/'Assets/Northline/Resources'
rng = random.Random(485)
u, pick = rng.uniform, rng.choice
v = lambda *x: np.array(x, float)
TAU = m.tau
# Per-face surface class travels in UV.x, baked light in UV.y and COLOR.a.
STONE, WOOD, PAVE, GLASS, STEEL, PLASTER, BRICK, CLOTH, BARK, LEAF, LAMP, TILE, ARMOR, SIGN, SCREEN, SKY = range(16)
iron=0x394045
black=0x18212a
edge=0x707576
glass=0x354553
wood=0xb98c59
paint=0xd8b476
white=0xe3dcca
navy=0x335777
hull=0x52604d
groups={}
name=None
offset=v(0,0,0)
rot=np.eye(3)


def matrix(yaw=0, pitch=0, roll=0):
    a,b,c = (m.radians(q) for q in (yaw,pitch,roll))
    ca,sa,cb,sb,cc,sc = m.cos(a),m.sin(a),m.cos(b),m.sin(b),m.cos(c),m.sin(c)
    return np.array([[ca,0,sa],[0,1,0],[-sa,0,ca]]) @ [[1,0,0],[0,cb,-sb],[0,sb,cb]] @ [[cc,-sc,0],[sc,cc,0],[0,0,1]]


@contextmanager
def at(point=(0,0,0),yaw=0,pitch=0,roll=0,group=None):
    global rot,offset,name
    old=rot,offset,name
    offset=rot@point+offset
    rot=rot@matrix(yaw,pitch,roll)
    if group:name=group
    yield
    rot,offset,name=old


def group(key):
    global name
    name=key


def mesh(p,tri,n,c,k):
    a=np.asarray(p)@rot.T+offset
    b=np.asarray(n)@rot.T
    rgb=np.broadcast_to([(c>>16)&255,(c>>8)&255,c&255,k],(len(a),4))
    groups.setdefault(name,[]).append((a,b,rgb,np.asarray(tri)))


def polygon(points,c,k=0):
    p=np.asarray(points)
    n=np.cross(p[1]-p[0],p[2]-p[0])
    length=np.linalg.norm(n)
    if length<1e-8:return
    mesh(p,[(0,j,j+1) for j in range(1,len(p)-1)],np.broadcast_to(n/length,p.shape),c,k)


def face(centre,across,up,c,k):
    p,a,b=np.asarray(centre),np.array(across)*.5,np.array(up)*.5
    polygon([p-a-b,p+a-b,p+a+b,p-a+b],c,k)


quad=np.array([(0,1,2),(0,2,3)])
box_faces=np.concatenate([quad+j*4 for j in range(6)])
box_pts,box_n=[],[]
for axis in range(3):
    for side in [-1,1]:
        n=np.eye(3)[axis]*side
        a,b=np.eye(3)[(axis+1)%3]*side,np.eye(3)[(axis+2)%3]
        box_pts.extend([(n-a-b)/2,(n+a-b)/2,(n+a+b)/2,(n-a+b)/2])
        box_n.extend([n]*4)
box_pts=np.array(box_pts)


def box(x,y,z,w,h,l,c,k=0,yaw=0,pitch=0,roll=0):
    if yaw or pitch or roll:
        with at((x,y,z),yaw,pitch,roll):box(0,0,0,w,h,l,c,k)
    else:mesh(box_pts*[w,h,l]+[x,y,z],box_faces,box_n,c,k)


def tube(a,b,r,c,k=STEEL,sides=9,end=None,caps=True):
    # Tapered ends for branches, supports, exhausts and wheel rims.
    a,b=np.array(a,float),np.array(b,float)
    d=b-a
    d/=np.linalg.norm(d)
    normal=np.eye(3)[np.argmin(abs(d))]
    x=np.cross(normal,d); x/=np.linalg.norm(x)
    y=np.cross(d,x)
    theta=np.arange(sides)[:,None]*(TAU/sides)
    norm=x*np.cos(theta)+y*np.sin(theta)
    rings=[norm*r+a,norm*(r if end is None else end)+b]
    idx=np.arange(sides)
    j=(idx+1)%sides
    f=np.vstack([np.stack([idx,j,idx+sides],1),np.stack([idx+sides,j,j+sides],1)])
    mesh(np.vstack(rings),f,np.vstack([norm,norm]),c,k)
    if caps:
        polygon(rings[0][::-1],c,k)
        polygon(rings[1],c,k)


def hull_shape(layers,c,k):
    # Clockwise outlines viewed down +Y. A ring permits arbitrary plate bevels.
    p=[]
    for y,w,z0,z1,cut in layers:
        p.append([[x,y,z] for x,z in [(-w+cut,z0),(w-cut,z0),(w,z0+cut),(w,z1-cut),
                 (w-cut,z1),(-w+cut,z1),(-w,z1-cut),(-w,z0+cut)]])
    polygon(p[0],c,k);polygon(p[-1][::-1],c,k)
    for a,b in zip(p,p[1:]):
        for i in range(8):
            j=(i+1)%8
            polygon([a[i],b[i],b[j],a[j]],c,k)


def shade(c,factor):
    return sum(min(255,round(((c>>shift)&255)*factor))<<shift for shift in (0,8,16))


def bag(x,y,z,ang=0,lean=0):
    # Superelliptic woven sacks with a pinched, folded seam.
    with at((x,y,z),ang,u(-4,4),lean):
        c=pick([0x8c8066,0x7d7354,0x706754,0xa79679,0x988869])
        verts=[];tris=[]
        for i,(a,w) in enumerate([(-.495,.25),(-.44,.81),(-.34,1),(-.035,1.08),(.32,1),(.44,.78),(.49,.27)]):
            for j in range(10):
                def flat(t):return m.copysign(abs(t)**.73,t)
                sy,sz=flat(m.cos(TAU*j/10)),flat(m.sin(TAU*j/10))
                verts.append((a,.158*sy*w+u(-.018,.018),.267*sz*w+u(-.018,.018)))
                if i:
                    l=(i-1)*10+j
                    h=(i-1)*10+(j+1)%10
                    tris.extend([(l,h,l+10),(h,h+10,l+10)])
        p=np.array(verts)
        t=np.array(tris)
        n=np.zeros_like(p)
        a,b,d=p[t[:,0]],p[t[:,1]],p[t[:,2]]
        for j in range(3):np.add.at(n,t[:,j],np.cross(b-a,d-a))
        n/=np.linalg.norm(n,axis=1)[:,None]
        mesh(p,t,n,c,CLOTH)
        polygon(p[0:10][::-1],c,CLOTH)
        polygon(p[-10:],c,CLOTH)
        for side in [-1,1]:
            box(.485*side,0,0,.034,.028,.28,shade(c,.8),CLOTH,roll=10)


def desk(x,z,a):
    with at((x,.58,z),a,89,4):
        box(0,.33,0,1.09,.055,.63,wood,WOOD)
        box(0,.16,0,.98,.265,.5,0x705434,WOOD)
        box(0,.16,-.245,.875,.18,.034,black)
        for side in [-1,1]:
            for end in [-1,1]:
                box(side*.434,-.106,.219*end,.034,.84,.034,iron,STEEL)
                box(side*.434,-.508,.219*end,.046,.069,.046,black,STEEL)
            box(side*.434,-.304,0,.03,.032,.46,iron,STEEL)
        box(0,-.309,.179,.87,.028,.035,edge,STEEL)


def school(x,z,a,width,floors,main=False):
    with at((x,0,z),a):
        top=floors*3.31+.45
        base=0xe4b765 if main else pick([0xaf7b50,0xcbac76,0xc18f53,0xc49b6a])
        # Local front faces negative z. Four has a true open foyer.
        if main:
            for d in [-1,1]:
                box(d*(width*.25+1.03),1.82,4,width*.5-2.06,3.64,8,base,PLASTER)
            box(0,top*.5+1.82,4,width,top-3.64,8,base,PLASTER)
        else: box(0,top*.5,4,width,top,8,base,PLASTER)
        for j in range(floors):
            for col in range(-int(width/5.1),int(width/5.1)+1):
                cx=col*2.43
                if main and j==0 and abs(cx)<3.8:continue
                y=2.03+3.31*j
                box(cx,y,-.076,1.26,2.16,.176,0xcac1a7,PLASTER)
                box(cx,y,-.172,1.063,1.976,.071,black,STEEL)
                box(cx,y,-.218,.935,1.843,.034,pick([0x313c43,0x4b5658,0x495054,0x2d3840]),GLASS)
                box(cx,y+.217,-.25,1.036,.052,.04,black,STEEL)
                box(cx,y-.374,-.247,.044,1.19,.035,iron,STEEL)
                box(cx,y-1.08,-.25,1.38,.115,.49,white,PLASTER)
        for side in [-1,1]:
            for cx in [width/2-.28,3.19] if main else [width/2-.28]:
                box(cx*side,top*.5,-.134,.47,top,.4,white,PLASTER)
                box(cx*side,top-.28,-.15,.75,.5,.54,white,PLASTER)
            box(side*(width*.25+1.04),.265,-.075,width/2-2.08,.54,.22,0x736b59,PLASTER)
            tube((side*(width*.5-.71),.08,-.23),(side*(width*.5-.71),top,-.23),.068,edge)
        for y,w,c in [(top,.65,white),(top+.23,.41,0xe5c688),(top+.38,.79,white)]:
            box(0,y,3.96,width+w,.184,8+w,c,PLASTER)
        for i in range(round(width/.43)):
            box(-width/2+.21+i*.43,top-.21,-.144,.208,.24,.326,white,PLASTER)
        # Standing seam roof and ridge cap.
        for side in [-1,1]:
            box(0,top+1.03,4+side*2.17,width+.78,.14,4.6,navy,STEEL,pitch=side*14.2)
            for j in range(int(width/.69)+1):
                box(-width*.5+j*.69,top+1.12,4+2.17*side,.037,.075,4.52,0x546d81,STEEL,pitch=side*14.2)
        box(0,top+1.67,4,width+.95,.155,.24,0x436380,STEEL)
        if not main:return
        # The glass transom, open double doors and the back of the same corridor.
        box(0,3.18,-.79,5.68,.212,2.36,white,PLASTER)
        box(0,3.04,-1.91,5.75,.183,.115,iron,STEEL)
        box(0,2.842,-.164,4.19,.457,.14,glass,GLASS)
        box(0,3.841,-.32,1.86,.731,.16,0x234b68,STEEL)
        face((0,3.84,-.41),(1.76,0,0),(0,-.646,0),white,SIGN)
        for d in [-1,1]:
            box(2.04*d,1.54,0,.16,3.16,.27,black,STEEL)
            box(2.556*d,1.55,-1.74,.22,3.15,.22,edge,STEEL)
            with at((1.91*d,0,-.16),-d*78):
                box(-d*.906,1.32,0,1.81,2.64,.118,iron,STEEL)
                box(-d*.906,1.51,0,1.62,1.95,.133,glass,GLASS)
                box(-d*.906,.944,0,1.653,.076,.149,edge,STEEL)
                box(-d*1.581,1.29,-.13,.034,.68,.054,white,STEEL)
        for x in [-1,1]:
            box(x*2.012,1.8,3.64,.135,3.64,7.46,0xbeb4a1,PLASTER)
            box(x*1.917,.56,3.64,.075,1.12,7.41,0x959184,TILE)
            for y in [.11,1.13]:box(x*1.88,y,3.64,.07,.086,7.44,iron,STEEL)
            for j in range(4):
                a=1+j*1.59
                box(x*1.907,2.08,a,.087,1.42,1.032,white,PLASTER)
                box(x*1.851,2.08,a,.045,1.32,.94,0x466477 if j%2 else 0x648682,PLASTER)
                for l in [-1,0,1]:box(x*1.818,2.12+.15*l,a,.029,.036,.76,white,PLASTER)
        box(0,3.35,3.69,4.1,.21,7.46,0xaeaca8,PLASTER)
        box(0,1.67,7.27,4.08,3.41,.18,0x9d968a,PLASTER)
        box(0,.008,3.6,4.12,.02,7.49,0x636160,TILE)
        for j in range(13):
            box(0,3.22,j*.592,4.12,.05,.026,iron,STEEL)
        for j in [-1,1]:
            box(j*.72,3.22,3.6,.027,.047,7.43,iron,STEEL)
            box(0,3.201,3.57+j*1.7,.396,.043,1.221,0xacc4cb,LAMP)
            box(j*1.1,1.43,7.08,1.127,2.876,.09,iron,STEEL)
            box(j*1.1,1.61,7.011,.71,1.05,.058,0x414441,GLASS)


def apartments(x,z,angle,width,levels):
    with at((x,0,z),angle):
        top=levels*2.89
        box(0,top/2,5,width,top,10,pick([0x9e8d77,0xb79670,0x856f62,0xb7a998]),PLASTER)
        box(0,top+.22,5,width+.5,.518,10.39,0x655d58)
        box(1,top+.92,6,width*.42,1.92,4.13,0x7f7669)
        for col in range(int(width/2.54)):
            xx=-width*.5+1.25+col*2.54
            if col%4==1:box(xx,top*.49,-.412,2.31,top*.98,.96,0x796a5f)
            for level in range(levels):
                depth=-.915 if col%4==1 else -.025
                yy=1.52+2.89*level
                box(xx,yy,depth,1.51,1.44,.17,pick([0x576366,0x3f4747,0x485055,0x353b46]),GLASS)
                if col%4==1:box(xx,yy-.87,depth-.19,2.37,.34,.47,0xc2b89a,PLASTER)
                if col%3==0 and level%2:box(xx+.94,yy-.38,depth-.17,.44,.47,.38,0xc1bcb1,STEEL)
        tube((2,top,4),(2,top+4.6,4),.052,edge)
        box(2,top+4.11,4,2.18,.09,.062,edge,STEEL)


def tree(x,z,size):
    # Forked crowns and curled individual autumn leaves. Thin, bare branches
    # silhouette against the sky even when distant leaves are sub-pixel.
    with at((x,0,z),u(0,360)):
        def branch(a,b,r,level):
            tube(a,b,r,0x594d3e,BARK,6 if level>1 else 4,r*.57,False)
            if level==0:
                for i in range(4):
                    t=b+v(u(-.47,.47),u(-.29,.33),u(-.37,.39))
                    leaf(t,u(.12,.37))
                return
            for j in range(3 if level>=2 else 2):
                angle=TAU*(j/3+u(.2,.9))
                distance=u(.58,.97)*level*size
                c=b+v(m.sin(angle)*distance,distance*u(.53,1.73),m.cos(angle)*distance)
                branch(b,c,r*u(.36,.65),level-1)
        base=v(.08,2.52*size,-.131)
        tube((0,-.13,0),base,.222*size,0x52453a,BARK,9,.161*size,False)
        tube((0,0,0),base*.38,.225*size,0xb4ab97,BARK,9,.208*size,False)
        for j in range(5):
            a=(j/5)*TAU
            branch(base,base+v(m.sin(a)*u(.5,1.44),u(1.27,3.38),m.cos(a)*u(.7,1.45))*size,.089*size,2)


def leaf(pos,size,ground=False):
    color=pick([0xb47128,0x946024,0xd6a746,0xcc8023,0xe3b147,0x906729,0x754b1d,0x884518])
    with at(pos,u(0,360),0 if ground else u(-85,85),0 if ground else u(-89,89)):
        p=np.array([[0,.12,-.53],[-.31,.065,-.06],[0,.058,.56],[.38,.084,0]])*size
        polygon(p,color,LEAF)


def wall(x,z,length,yaw,broken=False):
    with at((x,0,z),yaw):
        box(0,1.07,0,length,2.14,.412,0x935136,BRICK)
        box(0,.18,0,length,.355,.471,0x7c7368,STONE)
        box(0,2.206,0,length,.147,.509,0xaca494,STONE)
        for j in range(int(length/4)+1):
            xx=-length*.5+j*4
            box(xx,1.141,0,.53,2.282,.524,0x9f6244,BRICK)
            box(xx,2.343,0,.62,.123,.62,0xada899,STONE)
        if broken:
            for j in range(14):
                box(-length*.5+u(-1,1),u(.11,.21),u(-.88,.91),.35,.18,.252,0x8b4c39,BRICK,u(-90,90))


def car(x,z,ang,color):
    with at((x,0,z),ang):
        hull_shape([(.26,.83,-1.98,1.99,.19),(.67,.942,-2.2,2.23,.21),(.947,.874,-2.11,2.08,.16)],color,STEEL)
        hull_shape([(.951,.845,-1.51,1.24,.1),(1.462,.71,-.844,.555,.19)],0x304550,GLASS)
        box(0,1.473,-.16,1.41,.058,1.43,color,STEEL)
        for d in [-1,1]:
            for j in [-1,1]:
                z0=j*1.404
                tube((d*.769,.377,z0),(d*.984,.377,z0),.381,black,STEEL,16)
                tube((d*.974,.377,z0),(d*1.001,.377,z0),.245,edge,STEEL,12)
                tube((d*.989,.377,z0),(d*1.02,.377,z0),.111,iron,STEEL,9)
                box(d*.701,.723,j*2.178,.34,.184,.1,0x873f2e if j<0 else 0xd5d8c3,GLASS)
                tube((d*.81,.897,1.175*j-.15),(d*.61,1.46,.67*j-.15),.044,color)
            tube((d*.841,.937,-.192),(d*.696,1.45,-.136),.046,color)
            box(d*.918,.74,-.198,.08,.097,1.941,iron)
        box(0,.564,2.223,1.06,.192,.049,iron,STEEL)
        with at((.908,0,.978),-55):
            box(0,.716,-.544,.083,.594,1.12,color,STEEL)
            box(0,1.218,-.544,.056,.485,1.12,glass,GLASS)
            box(0,1.461,-.544,.083,.052,1.12,color,STEEL)


def courtyard():
    group('Ground')
    face((0,0,12),(130,0,0),(0,0,-123),0x6c6861,PAVE)
    # A distant haze dome. Its angular colour is set in the shared stage shader.
    box(0,26,10,138,104,143,0xadc4cd,SKY)
    group('District')
    school(1.45,-8.55,180,28,3,True)
    school(-25,11,-90,34,2)
    school(24,15,90,36,3)
    school(-15,26,0,11,3)
    apartments(1,47,0,48,6)
    apartments(-26,34,-70,19,9)
    apartments(32,27,90,21,8)
    apartments(-11,-23,180,25,9)
    apartments(22,-21,156,22,7)
    wall(16,10,40,90)
    wall(-16,19.55,20.92,90)
    wall(-16,-4.35,9.98,90)
    wall(-8.31,30,16.43,0)
    wall(11.2,30,10.54,0)
    for x in [-.125,6.093]:
        box(x,1.65,30,.908,3.28,.938,0x975435,BRICK)
        for y in [.21,2.91,3.32]:
            box(x,y,30,1.056,.167,1.03,0xb8aa8c,STONE)
        box(x,3.52,30,.687,.31,.727,0x60564e,STEEL)
        box(x,3.756,30,.776,.12,.812,0x30363a,STEEL)
    for x,z in [(-8,25),(13,22),(14,-.25),(-11,-5),(-11,32),(9,37)]:
        tube((x,0,z),(x,5.23,z),.099,edge,STEEL,8,.055)
        tube((x,5.21,z),(x-1.05,5.708,z),.052,edge)
        box(x-1.15,5.733,z,.73,.142,.298,iron,STEEL)
        box(x-1.14,5.645,z,.53,.051,.216,0xc1b69b,LAMP)
    for x,z in [(-9,16),(11,16),(-13,25),(11.8,26)]:
        box(x,.3,z,3.38,.586,3.51,0xa69886,STONE)
        box(x,.609,z,3.5,.105,3.59,0xb8b3a8,STONE)
        box(x,.67,z,3.13,.037,3.17,0x4c4637,STONE)
    car(-1,36,-47,0x858b93);car(6.5,40,120,0x424e54);car(13,36,176,0xb4ab94)
    for i in range(12):box((i-6)*4.65,.021,38.64,2.23,.013,.128,0xc2b691,PLASTER)
    group('Trees')
    for x,z in [(14.4,3),(14.3,10),(13.8,20),(-9,16),(11,16),(-13,25),(11.8,26),(-13,-4),
                (14,32),(-6,31.8),(-12,33),(-13,10),(15,-5)]:
        tree(x,z,u(.81,1.22))
        for j in range(60):
            leaf((x+u(-3.3,3.3),u(.006,.018),z+u(-4,4)),u(.07,.21),True)
    for i in range(446):
        leaf((u(-13,15),.01,u(-8,30)),u(.05,.181),True)
    for i in range(110):
        x,z=u(-11,13),u(-7,31)
        box(x,u(.013,.029),z,.213,.002,.285,pick([white,0x90836b,0xb3a78d]),CLOTH,u(-80,80),u(-7,7))
    # Pivot at the foot, so the whole gate can be pressed down during the arrival.
    group('Gate')
    for s in [-1,1]:
        with at((2.99+s*2.89,0,30),-s*57):
            for i in range(17):
                box(-s*(.15+i*.165),1.146,0,.043,2.26,.046,iron,STEEL)
            for y in [.32,1.56,2.12]:
                box(-s*1.39,y,0,2.78,.091,.076,black,STEEL)
            box(-s*1.39,.567,0,2.74,.336,.074,0x425454,STEEL)
    group('WestWall')
    wall(-16,4.89,8.52,90)
    group('BreachRubble')
    for j in range(114):
        box(u(-16,-10),u(.05,.45),u(.82,8.98),.31,.163,.201,pick([0x6b3f2a,0x7c4d36,0xa58966]),BRICK,u(-87,86),u(-43,43),u(-67,61))
    group('Sandbags')
    for x0,n in [(-8.94,11),(5.38,7)]:
        for j in range(4):
            for col in range(n):
                x=x0+.933*col+j%2*.271
                z=8.78+u(-.098,.085)-max(0,abs(x)-5)*.226
                bag(x,.158+j*.264+u(-.031,.03),z,u(-8,8),u(-7,7))
    for x in [-6,-4.7,6.25,8.6]:
        desk(x,7.5,u(6,45))
    for x in [-8,-6.1,-5.12,-3.61,6.48,8.55]:
        for j in range(rng.randint(1,3)):
            z=6.3+u(-.249,.27)
            y=.171+.353*j
            box(x,y,z,.851,.338,.507,0x575c3f,STEEL)
            for s in [-1,1]:
                box(x+s*.304,y,z,.055,.354,.518,0x272f23,STEEL)
    # Old mounted silhouette next to the line.
    group('Mount')
    for i in range(3):
        a=i*TAU/3
        tube((0,1,0),(m.cos(a)*.73,0,m.sin(a)*.73),.052,iron)
    tube((0,.8,0),(0,1.295,0),.087,iron)
    box(0,1.34,-.163,.26,.23,.9,black,STEEL)
    tube((0,1.401,.22),(0,1.44,1.69),.054,iron)
    tube((0,1.421,.6),(0,1.431,.95),.078,black)
    box(-.221,1.22,-.14,.242,.279,.38,0x474737,STEEL)
    group('Ruins')
    for j in range(112):
        x=u(-9,11);z=u(7.98,11.9)
        if 1<x<4.5:continue
        box(x,u(.092,.311),z,u(.25,.73),u(.085,.32),u(.17,.55),pick([0x473329,0x51483d,0x77695b]),STONE,u(-90,90),u(-48,48),u(-33,33))
    for j in range(24):
        bag(u(-7,9),u(.18,.39),u(8.12,10.1),u(-90,90),u(-38,38))
    for j in range(14):
        x,z=u(-9,9),u(8.7,11)
        box(x,.49,z,.107,.095,1.74,0x42362a,WOOD,u(0,90),u(-45,46))
    for j in range(92):
        x,z=u(-11,11),u(-5,15)
        box(x,.036,z,.211,.08,.103,pick([0x554535,0x372f29,0x7b6b56]),STONE,u(-90,90),u(-22,22))
    desk(-6.07,10.28,32);desk(4.1,9.87,73)
    box(2.002,.44,1.302,3.946,.92,.43,0x754334,BRICK)
    for j in range(8):box(.23+j*.491,.92,1.304,.468,.27,.42,0x85533e,BRICK,u(-9,9),u(-12,15))
    group('Brick')
    box(0,0,0,.302,.124,.164,0x84432d,BRICK,roll=7)
    group('Atlas')
    box(0,0,0,.343,.23,.035,black,STEEL)
    box(0,0,-.019,.281,.17,.008,0x36788c,SCREEN)
    for j in range(21):
        box(-.121+j*.0118,u(-.013,.016),-.024,.005,u(.018,.119),.0019,0x4dd6b5,LAMP)
    for s in [-1,1]:box(s*.145,0,0,.036,.25,.048,iron,STEEL)
    group('Fallen')
    # Visual prop only.
    box(0,0,0,.086,.136,.432,iron,STEEL)
    box(0,.02,-.329,.081,.105,.31,0x805339,WOOD,pitch=12)
    box(0,-.11,-.085,.059,.17,.067,black,STEEL,pitch=14)
    box(0,-.119,.137,.067,.23,.082,black,STEEL,pitch=-13)
    tube((0,.02,.191),(0,.021,.617),.017,black)
    box(0,.019,.293,.068,.07,.17,wood,WOOD)
    box(0,.069,.053,.047,.024,.139,0x424240,STEEL)
    for d in [-1,1]:
        box(d*.032,.053,.095,.013,.028,.087,iron,STEEL)
        box(d*.027,.073,.558,.008,.057,.034,black,STEEL)
    for z in [.242,.295,.349]:
        box(0,.018,z,.074,.077,.006,0x4c3422,WOOD)
    tube((0,.014,.4),(0,.014,.45),.027,iron,STEEL,12)
    tube((0,.014,.57),(0,.014,.63),.021,iron,STEEL,12)
    box(0,.054,-.177,.042,.034,.043,black,STEEL)
    box(0,.052,.558,.021,.054,.031,iron,STEEL)
    for z in [-.158,-.013,.122]:
        tube((-.045,.012,z),(.045,.012,z),.008,edge,STEEL,7)


def sleeves():
    # Reuse the authored hand and the competitive cuff. Bake their albedo to
    # vertex colours so a closeup costs no extra skinned character or texture.
    payload=(DEST/'StoryQu.glb').read_bytes()
    size=struct.unpack_from('<I',payload,12)[0]
    doc=json.loads(payload[20:20+size])
    def read(idx):
        item=doc['accessors'][idx]
        view=doc['bufferViews'][item['bufferView']]
        dtype=np.dtype({5126:'<f4',5123:'<u2',5121:'u1',5125:'<u4'}[item['componentType']])
        count={'VEC2':2,'VEC3':3,'VEC4':4,'SCALAR':1}[item['type']]
        offset=28+size+view.get('byteOffset',0)+item.get('byteOffset',0)
        stride=view.get('byteStride',dtype.itemsize*count)
        return np.ndarray((item['count'],count),dtype,payload,offset,strides=(stride,dtype.itemsize))
    textures={'StoryFace':np.asarray(Image.open(DEST/'StoryFaces.png').convert('RGB')),
              'CampusUniform':np.asarray(Image.open(DEST/'StoryUniform.jpg').convert('RGB'))}
    for prim in doc['meshes'][0]['primitives']:
        title=doc['materials'][prim['material']]['name']
        if title not in textures:continue
        attrib={k:read(value) for k,value in prim['attributes'].items()}
        ids=read(prim['indices']).reshape(-1,3)
        joint=np.take_along_axis(attrib['JOINTS_0'],attrib['WEIGHTS_0'].argmax(1)[:,None],1).ravel()
        image=textures[title]
        for side in [-1,1]:
            group('SleeveL' if side<0 else 'SleeveR')
            use=np.isin(joint,(10,11) if side<0 else (7,8))
            keep=ids[np.all(use[ids],1)]
            indices,tri=np.unique(keep,return_inverse=True)
            xyz=attrib['POSITION'][indices]
            x,y,z=xyz.T
            elbow=np.maximum(y-.93,0)
            p=np.stack([-x-side*.296+side*elbow*.15,z-.054-.26*elbow,.93-y-.53*elbow],1)
            nx,ny,nz=attrib['NORMAL'][indices].T
            n=np.stack([-nx,nz,-ny],axis=1)
            h,w=image.shape[:2]
            tx,ty=(attrib['TEXCOORD_0'][indices]*[w,h]).astype(int).T
            rgb=image[ty%h,tx%w]
            colors=np.column_stack((rgb,np.zeros(len(p))))
            groups.setdefault(name,[]).append((p,n,colors,tri.reshape(-1,3)[:,::-1]))


def vehicle(ally):
    # Art-directed shapes for the distant column and the hero vehicle.
    base=hull if ally else 0x918367
    shade1=0x343d2f if ally else 0x625945
    cls=ARMOR if ally else STEEL
    group('Relief' if ally else 'Column')
    hull_shape([(.39,1.31,-3.16,3.16,.28),(.928,1.67,-3.62,3.68,.182),(1.409,1.72,-3.585,2.77,.195)],base,cls)
    box(0,1.431,-.39,3.48,.109,5.691,shade1,cls)
    for s in [-1,1]:
        # Two continuous belts with inset road wheels, treads and panel sections.
        for i in range(8):
            z=-2.95+.826*i
            y=.532 if i!=0 and i!=7 else .762
            tube((s*1.23,y,z),(s*1.748,y,z),.41,black,STEEL,16)
            tube((s*1.743,y,z),(s*1.782,y,z),.32,shade1,cls,14)
            tube((s*1.767,y,z),(s*1.817,y,z),.211,base,cls,14)
            tube((s*1.811,y,z),(s*1.844,y,z),.097,iron,STEEL,8)
        for j in range(28):
            z=-3.18+j*.235
            box(s*1.534,.082+max(0,abs(z)-2.48)*.53,z,.64,.16,.212,0x2f3434,STEEL,pitch=-m.copysign(24,z) if abs(z)>2.48 else 0)
        for j in [-1,1]:
            box(s*1.528,.841,3.278*j,.639,.126,.89,black,STEEL,pitch=-j*76)
        for j in range(8):
            z=-3+j*.827
            box(s*1.764,1.052,z,.223,.624,.801,base if j%3 else shade1,cls)
            box(s*1.879,1.236,z,.029,.044,.732,shade1,STEEL)
        box(s*1.659,1.392,-.18,.577,.101,6.746,base,cls)
        box(s*1.48,1.302,3.157,.427,.186,.136,black,STEEL)
        tube((s*1.481,1.285,3.2),(s*1.481,1.285,3.28),.074,0xe3ac69,LAMP)
    for i in range(15):
        box(0,1.509,-3.23+i*.076,1.87,.033,.038,black,STEEL)
    for i in range(7):
        box(-1.195+i*.4,1.189,3.307,.376,.149,.746,base,cls,pitch=28)
    if ally:group('ReliefTop')
    # Pivot is the ring. Two separate hatch openings hold the actual characters.
    with at((0,1.483,0)):
        tube((0,-.053,0),(0,.215,0),1.236,shade1,STEEL,18)
        if ally:
            hull_shape([(.081,1.354,-1.87,1.7,.44),(.427,1.73,-1.835,2.13,.792),(.959,1.261,-1.48,1.14,.347)],base,cls)
        else:
            hull_shape([(.095,1.226,-2.39,1.91,.394),(.508,1.696,-2.31,1.779,.34),(.981,1.477,-2.22,1.399,.291)],base,cls)
        for d in [-1,1]:
            tube((d*.707,.91,-.178),(d*.707,.994,-.178),.427,iron,STEEL,18)
            tube((d*.707,.993,-.178),(d*.707,.998,-.178),.357,black,STEEL,18)
            if ally:
                with at((d*.705,1.313,-.564),0,-19):
                    tube((0,0,-.051),(0,0,.056),.405,base,ARMOR,18)
                    tube((0,0,.054),(0,0,.073),.325,shade1,STEEL,14)
            for j in range(4):
                box(d*1.51,.583,-1.621+j*.457,.268,.434,.438,shade1 if j==3 else base,cls,roll=d*9)
            tube((d*1.58,.66,-1.72),(d*1.58,.66,.477),.042,edge)
            tube((d*1.103,.88,-1.341),(d*1.228,2.31,-1.61),.014,iron)
        box(.01,.491,1.619,.681,.543,.71,shade1,cls)
        tube((0,.55,1.81),(0,.55,5.72),.128,shade1,STEEL,16,.088)
        tube((0,.55,2.841),(0,.55,3.42),.161,base,STEEL,12)
        tube((0,.55,5.63),(0,.55,5.9),.116,iron,STEEL,12)
        tube((0,.55,5.89),(0,.55,5.908),.087,black,STEEL,12)
        box(-.229,1.18,.605,.557,.391,.453,base,cls)
        box(-.229,1.223,.85,.388,.223,.039,0x455965,GLASS)
        if ally:
            with at((1.65,.571,-.708),90):
                for i in range(5):
                    a=i*TAU/5
                    def ray(t,s):return (s*m.sin(t),s*m.cos(t),0)
                    polygon([(0,0,0),ray(a-.628,.081),ray(a,.207),ray(a+.628,.081)],0xa4291a,STEEL)


def helicopter():
    group('Aircraft')
    paint=0x323932
    # Tandem canopy, undercarriage, engines and short wings.
    hull_shape([(-.97,.451,-2.6,2.742,.223),(-.43,.871,-3.61,3.71,.493),
                (.566,.928,-3.29,2.639,.412),(.93,.694,-2.641,1.171,.312)],paint,STEEL)
    hull_shape([(.177,.768,-.751,3.031,.251),(.741,.682,-.436,2.37,.27),
                (1.188,.462,-.41,.841,.14)],0x426075,GLASS)
    tube((0,-.421,2.75),(0,-.59,3.836),.455,iron,STEEL,12,.314)
    box(0,-.491,3.839,.411,.296,.07,black,GLASS)
    tube((0,-.74,1.83),(0,-1.23,1.84),.251,iron)
    tube((0,-1.16,1.79),(0,-1.31,3.22),.062,black)
    for d in [-1,1]:
        for z in [2.76,1.502,.064]:
            tube((d*.79,.197,z),(d*.507,1.152,z-.81),.043,iron)
        tube((d*.526,1.068,-.42),(d*.627,.833,2.12),.052,iron)
        tube((d*1.001,.487,-3.32),(d*1.001,.487,.321),.49,paint,STEEL,12)
        tube((d*1.001,.487,.318),(d*1.001,.487,.388),.379,black)
        tube((d*1.001,.487,-3.61),(d*1.001,.487,-3.26),.366,black)
        box(d*1.86,-.19,-.527,2.656,.16,1.191,paint,STEEL,roll=-d*5)
        for x in [1.694,2.579]:
            tube((d*x,-.361,-.495),(d*x,-.594,-.495),.082,iron)
            tube((d*x,-.612,-1.47),(d*x,-.612,.338),.256,iron)
            tube((d*x,-.612,.32),(d*x,-.612,.39),.221,black)
        tube((d*.697,-.511,1.118),(d*1.254,-1.615,1.398),.097,iron)
        tube((d*1.18,-1.577,1.406),(d*1.414,-1.577,1.406),.327,black)
        tube((d*1.401,-1.577,1.406),(d*1.43,-1.577,1.406),.171,edge)
    tube((0,.065,-2.329),(0,.397,-9.384),.569,paint,STEEL,8,.174)
    box(0,.523,-8.783,3.32,.133,1.091,paint,STEEL)
    box(0,1.342,-9.173,.231,2.427,.722,paint,STEEL,pitch=-24)
    tube((0,.738,-.946),(0,1.931,-.946),.163,iron)
    tube((0,1.911,-.946),(0,2.231,-.946),.673,paint,STEEL,16)
    group('Rotor')
    for i in range(4):
        with at(yaw=i*90):
            box(3.944,.01,0,7.26,.053,.379,iron,STEEL,roll=.87)
            box(7.44,.135,0,.283,.054,.392,0xb5a982,STEEL)
    group('Tail')
    for i in range(2):box(.02,0,0,.058,.144,2.97,black,STEEL,pitch=i*91+8)


def arrays(batch):
    p,n,rgb,f=zip(*batch)
    begin=np.cumsum([0]+[len(q) for q in p[:-1]])
    return (np.vstack(p).astype('f'),np.vstack(n).astype('f'),np.vstack(rgb),
            np.vstack([a+b for a,b in zip(f,begin)]).astype('i'))


def scene(items):
    s=rtcore_scene.EmbreeScene()
    meshes=[]
    for key in items:
        p,_,_,f=data[key]
        meshes.append(TriangleMesh(s,p,f))
    return s,meshes


def lightmap(accel,p,n,samples):
    s=accel[0]
    gen=np.random.default_rng(5748)
    p=np.ascontiguousarray(p+n*.023,dtype='f')
    # A little bevel occlusion, plus long shadows from the warm late sun.
    ao=np.zeros(len(p),'f')
    for _ in range(samples):
        a=gen.standard_normal((len(p),3),dtype='f')
        a/=np.maximum(np.linalg.norm(a,axis=1)[:,None],1e-7)
        a+=n
        a/=np.maximum(np.linalg.norm(a,axis=1)[:,None],1e-7)
        dist=s.run(p,a,query='DISTANCE')
        ao+=np.maximum(0,1-dist/2.1)**2
    sun=np.zeros(len(p),'f')
    for _ in range(4):
        d=np.array([.61,.674,-.42],'f')+gen.normal(0,.014,size=p.shape).astype('f')
        sun+=s.run(p,d)<0
    return np.clip(1-ao/samples,.13,1),sun*.25


def bake():
    fixed=scene(['District','Trees'])
    h,w=1024,768
    z,x=np.mgrid[0:h,0:w]
    p=np.stack([(x+.5)/16-24,z*0,46-(z+.5)/16],axis=2).reshape(-1,3).astype('f')
    n=np.tile(np.array([0,1,0],'f'),(len(p),1))
    ao,vis=lightmap(fixed,p,n,16)
    occ=gaussian_filter(ao.reshape(h,w),1.72)
    direct=gaussian_filter(vis.reshape(h,w),1.16)
    img=np.stack([occ,direct,np.zeros_like(occ)],axis=2)
    Image.fromarray(np.rint(img*255).astype('uint8')).save(DEST/'DefenceLight.png')
    for key,(p,n,c,f) in data.items():
        if key in ('Ground','Brick','Rotor','Tail','SleeveL','SleeveR'):
            ambient=daylight=np.ones(len(p),'f')
        else:
            static=key in ('District','Trees')
            accel=fixed if static else scene([key])
            ambient,daylight=lightmap(accel,p,n,24)
            if not static:daylight[:]=1
        rgb=np.column_stack((c[:,:3],np.rint(ambient*255))).astype('u1')
        uv=np.stack([c[:,3]/16,1-daylight],axis=1).astype('f')
        p[:,0]*=-1;n[:,0]*=-1
        yield key,p,n,uv,rgb,np.ascontiguousarray(f[:,::-1])


def export(custom=None, filename="DefenceSet.glb"):
    blob=bytearray()
    gltf=dict(asset=dict(version='2.0',generator='Northline | Fourth courtyard'),
              scene=0,scenes=[dict(nodes=list(range(len(data))))],nodes=[],meshes=[],
              materials=[dict(name='Courtyard',doubleSided=True,pbrMetallicRoughness=dict(
                  baseColorFactor=[1,1,1,1],metallicFactor=0,roughnessFactor=.92))],
              buffers=[],bufferViews=[],accessors=[])
    def accessor(a,kind,index=False,position=False):
        a=np.ascontiguousarray(a)
        length=a.nbytes
        view=len(gltf['bufferViews'])
        gltf['bufferViews'].append(dict(buffer=0,byteOffset=len(blob),byteLength=length,target=34963 if index else 34962))
        blob.extend(a.tobytes())
        blob.extend(bytes(-len(blob)%4))
        acc=dict(bufferView=view,componentType=5126 if a.dtype=='f' else 5121 if a.dtype=='u1' else 5125 if a.dtype=='u4' else 5123,
                 count=len(a),type=kind)
        if a.dtype=='u1':acc['normalized']=True
        if position:acc.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
        gltf['accessors'].append(acc)
        return len(gltf['accessors'])-1
    for key,p,n,uv,rgb,f in (custom if custom is not None else bake()):
        print(key,len(p),'vertices',len(f),'triangles',flush=True)
        attrs={'POSITION':accessor(p,'VEC3',position=True),'NORMAL':accessor(n,'VEC3'),
               'TEXCOORD_0':accessor(uv[:,:2],'VEC2'),'COLOR_0':accessor(rgb,'VEC4')}
        if uv.shape[1]==4:
            attrs['TEXCOORD_1']=accessor(uv[:,2:],'VEC2')
        idx=accessor(f.astype('u4' if len(p)>=65535 else 'u2').ravel(),'SCALAR',index=True)
        gltf['nodes'].append(dict(name=key,mesh=len(gltf['meshes'])))
        gltf['meshes'].append(dict(name=key,primitives=[dict(attributes=attrs,indices=idx,material=0)]))
    gltf['buffers'].append(dict(byteLength=len(blob)))
    header=json.dumps(gltf,separators=(',',':')).encode()
    header+=b' '*(-len(header)%4)
    with open(DEST/filename,'wb') as file:
        file.write(struct.pack('<4s4I',b'glTF',2,28+len(header)+len(blob),len(header),0x4e4f534a))
        file.write(header)
        file.write(struct.pack('<I4s',len(blob),b'BIN\0'))
        file.write(blob)


if __name__=='__main__':
    courtyard()
    sleeves()
    vehicle(True);vehicle(False)
    helicopter()
    data={key:arrays(parts) for key,parts in groups.items()}
    export()
