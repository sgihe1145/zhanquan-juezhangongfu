"""Fetch the optional Mixamo character for local game builds. Only distribute it inside the compiled game."""
from pathlib import Path
import hashlib,urllib.request
root=Path(__file__).resolve().parent.parent
dst=root/'Client'/'licensed'/'Vanguard.glb'
url='https://raw.githubusercontent.com/mrdoob/three.js/r180/examples/models/gltf/Soldier.glb'
sha256='dfb230fc1f942f259dd00281a1186953ad602fc5d69067ce63e24b2aa439736b'
def install():
    raw=urllib.request.urlopen(url,timeout=35).read()
    if hashlib.sha256(raw).hexdigest()!=sha256:
        raise ValueError("Unexpected character revision. No files were written.")
    dst.parent.mkdir(exist_ok=True)
    dst.write_bytes(raw)
    print('Character ready for local import:',dst.name)
if __name__=='__main__':install()
