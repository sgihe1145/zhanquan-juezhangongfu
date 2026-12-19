extends SceneTree
## Fixed camera for a visual regression clip. Use a real renderer and --fixed-fps 30.
## Run from the repo root: godot --path Client --script ../Tools/CaptureDepot.gd --fixed-fps 30 -- OUTPUT_DIR
func _initialize():
	run.call_deferred()


func run():
	var args = OS.get_cmdline_user_args()
	if args.is_empty() or DisplayServer.get_name()=="headless":
		push_error("Expected a rendering device and output directory.")
		quit(1)
		return
	var folder = args[0]
	if DirAccess.make_dir_recursive_absolute(folder) != OK:
		quit(1)
		return
	var game = load("res://Main.tscn").instantiate()
	root.add_child(game)
	current_scene = game
	await process_frame
	game.cycle_map()
	game.set_process(false)
	game.menu.visible = false
	var depot = game.preview_yard
	var point = Vector3(-4.,.10,-15.)
	game.cam.position = Vector3(-5.,2.05,-3.)
	game.cam.fov = 52.
	game.cam.look_at(point + Vector3.UP*1.6)
	for i in 5:
		await RenderingServer.frame_post_draw
	for i in 159:
		if i == 15:
			seed(304)
			depot.launch(41,0,point,Vector3.ZERO)
			depot.finish_throw(41,point)
		await RenderingServer.frame_post_draw
		var path = folder.path_join("frame%03d.png" % i)
		if root.get_texture().get_image().save_png(path) != OK:
			push_error("Could not write " + path)
			quit(1)
			return
	print("Depot clip captured")
	quit()
