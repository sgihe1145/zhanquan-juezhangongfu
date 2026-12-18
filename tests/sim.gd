extends SceneTree
var g
var started = false
var last = -3
var score = [0, 0]


func _initialize():
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	g.industrial = true
	g.operation = 0
	current_scene = g
	setup.call_deferred()


func setup():
	await process_frame
	g.auto_play = true
	g.practice()
	g.rules.bots.rng.seed = 635
	print("Path points ", g.rules.bots.plan(g.rules.BASE[0], g.rules.BASE[1]).size())
	started = true


func _physics_process(_d):
	if not started:
		return false
	if g.mode != g.PLAY:
		print("End ", score)
		quit(0)
		return false
	if g.elapsed > last + 5:
		var pos = []
		for a in g.bodies.values():
			pos.append("%d,%d [%d]" % [a.position.x, a.position.z, a.health])
		print("%.1f " % g.elapsed, pos, "  flags ", g.rules.holders, " scores ", g.rules.score)
		last = g.elapsed
	score = g.rules.score.duplicate()
	return false
