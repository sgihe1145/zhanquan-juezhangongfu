extends SceneTree
var g
var slot: int
var t = 0
var max_people = 0
var began = false
var done = false
var holding = false
var jumps = false
var ready_sent = false
var x0: Vector3
var moved = 0.
var max_alt = .0
var others_moved = 0.
var others_height = .0
var run_start = 0
var dropped = false
var saw_pickup = false
var saw_point = false
var saw_bot = false
var saw_breach = false
var saw_swap = false
var swap_sent = false
var burst_sent = false
var loaded = false
var reloading = false
var requested = false


func _initialize():
	slot = int(OS.get_cmdline_user_args()[0])
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	g.operation = 0
	current_scene = g
	initialize.call_deferred()


func initialize():
	await process_frame
	g.nickname = "Test" + str(slot)
	if slot == 0:
		g.industrial = true
		g.host()
	else:
		g.address = "127.0.0.1"
		g.join_room()
	t = Time.get_ticks_msec()


func hold(value):
	var key = InputEventKey.new()
	key.physical_keycode = KEY_W
	key.keycode = KEY_W
	key.pressed = value
	Input.parse_input_event(key)
	holding = value


func check():
	var ok = (
		max_people == 5
		and saw_pickup
		and saw_point
		and saw_breach and loaded and reloading and saw_swap
		and (saw_bot or slot == 4)
		and moved > 2.
		and max_alt > .65
		and others_moved > 2.
		and others_height > .65
	)
	print(
		"CHECK slot=",
		slot,
		" peers=",
		max_people,
		" distance=",
		moved,
		" altitude=",
		max_alt,
		" other_dist=",
		others_moved,
		" other_alt=",
		others_height,
		" dropped=",
		dropped,
		" swap=",saw_swap," breaches=",saw_breach," reload=",loaded,
		" status=",
		ok
	)
	done = true
	g.leave()
	quit(0 if ok else 3)


func _process(_dt):
	if not t or done:
		return false
	var now = Time.get_ticks_msec()
	if now - t > 36000:
		print("FAIL timeout phase ", g.mode, " players=", g.people, " entered=", began)
		quit(2)
		return false
	max_people = maxi(max_people, g.people.size())
	if g.mode == g.LOBBY:
		if began:
			if slot == 0 or now - run_start > 12000:
				check()
			return false
		if slot == 0:
			if g.people.size() == 5 and g.can_begin():
				print("BEGIN 5")
				g.room_action()
		elif not ready_sent and g.people.has(g.local_id()):
			ready_sent = true
			g.room_action()
	if g.mode == g.PLAY:
		var player = g.bodies[g.mine]
		if slot==0 and not requested and g.elapsed>.79:
			requested=true
			g.rules.attempt(g.bodies[1])
		if slot!=0 and g.mine==1 and player.rounds==29 and not requested:
			requested=true
			g.request_reload()
		if g.bodies[1].reloading>0.:
			reloading=true
		if reloading and g.bodies[1].reserve==119 and g.bodies[1].rounds==30:
			loaded=true
		# Spawn points follow the server-assigned slot, regardless of process startup order.
		if not burst_sent and g.mine in [0,1] and g.elapsed>.03:
			burst_sent = true
			g.request_burst()
		if g.mine==2 and not swap_sent and g.elapsed>.32:
			swap_sent=true
			g.request_swap()
		saw_swap=saw_swap or (g.bodies[2].weapon==3 and g.bodies[2].rounds==15)
		if g.yard and g.yard.broken.has(7) and g.yard.broken.has(14):
			saw_breach = true
		if not began:
			x0 = player.position
			run_start = now
			began = true
			print("PLAY ", slot, " name=", g.people[g.local_id()].nick)
		if g.elapsed > .15 and not holding and g.elapsed < 1.6:
			hold(true)
		if g.elapsed > .4 and not jumps:
			jumps = true
			var e = InputEventKey.new()
			e.keycode = KEY_SPACE
			e.pressed = true
			g._unhandled_input(e)
		if g.elapsed >= 1.6 and holding:
			hold(false)
		moved = maxf(moved, player.position.distance_to(x0))
		max_alt = maxf(max_alt, player.position.y)
		for id in g.bodies:
			if id != g.mine:
				var a = g.bodies[id]
				others_moved = maxf(others_moved, a.position.distance_to(g.start_point(a.slot)))
				others_height = maxf(others_height, a.position.y)
		if g.elapsed > 1.8 and slot == 0 and not saw_pickup:
			player.position = g.rules.BASE[1]
		if g.rules.holders[1] == 0:
			saw_pickup = true
		if g.elapsed > 2.6 and slot == 0 and saw_pickup and not saw_point:
			player.position = g.rules.BASE[0]
		if g.rules.score[0] == 1:
			saw_point = true
		if g.human_slots.size() == 4 and g.bodies.size() == 6 and g.is_bot(5):
			saw_bot = true
		if slot == 4 and g.elapsed > 3.8:
			check()
		elif slot == 0 and g.elapsed > 4.6 and saw_bot:
			dropped = true
			g.end_round("round complete")
	if not done and began and slot != 0 and g.mode == g.HOME:
		check()
	return false
