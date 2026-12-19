extends Node3D
const SKY = preload("res://world/sky.hdr")
const FINISH = preload("res://world/surface.gdshader")
const WINTER = preload("res://world/winter_light.hdr")
const SETS = {
	"Powder": ["snow_02", 1.63, 0.65, 1.09, 0.87, 0.72, 8],
	"Gable": ["rough_plaster_03", 1.92, 0.511, 0.315, 0.8, 0.077, 9],
	"Roof": ["painted_concrete_02", 3.1, 0.326, 0.41, 0.36, 0.06, 10],

	"Sport": ["rubberized_track", 1.38, .282, 3.92, .55, .57, 7],
	"Brick": ["painted_brick", 1.72, .594, 1.31, .75, .84, 2],
	"Curtain": ["rough_plaster_03", 1.25, .511, 1.75, .35, .11, 3],
	"Track": ["rubberized_track", 1.94, .282, 5.6, .59, .78, 1],
	"Asphalt": ["asphalt_02", 3.25, .352, 2.51, .76, .68, 0],
	"Render": ["rough_plaster_03", 3.3, .511, 1.52, .79, .44, 2],
	"Stone": ["dirty_concrete", 3.7, .515, 1.91, .74, .56, 0],
	"Metal": ["painted_concrete_02", 1.8, .326, 2.8, .46, .14, 5],
	"Timber": ["bark_brown_02", 2., .338, 3.2, .85, .74, 0],
	"Winter": ["withered_grass", 3.4, .591, 3.4, .84, .82, 6],
	"Pavers": ["concrete_pavement_02", 2.65, .488, 3.2, .77, .62, 0],
	"Window": ["dirty_concrete", 3.6, .514, 1.2, .16, .025, 3],
	"CityGlass": ["dirty_concrete", 4.2, .514, 1.04, .23, .07, 4],
	"Plain": ["painted_concrete_02", 2.24, .325, 2., .57, .29, 0]
}
var sun = DirectionalLight3D.new()
var env = Environment.new()
var panorama = PanoramaSkyMaterial.new()
var afternoon = ShaderMaterial.new()
var glazing: Array[ShaderMaterial] = []


func _ready():
	if DisplayServer.get_name() == "headless":
		$Exterior.visible = false
		add_child(sun)
		return
	var materials = {}
	for key in SETS:
		var info = SETS[key]
		var mat = ShaderMaterial.new()
		mat.shader = FINISH
		var base_path = "res://world/" + info[0]
		if key == "Brick":
			base_path = "res://surfaces/painted_brick"
		if key=="Asphalt":
			mat.set_shader_parameter("winter_tar",preload("res://world/asphalt_07_diff.jpg"))
			mat.set_shader_parameter("winter_grain",preload("res://world/asphalt_07_nor_gl.jpg"))
			mat.set_shader_parameter("melt",preload("res://surfaces/asphalt_snow_diff.jpg"))
		mat.set_shader_parameter("layer", 1 if key == "Brick" else (2 if key == "Curtain" else 0))
		mat.set_shader_parameter("defects",preload("res://surfaces/peeling_painted_wall_diff.jpg"))
		mat.set_shader_parameter("damage",preload("res://surfaces/rusty_painted_metal_diff.jpg"))
		mat.set_shader_parameter("rough_tex",preload("res://surfaces/painted_brick_rough.jpg"))
		mat.set_shader_parameter("reflected",preload("res://surfaces/WinterSky0.png"))
		mat.set_shader_parameter("reflected_north",preload("res://surfaces/WinterSky1.png"))
		mat.set_shader_parameter("base_tex", load(base_path + "_diff.jpg"))
		mat.set_shader_parameter("micro", load(base_path + "_nor_gl.jpg"))
		mat.set_shader_parameter("patina", preload("res://world/dirty_concrete_diff.jpg"))
		for i in 6:
			mat.set_shader_parameter(
				["tile", "midpoint", "variation", "roughness", "relief", "finish"][i], info[i + 1]
			)
		materials[key] = mat
		if key in ["Window", "CityGlass", "Curtain"]:
			glazing.append(mat)
	var plexi = StandardMaterial3D.new()
	plexi.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	plexi.albedo_color = Color(.64,.81,.83,.195)
	plexi.cull_mode = BaseMaterial3D.CULL_DISABLED
	plexi.roughness = .095
	plexi.metallic = .18
	materials["Acrylic"] = plexi
	var branches = StandardMaterial3D.new()
	branches.cull_mode = BaseMaterial3D.CULL_DISABLED
	branches.vertex_color_use_as_albedo = true
	branches.roughness = .92
	materials["Twig"] = branches
	for ob in $Exterior.find_children("*", "MeshInstance3D", true, false):
		for i in ob.mesh.get_surface_count():
			var key = ob.mesh.surface_get_material(i).resource_name
			if not materials.has(key):
				push_warning("Unknown finish " + key)
			ob.set_surface_override_material(i, materials.get(key, materials.Plain))
		if ob.name in ["City silhouette", "Apartment district", "Civic spire"]:
			ob.cast_shadow = 0
	var we = WorldEnvironment.new()
	var sky = Sky.new()
	panorama.panorama = SKY
	panorama.energy_multiplier = 1.04
	afternoon.shader = preload("res://world/afternoon.gdshader")
	afternoon.set_shader_parameter("winter", WINTER)
	afternoon.set_shader_parameter("cirrus", preload("res://world/dirty_concrete_diff.jpg"))
	sky.sky_material = panorama
	sky.radiance_size = Sky.RADIANCE_SIZE_256
	env.sky = sky
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("d9e2ed")
	env.ambient_light_energy = .514
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.fog_enabled = true
	env.fog_density = .00262
	env.fog_light_color = Color("cbd6df")
	env.fog_light_energy = .60
	env.fog_sky_affect = .13
	env.fog_aerial_perspective = .25
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = .81
	env.tonemap_white = 5.8
	env.adjustment_enabled = true
	env.adjustment_contrast = 1.103
	env.adjustment_saturation = .86
	we.environment = env
	add_child(we)
	sun.rotation_degrees = Vector3(-33, -26, 0)
	sun.light_color = Color("ffe9cc")
	sun.light_energy = 1.07
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 132.
	sun.directional_shadow_blend_splits = true
	sun.shadow_bias = .026
	sun.shadow_normal_bias = .67
	sun.shadow_blur = 1.8
	add_child(sun)
	quality(true)
	winter(true)


func winter(enabled: bool):
	if DisplayServer.get_name()=="headless":
		return
	# Lower, cooler light over the depot keeps the warm fixtures and blast readable.
	sun.rotation_degrees = Vector3(-17., 112., 0.) if enabled else Vector3(-14., -61., 0.)
	sun.light_energy = 1.91 if enabled else 1.72
	sun.light_color = Color("ffcf9c" if enabled else "ffbb87")
	var direction = sun.global_basis.z.normalized()
	for mat in glazing:
		mat.set_shader_parameter("sun_dir", direction)
	afternoon.set_shader_parameter("sun_dir", direction)
	afternoon.set_shader_parameter("brightness", 1. if enabled else .55)
	env.sky.sky_material = afternoon
	env.ambient_light_color = Color("bcd4f9" if enabled else "acc8ee")
	env.ambient_light_energy = .434 if enabled else .38
	env.fog_enabled = true
	env.fog_density = .00285 if enabled else .0046
	env.fog_sky_affect = .0
	env.fog_light_color = Color("d5d8e3" if enabled else "b1c2d8")
	env.fog_light_energy = .72 if enabled else .575
	env.fog_sun_scatter = .065
	env.fog_aerial_perspective = .19
	env.adjustment_contrast = 1.112 if enabled else 1.10
	env.adjustment_saturation = .94 if enabled else .89
	env.tonemap_exposure = .85 if enabled else .91
	env.ssr_enabled = false


func indoor(high: bool):
	env.sky.sky_material = panorama
	env.ambient_light_color = Color("cddbf3")
	env.ambient_light_energy = .43
	sun.rotation_degrees = Vector3(-24., 64., 0.)
	sun.light_color = Color("ffd2a0")
	sun.light_energy = 2.27
	env.fog_enabled = false
	env.adjustment_contrast = 1.075
	env.adjustment_saturation = .93
	env.ssr_enabled = high and RenderingServer.get_current_rendering_method()=="forward_plus"
	env.tonemap_exposure = .97


func quality(high):
	var full = RenderingServer.get_current_rendering_method() == "forward_plus"
	# 4x MSAA, SSAO and SSIL together took the 1080p campus battle on a 780M
	# from ~58 fps to ~18 fps (tests/perf.gd), while the rest cost little.
	# High keeps full render scale, glow and long shadows; smooth drops to 0.8.
	env.ssao_enabled = false
	env.ssao_radius = 1.58
	env.ssao_intensity = 3.73
	env.ssao_power = 1.74
	env.ssao_light_affect = .37
	env.ssil_enabled = false
	env.ssil_radius = 3.12
	env.ssil_intensity = .82
	env.ssao_sharpness = .84
	env.glow_enabled = high and full
	env.glow_intensity = .28
	env.glow_strength = .63
	env.glow_hdr_threshold = 1.3
	sun.directional_shadow_max_distance = 132 if high else 74
	get_viewport().msaa_3d = Viewport.MSAA_DISABLED
	get_viewport().scaling_3d_scale = 1. if high else .8
