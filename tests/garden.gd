extends SceneTree
## Real player movement and ray heights at the gate. World Z points away from the courts.
var passed := true


func _initialize():
	walk.call_deferred()


func check(ok, label):
	passed = passed and ok
	print("PASS " if ok else "FAIL ", label)


func walk():
	var scene = load("res://Campus.tscn").instantiate()
	root.add_child(scene)
	var player = load("res://scripts/runner.gd").new()
	scene.add_child(player)
	player.build(0, true)
	await physics_frame
	var space = scene.get_world_3d().direct_space_state
	for sample in [[-54, 80, .49], [-61, 56, .21], [-58, 71, 0.], [-42.8, 92, 0.],
				   [-47, 82, 0.], [-48.5, 82, .49], [-44, 140, .49], [-47, 148, 0.]]:
		var p = Vector3(sample[0], 1.0, -sample[1])
		var hit = space.intersect_ray(PhysicsRayQueryParameters3D.create(p, p + Vector3.DOWN * 2.))
		check(not hit.is_empty() and absf(hit.position.y - sample[2]) < .012, "level " + str(sample))
	for y in [103.5, 131.5]:
		player.position = Vector3(-41.35, .04, -y)
		player.velocity = Vector3.ZERO
		for direction in [Vector3.LEFT, Vector3.RIGHT]:
			for n in 53:
				await physics_frame
				player.simulate(direction, false, 1. / 60., false)
			print("walk ", player.position)
			if direction == Vector3.LEFT:
				check(player.position.x < -45 and absf(player.position.y - .49) < .025, "ascend without jumping")
			else:
				check(player.position.x > -42.4 and player.position.y < .04, "descend to court")
	player.position = Vector3(-56., .04, -55.94)
	player.velocity = Vector3.ZERO
	for n in 37:
		await physics_frame
		player.simulate(Vector3.LEFT, false, 1. / 60., false)
	check(player.position.x < -58 and absf(player.position.y - .21) < .025, "lower bed landing")
	player.position = Vector3(-40., .05, -72.5)
	player.velocity = Vector3.ZERO
	for n in 226:
		await physics_frame
		player.simulate(Vector3.LEFT, false, 1. / 60., false)
	check(player.position.x < -60 and player.position.y < .035, "clear entrance drive")
	if passed:
		print("Garden checks passed")
	quit(0 if passed else 1)
