extends SceneTree


func _initialize():
	run.call_deferred()


func run():
	var g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	g.industrial = true
	g.operation = 0
	current_scene = g
	await process_frame
	g.auto_play = true
	g.practice()
	var r = g.rules
	r.holders = [1, 2]
	r.flags = [r.BASE[1], r.BASE[0]]
	var ok = true
	for s in [0, 3, 4, 5]:
		if r.bots.goal(g.bodies[s]) != r.flags[s % 2]:
			ok = false
	print("Returners dispatched: ", ok)
	g.leave()
	quit(0 if ok else 1)
