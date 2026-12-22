"""Blender importer for Northline story actors and their shared Unity atlases.

Use File > Import > Northline Story Actor, or check all actors headlessly with
blender -b --factory-startup --python-exit-code 1 -P Unity/tools/northline_cast.py -- --check
"""

bl_info = {
    "name": "Northline Story Actor",
    "author": "Northline",
    "version": (1, 0, 0),
    "blender": (4, 3, 0),
    "location": "File > Import",
    "category": "Import-Export",
}

import math
import sys
from pathlib import Path

import bpy
from bpy_extras.io_utils import ImportHelper

ACTORS = ("Yue", "Huang", "Ming", "Liu", "Cai", "Li", "Fan", "Qu")
MAPS = {
    "StoryFace": "StoryFaces.png",
    "CrewSkin": "StoryCast.png",
    "LiuSkin": "StoryLiuSkin.png",
    "CampusUniform": "StoryUniform.jpg",
    "NightHair": "StoryStrands.png",
    "SilverHair": "StoryStrands.png",
}


def material_map(material, folder):
    """Match the detail masks in StoryCharacter.shader in a Principled shader."""
    key = material.name.partition(".")[0]
    if key not in MAPS and key != "Trainers":
        return
    graph = material.node_tree
    new, connect = graph.nodes.new, graph.links.new
    shader = next(n for n in graph.nodes if n.type == "BSDF_PRINCIPLED")
    base = shader.inputs["Base Color"]

    def make(kind, x, y):
        n = new("ShaderNode" + kind)
        n.location = (shader.location.x + x, shader.location.y + y)
        return n

    def mask():
        uv = make("UVMap", -970, -340)
        uv.uv_map = "UVMap.001"
        split = make("SeparateXYZ", -740, -340)
        connect(uv.outputs[0], split.inputs[0])
        return split.outputs[0]

    if key == "Trainers":
        soles = make("MixRGB", -310, -30)
        connect(mask(), soles.inputs[0])
        soles.inputs[1].default_value = (.094, .102, .119, 1)
        soles.inputs[2].default_value = (.017, .022, .029, 1)
        connect(soles.outputs[0], base)
        return

    image = make("TexImage", -980, 160)
    image.image = bpy.data.images.load(str(folder / MAPS[key]), check_existing=True)
    if key.endswith("Hair"):
        # Solid scalp and tapered cutout cards share one submesh.
        cutoff = make("Math", -580, -40)
        cutoff.operation = "GREATER_THAN"
        cutoff.inputs[1].default_value = .32
        connect(image.outputs["Alpha"], cutoff.inputs[0])
        alpha = make("Math", -310, -240)
        alpha.operation = "MAXIMUM"
        connect(mask(), alpha.inputs[0])
        connect(cutoff.outputs[0], alpha.inputs[1])
        connect(alpha.outputs[0], shader.inputs["Alpha"])
        tint = make("MixRGB", -310, 110)
        tint.blend_type = "MULTIPLY"
        silver = key == "SilverHair"
        tint.inputs[0].default_value = .45 if silver else .79
        tint.inputs[1].default_value = (.89, .89, .91, 1) if silver else (.016, .019, .025, 1)
        connect(image.outputs["Color"], tint.inputs[2])
        connect(tint.outputs[0], base)
        shader.inputs["Specular IOR Level"].default_value = .15
        shader.inputs["Roughness"].default_value = .7
    elif key == "StoryFace":
        temple = make("MixRGB", -300, 100)
        temple.inputs[2].default_value = (.49, .27, .187, 1)
        connect(mask(), temple.inputs[0])
        connect(image.outputs["Color"], temple.inputs[1])
        connect(temple.outputs[0], base)
    else:
        connect(image.outputs["Color"], base)


def pose(rig, name):
    animation = rig.animation_data
    animation.use_nla = False
    for track in animation.nla_tracks:
        if track.name.partition(".")[0] == name and track.strips:
            animation.action = track.strips[0].action
            return
    raise ValueError("No motion named " + name)


def load_actor(path, motion="Rest"):
    path = Path(path).resolve()
    if path.stem not in {"Story" + name for name in ACTORS}:
        raise ValueError("Select a Northline Story*.glb character")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    group = list(set(bpy.data.objects) - before)
    rig = next(ob for ob in group if ob.type == "ARMATURE")
    pose(rig, motion)
    materials = {m for ob in group if ob.type == "MESH" for m in ob.data.materials}
    for material in materials:
        material_map(material, path.parent)
    return group, rig


class NORTHLINE_OT_import(bpy.types.Operator, ImportHelper):
    bl_idname = "import_scene.northline_actor"
    bl_label = "Import Northline Actor"
    bl_options = {"UNDO"}

    filename_ext = ".glb"
    filter_glob: bpy.props.StringProperty(default="Story*.glb", options={"HIDDEN"})
    motion: bpy.props.EnumProperty(
        name="Motion", items=[(n, n, "") for n in ("Rest", "Walk", "Run", "Air")]
    )

    def execute(self, context):
        try:
            load_actor(self.filepath, self.motion)
        except (RuntimeError, ValueError, OSError) as e:
            self.report({"ERROR"}, str(e))
            return {"CANCELLED"}
        return {"FINISHED"}


def menu(self, context):
    self.layout.operator(NORTHLINE_OT_import.bl_idname, text="Northline Story Actor (.glb)")


def register():
    bpy.utils.register_class(NORTHLINE_OT_import)
    bpy.types.TOPBAR_MT_file_import.append(menu)


def unregister():
    bpy.types.TOPBAR_MT_file_import.remove(menu)
    bpy.utils.unregister_class(NORTHLINE_OT_import)


def check():
    resources = Path(__file__).resolve().parents[1] / "Assets" / "Northline" / "Resources"
    for name in ACTORS:
        group, rig = load_actor(resources / ("Story" + name + ".glb"))
        assert len(rig.data.bones) == 18
        meshes = [ob for ob in group if ob.type == "MESH"]
        names = {m.name.partition(".")[0] for ob in meshes for m in ob.data.materials}
        assert ("CampusUniform" in names) == (name != "Yue")
        assert ("SilverHair" if name == "Liu" else "NightHair") in names
        assert ("LiuSkin" if name == "Liu" else "CrewSkin" if name == "Yue" else "StoryFace") in names
        assert ("Acetate" in names) == (name == "Liu")
        assert ("WatchCase" in names) == (name == "Li")
        assert ("Visor" in names) == (name == "Fan")
        for action in ("Rest", "Walk", "Run", "Air"):
            pose(rig, action)
            for frame in (1, 5, 10, 15):
                bpy.context.scene.frame_set(frame)
                deps = bpy.context.evaluated_depsgraph_get()
                for ob in meshes:
                    evaluated = ob.evaluated_get(deps)
                    points = [evaluated.matrix_world @ v.co for v in evaluated.data.vertices]
                    assert all(math.isfinite(p.length) and p.length < 3 for p in points)
        print("Checked", name, len(rig.data.bones), "bones,", len(names), "materials")
        for ob in group:
            bpy.data.objects.remove(ob, do_unlink=True)


if __name__ == "__main__":
    register()
    if bpy.app.background and "--check" in sys.argv:
        check()
        unregister()
