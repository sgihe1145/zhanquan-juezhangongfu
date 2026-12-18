"""Run with Python 3.9+ to check the source asset set without a game engine."""
from pathlib import Path
import json,struct
root=Path(__file__).resolve().parent.parent
src=root/'UE'/'Import'
spec=json.loads((src/'manifest.json').read_text())
project=json.loads((root/'UE'/'Northline.uproject').read_text())
assert project['EngineAssociation']=='5.5'
with (root/'Client'/'world'/'District.glb').open('rb') as f:
    magic,version,size,length,chunk=struct.unpack('<4sIIII',f.read(20))
    assert (magic,version,chunk)==(b'glTF',2,0x4e4f534a)
    data=json.loads(f.read(length))
    assert size==f.seek(0,2)
assert len(data['meshes'])==35 and len(data['nodes'])==len(spec['geometry'])==44
boards=[n for n in data['nodes'] if n['name'].startswith('Competition board')]
assert len(boards)==10 and all(abs(n['translation'][1]-3.05)<.001 for n in boards)
assert len({tuple(n['translation']) for n in boards})==10
for node,record in zip(data['nodes'],spec['geometry']):
    mesh=data['meshes'][node['mesh']]
    path=src/'Meshes'/(record['name']+'.fbx')
    with path.open('rb') as stream:
        assert stream.read(18)==b'Kaydara FBX Binary'
    assert record['slots']==[data['materials'][p['material']]['name'] for p in mesh['primitives']]
    assert record['triangles']==sum(data['accessors'][p['indices']]['count']//3 for p in mesh['primitives'])
    assert set(record['slots']) <= set(spec['finishes'])|{'Twig','Acrylic'}
for row in spec['finishes'].values():
    for suffix in ['_diff.jpg','_nor_gl.jpg']:
        name=row[0]+suffix
        folder='surfaces' if name.startswith('painted_brick_') else 'world'
        assert (src/'Textures'/name).read_bytes()==(root/'Client'/folder/name).read_bytes()
hall=next(m for m in data['meshes'] if m['name']=='Blue roof hall')
assert {'Roof','Gable','Powder'} <= {data['materials'][p['material']]['name'] for p in hall['primitives']}
boxes=json.loads((root/'Client'/'world'/'boxes.json').read_text())
assert len(boxes)==215
assert [33.5,123.5,.035,15,54,5.215,.345] in boxes
slopes=[b for b in boxes if len(b)==8]
assert len(slopes)==4 and .37 < slopes[0][7] < .38
assert {b[1] for b in slopes[1:]}=={103.5,131.5,55.94}
assert {'Garden','Garden entrance'} <= {m['name'] for m in data['meshes']}
assert any(b[2]==0 and b[5]==.49 and b[3]>20 for b in boxes)
assert any(b[2]==0 and b[5]==.21 and b[3]>7 for b in boxes)
assert sum(1 for b in boxes if b[3:6]==[.286,.286,2.85])==3
assert any(b[3:6]==[6.35,1.956,.712] for b in boxes)
print('Asset checks passed:',sum(x['triangles'] for x in spec['geometry']),'triangles')
