extends SceneTree
## Measure frame time for the F3 quality switch, each individual feature, and candidate presets.
## Run windowed (not --headless): godot --path Client --script <abs>/tests/perf.gd -- [seconds] [campus|depot] [width] [height] [combos]

var g


func _initialize():
	run.call_deferred()


func measure(seconds := 3.0):
	await process_frame
	var begin = Time.get_ticks_usec()
	var frames = 0
	var worst := 0
	var last = begin
	while Time.get_ticks_usec() - begin < seconds * 1000000.0:
		await process_frame
		var now = Time.get_ticks_usec()
		worst = maxi(worst, now - last)
		last = now
		frames += 1
	var total = Time.get_ticks_usec() - begin
	return {"fps": frames * 1000000.0 / total, "worst": worst / 1000.0, "frames": frames}


func show(label: String, r: Dictionary):
	print("PERF %-30s fps=%6.1f avg=%5.1fms worst=%6.1fms frames=%d" % [label, r.fps, 1000.0 / r.fps, r.worst, r.frames])


func apply_preset(scene, vp, cfg: Dictionary):
	var msaa = cfg.get("msaa", Viewport.MSAA_4X)
	scene.quality(true)
	vp.msaa_3d = msaa
	vp.scaling_3d_scale = cfg.get("scale", 1.0)
	scene.env.ssao_enabled = cfg.get("ssao", true)
	scene.env.ssil_enabled = cfg.get("ssil", true)
	scene.env.glow_enabled = cfg.get("glow", true)
	scene.sun.directional_shadow_max_distance = cfg.get("shadow", 132.)


func run():
	var args = OS.get_cmdline_user_args()
	var seconds = float(args[0]) if args.size() > 0 and args[0].is_valid_float() else 3.0
	var use_depot = args.size() > 1 and args[1] == "depot"
	if args.size() > 3:
		DisplayServer.window_set_size(Vector2i(args[2].to_int(), args[3].to_int()))
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene = g
	await process_frame
	var scene = g.get_node("Campus")
	var vp = g.get_viewport()
	print("PERF window=", DisplayServer.window_get_size(), " method=", RenderingServer.get_current_rendering_method(), " maxfps=", Engine.max_fps)

	if use_depot:
		g.cycle_map()
	g.practice()
	await process_frame
	print("PERF map=", "depot" if g.yard else "campus", " operation=", g.operation, " battle=", g.battle, " bodies=", g.bodies.size())
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

	scene.quality(true)
	await measure(1.5)

	scene.quality(true)
	show("high (all on)", await measure(seconds))

	scene.quality(false)
	show("smooth (F3 off)", await measure(seconds))

	var combos = args.size() > 4 and args[4] == "deltas"
	if combos:
		for feature in ["msaa", "ssao", "ssil", "glow", "scale", "shadow"]:
			scene.quality(false)
			match feature:
				"msaa":
					vp.msaa_3d = Viewport.MSAA_4X
				"ssao":
					scene.env.ssao_enabled = true
				"ssil":
					scene.env.ssil_enabled = true
				"glow":
					scene.env.glow_enabled = true
				"scale":
					vp.scaling_3d_scale = 1.
				"shadow":
					scene.sun.directional_shadow_max_distance = 132.
			show("smooth plus " + feature, await measure(seconds))
		scene.quality(false)
		show("smooth again", await measure(seconds))
	elif args.size() > 4 and args[4] == "combos":
		var presets = [
			{"name": "noMSAA,1.0,all fx", "msaa": Viewport.MSAA_DISABLED, "scale": 1.0},
			{"name": "noMSAA,.9,all fx", "msaa": Viewport.MSAA_DISABLED, "scale": .9},
			{"name": "noMSAA,.85,all fx", "msaa": Viewport.MSAA_DISABLED, "scale": .85},
			{"name": "MSAA2x,1.0,all fx", "msaa": Viewport.MSAA_2X, "scale": 1.0},
			{"name": "noMSAA,1.0,noSSIL", "msaa": Viewport.MSAA_DISABLED, "scale": 1.0, "ssil": false},
			{"name": "noMSAA,1.0,noSSIL,sh100", "msaa": Viewport.MSAA_DISABLED, "scale": 1.0, "ssil": false, "shadow": 100.},
			{"name": "noMSAA,.9,noSSIL,sh100", "msaa": Viewport.MSAA_DISABLED, "scale": .9, "ssil": false, "shadow": 100.},
			{"name": "noMSAA,.9,noSSIL,noGlow,sh90", "msaa": Viewport.MSAA_DISABLED, "scale": .9, "ssil": false, "glow": false, "shadow": 90.}
		]
		for p in presets:
			apply_preset(scene, vp, p)
			show(p.name, await measure(seconds))
	else:
		for feature in ["msaa", "ssao", "ssil", "glow", "scale", "shadow"]:
			scene.quality(true)
			match feature:
				"msaa":
					vp.msaa_3d = Viewport.MSAA_DISABLED
				"ssao":
					scene.env.ssao_enabled = false
				"ssil":
					scene.env.ssil_enabled = false
				"glow":
					scene.env.glow_enabled = false
				"scale":
					vp.scaling_3d_scale = .8
				"shadow":
					scene.sun.directional_shadow_max_distance = 74.
			show("high minus " + feature, await measure(seconds))
		scene.quality(true)
		show("high again (drift check)", await measure(seconds))

	print("PERF viewport=", vp.size, " msaa=", vp.msaa_3d, " scale=", vp.scaling_3d_scale, " fxaa=", vp.screen_space_aa)
	g.queue_free()
	quit()
