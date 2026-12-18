extends Node3D
const TEAM = preload("res://scripts/runner.gd").SIDES
const EQUIPMENT = preload("res://scripts/equipment.gd")
const CLOTH = preload("res://art/flag.gdshader")
const SILVER = Color("676e71")
var g
var hand
var flags = []
var live = false

var sound = {}
var wind


func setup(game):
	g = game
	live = DisplayServer.get_name() != "headless"
	if not live:
		return
	hand = EQUIPMENT.new()
	g.cam.add_child(hand)
	hand.setup(g)
	# No output device is available when the engine falls back to the silent driver.
	if AudioServer.get_driver_name() == "Dummy":
		return
	for k in ["step", "pave", "report", "latch", "cloth", "notice", "absorb", "burst", "district"]:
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
	hand.reset()
	for item in get_children():
		if item != wind:
			item.queue_free()
	flags.clear()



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
	hand.reset()


func update(dt, focused):
	if not live:
		return
	var r = g.rules
	hand.update(dt,focused)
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


func action(s, origin, point, hit):
	if not live:
		return
	if not g.yard:
		if hit >= 0:
			cue("cloth",-6.,1.,origin)
		return
	if s == g.mine:
		hand.fired()
		cue("report",-6.,randf_range(.95,1.05))
	else:
		cue("report",-7.,randf_range(.93,1.07),origin)
	if hit == g.mine:
		cue("absorb",-8.)
	if hit < 0 and point.distance_to(origin)<g.rules.RANGE-.1:
		var chip = mesh(self,SphereMesh.new(),point,Color("b9aa90"))
		chip.scale = Vector3.ONE*.085
		var tw = chip.create_tween()
		tw.tween_property(chip,"scale",Vector3.ONE*.002,.158)
		tw.tween_callback(chip.queue_free)
