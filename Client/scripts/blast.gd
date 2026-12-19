extends Node3D
## Render-only depot burst. The yard owns the event and all physical destruction.
const CLOUD = preload("res://surfaces/plume.gdshader")
enum { FIRE, SOOT, DUST, JET, FLASH, WAVE }
static var grain
var layers = []
var lamp: OmniLight3D
var age := 0.
var rng := RandomNumberGenerator.new()
var rich := true
var quad := QuadMesh.new()


static func texture():
	if grain:
		return grain
	var noise = FastNoiseLite.new()
	noise.seed = 4061
	noise.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	noise.frequency = .022
	noise.fractal_octaves = 5
	noise.fractal_gain = .57
	var image = noise.get_seamless_image(256, 256, false, false, .16)
	image.generate_mipmaps()
	grain = ImageTexture.create_from_image(image)
	return grain


func puff(kind: int, offset: Vector3, size: float, life: float, delay: float):
	var card = MeshInstance3D.new()
	card.mesh = quad
	card.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	card.extra_cull_margin = 5.
	var mat = ShaderMaterial.new()
	mat.shader = CLOUD
	mat.set_shader_parameter("noise_map", texture())
	mat.set_shader_parameter("phase", rng.randf_range(0., TAU))
	mat.set_shader_parameter("kind", kind)
	if kind == FLASH:
		mat.render_priority = 1
	if kind == JET:
		mat.set_shader_parameter("axis", offset.normalized())
	if kind == WAVE:
		# One horizontal sheet under the upright dust cards. Draw behind the smoke.
		card.rotation.x = -PI*.5
		mat.render_priority = -1
	card.material_override = mat
	add_child(card)
	layers.append({"card":card, "mat":mat, "kind":kind, "offset":offset, "size":size,
		"life":life, "delay":delay})


func ignite():
	# The event already contains the centre. Reuse it for repeatable local visuals
	# without consuming the gameplay random sequence or sending extra state.
	rng.seed = hash(global_position)
	# Use the actual viewport setting so previews and the F3 quality switch agree.
	rich = get_viewport().scaling_3d_scale > .9 and RenderingServer.get_current_rendering_method() == "forward_plus"
	lamp = OmniLight3D.new()
	add_child(lamp)
	lamp.omni_range = 14.
	lamp.position.y = .81
	lamp.light_color = Color("ffdd9b")
	puff(FLASH, Vector3.UP * .48, 6.7, .118, 0.)
	puff(FIRE, Vector3.UP * .61, 4.35, 1.68, 0.)
	# Multiple lobes start in quick succession, then cool into the rising column.
	for i in (9 if rich else 6):
		var a = i * 2.39996
		var height = rng.randf_range(.22, 1.65)
		var radius = rng.randf_range(.78, 1.56) * (1.2 - height * .24)
		puff(FIRE, Vector3(radius*cos(a), height, radius*sin(a)), rng.randf_range(2.42, 3.68),
			rng.randf_range(1.07, 1.79), rng.randf_range(.0, .076))
	for i in (8 if rich else 5):
		var a = i * 2.39996
		var speed = rng.randf_range(.33, 1.49)
		puff(SOOT, Vector3(cos(a)*speed, rng.randf_range(.32, 1.97), sin(a)*speed),
			rng.randf_range(3.12, 4.62), rng.randf_range(3.16, 4.18), rng.randf_range(.10, .42))
	# Jets leave the centre before the slower billows catch up.
	for i in (9 if rich else 5):
		var a = i * 2.39996
		var path = Vector3(cos(a), rng.randf_range(.26, 1.55), sin(a)).normalized()
		puff(JET, path*rng.randf_range(3.6, 5.37), rng.randf_range(.64, 1.32), rng.randf_range(.55, .97), rng.randf_range(0., .047))
	if global_position.y < 1.65:
		for i in (11 if rich else 7):
			var a = i * TAU / (11. if rich else 7.) + .23
			var radius = rng.randf_range(3.61, 4.98) if i%3 else rng.randf_range(1.3, 2.5)
			puff(DUST, Vector3(cos(a)*radius, rng.randf_range(.11, .32)-global_position.y, sin(a)*radius),
				rng.randf_range(3.35, 4.31), rng.randf_range(1.57, 2.68), rng.randf_range(.01, .078))
		puff(WAVE, Vector3.UP*(.047-global_position.y), 13.6, 1.17, .015)
	sparks(true)
	sparks(false)
	if rich:
		sparks(true, true)
	advance(0.)


func sparks(hot, floating := false):
	var particles = CPUParticles3D.new()
	particles.use_fixed_seed = true
	particles.seed = rng.randi()
	particles.amount = (92 if hot else 55) if rich else (52 if hot else 28)
	particles.lifetime = 1.08 if hot else 1.52
	particles.lifetime_randomness = .46
	particles.one_shot = true
	particles.explosiveness = .957
	particles.direction = Vector3.UP
	particles.spread = 83.
	particles.gravity = Vector3.DOWN * (12. if hot else 17.)
	particles.initial_velocity_min = 5.1 if hot else 3.2
	particles.initial_velocity_max = 22. if hot else 13.
	particles.damping_min = 4. if hot else 0.
	particles.damping_max = 12. if hot else 2.
	particles.scale_amount_min = .4
	particles.scale_amount_max = 1.45
	particles.particle_flag_align_y = hot
	particles.angular_velocity_max = 0. if hot else 540.
	var taper = Curve.new()
	taper.add_point(Vector2(0., 1.))
	taper.add_point(Vector2(.34, .53 if hot else .97))
	taper.add_point(Vector2(.76, .29 if hot else .82))
	taper.add_point(Vector2(1., 0.))
	particles.scale_amount_curve = taper
	var mesh = BoxMesh.new()
	mesh.size = Vector3(.015,.31,.015) if hot else Vector3(.066,.094,.031)
	var mat = StandardMaterial3D.new()
	if hot:
		var heat = Gradient.new()
		heat.offsets = PackedFloat32Array([0., .17, .58, 1.])
		heat.colors = PackedColorArray([Color(6.,3.4,.98), Color(4.,1.08,.10),
			Color(1.7,.27,.018), Color(.35,.044,.008)])
		particles.color_ramp = heat
		mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		mat.vertex_color_use_as_albedo = true
	else:
		mat.albedo_color = Color("4a3930")
	if floating:
		# Put some of the original spark budget into slower, wind-blown embers.
		particles.amount = 28
		particles.lifetime = 1.63
		particles.explosiveness = .52
		particles.direction = Vector3(.13, 1., -.06).normalized()
		particles.spread = 67.
		particles.initial_velocity_min = 2.6
		particles.initial_velocity_max = 6.9
		particles.damping_min = .8
		particles.damping_max = 2.4
		particles.gravity = Vector3(.93, -1.8, -.22)
		mesh.size = Vector3(.027,.064,.026)
		particles.color_ramp.colors = PackedColorArray([Color(4.,.85,.08), Color(4.,.57,.04),
			Color(2.65,.28,.014), Color(.26,.02,.003)])
	mesh.material = mat
	particles.mesh = mesh
	particles.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(particles)
	particles.position.y = .19
	particles.restart(true)


func advance(dt):
	age += dt
	# Short white flash with a softer amber tail. No sustained light after the burn.
	if lamp.visible:
		lamp.light_energy = 61.*exp(-age*30.) + 21.*exp(-age*4.35)
		lamp.light_color = Color("ffdd9b").lerp(Color("ff762a"), 1.-exp(-age*10.))
		lamp.position.y = .81 + age*1.4
		lamp.visible = age < 1.05
	for i in range(layers.size()-1, -1, -1):
		var layer = layers[i]
		var card = layer.card
		var seconds = age - layer.delay
		if seconds >= layer.life:
			card.queue_free()
			layers.remove_at(i)
			continue
		card.visible = seconds >= 0.
		if seconds < 0.:
			continue
		var t = seconds / layer.life
		var drift = Vector3(.42, .0, -.10) * seconds * seconds
		var size = layer.size
		match layer.kind:
			WAVE:
				card.position = layer.offset
				card.scale = Vector3.ONE * size
			FLASH:
				card.position = layer.offset
				card.scale = Vector3.ONE * size * (.48 + .79 * sqrt(t))
			JET:
				var tail = 1. - exp(-seconds * 7.)
				card.position = layer.offset * .69 * tail + Vector3.UP*(.18 + seconds*.62) + drift*.32
				card.scale = Vector3(size*(.29+1.63*t), .3+layer.offset.length()*tail, 1.)
			DUST:
				var wave = 1. - exp(-seconds*6.7)
				var roll = sin(t*PI) * .32
				card.position = Vector3(layer.offset.x * wave, layer.offset.y + roll, layer.offset.z * wave) + drift*.29
				card.scale = Vector3(1., .17+.43*roll+.15*t, 1.) * size * (.32 + .71*wave + t*.41)
			FIRE, SOOT:
				var hot = layer.kind == FIRE
				var growth = 1. - exp(-seconds * (11.2 if hot else 3.9))
				card.position = layer.offset*growth + drift*.48
				# Leave a low, denser stem as the hot core lifts and cools.
				var rise = .82 + layer.offset.y*.46 if hot else .25 + layer.offset.y*.63
				card.position.y += .18 + seconds*rise
				card.scale = Vector3.ONE * size * (.24 + .77*growth + t*(.19 if hot else .58))
		layer.mat.set_shader_parameter("fraction", t)
	if layers.is_empty():
		queue_free()


func _process(dt):
	advance(dt)
