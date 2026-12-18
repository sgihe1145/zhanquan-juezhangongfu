extends SceneTree
## Walk a real player capsule across the steps, between the poles and back to grade.
func _initialize():
	walk.call_deferred()


func walk():
	var scene = load("res://Campus.tscn").instantiate()
	root.add_child(scene)
	var walker = load("res://scripts/runner.gd").new()
	scene.add_child(walker)
	walker.build(0, true)
	var base = Vector3(26.21,.04,-98.53)
	var right = Vector3.RIGHT.rotated(Vector3.UP,1.06)
	var forward = Vector3.FORWARD.rotated(Vector3.UP,1.06)
	var ok = true
	for offset in [.91,0.]:
		walker.position = base + right * offset - forward * 3.5
		walker.velocity = Vector3.ZERO
		var height = 0.
		var hit_pole = false
		for n in 86:
			await physics_frame
			walker.simulate(forward,false,1./60.,false)
			height = maxf(height,walker.position.y)
			for i in walker.get_slide_collision_count():
				var impact = walker.get_slide_collision(i)
				if impact.get_normal().dot(forward) < -.85 and walker.position.y > .68:
					hit_pole = true
					break
			if hit_pole:
				break
		var travel = (walker.position - base).dot(forward)
		print("offset=",offset," travel=",travel," top=",height," y=",walker.position.y)
		ok = ok and abs(height-.712)<.045
		if offset == 0.:
			ok = ok and hit_pole and travel < -.4 and travel > -.6 and walker.position.y > .68
		else:
			ok = ok and not hit_pole and travel > 2. and walker.position.y < .06
	if ok:
		print("Terrace checks passed")
	quit(0 if ok else 1)
