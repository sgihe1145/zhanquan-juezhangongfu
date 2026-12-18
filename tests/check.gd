extends SceneTree
var g
var ok = true


func _initialize():
	run.call_deferred()


func test(condition: bool, t: String):
	print(("PASS " if condition else "FAIL ") + t)
	ok = ok and condition


func click(t: String):
	for n in g.menu.ui.find_children("*", "Button", true, false):
		if n.text != t or not n.is_visible_in_tree():
			continue
		var pos = n.get_global_rect().get_center()
		var m = InputEventMouseMotion.new()
		m.position = pos
		root.push_input(m, true)
		for pressed in [true, false]:
			var e = InputEventMouseButton.new()
			e.button_index = MOUSE_BUTTON_LEFT
			e.position = pos
			e.pressed = pressed
			root.push_input(e, true)
		await process_frame
		return true
	test(false, "unable to find " + t)
	return false


func key(code):
	var k = InputEventKey.new()
	k.keycode = code
	k.physical_keycode = code
	k.pressed = true
	root.push_input(k, true)
	k.pressed = false
	root.push_input(k, true)
	await process_frame


func run():
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	g.industrial = true
	g.operation = 0
	current_scene = g
	for i in 4:
		await process_frame
	test(g.mode == g.HOME, "home")
	g.address = "invalid"
	await click("加入")
	test(g.mode == g.HOME and g.menu.message.text.contains("IPv4"), "invalid ip")
	g.address = ""
	await click("创建房间")
	test(g.mode == g.LOBBY and g.menu.actions.disabled, "host wait")
	await click("离开房间")
	test(g.mode == g.HOME, "leave")
	await click("自由漫游")
	test(
		g.mode == g.PLAY and g.exploring and g.bodies.size() == 1 and not g.menu.readout.visible,
		"walk mode"
	)
	for i in 15:
		await physics_frame
	test(g.bodies[0].is_on_floor(), "ground")
	await key(KEY_1)
	await process_frame
	test(g.viewpoint == 1 and is_equal_approx(g.cam.fov,52.), "track camera")
	await key(KEY_2)
	await process_frame
	test(g.viewpoint == 2, "hall camera")
	await key(KEY_3)
	await process_frame
	test(g.viewpoint == 3 and is_equal_approx(g.cam.fov,80.), "basketball camera")
	await key(KEY_4)
	await process_frame
	test(g.viewpoint == 4 and is_equal_approx(g.cam.fov,53.), "close hoop camera")
	await key(KEY_5)
	await process_frame
	test(g.viewpoint == 5 and is_equal_approx(g.cam.fov,89.91), "winter photo")
	test(g.cam.position.is_equal_approx(Vector3(50.,1.72,-87.3)), "winter photo position")
	var winter_basis = g.cam.basis
	for i in 4:
		await process_frame
	test(winter_basis.is_equal_approx(g.cam.basis) and winter_basis.x.y < -.1, "stable camera roll")
	await key(KEY_6)
	await process_frame
	test(g.viewpoint == 6 and g.cam.position.is_equal_approx(Vector3(-52.4, 1.67, -72.7)), "gate and lodge")
	await key(KEY_7)
	await process_frame
	test(g.viewpoint == 7 and g.cam.position.is_equal_approx(Vector3(-5., 26., -82.)), "garden overview")
	await key(KEY_0)
	await process_frame
	test(abs(g.cam.basis.x.y)<.01,"reset camera roll")
	test(g.viewpoint == 0 and g.cam.keep_aspect == Camera3D.KEEP_HEIGHT, "walk camera restored")
	g.bodies[0].position += Vector3(3, 0, 0)
	await key(KEY_ESCAPE)
	await click("回到起点")
	test(
		g.bodies[0].position.distance_to(g.start_point(0)) < .22 and not g.menu.overlay.visible,
		"reset"
	)
	await key(KEY_ESCAPE)
	await click("返回首页")
	test(g.mode == g.HOME and not g.exploring and g.bodies.is_empty(), "exit walk")
	await click("人机对战")
	test(g.offline and g.mode == g.PLAY and g.bodies.size() == 6 and g.is_bot(5), "bot fill")
	for i in 12:
		await physics_frame
	await key(KEY_ESCAPE)
	test(g.menu.overlay.visible, "menu")
	var timer = g.elapsed
	for i in 3:
		await physics_frame
	test(timer == g.elapsed, "offline pause")
	await click("继续")
	test(not g.menu.overlay.visible, "resume")
	var a = g.bodies[0]
	var b = g.bodies[1]
	var r = g.rules
	a.position = Vector3(0, 0, 0)
	a.facing = 0.
	a.tilt = 0.
	b.position = Vector3(0, 0, -2)
	r.attempt(a)
	test(b.health == 66 and b.down == 0, "initial hit")
	r.attempt(a)
	test(b.health == 32 and b.down == 0, "second rifle hit")
	r.attempt(a)
	test(b.health == 0 and b.down == 4 and a.tags == 1, "tag")
	r.reset_player(1)
	test(b.down == 0 and b.health == 100 and b.protect > 0, "return to play")
	a.position = r.BASE[1]
	r.interact()
	test(r.holders[1] == 0, "take")
	a.position = Vector3(5, 0, -16)
	r.lose(0)
	test(r.holders[1] == -1 and r.dropped[1] > 0, "drop")
	a.position = Vector3(10, 0, -15)
	b.position = r.flags[1]
	r.interact()
	test(r.home(1), "return")
	b.position = r.BASE[0]
	a.position = r.BASE[1]
	r.interact()
	b.position = Vector3(0, 0, -15)
	a.position = r.BASE[0]
	r.interact()
	test(r.score[0] == 0 and r.holders[0] == 1 and r.holders[1] == 0, "own flag must be home")
	r.put_back(0)
	r.interact()
	test(r.score[0] == 1, "first score")
	for i in 2:
		a.position = r.BASE[1]
		r.interact()
		a.position = r.BASE[0]
		r.interact()
	test(r.finished and r.score == [3, 0] and a.captures == 3, "three scores resolve round")
	g.elapsed = 12.
	r.until_exit = .01
	for i in 4:
		await physics_frame
	test(g.mode == g.HOME and g.rules == null, "back home")
	print("TEST DONE")
	quit(0 if ok else 1)
