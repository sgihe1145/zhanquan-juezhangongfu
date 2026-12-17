extends CharacterBody3D
## One shared movement model for the host and local client prediction.
const COLORS = [Color("8cf34c"), Color("39d9ff"), Color("ff7745"), Color("b395ff"), Color("ffcf3f")]
const RADIUS = 0.34
const HEIGHT = 1.85
const WALK = 5.8
const RUN = 9.2
const FONT = preload("res://art/Arena.otf")
const DARK = Color("172442")
const WHITE = Color("eef6ff")
const INK = Color("0d1426")
var doll = Node3D.new()
var hips = Node3D.new()
var head = Node3D.new()
var arms: Array[Node3D] = []
var legs: Array[Node3D] = []
var shins: Array[Node3D] = []
var tag = Label3D.new()
var saved_colors: Dictionary = {}
var clock := 0.0
var stride := 0.0
var strength := 0.0
var slot := 0
var target_pos := Vector3.ZERO
var target_yaw := 0.0
var target_velocity := Vector3.ZERO
var correction := Vector3.ZERO
var trigger_jump := false
var last_jump := 0
var next_input := Vector3.ZERO
var last_input_ms := 0
var feet_down := true


func ball(
	parent: Node3D, pos: Vector3, size: Vector3, color: Color, glow := false
) -> MeshInstance3D:
	var m = MeshInstance3D.new()
	var sph = SphereMesh.new()
	sph.radius = .5
	sph.height = 1
	sph.radial_segments = 20
	sph.rings = 12
	m.mesh = sph
	m.position = pos
	m.scale = size
	var key = color.to_html() + str(glow)
	if not saved_colors.has(key):
		var mat = StandardMaterial3D.new()
		mat.albedo_color = color
		mat.roughness = .50
		if glow:
			mat.emission_enabled = true
			mat.emission = color
			mat.emission_energy_multiplier = 1.3
		saved_colors[key] = mat
	m.material_override = saved_colors[key]
	parent.add_child(m)
	return m


func joint(parent: Node3D, p: Vector3) -> Node3D:
	var pivot = Node3D.new()
	parent.add_child(pivot)
	pivot.position = p
	return pivot


func build(index: int, nickname: String, show_tag: bool, decoration := false):
	slot = index
	var c: Color = COLORS[slot]
	if not decoration:
		var hit = CollisionShape3D.new()
		var cap = CapsuleShape3D.new()
		cap.radius = RADIUS
		cap.height = HEIGHT
		hit.shape = cap
		hit.position.y = HEIGHT * .5
		add_child(hit)
	collision_layer = 2
	collision_mask = 1
	floor_snap_length = .32
	add_child(doll)
	doll.add_child(hips)
	hips.position.y = .80
	ball(hips, Vector3(0, .02, 0), Vector3(.48, .36, .38), DARK)
	ball(hips, Vector3(0, .26, 0), Vector3(.55, .58, .408), c)
	ball(hips, Vector3(0, .09, 0), Vector3(.53, .136, .411), INK)
	ball(hips, Vector3(0, .48, 0), Vector3(.62, .205, .52), WHITE)
	ball(hips, Vector3(0, .535, 0), Vector3(.57, .14, .49), DARK)
	ball(hips, Vector3(0, .3, .168), Vector3(.364, .429, .17), DARK)
	ball(hips, Vector3(0, .30, .225), Vector3(.24, .306, .085), INK)
	var id = Label3D.new()
	id.font = preload("res://art/Speed.ttf")
	id.text = "%02d" % (slot + 1)
	id.font_size = 48
	id.pixel_size = .0026
	id.position = Vector3(0, .30, .28)
	id.modulate = c
	id.outline_size = 0
	hips.add_child(id)
	ball(hips, Vector3(0, .33, -.199), Vector3(.21, .21, .05), DARK)
	ball(hips, Vector3(0, .33, -.231), Vector3(.10, .10, .016), WHITE, true)
	hips.add_child(head)
	head.position = Vector3(0, .788, -.015)
	ball(head, Vector3.ZERO, Vector3(.686, .628, .65), WHITE)
	ball(head, Vector3(0, .035, .01), Vector3(.169, .627, .66), c)
	ball(head, Vector3(0, 0, -.134), Vector3(.662, .433, .459), INK)
	ball(head, Vector3(0, .125, -.218), Vector3(.59, .127, .18), DARK)
	for side in [-1., 1.]:
		ball(head, Vector3(side * .109, -.002, -.35), Vector3(.055, .152, .049), c, true)
		ball(head, Vector3(side * .335, -.021, .007), Vector3(.116, .26, .232), DARK)
		ball(head, Vector3(side * .381, -.021, .007), Vector3(.055, .174, .167), c)
		var arm = joint(hips, Vector3(.322 * side, .397, 0))
		arms.append(arm)
		arm.rotation.z = side * .13
		ball(arm, Vector3(0, -.124, 0), Vector3(.184, .347, .203), DARK)
		ball(arm, Vector3(0, -.06, 0), Vector3(.219, .24, .25), c)
		var elbow = joint(arm, Vector3(0, -.243, 0))
		elbow.rotation.x = .46
		ball(elbow, Vector3(0, -.098, 0), Vector3(.193, .288, .211), WHITE)
		ball(elbow, Vector3(0, -.176, 0), Vector3(.192, .104, .217), c)
		ball(elbow, Vector3(0, -.264, 0), Vector3(.17, .183, .193), INK)
		var leg = joint(hips, Vector3(side * .148, 0, 0))
		legs.append(leg)
		ball(leg, Vector3(0, -.164, 0), Vector3(.218, .397, .239), DARK)
		var knee = joint(leg, Vector3(0, -.339, 0))
		shins.append(knee)
		ball(knee, Vector3(0, -.13, 0), Vector3(.194, .384, .21), WHITE)
		ball(knee, Vector3(0, -.046, -.03), Vector3(.205, .166, .217), INK)
		ball(knee, Vector3(0, -.254, 0), Vector3(.219, .145, .226), c)
		ball(knee, Vector3(0, -.359, -.066), Vector3(.25, .185, .38), INK)
		ball(knee, Vector3(0, -.318, -.061), Vector3(.251, .165, .371), c)
		ball(knee, Vector3(0, -.337, -.163), Vector3(.24, .112, .201), WHITE)
	if show_tag:
		tag.text = nickname
		tag.font = FONT
		tag.font_size = 52
		tag.pixel_size = .005
		tag.position.y = 2.24
		tag.outline_size = 10
		tag.outline_modulate = INK
		tag.modulate = c
		tag.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		tag.visibility_range_end = 48
		add_child(tag)
	else:
		tag.free()


func simulate(wish: Vector3, jump: bool, dt: float):
	var speed = RUN if wish.y > .5 else WALK
	var move = Vector3(wish.x, 0, wish.z).limit_length()
	var accel = dt * (39. if is_on_floor() else 16.)
	velocity.x = move_toward(velocity.x, move.x * speed, accel)
	velocity.z = move_toward(velocity.z, move.z * speed, accel)
	if jump and is_on_floor():
		velocity.y = 7.25
	else:
		velocity.y = maxf(-28., velocity.y - 20.5 * dt)
	move_and_slide()
	position.x = clampf(position.x, -64.2, 51.2)
	position.z = clampf(position.z, -154.2, 66.2)
	feet_down = is_on_floor()
	if move.length() > .1:
		rotation.y = lerp_angle(rotation.y, atan2(-move.x, -move.z), minf(1, dt * 16.))


func animate(dt: float, demo := false):
	clock += dt
	var speed = Vector2(velocity.x, velocity.z).length()
	strength = lerpf(strength, minf(1., speed / 6.), minf(dt * 11, 1.))
	stride += dt * (5.6 + speed * .92)
	var step = sin(stride) * strength
	var jumping = not feet_down and not demo
	hips.position.y = .811 + sin(3 * clock) * .012 + absf(step) * .063
	hips.rotation.x = -.15 * strength
	hips.rotation.y = step * .11
	head.rotation.y = sin(clock * 1.4) * (.185 if demo else .038)
	head.rotation.z = sin(clock * 1.6) * .04
	for i in 2:
		var side = i * 2 - 1
		var swing = side * step
		arms[i].rotation.x = -swing * .93 - .08
		arms[i].rotation.z = side * (.139 + .045 * sin(clock * 2.6) + .2 * strength)
		legs[i].rotation.x = swing * .88 + .06 * strength
		shins[i].rotation.x = -maxf(0., cos(stride) * side) * strength * .98 - .06
		if jumping:
			arms[i].rotation.z = side * .94
			legs[i].rotation.x = .46 + side * .51
			shins[i].rotation.x = -.86
