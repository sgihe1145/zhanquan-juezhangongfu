"""Bake a small overhead HUD texture from the same footprints used by Unity collision.
Run from the repository root with Python and Inkscape."""
import json,subprocess,tempfile,math
from pathlib import Path
out=Path('Unity/Assets/Northline/Resources/CourtRadar.png')
svg=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 230 128" width="920" height="512"><rect width="230" height="128" rx="6" fill="#0a161e" opacity=".89"/>',
     '<g transform="translate(68 71)">']
for i in range(-60,160,20):
 svg.append(f'<path d="M{i} -70v127 M-67 {i}h229" stroke="#82a3b9" opacity=".13" stroke-width=".45"/>')
svg.append('<rect x="-23" y="-32" width="46" height="65" rx="22" fill="#29474d" stroke="#598285"/><rect x="-17" y="-26" width="34" height="53" rx="17" fill="none" stroke="#779296" stroke-width=".6"/>')
svg.append('<rect x="77" y="-42" width="64" height="40" fill="#29474d" stroke="#5b8589"/>')
for n in range(3):
 svg.append(f'<rect x="{81+20.5*n}" y="-36" width="15" height="28" stroke="#739496" stroke-width=".6" fill="none"/>')
for b in json.load(open('Client/world/boxes.json')):
 x,z,y,sx,sz,height,angle=b[:7]
 if height<1.2 or y>1.8 or sx*sz<1:continue
 svg.append(f'<rect transform="translate({z} {x}) rotate({-math.degrees(angle)})" x="{-sz/2}" y="{-sx/2}" width="{sz}" height="{sx}" fill="#435767" stroke="#728290" stroke-width=".55"/>')
svg.append('</g></svg>')
with tempfile.TemporaryDirectory() as tmp:
 f=Path(tmp)/'map.svg'
 f.write_text(''.join(svg))
 subprocess.run(['inkscape',str(f),'-o',str(out.resolve())],check=True)
