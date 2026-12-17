extends SceneTree
var g
var host: bool
var entered = 0
var ready = false
var start_time = 0
var phase = 0
var ability_pressed = false
var empty_slot = false
var abilities = []
var begin_clock = 0


func _initialize():
	host = OS.get_cmdline_user_args()[0] == "host"
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene = g
	setup.call_deferred()


func setup():
	await process_frame
	g.nickname = "追风者" if host else "小白"
	if host:
		g.host()
	else:
		g.address = "127.0.0.1"
		g.join_room()
	start_time = Time.get_ticks_msec()


func on_ability(id: int, slot: int):
	if id != 1 and g.bodies.has(id) and slot == 1:
		abilities.append([id, slot])


func _process(_dt):
	if not start_time:
		return false
	var now = Time.get_ticks_msec()
	if now - start_time > 22000:
		print(
			"FAIL host=",
			host,
			" entered=",
			entered,
			" phase=",
			phase,
			" mode=",
			g.mode,
			" abilities=",
			abilities
		)
		quit(2)
		return false
	if g.mode == g.LOBBY:
		if phase == 1:
			print("round ", entered, " ended reason: ", g.menu.message.text)
			phase = 0
			if entered == 1 and host:
				g.ability_requested.connect(on_ability)
		if host:
			if entered == 2:
				if abilities.size() == 1 and g.people.size() == 1:
					print("PASS 2 rounds, auto time and disconnect returns, ability handler")
					g.leave()
					quit()
			elif g.can_begin():
				g.room_action()
		elif not ready:
			g.room_action()
			ready = true
	elif g.mode == g.PLAY:
		ready = false
		if phase == 0:
			entered += 1
			phase = 1
			ability_pressed = false
			begin_clock = now
			print("round ", entered, " started")
		if host:
			if entered == 1 and g.elapsed > 1.5:
				g.elapsed = 179.99
		elif g.elapsed > 0.18 and not ability_pressed:
			var key = InputEventKey.new()
			key.keycode = KEY_E
			key.pressed = true
			g._unhandled_input(key)
			ability_pressed = true
		elif entered == 1 and g.menu.note.text == "超能力尚未配置":
			empty_slot = true
		elif entered == 2 and g.elapsed > 0.8 and empty_slot:
			print("PASS 2 rounds and empty slot notice")
			g.leave()
			quit()
	return false
