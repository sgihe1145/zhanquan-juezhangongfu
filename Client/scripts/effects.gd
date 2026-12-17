extends Node3D
const TEAM = preload("res://scripts/runner.gd").SIDES
const ARM = preload("res://art/Relay.glb")
const CLOTH = preload("res://art/flag.gdshader")
const SILVER = Color("676e71")
var g
var hand
var flags = []
var live = false
var ads = 0.
var sound = {}
var wind


func setup(game):
	g = game
	live = DisplayServer.get_name() != "headless"
	if not live:
		return
	hand = ARM.instantiate()
	g.cam.add_child(hand)
	hand.visible = false
	hand.scale = Vector3.ONE * .37
	for m in hand.find_children("*", "MeshInstance3D", true, false):
		m.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		for i in m.mesh.get_surface_count():
			var original = m.mesh.surface_get_material(i)
			var key = original.resource_name
			if key in ["white", "teal", "panel", "screw"]:
				continue
			var cloth = key in ["canvas", "jacket", "textile", "strap", "grip", "rubber"]
			var mat = ShaderMaterial.new()
			mat.shader = preload("res://art/finish.gdshader")
			mat.set_shader_parameter("fabric", cloth)
			mat.set_shader_parameter("tint", original.albedo_color)
			mat.set_shader_parameter("alloy", original.metallic)
			mat.set_shader_parameter("rough", original.roughness)
			mat.set_shader_parameter(
				"grain",
				(
					preload("res://art/denim_fabric_diff.jpg")
					if cloth
					else preload("res://world/dirty_concrete_diff.jpg")
				)
			)
			mat.set_shader_parameter(
				"bump",
				(
					preload("res://art/brown_leather_nor_gl.jpg")
					if key in ["grip", "rubber"]
					else preload("res://art/denim_fabric_nor_gl.jpg")
				)
			)
			m.set_surface_override_material(i, mat)
	# No output device is available when the engine falls back to the silent driver.
	if AudioServer.get_driver_name() == "Dummy":
		return
	for k in ["step", "pave", "ping", "tag", "notice", "absorb", "district"]:
		sound[k] = load("res://art/" + k + ".wav")
	wind = AudioStreamPlayer.new()
	wind.stream = sound.district
	wind.volume_db = -21
	add_child(wind)
	var bed: AudioStreamWAV = sound.district
	bed.loop_end = roundi(bed.get_length() * bed.mix_rate)
	bed.loop_mode = AudioStreamWAV.LOOP_FORWARD
	wind.play()


func silence():
	for node in get_children():
		if node is AudioStreamPlayer or node is AudioStreamPlayer3D:
			node.stop()
			node.stream = null
	sound.clear()


func _exit_tree():
	silence()


func cue(key, vol = -9., speed = 1., p = null):
	if not live or not sound.has(key):
		return
	var s
	if p == null:
		s = AudioStreamPlayer.new()
	else:
		s = AudioStreamPlayer3D.new()
		s.position = p
		s.unit_size = 4.
		s.max_distance = 41.
	add_child(s)
	s.stream = sound[key]
	s.volume_db = vol
	s.pitch_scale = speed
	s.finished.connect(s.queue_free)
	s.play()


func step(p):
	var paved = p.x > 2. or (p.z < -32 and p.z > -78)
	cue("pave" if paved else "step", -11., randf_range(.82, 1.13))


func reset():
	if not live:
		return
	hand.visible = false
	for item in get_children():
		if item != wind:
			item.queue_free()
	flags.clear()
	ads = 0.


func mesh(parent, geom, p, col, lumen = 0.):
	var shape = MeshInstance3D.new()
	shape.mesh = geom
	shape.position = p
	var mat = StandardMaterial3D.new()
	mat.albedo_color = col
	mat.metallic = .28
	mat.roughness = .54
	if lumen > 0.:
		mat.emission_enabled = true
		mat.emission = col
		mat.emission_energy_multiplier = lumen
	shape.material_override = mat
	parent.add_child(shape)
	return shape


func tube(parent, loc, r, h, col, lumen = 0.):
	var geo = CylinderMesh.new()
	geo.top_radius = r
	geo.bottom_radius = r
	geo.height = h
	geo.radial_segments = 32
	geo.rings = 1
	return mesh(parent, geo, loc, col, lumen)


func start():
	if not live:
		return
	for t in 2:
		var p = g.rules.BASE[t]
		tube(self, p + Vector3.UP * .087, .61, .132, SILVER)
		tube(self, p + Vector3.UP * .157, .573, .042, TEAM[t], 1.5)
		tube(self, p + Vector3.UP * .185, .528, .042, SILVER)
		var ring = TorusMesh.new()
		ring.inner_radius = 2.54
		ring.outer_radius = 2.62
		mesh(self, ring, p + Vector3.UP * .078, TEAM[t], 1.15)
		var mount = Node3D.new()
		add_child(mount)
		mount.position = p
		mount.rotation.y = -.62
		tube(mount, Vector3.UP * 1.87, .041, 3.69, SILVER)
		tube(mount, Vector3.UP * 3.72, .049, .122, TEAM[t], 2.)
		var plane = PlaneMesh.new()
		plane.orientation = PlaneMesh.FACE_Z
		plane.size = Vector2(1.86, 1.14)
		plane.subdivide_width = 26
		plane.subdivide_depth = 9
		var cloth = mesh(mount, plane, Vector3(.939, 3.01, 0), TEAM[t])
		var mat = ShaderMaterial.new()
		mat.shader = CLOTH
		mat.set_shader_parameter("tone", TEAM[t])
		cloth.material_override = mat
		flags.append(mount)
	hand.visible = true


func update(dt, focused):
	if not live:
		return
	var a = g.bodies[g.mine]
	var r = g.rules
	hand.visible = not r.finished and a.down <= 0
	ads = lerpf(ads, 1. if focused else 0., minf(dt * 12., 1.))
	var sway = sin(g.time_in_motion) * g.walk
	var bob = cos(g.time_in_motion * 2.) * g.walk
	var lift = sin(Time.get_ticks_msec() * .0025)
	var reach = Vector3(.246 + .016 * sway, -.245 + .01 * bob + .003 * lift, -.451)
	reach.y -= .054 * g.sprint + .008 * a.velocity.y * .25
	reach = reach.lerp(Vector3(.142, -.208, -.478), ads)
	reach += Vector3(0, .014, .033) * g.viewkick
	hand.position = reach * .37
	hand.rotation = Vector3(
		.18 + g.sprint * .18 - .14 * g.viewkick, .39 - ads * .19 + .045 * sway, .095 - .067 * sway
	)
	for t in 2:
		var slot = r.holders[t]
		var flag = flags[t]
		flag.visible = slot != g.mine
		if slot >= 0:
			var holder = g.bodies[slot]
			flag.position = holder.position + holder.transform.basis * Vector3(.12, .56, .19)
			flag.scale = Vector3.ONE * .61
		else:
			flag.position = r.flags[t]
			flag.scale = Vector3.ONE if r.home(t) else Vector3.ONE * .78


func beam(s, from, to, hit):
	if not live:
		return
	if s == g.mine:
		from = g.cam.global_transform * Vector3(.14, -.14, -.52)
		cue("ping", -9., randf_range(.94, 1.06))
		if hit >= 0:
			cue("tag", -11.)
	else:
		from.y -= .26
		cue("ping", -10., 1., from)
	if hit == g.mine:
		cue("absorb", -7.)
	var dist = from.distance_to(to)
	if dist < .15:
		return
	var ray = tube(self, (from + to) * .5, .016, dist, TEAM[s % 2], 3.6)
	ray.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	ray.quaternion = Quaternion(Vector3.UP, (to - from).normalized())
	var tw = ray.create_tween()
	tw.tween_property(ray, "scale", Vector3(.04, 1, .04), .123)
	tw.tween_callback(ray.queue_free)
	var spark = mesh(self, SphereMesh.new(), to, TEAM[s % 2], 4.1)
	spark.scale = Vector3.ONE * .13
	var blink = spark.create_tween()
	blink.tween_property(spark, "scale", Vector3.ONE * .01, .137)
	blink.tween_callback(spark.queue_free)
