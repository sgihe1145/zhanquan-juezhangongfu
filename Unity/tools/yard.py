"""Rebuild AutumnYard.glb and baked lighting, outside Unity.
python Unity/tools/yard.py <Poly Haven glTF 1k directory> Client/art/Arena.otf
Requires Node with meshoptimizer@0.23.0 and the dependencies from defence_set.py. Source directories are named for
the six assets under Autumn courtyard in Client/legal/PolyHaven.txt. Download
the gltf/1k/gltf entry from https://api.polyhaven.com/files/<asset> and its
include list. Keep the original relative paths of the .bin file and textures/,
renaming only the main .gltf file to model.gltf. For the two surface materials
only the textures/ subdirectory is required. These sources are not needed for
a Unity build or to play the game.
"""
import sys, json, shutil, subprocess
import numpy as np
from scipy.spatial.transform import Rotation
from scipy.ndimage import gaussian_filter
from PIL import Image, ImageDraw, ImageFont
from pathlib import Path
import defence_set as g
from defence_set import (box,tube,at,face,group,bag,shade,tree,leaf,v,polygon,TAU,
     STONE,WOOD,PAVE,GLASS,STEEL,PLASTER,BRICK,CLOTH,BARK,LEAF,LAMP,TILE,SIGN,
     iron,edge,black,white,DEST,u,pick,m)
scans=Path(sys.argv[1])
# 12 ramp, 13 marking, 14 shelter floor, 15 worn rubber, 16+ scanned props
models=['concrete_road_barrier_02','wooden_crate_02','barrel_03','utility_box_01']
cache={}
extra={}
def load_asset(name):
    root=scans/name
    src=json.loads((root/'model.gltf').read_text())
    blob=(root/src['buffers'][0]['uri']).read_bytes()
    def unpack(i):
        a=src['accessors'][i]; b=src['bufferViews'][a['bufferView']]
        typ={5125:'I',5123:'H',5126:'f'}[a['componentType']]
        size={'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]
        return np.frombuffer(blob,typ,a['count']*size,b.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,size)
    ps=[];uvs=[];ns=[];fs=[];offset=0
    for item in src['nodes']:
        turn=Rotation.from_quat(item.get('rotation',[0,0,0,1])).as_matrix()
        for prim in src['meshes'][item['mesh']]['primitives']:
            a=prim['attributes']
            pos=unpack(a['POSITION'])@turn.T+item.get('translation',[0,0,0])
            ps.append(pos);ns.append(unpack(a['NORMAL'])@turn.T);uvs.append(unpack(a['TEXCOORD_0']))
            fs.append(unpack(prim['indices']).astype(int).reshape(-1,3)+offset)
            offset+=len(pos)
    p=np.vstack(ps); n=np.vstack(ns)
    p-= (p.min(0)+p.max(0))*.5
    p[:,1]+=np.ptp(p[:,1])*.5
    uv=np.vstack(uvs)
    src_indices=np.vstack(fs).ravel()
    # Reduce scan density before instancing, keeping UV seams and shading normals.
    optimizer = """
    const S=require("meshoptimizer").MeshoptSimplifier;
    const t=JSON.parse(require("fs").readFileSync(0,"utf8"));
    S.ready.then(()=>{
        const [indices]=S.simplifyWithAttributes(new Uint32Array(t.i), new Float32Array(t.p),3,
            new Float32Array(t.a),5,[.1,.1,.1,.35,.35],null,Math.floor(t.i.length*.18/3)*3,.012,[]);
        process.stdout.write(JSON.stringify(Array.from(indices)));
    });
    """
    data=dict(p=p.ravel().tolist(),i=src_indices.tolist(),a=np.column_stack((n,uv)).ravel().tolist())
    indices=json.loads(subprocess.check_output(['node','-e',optimizer],input=json.dumps(data).encode()))
    used,idx=np.unique(indices,return_inverse=True)
    print(name,len(src_indices)//3,'->',len(idx)//3)
    return p[used],n[used],uv[used],idx.reshape(-1,3)
def prop(i,x,y,z,yaw=0,size=None):
    key='Salvage'+str(i)
    if i not in cache:cache[i]=load_asset(models[i])
    p,n,uv,f=cache[i]
    scale=np.array(size)/np.ptp(p,axis=0) if size else np.ones(3)
    with at((x,y,z),yaw,group=key):
        normals=n/scale
        g.mesh(p*scale,f,normals/np.linalg.norm(normals,axis=1)[:,None],0xffffff,16+i)
        extra.setdefault(key,[]).append(uv)
def scatter(x,z,count,r=1,y=0):
    for j in range(count):
        a=u(0,TAU);d=u(0,r)
        q=u(.038,.28)*(1-.62*d/r)
        c=pick([0x82543d,0x999488,0x715247,0xb6a388,0x61574c])
        box(x+d*m.cos(a),y+.09*q,z+d*m.sin(a),q,q*u(.21,.69),q*u(.36,.86),c,STONE,u(-90,90),u(-43,43),u(-25,25))
def wire(a,b,sag,r=.017):
    last=np.array(a)
    for t in np.linspace(.06,1,16):
        nex=(1-t)*np.array(a)+t*np.array(b)-[0,4*sag*t*(1-t),0]
        tube(last,nex,r,0x262528,STEEL,5,caps=False);last=nex
def emblem(x,y,z,w,h,num,yaw=0):
    with at((x,y,z),yaw,group='Paint'):
        face((0,0,0),(w,0,0),(0,-h,0),white,SIGN)
        extra.setdefault('Paint',[]).append(np.array([[.002,(num+.01)/8],[.998,(num+.01)/8],[.998,(num+.99)/8],[.002,(num+.99)/8]]))
def sackline(x,z,width,levels,y=0,yaw=0):
    with at((x,y,z),yaw):
        for i in range(levels):
            for j in range(width):
                bag((j+.5-width*.5)*.97+(-.06 if i%2 else .06),.127+i*.27,u(-.047,.047),u(-6,6),u(-4,4))
def stonework(x,z,width,h,d,broken=False,yaw=0):
    with at((x,0,z),yaw):
        box(0,h*.49,0,width,h*.98,d,0x974d31,BRICK)
        box(0,.22,0,width,.44,d+.07,0x746b5b)
        for sign in (-1,1):
            box(0,h*.47,sign*(d*.5+.013),width-.05,h*.92,.03,0xc3a277,PLASTER)
            box(0,.32,sign*(d*.5+.033),width,.61,.03,0x786d5f)
        if broken:
            # Dislodged render and masonry spill onto the court. Very small details
            # are below the step height and never block the breach.
            for side in [-1,1]:
                for j in range(int(width*4)):
                    a=u(-.48,.48)*width
                    z=side*(d*.5+u(.08,.49))
                    box(a,u(.026,.073),z,u(.13,.37),u(.065,.16),u(.12,.26),
                        pick([0x87533b,0x8e8679,0x806455,0x533c2f]),STONE,u(-50,50),u(-31,31),u(-14,14))
            for col in range(round(width/.28)):
                left=-width/2+(col+.5)*.28
                count=int(1+1.9*(1+m.sin(left*1.6))+.55*m.cos(left*4)+u(-.8,2))
                for step in range(count):
                    box(left+u(-.027,.027),h*.98+.05+step*.094,u(-.048,.048),.275,.091,min(.54,d*.9),
                        shade(0x9c5538,u(.62,1.24)),STONE,u(-3,3),u(-1,1),u(-3,3))
                if d>.6:
                    for side in [-1,1]:
                        for j in range(int(count*u(.41,1.1))):
                            box(left+u(-.039,.039),h*.965+.043+j*.093,side*(d*.5-.085)+u(-.038,.038),
                                .273,.094,.219,shade(0x9c5034,u(.58,1.34)),STONE,u(-12,12),u(-6,6),u(-3,3))
                if u(0,1)<.38:
                    tube((left,h-.15,0),(left+u(-.21,.19),h+u(.5,1.2),u(-.16,.2)),.016,0x583827)
        else:box(0,h,0,width+.07,.14,d+.08,0xaaa08b)
        for s in [-1,1]:scatter(s*width*.42,0,22,1.3)
def portal(z):
    # Lateral wings in the foreground frame a vacant floor with broken window bays.
    with at((0,0,z),180 if z<0 else 0):
        stonework(0,0,8,3.6,1,True)
        for x in [-3.65,3.65]:
            box(x,1.65,-.55,.48,3.3,.17,0xb7ac94,STONE)
            box(x,.37,-.61,.59,.74,.21,0x776c5d)
            box(x,3.32,-.52,.68,.23,.32,0xd2c5a8)
        for x in [-3.84,-3.61,2.91]:
            tube((x,.08,.57),(x,3.62,.57),.041,iron)
        wire((-4,3.45,.59),(3.9,3.52,.6),.86)
        emblem(0,1.91,.548,6.25,1.55,0 if z<0 else 1,180)
        emblem(0,1.91,-.548,6.25,1.55,1 if z<0 else 0)
        # A collapsed edge, weathered upper beam and curled reinforcing rods.
        box(-1.18,3.67,0,5.86,.21,1.17,0x847f76,STONE,roll=-3)
        for i in range(6):
            a=(-3.67+i*.119,3.69,u(-.5,.5))
            tube(a,(a[0]+u(-.83,.4),4.85,a[2]+u(-.22,.3)),.015,0x5d4335)
        sackline(-2.05,.76,2,2)
def ruined(x,z,yaw,w,floors):
    # Open shell. Sill fragments, exposed floor plates, piers and joists have real depth.
    with at((x,0,z),yaw):
        box(0,3.6,5.9,w,7.5,.46,0x493931,BRICK)
        # Interior partitions and damaged return walls behind the torn frontage.
        for j in range(-2,3):
            x=j*2.54
            for y in [1.75,5.05]:
                box(x,y,5.62,1.79,2.56,.07,0x272728,STEEL)
                box(x-.31,y,5.54,.074,2.56,.12,iron,STEEL)
                box(x,y+.44,5.54,1.82,.074,.12,iron,STEEL)
            box(x+1.14,3.5,4.58,.26,7,2.15,0x765f49,PLASTER)
        for y in [3.31,6.72]:
            box(0,y,4.86,w,.31,2.25,0x534942)
            for k in range(-5,6):
                x=k*1.14
                depth=1.96+1.58*m.sin(x*.88+y)
                box(x,y-.12,3.9-depth*.5,1.18,.29,depth+.1,0x766d60,STONE,pitch=7*(4-depth))
                for r in [-1,1]:
                    rod=x+.36*r
                    tube((rod,y,4.07),(rod+.2*r,y-.68,3.32-depth),.031,0x432c26)
        for i in range(24):
            x=-6.65+.554*i
            for j in range(1+int(2.9*(1+m.sin(x*.8)))):
                box(x,7.36+j*.17,5.9,.55,.17,.45,shade(0x85523c,u(.7,1.11)),STONE,roll=u(-5,5))
        for side in (-1,1):
            box(side*(w*.5-.2),3.15,3,.42,7,5.8,0x774735,BRICK)
        for i in range(floors):
            y=i*3.35
            box(0,y,3,w,.32,5.8,0x746453)
            for j in range(int(w/2.6)+1):
                a=j*2.6-w/2
                if a>w*.5-.6:continue
                if i>0 and j in [2,3]:
                    for n in range(4):
                        tube((a+n*.13,y+.05,.2),(a+n*.13+u(-.45,.2),y+u(.38,1.56),u(-.51,.1)),.016,0x603729)
                    continue
                box(a,y+1.65,.35,.68,3.33,.73,0xa36244,BRICK)
                box(a,y+1.65,-.04,.58,3.31,.08,0xb48b52,PLASTER)
                box(a+1.28,y+.5,.42,1.94,.99,.65,0x8d5036,BRICK)
                box(a+1.27,y+1,.26,2,.086,.79,0x8b7e68)
                for s in [-1,1]:
                    tube((a+s*.17,y+3,.19),(a+s*.14+u(-.42,.42),y+3.65+u(0,.74),.16),.018,iron)
                if u(0,1)>.35:
                    box(a+.44,y+1.9,.13,.069,2,.09,iron,STEEL,roll=u(-11,11))
                    box(a+1.18,y+2.69,.12,1.63,.066,.09,iron,STEEL,roll=u(-17,13))
                scatter(a,y*.04+.5,35,1.48,y+.17)
            wire((-w/2,y+2.98,.05),(w/2,y+3.23,.1),u(.7,2.1))
        # Slipped casement, its crossbars and a run of severed service pipes.
        with at((1.8,5.2,.17),-11,pitch=22,roll=31):
            for j in [-.81,0,.81]:box(j,0,0,.066,2.28,.095,0x61574c,STEEL)
            for j in [-1.14,.32,1.14]:box(0,j,0,1.72,.067,.095,0x64574d,STEEL)
        for x in [-3.86,-3.69,4.04]:
            tube((x,.1,.21),(x,5.78,.21),.061,0x463729)
            tube((x,5.78,.21),(x-.64,6.11,.44),.061,0x463729)
        wire((-6.6,6.32,.13),(5.35,6.06,.06),1.19,.028)
        for j in range(4):
            box(-2+j*1.7,3.4*u(.6,1),1.4,3,.29,2.9,0x736e65,STONE,roll=u(-41,28),pitch=u(-21,30))
def barricade(x,z,length,yaw):
    # Open-topped works fence. Keep the actual district facades in view.
    with at((x,0,z),yaw):
        for i in range(length//4):
            t=4*i-length*.5+2
            box(t,.27,0,3.96,.57,.32,0x828178)
            for a in [-1.94,1.94]:
                box(t+a,1.22,0,.073,2.46,.074,iron,STEEL)
            for y in [.59,1.37,2.32]:
                box(t,y,0,3.95,.051,.055,0x697371,STEEL)
            for j in range(20):
                box(t-1.87+j*.197,1.39,0,.013,1.77,.014,iron,STEEL)
            for a in [-1.5,1.5]:
                box(t+a,.34,0,.47,.095,.333,0xb89c62,STEEL)
def yard():
    # The ground, scenery and sports equipment come from District.glb in Unity.
    # This asset contains only the gameplay additions.
    group('Boundary')
    for s in [-1,1]:
        barricade(-2,28.17*s,64,0)
        barricade(-2+32.17*s,0,56,90)
    group('Buildings')
    ruined(-28,0,-90,14,2)
    for s in [-1,1]:
        scatter(-28,6*s,168,2.15)
        prop(0,-27.8,0,5*s,90,(2.6,1.09,.68))
        for j in range(2):
            prop(0,-29.3+1.74*j,0,s*21,180 if s>0 else 0,(1.73,1.17,.72))
        sackline(-22,s*20,3,5)
        for j in range(2):
            prop(1,-25,1.12*j,s*5,90,(2,1.12,1.56))
        for x in [-28.5,-23.5]:
            scatter(x,20*s,57,2.1)
    for k in range(550):
        x=u(-33,29);z=u(-27,27)
        if (abs(x+12)<3.5 or abs(x-23)<3.5) and 7<abs(z)<23:continue
        if abs(x)>17 or k%3==0:leaf(v(x,.028,z),u(.064,.184),True)
    stonework(-21.75,0,3.2,1.96,1.35,True,90)
    group('Ruins')
    for a in [-1,1]:
        portal(19*a)
        stonework(1.1,6*a,7,3.28,1.2,True,90)
        for cx in [-12,23]:
            # A low cast parapet keeps the view of the original oval open.
            box(cx,.54,7.8*a,6.72,1.16,.41,0x84796b)
            box(cx,1.14,7.8*a,6.78,.12,.49,0x544f47)
            for x in [cx-3.18,cx+3.18]:
                box(x,-2.51,15*a,.36,7.21,14,0x837e72,STONE)
                box(x,1.13,15*a,.42,.13,14.1,0x6d6454)
                for z in (9,13,17,21):
                    box(x,.56,z*a,.49,1.14,.31,0x938778)
                box(x,.56,22*a,.44,1.17,.14,0xd4ab52,STEEL)
            for sign in [-1,1]:
                box(cx,.59,7.8*a+.22*sign,2.74,.73,.043,0x304642,STEEL)
                emblem(cx,.59,7.8*a+.248*sign,2.57,.65,6,180 if sign>0 else 0)
        for j in range(2):prop(0,10.2+j*1.6,0,17*a,180 if a==1 else 0,(1.59,1.14,.7))
        stonework(17.65,13*a,3,2.3,1.1,True)
        for x,z in [(-17.5,17),(9,6)]:
            for row in [-.24,.24]:sackline(x,z*a+row,2,4 if row>0 else 5)
        # A stacked pallet and a broken loading bay. The two sides use the same dimensions.
        stonework(-24,12*a,4,2.2,3,True,90)
        for j in [-1,1]:
            prop(2,-24+j*.43,0,12*a+2.24*a,j*33)
        for i in range(3):
            for j in [-1,1]:
                box(15+i, .57,9*a+j*.5,.99,1.14,.97,0x7c7560,CLOTH)
                for dy in [.11,.52,.96]:
                    box(15+i,dy,9*a+j*.5,1.005,.042,.99,0x625c4d,STEEL)
        sackline(16,9*a,3,1,1.12)
        stonework(-18,3.8*a,3,2,2,False,90)
        for j in range(2):
            for k in range(3):
                prop(1,-4.72+1.47*j,.49*k,14*a,90+(180 if a==1 else 0),(1.86,.487,1.42))
        for x,z in [(11,17),(16,9),(9,6),(-4,14),(-18,4),(17.65,13),(-24,12)]:
            scatter(x,z*a,59,2.8)
    for x in [-5.4,-.6]:stonework(x,0,2.2,3.1,1,True)
    box(-3,2.93,0,2.61,.34,1,0x827565)
    stonework(16,0,2,2.34,3,True)
    emblem(14.978,1.32,0,2.41,1.32,2,90)
    for a in [-.66,0,.66]:sackline(5,a,2,5)
    # Existing reinforced opening. Preserve the entire playable width.
    for side in [-1,1]:
        for x in [-4.38,-1.62]:
            box(x,1.39,side*.536,.132,2.78,.083,0x423831,STEEL)
            for y in [.29,1.45,2.39]:
                box(x,y,side*.58,.154,.23,.046,0x6f5b49,STEEL)
                tube((x,y,side*.59),(x,y,side*.64),.027,iron,STEEL,6)
            scatter(x,side*.77,56,.88)
        box(-3,2.79,side*.517,2.86,.118,.14,0x504336,STEEL)
        wire((-5.3,3.24,side*.62),(-.22,3.41,side*.62),.68,.019)
    scatter(16,0,77,2.8)
    for z in [-4,-1,2.8]:
        wire((1.15,3.7,z+3),(15.98,2.52,z*.28),u(.56,1.12),.013)
    for i in range(3):
        x,z=[(18,21),(-18,-8),(14,-11)][i]
        scatter(x,z,220,2.2)
def shelter():
    group('Lower')
    face((3,-6,0),(48,0,0),(0,0,-16),0x999997,14)
    box(3,-.32,0,48,.39,16,0x746f66)
    for s in [-1,1]:
        box(3+24.25*s,-3,0,.5,6,16,0x736f64)
        box(5.5,-3.1,8.25*s,29,6,.5,0x9d9d8e)
        box(-18,-3.1,8.25*s,6,6,.5,0xb1af98)
        # Underpasses. Curb, cast concrete joints and continuous handrails.
        box(26.5,-3.1,8.25*s,1,6,.5,0x8b8578)
        for cx in [-12,23]:
            with at((cx,-3,15*s),pitch=-s*m.degrees(m.atan2(6,14))):
                box(0,-.2,0,6,.4,m.sqrt(232),0x88847b,12)
                for side in [-1,1]:
                    x=2.84*side
                    tube((x,1.06,-7.4),(x,1.06,7.4),.049,0x97784b)
                    for i in range(-7,8,2):
                        tube((x,1.06,i),(x+side*.23,1.06,i),.028,iron)
                    box(x,.05,0,.25,.11,15.24,0x807763)
        for xx in [-18,5.5]:
            for yy in [-5.84,-4.44]:
                box(xx,yy,7.96*s,6 if xx<0 else 28.95,.093,.08,0x48443c,STEEL)
        for x in [-19,-15.5,-8.6,-4.1,.4,4.9,9.4,13.9,18.4]:
            box(x,-3.2,7.83*s,.35,5.58,.43,0x8b8578)
            for yy in [-5.72,-1.26]:box(x,yy,7.8*s,.44,.46,.46,0x66594b)
        # Ribbed pressure door, steel collar, dog locks, turning wheel, status lamp.
        with at((-6.36,-6,7.98*s),180 if s<0 else 0):
            box(0,1.84,-.04,4,3.78,.28,0x423e36,STEEL)
            for j in [-1,1]:
                x=j*.86
                box(x,1.63,-.26,1.68,3.25,.19,0x5b655c,STEEL)
                box(x,1.62,-.37,1.36,2.87,.08,0x474f47,STEEL)
                for i in range(5):
                    box(x,.43+.58*i,-.44,1.4,.077,.12,0x879083,STEEL)
                    box(j*1.68,.52+.56*i,-.49,.45,.14,.09,iron,STEEL)
                box(1.94*j,1.81,-.34,.29,3.72,.41,0x665d4a,STEEL)
            for i in range(20):
                a=i*TAU/20;b=a+TAU/20
                ax,ay=.44*m.sin(a),1.44+.44*m.cos(a)
                tube((ax,ay,-.71),(.44*m.sin(b),1.44+.44*m.cos(b),-.71),.045,0xa64729,STEEL,7,caps=False)
                if i%5==0:tube((0,1.44,-.71),(ax,ay,-.71),.028,0x9d4826)
            tube((0,1.44,-.44),(0,1.44,-.78),.115,iron)
            box(0,3.88,-.26,3.31,.77,.09,0x343a39,STEEL)
            emblem(0,3.88,-.317,3.11,.69,4)
            box(0,4.48,-.32,1.55,.07,.25,0xfbf7df,LAMP)
        prop(3,-3.41,-5.12,7.68*s,180 if s==1 else 0)
        for j in range(3):
            yy=-1.24-.38*j;z=(6.16+j*.41)*s
            tube((-20.95,yy,z),(20.95,yy,z),.132,0x804c35 if j==0 else 0x586664,STEEL,12)
            for x in range(-20,21,4):
                tube((x-.065,yy,z),(x+.065,yy,z),.17,iron,STEEL,12)
                box(x,yy+.32,z,.055,.81,.068,iron,STEEL)
        box(4,-3.25,4*s,1.2,5.5,1.2,0x9b978c)
        box(4,-5.36,4*s,1.3,1.26,1.3,0x53635d,STEEL)
        for j in [-1,1]:
            box(-2,-5.2,4.8*s+j*.5,3,1.6,1.04,0x637168,STEEL)
            for k in range(10):
                box(-3.35+k*.3,-5.2,4.8*s+j*1.04,.13,1.46,.11,0x536257,STEEL)
            for yy in [-5.92,-4.46]:box(-2,yy,4.8*s+j*1.07,3,.1,.15,0x393e3d,STEEL)
        box(12,-5,3*s,3,2,2,0x5d6869,STEEL)
        for j in range(4):
            x=10.9+j*.73
            box(x,-5,4.02*s,.704,1.89,.07,0x706f65,STEEL)
            for k in range(7):box(x,-4.24-.065*k,4.06*s,.49,.028,.046,iron,STEEL)
        for z in [-.68,0,.68]:prop(2,2.7,-6,z+7.0*s,35*s)
        for x in [-8,3,15]:scatter(x,s*7,36,1.9,-6)
    box(-13,-4.45,0,4,3.1,1.5,0x8d8c7e,STONE)
    for s in [-1,1]:emblem(-13,-4.22,.761*s,2.92,1.18,5,180 if s>0 else 0)
    for x in range(-18,25,6):
        box(x,-.79,0,.43,.66,15.96,0x817c6d)
        for z in [-3.1,3.1]:
            box(x,-1.69,z,.49,.13,2.67,0x414746,STEEL)
            for d in [-1,1]:
                tube((x,-1.68,z+d*1.16),(x,-.91,z+d*1.16),.018,iron)
                tube((x+.097*d,-1.79,z-1.17),(x+.097*d,-1.79,z+1.17),.045,0xf0f6ff,LAMP,9)
    for j in [-1,1]:
        wire((-12,-1.03,j*1.53),(0,-1.02,j*1.23),1.57,.024)
        for i in range(16):
            box(-19+i*3,-5.99,6.87*j,2.94,.025,.176,iron,STEEL)
    # A new switch room and two overhead cable bridges join the east ramps.
    for s in (-1,1):
        for cx in [-12,23]:
            box(cx,-1.31,s*7.8,6,1.94,.4,0x827d70)
            box(cx,-2.26,s*7.8,6,.12,.49,0x4c4d40,STEEL)
            emblem(cx,-1.42,s*8.023,3.8,1.02,6 if cx<0 else 7,180 if s>0 else 0)
        box(17,-3.25,s*5.58,.59,5.5,4.84,0x88857b)
        box(17,-3.25,s*3.16,.84,5.5,.27,0x574f36,STEEL)
        box(17,-1.43,s*1.57,.83,1.84,3.16,0x6b695e)
        for y in [-1.25,-1.55,-1.85]:
            tube((17.4,y,5*s),(26.95,y,5*s),.077,0x8e5531,STEEL,8)
        for j in range(6):
            x=20.2+.92*j
            box(x,-4.76,0,.89,2.48,1.22,0x405253,STEEL)
            box(x,-4.83,.633*s,.77,2.09,.053,0x667175,STEEL)
            for i in range(9):
                box(x,-4.19-i*.053,.666*s,.5,.024,.042,0x252d2d,STEEL)
            box(x,-3.99,.671*s,.16,.05,.033,0x56cf8f if j!=4 else 0xe7ac66,LAMP)
        emblem(22.49,-4.91,.68*s,2.9,.86,7,180 if s>0 else 0)
        scatter(18.6,s*5.6,72,1.45,-6)
        wire((16.9,-1.17,s*4.27),(26.7,-1.33,s*4.27),1.65,.033)
def typography():
    img=Image.new('RGB',(1024,2048))
    pen=ImageDraw.Draw(img)
    for j,t in enumerate(['B        A','A        B','A   /   02','二 号 院','04    地下安全屋','B   /   04','B    安全屋','04    配电间']):
        f=ImageFont.truetype(sys.argv[2],162 if j!=4 else 123)
        pen.text((512,256*j+125),t,font=f,fill=(249,242,216),anchor='mm',stroke_width=2)
        if j<2:
            for side in [-1,1]:
                x=512+side*357
                y=j*256+125
                pen.polygon([(x+side*a,y+b) for a,b in [(84,0),(16,-47),(16,-15),(-72,-15),(-72,15),(16,15),(16,47)]],fill=(249,242,216))
    img.save(DEST/'YardType.png')
def textures():
    for j,name in enumerate(models+['concrete_floor_worn_02','chipped_concrete']):
        for t in ['diff','nor_gl','arm']:
            if j==5 and t!='diff':continue
            src=scans/name/'textures'/(name+'_'+t+'_1k.jpg')
            if j==4 and t=='arm':continue
            shutil.copyfile(src,DEST/f'Yard{j}_{t}.jpg')
W,H=4096,2048
def bake():
    g.data={k:g.arrays(b) for k,b in g.groups.items()}
    fixed=g.scene([k for k in g.data if k!='Paint'])
    e=fixed[0]
    rand=np.random.default_rng(232)
    def cast(p,n,q):
        o=np.ascontiguousarray(p+.016*n,'f')
        ao=np.zeros(len(p),'f')
        sun=np.zeros(len(p),'f')
        sky=np.zeros(len(p),'f')
        for i in range(q):
            ray=rand.standard_normal(o.shape,dtype='f')
            ray/=np.maximum(1.e-7,np.linalg.norm(ray,axis=1)[:,None])
            ray+=n
            ray/=np.maximum(1.e-7,np.linalg.norm(ray,axis=1)[:,None])
            d=e.run(o,ray,query='DISTANCE')
            ao+=np.clip(1-d*.48,0,1)**2
            sky+=np.minimum(d*.09,1)
        count=6 if q>10 else 3
        for i in range(count):
            ray=rand.standard_normal(o.shape,dtype='f')*.009+np.array([.81,.47,.35],'f')
            sun+=e.run(o,ray)<0
        return np.stack((1-ao/q,sun/count,sky/q),axis=1)
    # Contact shading for the original sports surface, aligned to local metres.
    gy,gx=np.mgrid[:896,:1024]
    ground=np.column_stack(((gx.ravel()+.5)/16-34,np.zeros(gx.size),28-(gy.ravel()+.5)/16))
    samples=cast(ground,np.broadcast_to([0.,1.,0.],ground.shape),16)
    shade_map=gaussian_filter(samples.reshape(896,1024,3),(.84,.84,0))
    Image.fromarray(np.rint(shade_map*255).astype('u1')).save(DEST/'YardShade.png')
    atlas=np.zeros((H,W,3),np.uint8)
    patches=[]
    uvs={}
    for k,entries in g.groups.items():
        p,n,c,t=g.data[k]
        uv=uvs[k]=np.zeros((len(p),2),'f')
        if k in extra:
            uv[:]=np.vstack(extra[k])
            continue
        first=0
        for a,_,_,f in entries:
            if len(a)==24 or len(a)==4:
                for i in range(first,first+len(a),4):
                    start=p[i]
                    across=p[i+1]-start
                    up=p[i+3]-start
                    dx,dy=np.linalg.norm(across),np.linalg.norm(up)
                    if dx*dy<.6 or min(dx,dy)<.18 or abs(start[0])>34 or abs(start[2])>38:continue
                    if k=='Buildings' and (dx>4 and (start[1]>11 or n[i,1]<-.9)):continue
                    density=24 if k=='Court' else 21 if k=='Lower' and c[i,3]==14 else 10
                    w,h=max(4,int(density*dx)),max(4,int(density*dy))
                    patches.append((min(w,h),max(w,h),k,i,across,up,w<h))
            first+=len(a)
    print('Atlas count',len(patches),'texels',sum((w+5)*(h+5) for h,w,*_ in patches))
    x=y=row=0
    for h,w,k,i,across,up,transpose in sorted(patches,key=lambda a:-a[0]):
        if x+w+6>=W:x=0;y+=row;row=0
        if y+h+6>=H:raise ValueError('light atlas overflow')
        p,n,c,_=g.data[k]
        if transpose:across,up=up,across
        gy,gx=np.mgrid[:h,:w]
        field=p[i]+((gx.ravel()+.5)/w)[:,None]*across+((gy.ravel()+.5)/h)[:,None]*up
        values=cast(field,np.broadcast_to(n[i],field.shape),15)
        tile=gaussian_filter(values.reshape(h,w,3),(.94,.94,0))
        atlas[y:y+h+6,x:x+w+6]=np.pad(np.rint(255*tile).astype('u1'),((3,3),(3,3),(0,0)),mode='edge')
        uvs[k][i:i+4]=np.array([[x+3,y+3],[x+w+3,y+3],[x+w+3,y+h+3],[x+3,y+h+3]])/[W,H]
        if transpose:uvs[k][i:i+4]=uvs[k][[i,i+3,i+2,i+1]]
        x+=w+6;row=max(row,h+6)
    print('baked',y+row)
    Image.fromarray(atlas).save(DEST/'YardLight.png')
    for k,(p,n,c,f) in g.data.items():
        light=cast(p,n,22)
        col=np.column_stack((c[:,:3],np.rint(light[:,0]*255))).astype('u1')
        uv=np.column_stack((c[:,3]/32,1-light[:,1],uvs[k])).astype('f')
        p[:,0]*=-1;n[:,0]*=-1
        yield k,p,n,uv,col,np.ascontiguousarray(f[:,::-1])
if __name__=='__main__':
    yard();shelter();typography();textures()
    g.data=g.groups;g.export(bake(),'AutumnYard.glb')
