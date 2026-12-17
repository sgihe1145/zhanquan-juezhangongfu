@tool
extends Node3D


# Some Godot import presets leave vertex colors disabled on the shared material.
func _ready() -> void:
	var palette := StandardMaterial3D.new()
	palette.resource_name = "Campus Palette"
	palette.vertex_color_use_as_albedo = true
	palette.roughness = 0.73
	for mesh in $Exterior.find_children("*", "MeshInstance3D", true, false):
		mesh.material_override = palette
