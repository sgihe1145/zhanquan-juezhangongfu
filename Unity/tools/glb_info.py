"""Print rig / mesh / animation summary for a .glb (no third-party deps)."""
import json, struct, sys

def load(path):
    with open(path, 'rb') as f:
        data = f.read()
    magic, version, length = struct.unpack_from('<4sII', data, 0)
    assert magic == b'glTF', path
    off = 12
    js = None
    bin_len = 0
    while off < length:
        clen, ctype = struct.unpack_from('<II', data, off)
        chunk = data[off + 8: off + 8 + clen]
        if ctype == 0x4E4F534A:
            js = json.loads(chunk.decode('utf-8'))
        elif ctype == 0x004E4942:
            bin_len = clen
        off += 8 + clen + ((4 - clen % 4) % 4 if False else 0)
        off += (-(clen)) % 4 if False else 0
    return js, len(data), bin_len

def main(path):
    g, size, bin_len = load(path)
    acc = g.get('accessors', [])
    nodes = g.get('nodes', [])
    meshes = g.get('meshes', [])
    skins = g.get('skins', [])
    anims = g.get('animations', [])
    mats = g.get('materials', [])
    print(f'== {path}')
    print(f'file={size} bytes json_nodes={len(nodes)} meshes={len(meshes)} skins={len(skins)} anims={len(anims)} mats={len(mats)} images={len(g.get("images", []))}')
    tris = 0
    verts = 0
    for m in meshes:
        for p in m.get('primitives', []):
            if 'indices' in p:
                tris += acc[p['indices']]['count'] // 3
            else:
                tris += acc[p['attributes']['POSITION']]['count'] // 3
            verts += acc[p['attributes']['POSITION']]['count']
    print(f'total tris={tris} verts={verts}')
    for i, s in enumerate(skins):
        print(f'skin[{i}] joints={len(s.get("joints", []))} name={s.get("name", "")} skeletonRoot={s.get("skeleton")}')
    if anims:
        for a in anims:
            dur = 0.0
            for sampler in a.get('samplers', []):
                inp = acc[sampler['input']]
                if 'max' in inp:
                    dur = max(dur, inp['max'][0])
            print(f'anim "{a.get("name", "")}" duration={dur:.2f}s channels={len(a.get("channels", []))}')
    names = [n.get('name', '') for n in nodes]
    bones = [n for n in names if any(k in n for k in ('Bip', 'Hand', 'Foot', 'Spine', 'Arm', 'Hips', 'Head', 'Leg', 'Neck', 'Shoulder', 'mixamorig'))]
    print('bone-ish nodes:', len(bones), bones[:40])

if __name__ == '__main__':
    for p in sys.argv[1:]:
        main(p)
