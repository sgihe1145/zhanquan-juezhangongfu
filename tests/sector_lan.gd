extends SceneTree
# All five processes verify the same capture, role change, team order, crate and reconnection to lobby.
var g
var peer
var orange = false
var t
var launched = false
var began = false
var got_order = false
var got_role = false
var got_point = false
var got_kit = false
var got_revival = false
var got_bot = false
var got_end = false
var helped = false
var active = false
var left = false


func _initialize():
	peer = int(OS.get_cmdline_user_args()[0])
	orange = peer >= 5
	peer %= 5
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene = g
	start.call_deferred()


func start():
	await process_frame
	g.nickname = "Net" + str(peer)
	g.preference = 0
	g.industrial = orange if peer == 0 else not orange
	g.operation = 1 if peer == 0 else 2
	if peer == 0:
		g.preferred_side = 1 if orange else 0
		g.host()
	else:
		g.address = "127.0.0.1"
		g.join_room()
	t = Time.get_ticks_msec()
	launched = true


func done():
	var ok = (
		got_order
		and got_role
		and got_point
		and got_kit
		and got_revival
		and (peer == 4 or (got_bot and got_end))
	)
	print(
		"SECTOR LAN ",
		peer,
		" synced=",
		[got_order, got_role, got_point, got_kit, got_revival, got_bot, got_end],
		" status=",
		ok
	)
	launched = false
	g.leave()
	quit(0 if ok else 3)


func _process(_delta):
	if not launched:
		return false
	if Time.get_ticks_msec() - t > 41000:
		print("FAIL timeout ", peer, " mode ", g.mode)
		done()
		return false
	if g.mode == g.LOBBY:
		if began:
			done()
			return false
		elif peer == 0 and g.people.size() == 5 and g.can_begin():
			g.room_action()
		elif peer != 0 and not active and g.people.has(g.local_id()):
			active = true
			g.room_action()
	if g.mode == g.HOME and began:
		done()
	if g.mode != g.PLAY:
		return false
	var r = g.rules
	if not began:
		began = true
		if (
			g.operation != 1
		or g.industrial != orange
		or (g.yard != null) != orange
			or not g.battle
			or g.bodies.size() != 12
			or g.people[1].slot != int(orange)
			or g.is_bot(5 if orange else 4)
		):
			print("FAIL wrong mode")
			done()
			return false
		if g.mine == 1:
			g.order("role", 1)
	got_role = got_role or r.units[1].role == 1
	if not left and g.mine == 1 and g.elapsed > .15:
		left = true
		g.order("point", 1)
		g.order("kit")
		var key = InputEventKey.new()
		key.keycode = KEY_E
		key.physical_keycode = KEY_E
		key.pressed = true
		Input.parse_input_event(key)
	if peer == 0 and g.elapsed > .04 and not helped:
		helped = true
		var b = g.bodies[3]
		b.position = g.bodies[1].position + Vector3.RIGHT
		b.down = 8.
		b.health = 0.
		g.snap(3, b.position)
		g.snap(0, r.NODES[0])
		r.meter[0] = .98
	got_point = got_point or r.owners[0] == 0
	got_order = got_order or r.orders[1] == 1
	got_kit = got_kit or r.caches.has(1)
	got_revival = got_revival or (r.units[1].revives > 0 and g.bodies[3].health > 0)
	got_bot = (
		got_bot or (g.people.size() == 4 and g.human_slots.size() == 4 and g.bodies.size() == 12)
	)
	if peer == 4 and g.elapsed > 3.3:
		done()
		return false
	if peer == 0 and got_bot and g.elapsed > 4. and not r.finished:
		r.score[1] = 0
	got_end = got_end or (r.finished and r.winner == 0)
	if peer == 0 and r.finished and g.elapsed > 3.9:
		r.until_exit = minf(.6, r.until_exit)
	return false
