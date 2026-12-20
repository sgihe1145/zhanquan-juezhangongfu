"""Run with Python 3.9+ to check the source asset set without a game engine."""
from pathlib import Path
import json,struct
root=Path(__file__).resolve().parent.parent
finishes=json.loads((root/'Tools'/'materials.json').read_text())
with (root/'Client'/'world'/'District.glb').open('rb') as f:
    magic,version,size,length,chunk=struct.unpack('<4sIIII',f.read(20))
    assert (magic,version,chunk)==(b'glTF',2,0x4e4f534a)
    data=json.loads(f.read(length))
    assert size==f.seek(0,2)
assert len(data['meshes'])==35 and len(data['nodes'])==44
boards=[n for n in data['nodes'] if n['name'].startswith('Competition board')]
assert len(boards)==10 and all(abs(n['translation'][1]-3.05)<.001 for n in boards)
assert len({tuple(n['translation']) for n in boards})==10
triangles=0
for node in data['nodes']:
    mesh=data['meshes'][node['mesh']]
    for primitive in mesh['primitives']:
        name=data['materials'][primitive['material']]['name']
        assert name in finishes or name in {'Twig','Acrylic'}, name
        triangles+=data['accessors'][primitive['indices']]['count']//3
for material,row in finishes.items():
    folder='surfaces' if material=='Brick' else 'world'
    prefix='painted_brick' if material=='Brick' else row[0]
    for suffix in ['_diff.jpg','_nor_gl.jpg']:
        path=root/'Client'/folder/(prefix+suffix)
        assert path.stat().st_size>0, path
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
print('Asset checks passed:',triangles,'triangles')
