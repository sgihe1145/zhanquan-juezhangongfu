extends CharacterBody3D
## Character motion shared by player prediction and authority. Slot parity determines side.
const SIDES = [Color("50c8ff"), Color("ff944d")]
const COLD = Color("303b43")
const COAL = Color("171c20")
const GREY = Color("565951")
const HEIGHT = 1.83
var slot = 0
var side = 0
var facing = 0.
var tilt = 0.
var model = Node3D.new()
var torso = Node3D.new()
var legs = []
var knees = []
var arms = []
var stride = 0.
var swing = 0.
var feet_down = true
var palette = {}
var target_pos = Vector3.ZERO
var target_velocity = Vector3.ZERO
var target_yaw = 0.
var correction = Vector3.ZERO
var active_input = Vector3.ZERO
var last_input_ms = 0
var last_jump = 0
var trigger_jump = false
var pressing = false
var cooldown = 0.
var down = 0.
var protect = 0.
var shield = 100.
var since_hit = 0.
var captures = 0
var tags = 0
var scoped = false
var phase = 0.


func joint(parent, loc):
	var ob = Node3D.new()
	parent.add_child(ob)
	ob.position = loc
	return ob


func part(parent, p, dim, col, kind = 0, glow = false):
	var ob = MeshInstance3D.new()
	var mesh
	if kind == 0:
		mesh = SphereMesh.new()
		mesh.radius = .5
		mesh.height = 1
		mesh.radial_segments = 14
		mesh.rings = 8
	elif kind == 1:
		mesh = BoxMesh.new()
	else:
		mesh = CylinderMesh.new()
		mesh.radial_segments = 14
		mesh.rings = 2
		mesh.top_radius = .48
		mesh.bottom_radius = .43
		mesh.height = 1.
	ob.mesh = mesh
	ob.position = p
	ob.scale = dim
	var key = col.to_html() + str(glow)
	if not palette.has(key):
		var m = StandardMaterial3D.new()
		m.albedo_color = col
		m.roughness = .68 if not glow else .35
		if glow:
			m.emission_enabled = true
			m.emission = col
			m.emission_energy_multiplier = .42
		else:
			m.normal_enabled = true
			m.normal_texture = preload("res://art/denim_fabric_nor_gl.jpg")
			m.uv1_scale = Vector3(1.46, 1.6, 1.46)
			m.normal_scale = .47
		palette[key] = m
	ob.material_override = palette[key]
	parent.add_child(ob)
	return ob


func build(s: int, mine: bool):
	slot = s
	side = slot % 2
	var team = SIDES[side]
	var cap = CapsuleShape3D.new()
	cap.radius = .34
	cap.height = HEIGHT
	var shape = CollisionShape3D.new()
	shape.shape = cap
	shape.position.y = HEIGHT * .5
	add_child(shape)
	collision_layer = 2
	collision_mask = 1
	floor_snap_length = .26
	add_child(model)
	model.add_child(torso)
	if mine or DisplayServer.get_name() == "headless":
		model.visible = false
		return
	var suit = Color("39454e") if side == 0 else Color("524438")
	var coat = Color("48606a") if side == 0 else Color("725847")
	phase = slot * 1.29
	torso.position.y = .91
	part(torso, Vector3(0, .035, 0), Vector3(.355, .256, .264), suit)
	part(torso, Vector3(0, .233, 0), Vector3(.339, .4, .231), suit, 2)
	part(torso, Vector3(0, .414, 0), Vector3(.458, .391, .267), coat)
	part(torso, Vector3(0, .348, -.021), Vector3(.386, .343, .307), COLD, 2)
	part(torso, Vector3(0, .31, -.156), Vector3(.257, .263, .058), COAL, 1)
	part(torso, Vector3(0, .372, -.188), Vector3(.196, .056, .012), team, 1, true)
	part(torso, Vector3(0, .363, .129), Vector3(.295, .37, .141), COLD, 2)
	part(torso, Vector3(0, .377, .205), Vector3(.189, .04, .021), team, 1, true)
	part(torso, Vector3(0, .114, 0), Vector3(.398, .077, .27), COAL, 2)
	part(torso, Vector3(0, .573, 0), Vector3(.176, .186, .162), COAL, 2)
	part(torso, Vector3(0, .70, -.024), Vector3(.217, .284, .229), COAL)
	part(torso, Vector3(0, .775, -.02), Vector3(.266, .227, .274), COLD)
	part(torso, Vector3(0, .715, -.093), Vector3(.26, .117, .207), Color("121c24"))
	part(torso, Vector3(0, .731, -.118), Vector3(.251, .036, .156), team, 0, true)
	part(torso, Vector3(0, .81, -.133), Vector3(.235, .055, .134), COAL)
	part(torso, Vector3(0, .334, .184), Vector3(.248, .30, .094), suit, 2)
	for j in range(3):
		part(torso, Vector3(0, .236 + j * .041, .234), Vector3(.192, .016, .011), GREY, 1)
	part(torso, Vector3(0, .39, .234), Vector3(.151, .05, .012), team, 1, true)
	for signum in [-1., 1.]:
		part(torso, Vector3(signum * .098, .395, .178), Vector3(.036, .324, .08), COAL, 1).rotation.x = -.212
		part(torso, Vector3(signum * .125, .461, .154), Vector3(.051, .053, .035), GREY, 1)
		part(torso, Vector3(signum * .088, .214, -.181), Vector3(.094, .129, .048), suit, 1)
		part(torso, Vector3(signum * .094, .443, -.112), Vector3(.043, .207, .103), coat, 1)
		part(torso, Vector3(signum * .118, .76, -.044), Vector3(.031, .061, .084), GREY, 1)
		part(torso, Vector3(signum * .111, .694, -.01), Vector3(.047, .13, .105), COLD)
		part(torso, Vector3(signum * .132, .509, -.075), Vector3(.072, .195, .141), GREY, 1).rotation.x = .45
		part(torso, Vector3(signum * .173, .106, 0), Vector3(.092, .127, .144), COLD, 1)
		var a = joint(torso, Vector3(signum * .233, .495, 0))
		arms.append(a)
		part(a, Vector3(0, -.123, 0), Vector3(.154, .387, .157), coat)
		part(a, Vector3(0, -.09, 0), Vector3(.158, .068, .166), team, 2, true)
		part(a, Vector3(0, -.178, 0), Vector3(.15, .064, .147), COLD, 2)
		part(a, Vector3(0, -.205, 0), Vector3(.141, .06, .144), GREY, 2)
		var elbow = joint(a, Vector3(0, -.284, 0))
		elbow.rotation.x = 1.16
		part(elbow, Vector3(0, -.105, 0), Vector3(.124, .29, .124), suit)
		part(elbow, Vector3(0, -.188, 0), Vector3(.129, .115, .131), COAL, 2)
		part(elbow, Vector3(0, -.244, 0), Vector3(.12, .042, .114), team, 2, true)
		part(elbow, Vector3(0, -.326, 0), Vector3(.106, .156, .117), COAL)
		var leg = joint(torso, Vector3(signum * .1, 0, 0))
		legs.append(leg)
		part(leg, Vector3(0, -.18, 0), Vector3(.172, .502, .192), suit)
		part(leg, Vector3(signum * .063, -.169, .012), Vector3(.079, .165, .155), coat, 1)
		part(leg, Vector3(0, -.366, -.056), Vector3(.143, .174, .127), COLD)
		part(leg, Vector3(0, -.224, .011), Vector3(.178, .05, .185), COLD, 2)
		part(leg, Vector3(0, -.297, .011), Vector3(.157, .044, .172), COAL, 2)
		var knee = joint(leg, Vector3(0, -.399, 0))
		knees.append(knee)
		part(knee, Vector3(0, -.149, .013), Vector3(.151, .401, .163), suit)
		part(knee, Vector3(0, -.328, .0), Vector3(.14, .143, .161), COAL, 2)
		part(knee, Vector3(0, -.432, -.042), Vector3(.146, .139, .28), COAL)
		part(knee, Vector3(0, -.473, -.043), Vector3(.146, .041, .261), Color("171819"), 1)


func simulate(wish: Vector3, jump: bool, dt: float, carrying: bool):
	var speed = (8.9 if wish.y > .5 else 5.6) * (.93 if carrying else 1.)
	var move = Vector3(wish.x, 0, wish.z).limit_length()
	var accel = dt * (43. if is_on_floor() else 15.)
	velocity.x = move_toward(velocity.x, move.x * speed, accel)
	velocity.z = move_toward(velocity.z, move.z * speed, accel)
	if jump and is_on_floor():
		velocity.y = 6.35
	else:
		velocity.y = maxf(-28., velocity.y - 20.5 * dt)
	move_and_slide()
	position.x = clampf(position.x, -64.2, 51.2)
	position.z = clampf(position.z, -154.2, 66.2)
	feet_down = is_on_floor()
	rotation.y = facing


func animate(dt):
	if legs.is_empty():
		return
	model.visible = down <= 0.
	var speed = Vector2(velocity.x, velocity.z).length()
	swing = lerpf(swing, minf(1., speed / 6.), minf(dt * 11, 1.))
	stride += dt * (5.6 + speed * .94)
	var step = sin(stride) * swing
	phase += dt
	torso.position.y = .918 + .008 * sin(phase * 2.8) + absf(step) * .042
	torso.rotation.x = -.148 * swing + clampf(tilt, -.65, .65) * .27
	torso.rotation.y = step * .121
	for i in 2:
		var k = i * 2. - 1.
		arms[i].rotation.z = k * .108
		arms[i].rotation.x = (
			1.18 + tilt * .63 if i == 1 and cooldown > .1 else -.59 * k * step + .16
		)
		legs[i].rotation.x = step * k * .84 + .097 * swing
		knees[i].rotation.x = -maxf(0., cos(stride) * k) * swing * 1.15 - .084
		if not feet_down and (velocity.y > 0.45 or velocity.y < -2.6):
			legs[i].rotation.x = .58 + k * .54
			knees[i].rotation.x = -1.12
