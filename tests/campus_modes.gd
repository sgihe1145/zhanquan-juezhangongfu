extends SceneTree
## Exercise the default menu, both campus operations, sport CTF and tour on one scene instance.
var g
var passed = true


func _initialize():
	run.call_deferred()


func check(condition, what):
	print("PASS " if condition else "FAIL ", what)
	passed = passed and condition


func press_button(caption):
	for b in g.menu.ui.find_children("*", "Button", true, false):
		if b.is_visible_in_tree() and b.text.contains(caption):
			b.pressed.emit()
			return
	check(false, "menu button missing " + caption)


func navigable(r):
	for i in 3:
		r.stage = i
		for slot in 12:
			var p = r.field_start(slot)
			var label = r.NODES[r.sector_for(slot)]
			var goal = Vector2(roundf(label.x), roundf(label.z))
			var path = r.bots.plan(p, label)
			if path.is_empty() or path[-1] != goal or path[0] != Vector2(roundf(p.x), roundf(p.z)):
				print("Missing route ", i, " ", slot)
				return false
	r.stage = 0
	return true


func run():
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene = g
	await process_frame
	var scene = g.get_node("Campus")
	var physics = scene.get_node("Collision")
	check(not g.industrial and g.operation == 1 and g.preview_yard == null, "campus default")
	check(scene.scene_file_path == "res://Campus.tscn", "original scene")
	for mode in [1, 2]:
		press_button("人机对战")
		await physics_frame
		var r = g.rules
		check(g.yard == null and g.get_node("Campus") == scene and physics.collision_layer == 1, "original campus and collision stay active")
		check(g.battle and g.equipped and g.bodies.size() == 12 and g.operation == mode, "campus match " + str(mode))
		check(g.mine == mode - 1 and r.assault == (mode == 2), "side and mode selection")
		check(r.LABELS == ["环形跑道", "中央广场", "三联球场"], "campus labels")
		check(navigable(r), "all staging areas reachable")
		g.elapsed = .1
		g.battle_key(KEY_M)
		await process_frame
		check(g.map_open and r.bots != null, "command map")
		g.battle_key(KEY_M)
		g.request_burst()
		check(g.burst_times.is_empty(), "campus geometry is immutable")
		g.bodies[g.mine].rounds = 12
		g.request_reload()
		check(g.bodies[g.mine].reloading > 0., "equipment active")
		g.leave()
		await process_frame
		check(g.mode == g.HOME and not g.industrial, "return to campus home")
		if mode == 1:
			g.switch_side()
		press_button("模式")
		await process_frame
	press_button("人机对战")
	check(not g.equipped and not g.battle and g.bodies.size() == 6, "sport CTF")
	g.leave()
	await process_frame
	press_button("自由漫游")
	check(g.exploring and not g.equipped and g.bodies.size() == 1, "campus tour")
	g.leave()
	g.cycle_map()
	g.cycle_map()
	check(not g.industrial and g.get_node("Campus") == scene, "switching back preserves scene")
	if passed:
		print("Campus checks passed")
	quit(0 if passed else 1)
