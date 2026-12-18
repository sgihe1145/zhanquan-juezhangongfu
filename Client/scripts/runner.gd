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
var feet_down = true
var stock := false
var player: AnimationPlayer
var bones: Skeleton3D
var pose := 0.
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
const Gear = preload("res://scripts/loadout.gd")
var depot_kit = false
var primary = 0
var weapon = 0
var stowed = 15
var spare = 60
var grenades = 0
var change = 0.
var toss = 0.
var heat = 0.
var trigger_held = false
var focus = false
var held_id = 0
var CAPACITY = 30
var RELOAD_TIME = 2.42
var rounds: int = CAPACITY
var reserve := 120
var reloading := 0.
var health = 100.
var held: Node3D
var since_hit = 0.
var captures = 0
var tags = 0
var scoped = false
var phase = 0.


func select_model(id):
	weapon = id
	CAPACITY = Gear.MAGS[id]
	RELOAD_TIME = Gear.LOAD[id]


func deploy_gear(role):
	depot_kit = true
	primary = Gear.ROLE[role]
	select_model(primary)
	rounds = CAPACITY
	reserve = Gear.POOL[weapon]
	stowed = Gear.MAGS[Gear.SIDE]
	spare = Gear.POOL[Gear.SIDE]
	grenades = 2
	change = 0.
	heat = 0.
	toss = 0.
	cooldown = 0.
	reloading = 0.
	trigger_held = false


func swap_weapon():
	if not depot_kit or down > 0 or change > 0. or toss > 0. or cooldown > .13:
		return
	var old_rounds = rounds
	var old_reserve = reserve
	select_model(primary if weapon == Gear.SIDE else Gear.SIDE)
	rounds = stowed
	reserve = spare
	stowed = old_rounds
	spare = old_reserve
	reloading = 0.
	heat = 0.
	change = .34
	cooldown = maxf(cooldown, change)
	pressing = false


func use_vanguard():
	var path = "res://licensed/Vanguard.glb"
	if not ResourceLoader.exists(path):
		return false
	var obj = load(path).instantiate()
	model.rotation.y = 0
	model.add_child(obj)
	player = obj.get_node("AnimationPlayer")
	bones = obj.get_node("Character/Skeleton3D")
	stock = true
	for clip in ["Idle", "Walk", "Run"]:
		player.get_animation(clip).loop_mode = Animation.LOOP_LINEAR
	player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	player.play("Idle")
	player.advance(0.)
	player.seek(.27*slot,true)
	for m in obj.find_children("*","MeshInstance3D",true,false):
		var mat = m.mesh.surface_get_material(0)
		var sh = ShaderMaterial.new()
		sh.shader = preload("res://art/vanguard.gdshader")
		sh.set_shader_parameter("color_map",mat.albedo_texture)
		sh.set_shader_parameter("normal_tex",mat.normal_texture)
		sh.set_shader_parameter("environment",preload("res://surfaces/WinterSky0.png"))
		sh.set_shader_parameter("detail",preload("res://world/dirty_concrete_diff.jpg"))
		sh.set_shader_parameter("amber",side == 1)
		sh.set_shader_parameter("visor","Visor" in mat.resource_name)
		m.material_override = sh
	return true


func use_varsity():
	var obj = preload("res://art/Varsity.glb").instantiate()
	model.add_child(obj)
	player = obj.get_node("AnimationPlayer")
	bones = obj.get_node("RunnerSkeleton/Skeleton3D")
	for clip in ["Rest", "Walk", "Run", "Air"]:
		player.get_animation(clip).loop_mode = Animation.LOOP_LINEAR
	player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	player.play("Rest")
	player.advance(0.)
	player.seek(.423*slot,true)
	for m in obj.find_children("*","MeshInstance3D",true,false):
		for i in m.mesh.get_surface_count():
			var mat = m.mesh.surface_get_material(i).duplicate()
			var key = mat.resource_name
			if key in ["Hair","Body","Shoes"]:
				if key == "Body":
					mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
					mat.alpha_scissor_threshold = .45
					mat.roughness = .83
					mat.albedo_color = Color("ffefe2")
				if key == "Hair":
					mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
					mat.alpha_scissor_threshold = .29
					mat.cull_mode = BaseMaterial3D.CULL_DISABLED
				m.set_surface_override_material(i,mat)
			else:
				var sh = ShaderMaterial.new()
				sh.shader = preload("res://art/varsity.gdshader")
				sh.set_shader_parameter("coat",key=="Warmup")
				sh.set_shader_parameter("white",key=="Line")
				sh.set_shader_parameter("orange",side==1)
				sh.set_shader_parameter("weave",preload("res://surfaces/denim_fabric_06_diff.jpg"))
				sh.set_shader_parameter("relief",mat.normal_texture if mat.normal_texture else preload("res://art/denim_fabric_nor_gl.jpg"))
				sh.set_shader_parameter("creases",mat.albedo_texture if mat.albedo_texture else preload("res://art/denim_fabric_diff.jpg"))
				m.set_surface_override_material(i,sh)


func build(s: int, mine: bool, kit := 0, armed := false):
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
	model.rotation.y = PI
	if mine or DisplayServer.get_name() == "headless":
		model.visible = false
		return
	if armed:
		held = Gear.make(0,true)
		add_child(held)
		held.rotation.y = PI
		held.scale = Vector3.ONE*.411
	if kit == 0:
		use_varsity()
		return
	if kit == 1 and use_vanguard():
		return
	var courier = preload("res://art/Courier.glb").instantiate()
	model.add_child(courier)
	player = courier.get_node("AnimationPlayer")
	for clip in ["Walk", "Run", "Rest", "Air"]:
		player.get_animation(clip).loop_mode = Animation.LOOP_LINEAR
	player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	player.play("Rest")
	player.advance(0.)
	player.seek(s * .463, true)
	bones = courier.get_node("RunnerSkeleton/Skeleton3D")
	for mesh in courier.find_children("*", "MeshInstance3D", true, false):
		for j in mesh.mesh.get_surface_count():
			var mat = mesh.mesh.surface_get_material(j).duplicate()
			var key = mat.resource_name
			if key == "stripe" or key == "mark":
				mat.albedo_color = team if key == "stripe" else Color("eae8d9")
			if side and key in ["shell","shadow","lens"]:
				mat.albedo_color = {"shell":Color("915f3e"),"shadow":Color("583e30"),"lens":Color("75431f")}[key]
			var surface = ShaderMaterial.new()
			surface.shader = preload("res://art/courier.gdshader")
			var category = 0
			if key in ["skin", "lens", "glint", "clip", "brass", "rubber","shoe","leather","dark","reflect","mark"]:
				category = 3 if key == "lens" else (2 if key in ["clip","brass"] else 1)
			surface.set_shader_parameter("kind",category)
			surface.set_shader_parameter("pigment",mat.albedo_color)
			surface.set_shader_parameter("warm",side==1)
			surface.set_shader_parameter("reflection",preload("res://surfaces/WinterSky0.png"))
			surface.set_shader_parameter("weave", preload("res://surfaces/denim_fabric_06_diff.jpg"))
			surface.set_shader_parameter("grain",preload("res://surfaces/denim_fabric_06_rough.jpg"))
			surface.set_shader_parameter("normal_fiber",preload("res://art/brown_leather_nor_gl.jpg") if category==1 else preload("res://surfaces/denim_fabric_06_nor_gl.jpg"))
			surface.set_shader_parameter("stain",preload("res://world/dirty_concrete_diff.jpg"))
			mesh.set_surface_override_material(j, surface)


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
	if not player:
		return
	model.visible = down <= 0.
	var speed = Vector2(velocity.x, velocity.z).length()
	var clip := "Rest"
	if speed > .36:
		clip = "Run" if speed > 6.2 else "Walk"
	if not feet_down and absf(velocity.y) > .45:
		clip = "Air"
	var rate = {"Walk": clampf(speed / 3.9, .62, 1.42), "Run": clampf(speed / 6.9, .88, 1.47)}.get(clip,1.)
	if stock:
		clip = "Idle" if clip == "Rest" else ("Run" if clip == "Air" else clip)
		if not feet_down:
			rate = .18
	if player.current_animation != clip:
		player.play(clip,.156)
	player.speed_scale = rate
	player.advance(dt)
	pose = move_toward(pose, 1.0 if cooldown > .04 or pressing else 0., dt * 7.)
	if held:
		if held_id != weapon:
			held.queue_free()
			held = Gear.make(weapon,true)
			add_child(held)
			held_id = weapon
			held.scale = Vector3.ONE * [.411, .01, .01, 1.][weapon]
		held.visible = model.visible and toss < .26
		var dip = sin(PI*reloading/RELOAD_TIME)
		held.position = Vector3(.019,1.361-.074*dip,-.125)
		held.position += [Vector3.ZERO,Vector3(.1,-.14,-.22),Vector3(.1,-.13,-.28),Vector3(.071,-.063,-.008)][weapon]
		held.rotation = Vector3(.135+dip*.42-clampf(tilt,-.57,.52),PI,.11*dip)
		if not stock and weapon == 0:
			align_arm("L",Vector3(.241,-.247,-.298),1.)
			align_arm("R",Vector3(.155,-.088,-.86),-1.)
		elif not stock:
			for side_key in ["L","R"]:
				var target = Vector3(.119,1.216,-.408) if side_key=="R" else Vector3(.071,1.216,-.606 if weapon!=3 else -.434)
				var local = held.transform.affine_inverse()*target
				align_arm(side_key,Vector3(-local.x,local.y,-local.z),1. if side_key=="L" else -1.)
	if stock:
		var neck = bones.find_bone("mixamorig_Head")
		var gaze_stock = Quaternion(Vector3.RIGHT, clampf(tilt,-.55,.55))
		bones.set_bone_pose_rotation(neck, bones.get_bone_pose_rotation(neck)*gaze_stock)
		return
	var head = bones.find_bone("Head")
	var gaze = Quaternion(Vector3.RIGHT, -clampf(tilt,-.53,.53))
	bones.set_bone_pose_rotation(head,gaze * bones.get_bone_pose_rotation(head))
	if not held and pose > 0.:
		for key in ["ArmR", "ForearmR"]:
			var idx = bones.find_bone(key)
			var offset = -1.3 - tilt if key == "ArmR" else -.13
			var aim = Quaternion(Vector3.RIGHT,offset)
			bones.set_bone_pose_rotation(idx,bones.get_bone_pose_rotation(idx).slerp(aim,pose))

func align_arm(side_key: String, wrist: Vector3, sign_x: float):
	var upper = bones.find_bone("Arm"+side_key)
	var lower = bones.find_bone("Forearm"+side_key)
	var hand = bones.find_bone("Hand"+side_key)
	var shoulder = bones.get_bone_global_pose(upper).origin
	var endpoint = bones.to_local(to_global(held.position+held.basis*Vector3(-wrist.x,wrist.y,-wrist.z)))
	var reach = endpoint-shoulder
	var length_a = bones.get_bone_rest(lower).origin.length()
	var length_b = bones.get_bone_rest(hand).origin.length()
	var d = clampf(reach.length(),.11,length_a+length_b-.002)
	var axis = reach.normalized()
	var bend = bones.global_basis.inverse()*global_basis*Vector3(.43*sign_x,-1.,.18)
	var tangent = (bend-axis*axis.dot(bend)).normalized()
	var h = (length_a*length_a-length_b*length_b+d*d)/(2.*d)
	var elbow = shoulder+axis*h+tangent*sqrt(maxf(0.,length_a*length_a-h*h))
	for pair in [[upper,lower,elbow],[lower,hand,endpoint]]:
		var joint = bones.get_bone_global_pose(pair[0])
		var current = (bones.get_bone_global_pose(pair[1]).origin-joint.origin).normalized()
		var desired = (pair[2]-joint.origin).normalized()
		joint.basis = Basis(Quaternion(current,desired))*joint.basis
		bones.set_bone_global_pose(pair[0],joint)
