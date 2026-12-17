extends Node3D
## Local practice and LAN listen server. The server owns the roster, clock and physics.
const Runner = preload("res://scripts/runner.gd")
const HUD = preload("res://scripts/interface.gd")
## Emitted on the host only. Future handlers can validate the ability and apply its rules.
signal ability_requested(peer_id: int, slot: int)
const PORT = 29736
const MAX_PLAYERS = 5
const DURATION = 180.0
const VERSION = 1
enum { HOME, CONNECTING, LOBBY, PLAY }
var mode = HOME
var offline = false
var nickname = ""
var address = ""
var lobby_address = ""
var local_addresses: Array[String] = []
var people: Dictionary = {}
var bodies: Dictionary = {}
var elapsed := 0.0
var round_id := 0
var epoch := 0
var tick := 0
var join_deadline := 0
var cam = Camera3D.new()
var demo = Runner.new()
var menu = HUD.new()
var yaw: float = -.96
var pitch: float = -.243
var zoom: float = 5.2
var jump_id = 0
var reset_time: Dictionary = {}
var last_cam = Vector3.ZERO
var first_camera = true
var menu_yaw = -.76
var bgclock := 0.0
var last_size := Vector2.ZERO
var profile = ConfigFile.new()


func _ready():
	get_window().min_size = Vector2i(900, 540)
	Engine.max_fps = 90
	profile.load("user://profile.cfg")
	nickname = profile.get_value("user", "nickname", "跑者%03d" % randi_range(1, 999))
	address = profile.get_value("user", "address", "")
	_lights()
	add_child(cam)
	cam.current = true
	cam.near = .065
	cam.far = 580
	add_child(demo)
	demo.build(0, "", false, true)
	add_child(menu)
	menu.build(self)
	multiplayer.connected_to_server.connect(_connected)
	multiplayer.connection_failed.connect(_failed)
	multiplayer.server_disconnected.connect(_lost)
	multiplayer.peer_disconnected.connect(_departed)
	multiplayer.peer_connected.connect(_arrived)
	home()
	last_size = get_viewport().get_visible_rect().size


func _lights():
	var scatter = WorldEnvironment.new()
	var env = Environment.new()
	var sky = Sky.new()
	var sm = ProceduralSkyMaterial.new()
	sm.sky_top_color = Color("449dde")
	sm.sky_horizon_color = Color("d7f1ff")
	sm.sky_curve = .35
	sm.ground_horizon_color = Color("e1f4ff")
	sm.ground_bottom_color = Color("81b4d3")
	sky.sky_material = sm
	env.sky = sky
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("ecf4ff")
	env.ambient_light_energy = .45
	env.fog_enabled = true
	env.fog_density = .0017
	env.fog_light_color = Color("c7eaff")
	scatter.environment = env
	add_child(scatter)
	var sun = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-53, -49, 0)
	sun.light_energy = .70
	sun.light_color = Color("fff3d9")
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 110
	sun.shadow_bias = .04
	add_child(sun)


func local_id() -> int:
	return multiplayer.get_unique_id()


func is_host() -> bool:
	return multiplayer.is_server()


func _nickname(t: String) -> String:
	return t.replace("\n", "").replace("\r", "").replace("\t", "").strip_edges().left(10)


func _save():
	nickname = _nickname(nickname)
	if nickname.is_empty():
		nickname = "跑者%03d" % randi_range(1, 999)
	profile.set_value("user", "nickname", nickname)
	profile.set_value("user", "address", address)
	profile.save("user://profile.cfg")


## Keep the visual map and static collision when switching rooms or starting over.
func _clear_bodies():
	for a in bodies.values():
		remove_child(a)
		a.queue_free()
	bodies.clear()
	reset_time.clear()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _front():
	demo.visible = true
	cam.fov = 38
	var c = Vector3(-30., 1.44, -95.0)
	cam.position = c
	cam.rotation = Vector3(-.101, menu_yaw, 0)
	demo.position = c + Basis(Vector3.UP, menu_yaw) * Vector3(1.01, -1.379, -4.12)
	demo.rotation.y = menu_yaw + PI + .27


func home(message := ""):
	_clear_bodies()
	mode = HOME
	people.clear()
	offline = false
	_front()
	menu.home(message)


func leave(message := ""):
	mode = HOME
	epoch += 1
	if multiplayer.multiplayer_peer:
		multiplayer.multiplayer_peer.close()
	multiplayer.multiplayer_peer = OfflineMultiplayerPeer.new()
	home(message)


func practice():
	if mode != HOME:
		return
	_save()
	offline = true
	people = {1: {"nick": nickname, "ready": true, "slot": 0}}
	round_id += 1
	_begin_run(round_id, people)


func _local_ips() -> Array[String]:
	var found: Array[String] = []
	for ip in IP.get_local_addresses():
		if ip.contains(":") or ip.begins_with("127.") or ip.begins_with("169.254."):
			continue
		if ip in found:
			continue
		if ip.begins_with("192.168."):
			found.push_front(ip)
		else:
			found.append(ip)
	if found.is_empty():
		found.append("127.0.0.1")
	return found


func host():
	if mode != HOME:
		return
	_save()
	var peer = ENetMultiplayerPeer.new()
	var result = peer.create_server(PORT, MAX_PLAYERS - 1)
	if result != OK:
		menu.notice("建房失败，请确认没有重复开房")
		return
	epoch += 1
	multiplayer.multiplayer_peer = peer
	mode = LOBBY
	local_addresses = _local_ips()
	lobby_address = local_addresses[0]
	people = {1: {"nick": nickname, "ready": true, "slot": 0}}
	menu.lobby()
	print("HOST online ", PORT)


func join_room():
	if mode != HOME:
		return
	_save()
	if address.contains(":") or not address.is_valid_ip_address():
		menu.notice("请填写房主的 IPv4 地址")
		return
	var peer = ENetMultiplayerPeer.new()
	if peer.create_client(address, PORT) != OK:
		menu.notice("无法发起连接，请检查地址")
		return
	mode = CONNECTING
	epoch += 1
	join_deadline = Time.get_ticks_msec() + 7000
	lobby_address = address
	menu.connecting()
	multiplayer.multiplayer_peer = peer


func _failed():
	if mode == CONNECTING:
		leave("连接失败，请确认地址和网络")


func _lost():
	if mode != HOME:
		leave("与房主断开连接，房间已关闭")


func _connected():
	if mode == CONNECTING:
		_register.rpc_id(1, nickname, VERSION)


func _arrived(id: int):
	if not is_host() or mode == HOME:
		return
	var mark = epoch
	await get_tree().create_timer(5.0).timeout
	if epoch == mark and not people.has(id) and id in multiplayer.get_peers():
		multiplayer.multiplayer_peer.disconnect_peer(id)


func _departed(id: int):
	if not is_host() or not people.has(id) or mode == HOME:
		return
	people.erase(id)
	if mode == PLAY and people.size() < 2:
		end_round("其他玩家已离开，已返回大厅")
	else:
		_broadcast()


@rpc("any_peer", "call_remote", "reliable")
func _register(nick: String, version: int):
	if not is_host():
		return
	var id = multiplayer.get_remote_sender_id()
	if people.has(id):
		return
	if mode != LOBBY or version != VERSION or people.size() >= MAX_PLAYERS:
		_refused.rpc_id(id, "房间已开局、已满或版本不同")
		return
	var slots = []
	for item in people.values():
		slots.append(item.slot)
	var slot = 1
	while slot in slots:
		slot += 1
	var cleaned = _nickname(nick)
	people[id] = {
		"nick": cleaned if cleaned != "" else "跑者" + str(slot + 1), "slot": slot, "ready": false
	}
	_broadcast()


@rpc("authority", "call_remote", "reliable")
func _refused(msg: String):
	if mode == CONNECTING:
		leave.call_deferred(msg)


func _broadcast():
	for uid in people:
		if uid != 1:
			_sync_room.rpc_id(uid, people)
	_sync_room(people)


@rpc("authority", "call_remote", "reliable")
func _sync_room(data: Dictionary):
	var old = people
	people = data
	if mode == CONNECTING:
		mode = LOBBY
		menu.lobby()
	elif mode == LOBBY:
		menu.lobby_update()
	elif mode == PLAY:
		for id in bodies.keys():
			if not data.has(id):
				bodies[id].queue_free()
				bodies.erase(id)
				if old.has(id):
					menu.toast(old[id].nick + " 离开了房间")
		menu.update_hud_roster()


func can_begin() -> bool:
	if mode != LOBBY or people.size() < 2:
		return false
	for a in people.values():
		if not a.ready:
			return false
	return true


func room_action():
	if mode != LOBBY:
		return
	if is_host():
		if not can_begin():
			return
		round_id += 1
		_begin_run.rpc(round_id, people)
		_begin_run(round_id, people)
	else:
		_set_ready.rpc_id(1, not people[local_id()].ready)


@rpc("any_peer", "call_remote", "reliable")
func _set_ready(value: bool):
	var id = multiplayer.get_remote_sender_id()
	if not is_host() or mode != LOBBY or not people.has(id):
		return
	people[id].ready = value
	_broadcast()


## A shallow V keeps five players visible from the host camera.
func start_point(slot: int) -> Vector3:
	var offset = [
		Vector3.ZERO,
		Vector3(-2.4, 0, -1.6),
		Vector3(2.4, 0, -1.6),
		Vector3(-5.3, 0, -3.2),
		Vector3(5.3, 0, -3.2)
	]
	return Vector3(-29.5, .09, -86.8) + Basis(Vector3.UP, -.6) * offset[slot]


@rpc("authority", "call_remote", "reliable")
func _begin_run(num: int, roster: Dictionary):
	if not roster.has(local_id()):
		return
	_clear_bodies()
	mode = PLAY
	people = roster
	round_id = num
	demo.visible = false
	elapsed = 0. if offline else -3.0
	tick = 0
	jump_id = 0
	yaw = -.6
	pitch = -.252
	zoom = 5.2
	cam.fov = 67
	first_camera = true
	for id in people:
		var info = people[id]
		var runner = Runner.new()
		runner.name = "Runner_" + str(id)
		add_child(runner)
		runner.build(info.slot, info.nick, id != local_id())
		runner.position = start_point(info.slot)
		runner.rotation.y = yaw
		runner.target_pos = runner.position
		runner.target_yaw = yaw
		bodies[id] = runner
	menu.hud()
	_follow_camera(0.0)
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	print("RUN ", round_id, " people=", people.size(), " id=", local_id())


func end_round(text: String):
	if not is_host() or mode != PLAY:
		return
	if offline:
		leave()
		return
	for id in people:
		people[id].ready = (id == 1)
	_back.rpc(people, text)
	_back(people, text)


@rpc("authority", "call_remote", "reliable")
func _back(data: Dictionary, text: String):
	if mode != PLAY:
		return
	_clear_bodies()
	people = data
	mode = LOBBY
	_front()
	menu.lobby()
	menu.notice(text)
	print("LOBBY restored ", people.size())


func exit_run():
	if offline or not is_host():
		leave()
	else:
		end_round("试跑已结束，可以再次准备")


func toggle_menu():
	if mode != PLAY:
		return
	menu.overlay.visible = not menu.overlay.visible
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = (
			Input.MOUSE_MODE_VISIBLE if menu.overlay.visible else Input.MOUSE_MODE_CAPTURED
		)


func request_reset():
	if menu.overlay.visible:
		toggle_menu()
	if is_host():
		_respawn(1)
	else:
		_ask_reset.rpc_id(1)


@rpc("any_peer", "call_remote", "reliable")
func _ask_reset():
	if is_host() and mode == PLAY:
		_respawn(multiplayer.get_remote_sender_id())


func _respawn(id: int):
	if not bodies.has(id):
		return
	var now = Time.get_ticks_msec()
	if now - reset_time.get(id, -3000) < 1500:
		return
	reset_time[id] = now
	var pos = start_point(people[id].slot)
	if not offline:
		_relocate.rpc(id, pos)
	_relocate(id, pos)


@rpc("authority", "call_remote", "reliable")
func _relocate(id: int, pos: Vector3):
	if not bodies.has(id):
		return
	var a: Runner = bodies[id]
	a.position = pos
	a.target_pos = pos
	a.velocity = Vector3.ZERO
	a.target_velocity = Vector3.ZERO
	a.correction = Vector3.ZERO
	if id == local_id():
		first_camera = true


func _unhandled_input(e):
	if e is InputEventKey and e.pressed and not e.echo:
		match e.keycode:
			KEY_F11:
				var full = DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN
				DisplayServer.window_set_mode(
					(
						DisplayServer.WINDOW_MODE_WINDOWED
						if full
						else DisplayServer.WINDOW_MODE_FULLSCREEN
					)
				)
			KEY_ESCAPE:
				if mode == PLAY:
					toggle_menu()
				elif mode != HOME:
					leave()
			KEY_Q, KEY_E:
				if mode == PLAY and elapsed >= 0 and not menu.overlay.visible:
					var slot = 0 if e.keycode == KEY_Q else 1
					if is_host():
						_route_ability(local_id(), slot)
					else:
						_request_ability.rpc_id(1, round_id, slot)
			KEY_SPACE:
				if mode == PLAY and elapsed >= 0 and not menu.overlay.visible:
					jump_id += 1
	if mode != PLAY or menu.overlay.visible:
		return
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		yaw -= e.relative.x * .0032
		pitch = clampf(pitch - e.relative.y * .0032, -1.14, .44)
	elif e is InputEventMouseButton and e.pressed:
		if e.button_index == MOUSE_BUTTON_WHEEL_UP:
			zoom = maxf(2.1, zoom - .45)
		elif e.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			zoom = minf(8., zoom + .45)
		elif e.button_index == MOUSE_BUTTON_LEFT:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


@rpc("any_peer", "call_remote", "reliable")
func _request_ability(num: int, slot: int):
	if is_host() and round_id == num:
		_route_ability(multiplayer.get_remote_sender_id(), slot)


func _route_ability(id: int, slot: int):
	if mode != PLAY or elapsed < 0 or not bodies.has(id) or slot not in [0, 1]:
		return
	if ability_requested.get_connections().is_empty():
		if id == local_id():
			_empty_slot()
		else:
			_empty_slot.rpc_id(id)
		return
	ability_requested.emit(id, slot)


@rpc("authority", "call_remote", "reliable")
func _empty_slot():
	if mode == PLAY:
		menu.toast("超能力尚未配置")


func _notification(what):
	if (
		what == NOTIFICATION_APPLICATION_FOCUS_OUT
		and mode == PLAY
		and is_instance_valid(menu.overlay)
		and not menu.overlay.visible
	):
		toggle_menu()


func local_wish() -> Vector3:
	if menu.overlay.visible or elapsed < 0:
		return Vector3.ZERO
	var v = Vector3(
		float(Input.is_physical_key_pressed(KEY_D)) - float(Input.is_physical_key_pressed(KEY_A)),
		0,
		float(Input.is_physical_key_pressed(KEY_S)) - float(Input.is_physical_key_pressed(KEY_W))
	)
	v = Basis(Vector3.UP, yaw) * v.limit_length()
	v.y = float(Input.is_key_pressed(KEY_SHIFT))
	return v


@rpc("any_peer", "call_remote", "unreliable_ordered", 1)
func _input_frame(num: int, wish: Vector3, jumps: int):
	if not is_host() or mode != PLAY or num != round_id or not wish.is_finite():
		return
	var id = multiplayer.get_remote_sender_id()
	if not bodies.has(id):
		return
	var a: Runner = bodies[id]
	a.last_input_ms = Time.get_ticks_msec()
	a.next_input = wish.clamp(Vector3(-1, 0, -1), Vector3.ONE)
	if jumps > a.last_jump:
		a.trigger_jump = true
		a.last_jump = jumps


@rpc("authority", "call_remote", "unreliable_ordered", 2)
func _state_frame(num: int, clock: float, data: Dictionary):
	if mode != PLAY or num != round_id:
		return
	elapsed = clock
	for id in data:
		if not bodies.has(id):
			continue
		var a: Runner = bodies[id]
		var state: Array = data[id]
		a.target_pos = state[0]
		a.target_velocity = state[1]
		a.target_yaw = state[2]
		if id == local_id():
			a.correction = a.target_pos - a.position
			if a.correction.length() > 2.3:
				a.position = a.target_pos
				a.velocity = a.target_velocity
				a.correction = Vector3.ZERO
		else:
			a.feet_down = state[3]


## Simulate at 60 Hz. Clients send input every other tick. The host sends a snapshot every third tick.
func _physics_process(dt):
	if mode != PLAY:
		return
	if offline and menu.overlay.visible:
		return
	elapsed += dt
	tick += 1
	if elapsed > DURATION and is_host() and not offline:
		end_round("时间到，已返回大厅")
		return
	var wish = local_wish()
	var mine = local_id()
	var me: Runner = bodies[mine]
	me.next_input = wish
	if me.last_jump != jump_id:
		me.last_jump = jump_id
		me.trigger_jump = true
	if not is_host() and tick % 2 == 0:
		_input_frame.rpc_id(1, round_id, wish, jump_id)
	var snapshot = {}
	for id in bodies:
		var a: Runner = bodies[id]
		if is_host() or id == mine:
			if id != mine and Time.get_ticks_msec() - a.last_input_ms > 380:
				a.next_input = Vector3.ZERO
			a.simulate(
				a.next_input if elapsed >= 0 else Vector3.ZERO, a.trigger_jump and elapsed >= 0, dt
			)
			a.trigger_jump = false
			if is_host():
				if a.position.y < -3:
					_respawn(id)
				if tick % 3 == 0:
					snapshot[id] = [a.position, a.velocity, a.rotation.y, a.feet_down]
			else:
				var adjust = a.correction * minf(1., dt * 6.)
				if a.correction.length() > .085:
					a.move_and_collide(adjust)
				a.correction -= adjust
		else:
			a.position = a.position.lerp(a.target_pos, minf(1., dt * 18.))
			a.rotation.y = lerp_angle(a.rotation.y, a.target_yaw, minf(1., dt * 18.))
			a.velocity = a.target_velocity
	if is_host() and not offline and tick % 3 == 0:
		_state_frame.rpc(round_id, elapsed, snapshot)


func _follow_camera(dt):
	var a: Runner = bodies[local_id()]
	var focus = a.position + Vector3.UP * 1.47
	var rot = Basis.from_euler(Vector3(pitch, yaw, 0), EULER_ORDER_YXZ)
	var desired = focus + rot.z * zoom
	var ray = PhysicsRayQueryParameters3D.create(focus, desired, 1)
	var hit = get_world_3d().direct_space_state.intersect_ray(ray)
	if hit:
		desired = hit.position - rot.z * .22
	desired.y = maxf(desired.y, .26)
	if first_camera or hit:
		last_cam = desired
	else:
		last_cam = last_cam.lerp(desired, 1. - exp(-dt * 27.))
	first_camera = false
	cam.position = last_cam
	cam.rotation = Vector3(pitch, yaw, 0)
	a.doll.visible = cam.position.distance_to(focus) > .74


func _process(dt):
	if mode == CONNECTING and Time.get_ticks_msec() > join_deadline:
		leave("连接超时，请检查地址、房间人数和局域网")
	if mode != PLAY:
		bgclock += dt
		demo.animate(dt, true)
		demo.rotation.y = menu_yaw + PI + .27 + .12 * sin(bgclock * .81)
	else:
		for a in bodies.values():
			a.animate(dt)
		_follow_camera(dt)
		menu.hud_tick(dt)
	var size_now = get_viewport().get_visible_rect().size
	if last_size != size_now:
		last_size = size_now
		match mode:
			HOME:
				menu.home()
			CONNECTING:
				menu.connecting()
			LOBBY:
				menu.lobby()
			PLAY:
				var shown = menu.overlay.visible
				menu.hud()
				menu.overlay.visible = shown
