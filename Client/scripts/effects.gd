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
	for k in ["step", "pave", "report", "latch", "cloth", "notice", "absorb", "burst", "glass", "district"]:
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
	stock.clear()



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
	for t in 3 if g.battle else 2:
		var p = g.rules.NODES[t] if g.battle else g.rules.BASE[t]
		var col = Color("ced5d7") if g.battle else TEAM[t]
		tube(self, p + Vector3.UP * .087, .61, .132, SILVER)
		tube(self, p + Vector3.UP * .157, .573, .042, col, 1.5)
		tube(self, p + Vector3.UP * .185, .528, .042, SILVER)
		var ring = TorusMesh.new()
		ring.inner_radius = g.rules.RADIUS-.066 if g.battle else 2.54
		ring.outer_radius = g.rules.RADIUS if g.battle else 2.62
		mesh(self, ring, p + Vector3.UP * (.054 if g.yard else .087), col, .04 if g.battle else 1.15)
		var mount = Node3D.new()
		add_child(mount)
		mount.position = p
		mount.rotation.y = -.62
		tube(mount, Vector3.UP * 1.87, .041, 3.69, SILVER)
		tube(mount, Vector3.UP * 3.72, .049, .122, col, 2.)
		var plane = PlaneMesh.new()
		plane.orientation = PlaneMesh.FACE_Z
		plane.size = Vector2(1.86, 1.14)
		plane.subdivide_width = 26
		plane.subdivide_depth = 9
		var cloth = mesh(mount, plane, Vector3(.939, 3.01, 0), col)
		var mat = ShaderMaterial.new()
		mat.shader = CLOTH
		mat.set_shader_parameter("tone", col)
		cloth.material_override = mat
		flags.append(mount)
		if g.battle:
			var glyph=Label3D.new()
			glyph.text=g.rules.LETTERS[t]
			glyph.font=preload("res://art/Speed.ttf")
			glyph.font_size=136
			glyph.outline_size=0
			glyph.pixel_size=.005
			glyph.double_sided=true
			mount.add_child(glyph)
			glyph.position=Vector3(.96,3.,.083)
			mount.set_meta("label",glyph)
			mount.set_meta("cloth",cloth)
	hand.reset()


func update(dt, focused):
	if not live:
		return
	var r = g.rules
	hand.update(dt,focused)
	if g.battle:
		sector_art(r)
		return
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
	if not g.equipped:
		if hit >= 0:
			cue("cloth",-6.,1.,origin)
		return
	if s == g.mine:
		hand.fired()
		cue("report",-6.,randf_range(.95,1.05)*g.bodies[s].Gear.SOUND[g.bodies[s].weapon])
	else:
		cue("report",-7.,randf_range(.93,1.07)*g.bodies[s].Gear.SOUND[g.bodies[s].weapon],origin)
	if hit == g.mine:
		cue("absorb",-8.)
	if hit < 0 and point.distance_to(origin)<g.rules.RANGE-.1:
		var chip = mesh(self,SphereMesh.new(),point,Color("b9aa90"))
		chip.scale = Vector3.ONE*.085
		var tw = chip.create_tween()
		tw.tween_property(chip,"scale",Vector3.ONE*.002,.158)
		tw.tween_callback(chip.queue_free)


var stock={}
func sector_art(r):
	for j in 3:
		var pole=flags[j]
		var cloth=pole.get_meta("cloth")
		var color=Color("929ca2") if r.owners[j]<0 else TEAM[r.owners[j]]
		cloth.material_override.set_shader_parameter("tone",color)
		cloth.position.y=1.26+absf(r.meter[j])*1.75
		pole.get_meta("label").position.y=cloth.position.y
	for s in stock.keys():
		if not r.caches.has(s):
			stock[s].queue_free()
			stock.erase(s)
	for s in r.caches:
		var item=r.caches[s]
		if stock.has(s):
			stock[s].position=item.pos
			continue
		var crate=Node3D.new()
		add_child(crate)
		stock[s]=crate
		crate.position=item.pos
		var med=item.role==1
		for k in 2:
			var box=BoxMesh.new()
			box.size=Vector3(.75+k*.024,.39 if k==0 else .066,.49+k*.024)
			mesh(crate,box,Vector3.UP*(.206 if k==0 else .414),Color("405849") if med else Color("66533c"))
		for sign_x in [-1,1]:
			var strap=BoxMesh.new()
			strap.size=Vector3(.045,.449,.528)
			mesh(crate,strap,Vector3(sign_x*.26,.23,0.),Color("242929"))
		for k in 2 if med else 3:
			var symbol=BoxMesh.new()
			symbol.size=Vector3(.242 if med and k==0 else .062,.009,.24 if k>0 or not med else .062)
			mesh(crate,symbol,Vector3(0. if med else .11*(k-1),.456,0.),Color("e7ece8"))
