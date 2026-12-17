extends Node3D
## Local practice and LAN listen server. The server owns the roster, clock and physics.
const Runner = preload("res://scripts/runner.gd")
const HUD = preload("res://scripts/interface.gd")
const MatchRules = preload("res://scripts/flags.gd")
const Visuals = preload("res://scripts/effects.gd")
const NAMES = ["寒杉", "岩雀", "星河", "飞云", "回声", "远山"]
var rules
var fx = Visuals.new()
var mine = 0
var exploring = false
var high = true
var human_slots = {}
var time_in_motion = 0.
var walk = 0.
var sprint = 0.
var viewkick = 0.
var flash = 0.
var trigger_buffer = 0.
var look_sensitivity = .00235
var auto_play = false
var closing = false
const PORT = 29738
const MAX_PLAYERS = 5
const DURATION = 300.0
const VERSION = 3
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

var menu = HUD.new()
var viewpoint := 0
var yaw: float = -.96
var pitch: float = 0.
var jump_id = 0
var reset_time: Dictionary = {}

var bgclock := 0.0
var last_size := Vector2.ZERO
var profile = ConfigFile.new()


func _ready():
	get_window().min_size = Vector2i(900, 540)
	get_tree().auto_accept_quit = false
	if RenderingServer.get_current_rendering_method() != "gl_compatibility":
		get_viewport().screen_space_aa = Viewport.SCREEN_SPACE_AA_FXAA
	Engine.max_fps = 90
	profile.load("user://profile.cfg")
	nickname = profile.get_value("user", "nickname", "跑者%03d" % randi_range(1, 999))
	address = profile.get_value("user", "address", "")
	high = profile.get_value("user", "quality", true)
	$Campus.quality(high)
	add_child(cam)
	cam.current = true
	cam.near = .028
	cam.far = 970
	add_child(fx)
	fx.setup(self)
	add_child(menu)
	menu.build(self)
	multiplayer.connected_to_server.connect(_connected)
	multiplayer.connection_failed.connect(_failed)
	multiplayer.server_disconnected.connect(_lost)
	multiplayer.peer_disconnected.connect(_departed)
	multiplayer.peer_connected.connect(_arrived)
	home()
	last_size = get_viewport().get_visible_rect().size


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
	profile.set_value("user", "quality", high)
	profile.save("user://profile.cfg")


## Keep the visual map and static collision when switching rooms or starting over.
func _clear_bodies():
	viewpoint = 0
	cam.keep_aspect = Camera3D.KEEP_HEIGHT
	for a in bodies.values():
		remove_child(a)
		a.queue_free()
	bodies.clear()
	rules = null
	fx.reset()
	reset_time.clear()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _front():
	cam.fov = 52
	cam.position = Vector3(20., 16., 14.)
	cam.look_at(Vector3(-18., 7., -34.))


func home(message := ""):
	_clear_bodies()
	mode = HOME
	exploring = false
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


func tour():
	if mode == HOME:
		exploring = true
		practice()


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
	var departed_slot = people[id].slot
	people.erase(id)
	if mode == PLAY:
		rules.bots.reset(departed_slot)
		bodies[departed_slot].pressing = false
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
		_slots()
		for id in old:
			if not data.has(id):
				menu.toast(old[id].nick + " 离开了房间，人机已接替")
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


func _slots():
	human_slots.clear()
	for id in people:
		human_slots[people[id].slot] = id


func is_bot(s):
	return auto_play or not human_slots.has(s)


func player_name(s):
	if is_bot(s):
		return NAMES[s] + " · AI"
	return people[human_slots[s]].nick


func start_point(s: int):
	var offset = [Vector3(0, 0, 5), Vector3(-3, 0, 1), Vector3(3, 0, 1)][s >> 1]
	if s % 2:
		offset.z = -offset.z
	return MatchRules.BASE[s % 2] + offset + Vector3.UP * .005


func start_yaw(s: int):
	return .44 if s % 2 == 0 else -2.74


@rpc("authority", "call_remote", "reliable")
func _begin_run(num: int, roster: Dictionary):
	if not roster.has(local_id()):
		return
	_clear_bodies()
	mode = PLAY
	people = roster
	_slots()
	mine = people[local_id()].slot
	round_id = num
	elapsed = 0. if exploring else -3.
	tick = 0
	jump_id = 0
	trigger_buffer = 0.
	walk = 0.
	flash = 0.
	viewkick = 0.
	time_in_motion = 0.
	yaw = start_yaw(mine)
	pitch = 0.
	cam.fov = 70.
	for s in 1 if exploring else 6:
		var a = Runner.new()
		a.name = "Slot" + str(s)
		add_child(a)
		a.build(s, s == mine)
		a.position = start_point(s)
		a.rotation.y = start_yaw(s)
		a.facing = a.rotation.y
		a.target_yaw = a.facing
		a.target_pos = a.position
		bodies[s] = a
	rules = MatchRules.new()
	if not exploring:
		rules.init(self)
		fx.start()
	menu.hud()
	_follow(0.)
	if DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	print(
		"Match ",
		round_id,
		" humans=",
		people.size(),
		" slot=",
		mine,
		" bots=",
		0 if exploring else 6 - people.size()
	)


func end_round(text: String):
	if not is_host() or mode != PLAY:
		return
	if offline:
		leave(text)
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
		end_round("本局已结束，可以再次准备")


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
	if exploring:
		_snap(round_id, mine, start_point(mine))
		return
	if is_host():
		_manual_reset(mine)
	else:
		_ask_reset.rpc_id(1, round_id)


func _manual_reset(s: int):
	var now = Time.get_ticks_msec()
	if bodies[s].down > 0 or rules.finished or elapsed < 0 or now - reset_time.get(s, -8000) < 8000:
		return
	reset_time[s] = now
	rules.lose(s)
	bodies[s].down = 4.
	bodies[s].shield = 0.


@rpc("any_peer", "call_remote", "reliable")
func _ask_reset(num: int):
	var id = multiplayer.get_remote_sender_id()
	if is_host() and mode == PLAY and num == round_id and people.has(id):
		_manual_reset(people[id].slot)


func snap(s, p):
	if not offline:
		_snap.rpc(round_id, s, p)
	_snap(round_id, s, p)


@rpc("authority", "call_remote", "reliable")
func _snap(num: int, s: int, p: Vector3):
	if mode != PLAY or round_id != num:
		return
	var a = bodies[s]
	a.position = p
	a.target_pos = p
	a.target_velocity = Vector3.ZERO
	a.correction = Vector3.ZERO
	a.velocity = Vector3.ZERO
	if mine == s:
		yaw = start_yaw(s)
		pitch = 0.
		viewkick = 0.


func report(msg):
	if not offline:
		_announce.rpc(round_id, msg)
	_announce(round_id, msg)


@rpc("authority", "call_remote", "reliable")
func _announce(num: int, msg: String):
	if mode == PLAY and round_id == num:
		menu.toast(msg)
		fx.cue("notice")


func beam(s, origin, point, hit):
	if not offline:
		_beam.rpc(round_id, s, origin, point, hit)
	_beam(round_id, s, origin, point, hit)


@rpc("authority", "call_remote", "unreliable", 3)
func _beam(num: int, s: int, origin: Vector3, point: Vector3, hit: int):
	if mode != PLAY or num != round_id:
		return
	if s == mine:
		viewkick = 1.
		if hit >= 0:
			menu.hit_time = .21
	if hit == mine:
		flash = 1.
	fx.beam(s, origin, point, hit)


func _unhandled_input(e):
	if e is InputEventKey and e.pressed and not e.echo:
		match e.keycode:
			KEY_1, KEY_2, KEY_3, KEY_0, KEY_W, KEY_A, KEY_S, KEY_D:
				if mode == PLAY and exploring and not menu.overlay.visible:
					viewpoint = {KEY_1: 1, KEY_2: 2, KEY_3: 3}.get(e.keycode, 0)
					if viewpoint == 0:
						cam.keep_aspect = Camera3D.KEEP_HEIGHT
						cam.fov = 70.
			KEY_F11:
				var full = DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN
				DisplayServer.window_set_mode(
					(
						DisplayServer.WINDOW_MODE_WINDOWED
						if full
						else DisplayServer.WINDOW_MODE_FULLSCREEN
					)
				)
			KEY_F3:
				high = not high
				$Campus.quality(high)
				_save()
				var info = "高画质" if high else "流畅画质"
				if mode == PLAY:
					menu.toast(info)
				else:
					menu.notice(info)
			KEY_ESCAPE:
				if mode == PLAY:
					toggle_menu()
				elif mode != HOME:
					leave()
			KEY_SPACE:
				if (
					mode == PLAY
					and elapsed >= 0
					and not menu.overlay.visible
					and bodies[mine].down <= 0
				):
					jump_id += 1
	if mode != PLAY or menu.overlay.visible or rules.finished:
		return
	if exploring and viewpoint > 0:
		return
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		var k = (
			look_sensitivity * (.61 if Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT) else 1.)
		)
		yaw -= e.screen_relative.x * k
		pitch = clampf(pitch - e.screen_relative.y * k, -1.39, 1.39)
	elif e is InputEventMouseButton and e.pressed and e.button_index == MOUSE_BUTTON_LEFT:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
		trigger_buffer = .105


func shutdown():
	if closing:
		return
	closing = true
	fx.silence()
	# Let the audio device finish pending buffers before the engine tears down the mixer.
	if AudioServer.get_driver_name() != "Dummy":
		await get_tree().create_timer(.15, true, false, true).timeout
	get_tree().quit()


func _notification(what):
	if what == NOTIFICATION_WM_CLOSE_REQUEST:
		shutdown()
		return
	if (
		what == NOTIFICATION_APPLICATION_FOCUS_OUT
		and mode == PLAY
		and is_instance_valid(menu.overlay)
		and not menu.overlay.visible
		and not rules.finished
	):
		toggle_menu()


func local_wish():
	if menu.overlay.visible or elapsed < 0 or rules.finished:
		return Vector3.ZERO
	var v = Vector3(
		float(Input.is_physical_key_pressed(KEY_D)) - float(Input.is_physical_key_pressed(KEY_A)),
		0,
		float(Input.is_physical_key_pressed(KEY_S)) - float(Input.is_physical_key_pressed(KEY_W))
	)
	v = Basis(Vector3.UP, yaw) * v.limit_length()
	v.y = float(
		Input.is_key_pressed(KEY_SHIFT) and not Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT)
	)
	return v


@rpc("any_peer", "call_remote", "unreliable_ordered", 1)
func _input_frame(num: int, wish: Vector3, jumps: int, orientation: Vector2, press: bool):
	if (
		not is_host()
		or mode != PLAY
		or num != round_id
		or not wish.is_finite()
		or not orientation.is_finite()
	):
		return
	var id = multiplayer.get_remote_sender_id()
	if not people.has(id):
		return
	var a = bodies[people[id].slot]
	a.last_input_ms = Time.get_ticks_msec()
	a.active_input = wish.clamp(Vector3(-1, 0, -1), Vector3.ONE)
	a.facing = wrapf(orientation.x, -PI, PI)
	a.tilt = clampf(orientation.y, -1.39, 1.39)
	a.pressing = press
	if jumps > a.last_jump:
		a.trigger_jump = true
		a.last_jump = jumps


@rpc("authority", "call_remote", "unreliable_ordered", 2)
func _state(num: int, clock: float, items: Array, status: Array):
	if mode != PLAY or round_id != num:
		return
	elapsed = clock
	rules.receive(status)
	for s in 6:
		var a = bodies[s]
		var q = items[s]
		a.target_pos = q[0]
		a.target_velocity = q[1]
		a.target_yaw = q[2]
		a.tilt = q[3]
		a.feet_down = q[4]
		a.shield = q[5]
		a.down = q[6]
		a.cooldown = q[7]
		a.tags = q[8]
		a.captures = q[9]
		a.protect = q[10]
		if s == mine:
			a.correction = a.target_pos - a.position
		if a.target_pos.distance_to(a.position) > 2.4:
			a.position = a.target_pos
			a.velocity = a.target_velocity
			a.correction = Vector3.ZERO


func _physics_process(dt):
	if mode != PLAY:
		return
	if offline and menu.overlay.visible and not rules.finished:
		return
	tick += 1
	if not rules.finished:
		elapsed += dt
	var me = bodies[mine]
	if not auto_play:
		me.active_input = local_wish()
		me.facing = yaw
		me.tilt = pitch
		me.pressing = (
			elapsed >= 0
			and not menu.overlay.visible
			and me.down <= 0
			and (trigger_buffer > 0 or Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT))
		)
		trigger_buffer = maxf(0., trigger_buffer - dt)
		if jump_id != me.last_jump:
			me.last_jump = jump_id
			me.trigger_jump = true
		if not is_host() and tick % 2 == 0:
			_input_frame.rpc_id(
				1, round_id, me.active_input, jump_id, Vector2(yaw, pitch), me.pressing
			)
	if exploring:
		me.simulate(me.active_input, me.trigger_jump, dt, false)
		me.trigger_jump = false
		return
	var authority = is_host()
	if authority:
		for s in 6:
			if (
				s != mine
				and not is_bot(s)
				and Time.get_ticks_msec() - bodies[s].last_input_ms > 420
			):
				bodies[s].active_input = Vector3.ZERO
				bodies[s].pressing = false
		if elapsed >= 0:
			rules.advance(dt)
		if rules.finished and rules.until_exit <= 0.:
			end_round(rules.summary + "    %d  –  %d" % [rules.score[0], rules.score[1]])
			return
	var items = []
	for s in 6:
		var a = bodies[s]
		if authority or s == mine:
			if not rules.finished and a.down <= 0:
				a.simulate(
					a.active_input if elapsed >= 0 else Vector3.ZERO,
					a.trigger_jump and elapsed >= 0,
					dt,
					rules.carrying(s)
				)
			a.trigger_jump = false
			if authority:
				if a.position.y < -3:
					rules.reset_player(s)
				if tick % 3 == 0 and not offline:
					items.append(
						[
							a.position,
							a.velocity,
							a.rotation.y,
							a.tilt,
							a.feet_down,
							a.shield,
							a.down,
							a.cooldown,
							a.tags,
							a.captures,
							a.protect
						]
					)
			else:
				var adjust = a.correction * minf(1., dt * 6.8)
				if a.correction.length() > .09:
					a.move_and_collide(adjust)
				a.correction -= adjust
		else:
			a.position = a.position.lerp(a.target_pos, minf(1., dt * 18.))
			a.rotation.y = lerp_angle(a.rotation.y, a.target_yaw, minf(1., dt * 18.))
			a.velocity = a.target_velocity
	if authority and not offline and tick % 3 == 0:
		_state.rpc(round_id, elapsed, items, rules.contents())


func _follow(dt):
	if exploring and viewpoint > 0:
		cam.keep_aspect = Camera3D.KEEP_WIDTH
		cam.position = Vector3(5.4, 3.98, -36.6)
		cam.fov = 52.
		match viewpoint:
			1:
				cam.look_at(Vector3(20.3, 3.5, 31.))
			2:
				cam.look_at(Vector3(36., 3.49, -5.04))
			3:
				cam.fov = 80.
				cam.position = Vector3(-31., 1.69, -84.)
				cam.look_at(Vector3(5., 4., -127.))
		return
	var a = bodies[mine]
	var speed = Vector2(a.velocity.x, a.velocity.z).length()
	walk = lerpf(
		walk,
		minf(1., speed / 5.6) if a.feet_down and a.down <= 0 and not rules.finished else 0.,
		minf(1., dt * 12.)
	)
	sprint = lerpf(sprint, clampf((speed - 5.6) / 3.3, 0., 1.), minf(1., dt * 7.))
	var prev = time_in_motion
	time_in_motion += dt * (6. + speed * 1.03)
	if int(prev / PI) != int(time_in_motion / PI) and walk > .5:
		fx.step(a.position)
	var focused = (
		Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT)
		and not menu.overlay.visible
		and a.down <= 0
	)
	cam.fov = lerpf(cam.fov, 48. if focused else 70. + sprint * 4., minf(1., dt * 14.))
	cam.position = a.position + Vector3.UP * (1.63 + sin(time_in_motion * 2.) * .014 * walk)
	cam.rotation = Vector3(pitch + .016 * viewkick, yaw, .006 * walk * sin(time_in_motion))
	if not exploring:
		fx.update(dt, focused)
	viewkick = maxf(viewkick - dt * 5.1, 0.)
	flash = maxf(flash - dt * 2.3, 0.)


func _process(dt):
	if mode == CONNECTING and Time.get_ticks_msec() > join_deadline:
		leave("连接超时，请检查地址、房间人数和局域网")
	if mode != PLAY:
		bgclock += dt
		cam.position.x = 20. + sin(bgclock * .057) * 3.
		cam.look_at(Vector3(-18., 7., -34.))
	else:
		for a in bodies.values():
			a.animate(dt)
		_follow(dt)
		menu.hud_tick(dt)
	var now = get_viewport().get_visible_rect().size
	if last_size != now:
		last_size = now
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
