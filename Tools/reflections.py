"""Run on World/Northline.blend. Cached panoramas for the two outdoor areas."""
import bpy
from math import pi
from pathlib import Path
root=Path(__file__).resolve().parents[1]
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=4
scene.cycles.max_bounces=2
scene.render.resolution_x=1536
scene.render.resolution_y=768
scene.render.resolution_percentage=100
for j,m in enumerate([(2,0,3.5),(-18,100,3.5)]):
 cam=scene.camera
 cam.location=m
 cam.rotation_euler=(pi*.5,0.,0.)
 cam.data.type='PANO'
 cam.data.panorama_type='EQUIRECTANGULAR'
 scene.render.filepath=str(root/'Client/surfaces'/('WinterSky%d.png'%j))
 bpy.ops.render.render(write_still=True)
