extends SceneTree
## Requires a renderer. Check both F3 settings and release of overlapping effects.
const Blast = preload("res://scripts/blast.gd")


func _initialize():
	run.call_deferred()


func run():
	if DisplayServer.get_name() == "headless":
		quit(1)
		return
	var camera = Camera3D.new()
	root.add_child(camera)
	camera.position = Vector3(0., 2., 12.)
	var effects = Node3D.new()
	root.add_child(effects)
	for quality in [1., .8]:
		root.scaling_3d_scale = quality
		for height in [.1, 2.7]:
			var effect = Blast.new()
			effects.add_child(effect)
			effect.position = Vector3(height-1., height, 0.)
			effect.ignite()
			effect.set_process(false)
			var waves = effect.layers.filter(func(layer): return layer.kind == Blast.WAVE)
			var full = quality > .9 and RenderingServer.get_current_rendering_method() == "forward_plus"
			if waves.size() != int(height < 1.65) or effect.rich != full:
				push_error("Incorrect floor or detail selection")
				quit(1)
				return
		for dt in [.06, .16, .33, .77, 1.1, 2.5]:
			for effect in effects.get_children():
				effect.advance(dt)
			await RenderingServer.frame_post_draw
		await process_frame
		if effects.get_child_count() != 0:
			push_error("Unreleased blast")
			quit(1)
			return
	print("Blast detail and cleanup checks passed")
	quit()
