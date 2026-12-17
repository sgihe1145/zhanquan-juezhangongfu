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
	await click("单人试跑")
	test(g.mode == g.PLAY and g.offline, "practice")
	for i in 12:
		await physics_frame
	test(g.bodies[1].is_on_floor(), "touch floor")
	await key(KEY_Q)
	test(g.menu.note.text == "超能力尚未配置", "slot empty")
	g.bodies[1].position += Vector3(3, 0, 0)
	await key(KEY_ESCAPE)
	test(g.menu.overlay.visible, "menu")
	await click("回到起点")
	test(
		not g.menu.overlay.visible and g.bodies[1].position.distance_to(g.start_point(0)) < .2,
		"return to spawn"
	)
	await key(KEY_ESCAPE)
	await click("继续")
	test(not g.menu.overlay.visible, "resume")
	await key(KEY_ESCAPE)
	await click("返回首页")
	test(g.mode == g.HOME and not g.offline and g.bodies.is_empty(), "return home")
	print("TEST DONE")
	quit(0 if ok else 1)
