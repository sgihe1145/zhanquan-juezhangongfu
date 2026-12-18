extends Node3D
## Local practice and LAN listen server. The server owns the roster, clock and physics.
const Runner = preload("res://scripts/runner.gd")
const HUD = preload("res://scripts/interface.gd")
const MatchRules = preload("res://scripts/flags.gd")
const Visuals = preload("res://scripts/effects.gd")
const NAMES = ["寒杉", "岩雀", "星河", "飞云", "回声", "远山", "夜航", "海盐", "苍松", "白露", "飞鸟", "雪线"]
var rules
var fx = Visuals.new()
var mine = 0
var exploring = false
const TourSpaces = preload("res://scripts/tour_spaces.gd")
var interior
var previous_eye = Vector3.ZERO
var previous_aim = Vector2.ZERO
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
const VERSION = 9
var shot_number = 0
const Operations = preload("res://scripts/operations.gd")
const MODES = ["双旗争夺", "据点征服", "分区突破"]
var operation := 1
var battle := false
var preference := 0
var preferred_side := 0
var map_open := false
var preview_yard
var feed := []
var last_damage := Vector3.ZERO
var total_xp := 0
var last_round := -1
var industrial := false
var equipped := false
var kit := 1
var yard
var burst_times := {}
var snapshots := {}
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
	kit = 1 if ResourceLoader.exists("res://licensed/Vanguard.glb") else 2
	nickname = profile.get_value("user", "nickname", "跑者%03d" % randi_range(1, 999))
	address = profile.get_value("user", "address", "")
	total_xp = profile.get_value("user","xp",0)
	preference = clampi(profile.get_value("user","class",0),0,3)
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
	profile.set_value("user","class",preference)
	profile.set_value("user","xp",total_xp)
	profile.save("user://profile.cfg")


## Keep the visual map and static collision when switching rooms or starting over.
func _clear_bodies():
	close_exhibit()
	hide_depot()
	battle = false
	equipped = false
	map_open = false
	feed.clear()
	snapshots.clear()
	burst_times.clear()
	if yard:
		remove_child(yard)
		yard.queue_free()
		yard = null
		$Campus.winter(true)
		$Campus/Collision.collision_layer = 1
		for ob in $Campus/Exterior.get_children():
			ob.visible = true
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


func hide_depot():
	if preview_yard:
		remove_child(preview_yard)
		preview_yard.queue_free()
		preview_yard = null
		$Campus.winter(true)
		$Campus/Collision.collision_layer = 1
		for ob in $Campus/Exterior.get_children():
			ob.visible = true


func _front():
	hide_depot()
	cam.fov = 52
	if industrial and DisplayServer.get_name() != "headless":
		$Campus.winter(false)
		$Campus/Collision.collision_layer = 0
		for ob in $Campus/Exterior.get_children():
			ob.visible = ob.name in ["City silhouette","Apartment district","Civic spire","Roads"]
		preview_yard=preload("res://scripts/yard.gd").new()
		add_child(preview_yard)
		preview_yard.setup()
		if operation!=0:
			preview_yard.cargo()
		cam.position=Vector3(24.,8.6,-8.)
		cam.look_at(Vector3(-7.,4.,-57.))
	else:
		_campus_front()


func _campus_front():
	cam.fov = 58.
	cam.position = Vector3(-56. + sin(bgclock * .057) * 2., 67., -59.)
	cam.look_at(Vector3(-8., 1., -131.))


func map_title():
	return "货运仓库" if industrial else "旧城校区"


func mode_title():
	return "运动夺旗" if not industrial and operation == 0 else MODES[operation]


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


func cycle_map():
	industrial = not industrial
	_front()
	menu.home()


func cycle_mode():
	operation = (operation + 1) % MODES.size()
	_front()
	menu.home()


func first_slot():
	return preferred_side if operation!=0 and not exploring else 0


func seats():
	# Keep the two 3-player squads consecutive in the lobby regardless of host side.
	return [1,0,3,2,5] if people.get(1,{}).get("slot",0)==1 else [0,1,2,3,4]


func switch_side():
	preferred_side=1-preferred_side
	menu.home()


func cycle_role():
	preference = (preference+1)%4
	menu.home()


func cycle_kit():
	kit = (kit+1)%3
	if kit == 1 and not ResourceLoader.exists("res://licensed/Vanguard.glb"):
		kit = 2
	menu.home()


func close_exhibit():
	if not interior:
		return
	remove_child(interior)
	interior.queue_free()
	interior = null
	if bodies.has(mine):
		bodies[mine].position = previous_eye
		bodies[mine].velocity = Vector3.ZERO
	yaw=previous_aim.x
	pitch=previous_aim.y
	if fx.live:
		$Campus.winter(true)
		$Campus.env.ssr_enabled = false
		$Campus.env.fog_enabled = true
		$Campus.env.tonemap_exposure = .81


func exhibit(index):
	if not exploring or mode!=PLAY or yard or battle:
		return
	if interior:
		close_exhibit()
	var me=bodies[mine]
	previous_eye=me.position
	previous_aim=Vector2(yaw,pitch)
	interior=TourSpaces.new()
	add_child(interior)
	interior.position=Vector3(0,22.,0)
	interior.build(index)
	me.position=interior.position+interior.eye
	me.velocity=Vector3.ZERO
	me.active_input=Vector3.ZERO
	pitch=-.041
	yaw=.064
	viewpoint=0
	cam.keep_aspect=Camera3D.KEEP_HEIGHT
	cam.fov=68.
	if fx.live:
		$Campus.sun.rotation_degrees=Vector3(-31.,67.,0.)
		$Campus.sun.light_energy=2.09
		$Campus.env.fog_enabled=false
		$Campus.env.ssr_enabled=high and RenderingServer.get_current_rendering_method()=="forward_plus"
		$Campus.env.tonemap_exposure=1.09
	menu.toast("%02d / %02d    %s   ·   %s      9 下一处     0 室外" % [interior.room+1,TourSpaces.NAMES.size(),TourSpaces.NAMES[interior.room],TourSpaces.TYPES[interior.theme]])


func nearest_exhibit():
	var best=INF
	var choice=0
	var me=bodies[mine].position
	for n in TourSpaces.CENTRES.size():
		var distance=TourSpaces.CENTRES[n].distance_to(Vector2(me.x,me.z))
		if distance<best:
			best=distance
			choice=n
	return choice


func tour():
	if mode == HOME:
		exploring = true
		practice()


func practice():
	if mode != HOME:
		return
	_save()
	offline = true
	people = {1: {"nick": nickname, "ready": true, "slot": first_slot(), "role": preference}}
	round_id += 1
	_begin_run(round_id, people, industrial and not exploring, operation)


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
	people = {1: {"nick": nickname, "ready": true, "slot": first_slot(), "role": preference}}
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
		_register.rpc_id(1, nickname, VERSION, preference)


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
func _register(nick: String, version: int, role: int):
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
	var slot = -1
	for seat in seats():
		if seat not in slots:
			slot=seat
			break
	if slot<0:
		return
	var cleaned = _nickname(nick)
	people[id] = {
		"nick": cleaned if cleaned != "" else "跑者" + str(slot + 1), "slot": slot, "ready": false, "role": clampi(role,0,3)
	}
	_broadcast()


@rpc("authority", "call_remote", "reliable")
func _refused(msg: String):
	if mode == CONNECTING:
		leave.call_deferred(msg)


func _broadcast():
	for uid in people:
		if uid != 1:
			_sync_room.rpc_id(uid, people, industrial, operation)
	_sync_room(people, industrial, operation)


@rpc("authority", "call_remote", "reliable")
func _sync_room(data: Dictionary, depot: bool, selected: int):
	operation = selected
	industrial = depot
	var old = people
	people = data
	if mode == CONNECTING:
		mode = LOBBY
		_front()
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
		_begin_run.rpc(round_id, people, industrial, operation)
		_begin_run(round_id, people, industrial and not exploring, operation)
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
	if battle and rules:
		return rules.field_start(s)
	var offset = [Vector3(0, 0, 5), Vector3(-3, 0, 1), Vector3(3, 0, 1), Vector3(-6,0,3),Vector3(6,0,3),Vector3(0,0,1)][s >> 1]
	if s % 2:
		offset.z = -offset.z
	return MatchRules.BASE[s % 2] + offset + Vector3.UP * .005


func start_yaw(s: int):
	if battle:
		if rules and not yard:
			return rules.field_yaw(s)
		return 0. if s%2==0 else PI
	return .44 if s % 2 == 0 else -2.74


@rpc("authority", "call_remote", "reliable")
func _begin_run(num: int, roster: Dictionary, depot := false, selected := 0):
	if not roster.has(local_id()):
		return
	_clear_bodies()
	operation = selected
	battle = selected in [1, 2] and not exploring
	equipped = not exploring and (depot or battle)
	mode = PLAY
	people = roster
	last_round = -1
	_slots()
	mine = people[local_id()].slot
	round_id = num
	elapsed = 0. if exploring else (-6. if battle else -3.)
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
	if depot:
		$Campus.winter(false)
		$Campus/Collision.collision_layer = 0
		for ob in $Campus/Exterior.get_children():
			ob.visible = ob.name in ["City silhouette","Apartment district","Civic spire","Roads"]
		yard = preload("res://scripts/yard.gd").new()
		add_child(yard)
		yard.setup()
		if battle:
			yard.cargo()
	for s in 1 if exploring else (12 if battle else 6):
		snapshots[s] = preload("res://vendor/snapshots.gd").new()
		var a = Runner.new()
		a.name = "Slot" + str(s)
		add_child(a)
		a.build(s, s == mine, kit, equipped)
		a.position = start_point(s)
		a.rotation.y = start_yaw(s)
		a.facing = a.rotation.y
		a.target_yaw = a.facing
		a.target_pos = a.position
		bodies[s] = a
	rules = Operations.new() if battle else MatchRules.new()
	if not exploring:
		rules.init(self)
		if yard:
			for a in bodies.values():
				a.deploy_gear(rules.units[a.slot].role if battle else 0)
		if battle:
			for a in bodies.values():
				a.position = rules.field_start(a.slot)
				a.target_pos = a.position
				a.facing = start_yaw(a.slot)
				a.target_yaw = a.facing
				a.rotation.y = a.facing
			yaw = start_yaw(mine)
		fx.start()
	menu.hud()
	if exploring:
		menu.toast("8 室内漫游     9 下一处     E 就近参观     0 回到室外")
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
		0 if exploring else bodies.size() - people.size()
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
		close_exhibit()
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
	if battle:
		rules.withdraw(s)
	bodies[s].health = 0.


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
	snapshots[s].snapshot_buffer.clear()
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


func action_event(s, origin, point, hit):
	if not offline:
		_action_event.rpc(round_id, s, origin, point, hit)
	_action_event(round_id, s, origin, point, hit)


@rpc("authority", "call_remote", "unreliable", 3)
func _action_event(num: int, s: int, origin: Vector3, point: Vector3, hit: int):
	if mode != PLAY or num != round_id:
		return
	if s == mine:
		viewkick = 1. if equipped else 0.
		if hit >= 0:
			menu.hit_time = .21
	if hit == mine:
		flash = 1.
		last_damage = origin
	if s>=0:
		fx.action(s, origin, point, hit)


func request_reload():
	if not equipped or mode != PLAY or elapsed<0. or rules.finished:
		return
	if is_host():
		rules.begin_reload(bodies[mine])
	else:
		_ask_reload.rpc_id(1,round_id)


@rpc("any_peer","call_remote","reliable")
func _ask_reload(num: int):
	var id = multiplayer.get_remote_sender_id()
	if is_host() and equipped and mode==PLAY and num==round_id and people.has(id):
		rules.begin_reload(bodies[people[id].slot])


func request_burst():
	if not yard or mode != PLAY or menu.overlay.visible or elapsed < 0. or rules.finished:
		return
	if is_host():
		_try_burst(mine)
	else:
		_ask_burst.rpc_id(1, round_id)


@rpc("any_peer", "call_remote", "reliable")
func _ask_burst(num: int):
	var id = multiplayer.get_remote_sender_id()
	if is_host() and mode == PLAY and num == round_id and people.has(id):
		_try_burst(people[id].slot)


func request_swap():
	if not yard or mode!=PLAY or menu.overlay.visible or map_open or elapsed<0 or rules.finished:
		return
	if is_host():
		bodies[mine].swap_weapon()
	else:
		_swap_slot.rpc_id(1,round_id)


@rpc("any_peer","call_remote","reliable")
func _swap_slot(num: int):
	var id = multiplayer.get_remote_sender_id()
	if is_host() and mode==PLAY and yard and round_id==num and people.has(id) and elapsed>=0 and not rules.finished:
		bodies[people[id].slot].swap_weapon()


func _try_burst(s: int):
	if not yard or elapsed<0. or rules.finished or bodies[s].down>0.:
		return
	var a = bodies[s]
	if a.grenades<=0 or a.change>0. or a.toss>0. or elapsed-burst_times.get(s,-5.)<1.15:
		return
	if s == mine:
		a.facing = yaw
		a.tilt = pitch
	var dir = -Basis.from_euler(Vector3(a.tilt,a.facing,0),EULER_ORDER_YXZ).z
	var p = a.position + Vector3.UP*1.52
	var v = dir*15.2+Vector3.UP*4.8
	shot_number += 1
	a.grenades -= 1
	a.reloading = 0.
	burst_times[s] = elapsed
	if not offline:
		_throw_fx.rpc(round_id,shot_number,s,p,v)
	_throw_fx(round_id,shot_number,s,p,v)


@rpc("authority","call_remote","reliable")
func _throw_fx(num:int, uid:int, slot:int, p:Vector3, v:Vector3):
	if not yard or mode!=PLAY or num!=round_id:
		return
	bodies[slot].toss = .61
	yard.launch(uid,slot,p,v)
	if slot==mine:
		fx.cue("cloth",-6.)
		fx.cue("latch",-9.,1.25)


func explode(uid,slot,p):
	if not is_host() or not yard or rules.finished:
		return
	var hits = yard.affected(p)
	if not offline:
		_blast.rpc(round_id,uid,p,hits)
	_blast(round_id,uid,p,hits)
	for a in bodies.values():
		if a.side==bodies[slot].side or a.down>0. or a.protect>0.:
			continue
		var centre = a.position+Vector3.UP
		var factor = clampf(1.-p.distance_to(centre)/6.,0.,1.)
		if factor>0. and rules.clear(p,centre):
			rules.apply_hit(bodies[slot],a,126.*factor)
			action_event(-1,p,centre,a.slot)


@rpc("authority","call_remote","reliable")
func _blast(num:int,uid:int,p:Vector3,hits:PackedInt32Array):
	if not yard or mode!=PLAY or num!=round_id or not yard.finish_throw(uid,p):
		return
	for id in hits:
		if id >= 1000:
			yard.destroy_prop(id-1000)
		else:
			yard.fracture(id)
	if is_host() and hits.size()>0:
		rules.bots.setup(self)
	fx.cue("burst",-1.,randf_range(.86,1.03),p)
	viewkick = maxf(viewkick,clampf(1.-p.distance_to(cam.position)/22.,0.,1.)*3.)


func break_prop(index):
	if not is_host() or not yard:
		return
	if not offline:
		_break_fx.rpc(round_id,index)
	_break_fx(round_id,index)


@rpc("authority","call_remote","reliable")
func _break_fx(num:int,id:int):
	if yard and mode==PLAY and num==round_id and yard.destroy_prop(id) and is_host() and yard.props[id].kind!="glass":
		rules.bots.setup(self)


func _unhandled_input(e):
	if e is InputEventKey and e.pressed and not e.echo:
		if battle and mode==PLAY and not menu.overlay.visible and not rules.finished:
			if battle_key(e.keycode) or (map_open and e.keycode in [KEY_G,KEY_F,KEY_R,KEY_SPACE]):
				return
		match e.keycode:
			KEY_1, KEY_2, KEY_3, KEY_4, KEY_5, KEY_6, KEY_7, KEY_0, KEY_W, KEY_A, KEY_S, KEY_D:
				if mode == PLAY and exploring and not menu.overlay.visible:
					if e.keycode not in [KEY_A,KEY_D,KEY_W,KEY_S]:
						close_exhibit()
					viewpoint = {KEY_1: 1, KEY_2: 2, KEY_3: 3, KEY_4: 4, KEY_5: 5, KEY_6: 6, KEY_7: 7}.get(e.keycode, 0)
					if viewpoint == 0:
						cam.keep_aspect = Camera3D.KEEP_HEIGHT
						cam.fov = 70.
			KEY_8, KEY_9, KEY_E:
				if mode == PLAY and exploring and not menu.overlay.visible:
					if e.keycode==KEY_E and interior:
						close_exhibit()
					elif e.keycode==KEY_E:
						exhibit(nearest_exhibit())
					else:
						exhibit(0 if e.keycode==KEY_8 else (interior.room+1 if interior else 1))
			KEY_V:
				request_swap()
			KEY_G:
				request_burst()
			KEY_F:
				if equipped and fx.live:
					fx.hand.inspect()
			KEY_R:
				if equipped and not menu.overlay.visible:
					request_reload()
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
	if (exploring and viewpoint > 0) or map_open:
		return
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		var k = (
			look_sensitivity * (.61 if Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT) else 1.)
		)
		if yard and bodies[mine].weapon==2 and Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
			k *= .43
		yaw -= e.screen_relative.x * k
		pitch = clampf(pitch - e.screen_relative.y * k, -1.39, 1.39)
	elif e is InputEventMouseButton and e.pressed and e.button_index in [MOUSE_BUTTON_WHEEL_UP,MOUSE_BUTTON_WHEEL_DOWN]:
		request_swap()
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
	if menu.overlay.visible or map_open or elapsed < 0 or rules.finished:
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
func _input_frame(num: int, wish: Vector3, jumps: int, orientation: Vector2, press: bool, helping: bool, focus: bool):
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
	a.focus = focus
	if battle:
		rules.units[a.slot].helping = helping
	if jumps > a.last_jump:
		a.trigger_jump = true
		a.last_jump = jumps


@rpc("authority", "call_remote", "unreliable_ordered", 2)
func _state(num: int, clock: float, items: Array, status: Array):
	if mode != PLAY or round_id != num:
		return
	elapsed = clock
	rules.receive(status)
	if battle:
		items = rules.unpack_actors(items[0])
	for s in bodies.size():
		var a = bodies[s]
		var q = items[s]
		a.target_pos = q[0]
		a.target_velocity = q[1]
		a.target_yaw = q[2]
		a.tilt = q[3]
		a.feet_down = q[4]
		a.health = q[5]
		a.down = q[6]
		a.cooldown = q[7]
		a.tags = q[8]
		a.captures = q[9]
		a.protect = q[10]
		a.rounds = q[11]
		a.reserve = q[12]
		a.reloading = q[13]
		if yard:
			a.select_model(int(q[14]) & 3)
			a.grenades = int(q[14]) >> 2
			a.stowed = q[15]
			a.spare = q[16]
			a.primary = a.Gear.ROLE[rules.units[s].role] if battle else 0
		if s == mine:
			a.correction = a.target_pos - a.position
		else:
			snapshots[s].push(clock,q)
		if s == mine and a.target_pos.distance_to(a.position) > 2.4:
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
		me.focus = Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT) and not map_open and not menu.overlay.visible
		me.pressing = (
			elapsed >= 0
			and not menu.overlay.visible
			and me.down <= 0 and not map_open
			and (trigger_buffer > 0 or Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT))
		)
		var helping = battle and not map_open and not menu.overlay.visible and Input.is_physical_key_pressed(KEY_E)
		if battle:
			rules.units[mine].helping = helping
		trigger_buffer = maxf(0., trigger_buffer - dt)
		if jump_id != me.last_jump:
			me.last_jump = jump_id
			me.trigger_jump = true
		if not is_host() and tick % 2 == 0:
			_input_frame.rpc_id(
				1, round_id, me.active_input, jump_id, Vector2(yaw, pitch), me.pressing, helping, me.focus
			)
	if exploring:
		me.simulate(me.active_input, me.trigger_jump, dt, false)
		me.trigger_jump = false
		return
	var authority = is_host()
	if yard and not rules.finished:
		yard.update_throws(self,dt)
		if not authority:
			for a in bodies.values():
				a.toss = maxf(0.,a.toss-dt)
	if authority:
		for s in bodies.size():
			if (
				s != mine
				and not is_bot(s)
				and Time.get_ticks_msec() - bodies[s].last_input_ms > 420
			):
				bodies[s].active_input = Vector3.ZERO
				bodies[s].pressing = false
				if battle:
					rules.units[s].helping = false
		if elapsed >= 0:
			rules.advance(dt)
		if rules.finished and rules.until_exit <= 0.:
			end_round(rules.summary if battle else rules.summary + "    %d  –  %d" % [rules.score[0], rules.score[1]])
			return
	var items = []
	for s in bodies.size():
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
							a.health,
							a.down,
							a.cooldown,
							a.tags,
							a.captures,
							a.protect, a.rounds, a.reserve, a.reloading,
							a.weapon | (a.grenades << 2), a.stowed, a.spare
						]
					)
			else:
				var adjust = a.correction * minf(1., dt * 6.8)
				if a.correction.length() > .09:
					a.move_and_collide(adjust)
				a.correction -= adjust
		else:
			snapshots[s].advance(a,dt)
	if authority and not offline and tick % 3 == 0:
		_state.rpc(round_id, elapsed, [rules.pack_actors(items)] if battle else items, rules.contents())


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
			6:
				cam.fov = 81.
				cam.position = Vector3(-52.4, 1.67, -72.7)
				cam.look_at(Vector3(-63.1, 2., -68.8))
			7:
				cam.fov = 76.
				cam.position = Vector3(-5., 26., -82.)
				cam.look_at(Vector3(-51., 1., -86.))
			5:
				cam.fov = 89.91
				cam.position = Vector3(50.,1.72,-87.3)
				cam.look_at(Vector3(35.97249,1.95999,-94.9923))
				cam.rotate_object_local(Vector3.BACK,-.115)
			4:
				cam.fov = 53.
				cam.position = Vector3(24.4,1.65,-29.36)
				cam.look_at(Vector3(20.83,3.01,-27.70))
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
		and a.reloading <= 0.
	)
	focused = focused and a.toss<=0. and a.change<=0. and not map_open
	var zoom = a.Gear.ZOOM[a.weapon] if yard else (54. if equipped else 48.)
	cam.fov = lerpf(cam.fov, zoom if focused else 70. + sprint * 4., minf(1., dt * 14.))
	cam.position = a.position + Vector3.UP * (1.63 + sin(time_in_motion * 2.) * .014 * walk)
	cam.rotation = Vector3(pitch + .009 * viewkick, yaw, .006 * walk * sin(time_in_motion))
	if not exploring:
		fx.update(dt, focused)
		if yard and fx.live:
			cam.rotation.x += fx.hand.recoil.x
			cam.rotation.y += fx.hand.recoil.y
	viewkick = maxf(viewkick - dt * 5.1, 0.)
	flash = maxf(flash - dt * 2.3, 0.)


func _process(dt):
	if mode == CONNECTING and Time.get_ticks_msec() > join_deadline:
		leave("连接超时，请检查地址、房间人数和局域网")
	if mode != PLAY:
		bgclock += dt
		if preview_yard:
			cam.position.x=24.+sin(bgclock*.08)*3.
			cam.look_at(Vector3(-7.,4.,-57.))
		else:
			_campus_front()
	else:
		if battle:
			if bodies[mine].down>0.:
				map_open=false
			for row in feed:
				row.life -= dt
			while feed.size() and feed[0].life <= 0.:
				feed.pop_front()
			if rules.finished and last_round != round_id and not auto_play:
				last_round = round_id
				total_xp += rules.units[mine].points
				_save()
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


func battle_key(code: int) -> bool:
	match code:
		KEY_M:
			if bodies[mine].down<=0.:
				map_open = not map_open
				trigger_buffer = 0.
		KEY_1, KEY_2, KEY_3, KEY_4:
			var index = code - KEY_1
			if map_open and bodies[mine].down <= 0. and elapsed >= 0.:
				if index < 3:
					order("point", index)
			else:
				preference = index
				order("role",index)
				menu.toast(("出战兵种  " if elapsed<0. else "下次部署  ")+Operations.CLASSES[index])
		KEY_Q:
			order("mark")
		KEY_X:
			order("kit")
		KEY_H:
			order("help")
		KEY_LEFT,KEY_RIGHT,KEY_Z,KEY_C:
			if bodies[mine].down > 0.:
				order("spawn",-1 if code in [KEY_LEFT,KEY_Z] else 1)
		KEY_SPACE:
			if bodies[mine].down<=0.:
				return false
			order("skip")
		KEY_ESCAPE:
			if not map_open:
				return false
			map_open = false
		_:
			return false
	return true


func order(action: String, value := 0):
	if not battle or mode != PLAY or menu.overlay.visible or (map_open and action not in ["point","role"]):
		return
	if is_host():
		rules.command(mine, action, value)
	else:
		_order.rpc_id(1, round_id, action, value)


@rpc("any_peer","call_remote","reliable")
func _order(num: int, action: String, value: int):
	var who = multiplayer.get_remote_sender_id()
	if is_host() and mode==PLAY and battle and round_id==num and people.has(who):
		rules.command(people[who].slot,action,value)


func dispatch(actor, message, side := -1):
	if not offline:
		_feed.rpc(round_id,actor,message,side)
	_feed(round_id,actor,message,side)


@rpc("authority","call_remote","reliable")
func _feed(num: int, actor: int, message: String, side: int):
	if mode!=PLAY or not battle or num!=round_id or (side!=-1 and mine%2!=side):
		return
	feed.append({"life":4.4,"actor":actor,"message":message})
	if feed.size()>4:
		feed.pop_front()
