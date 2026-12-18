extends SceneTree
var g
var started = false
var last = -20
var played
var order
var mode = 1
var decisive = false


func _initialize():
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene = g
	mode = int(OS.get_cmdline_user_args()[0])
	begin.call_deferred()


func begin():
	await process_frame
	g.industrial = mode <= 2
	g.operation = 1 + (mode - 1) % 2
	g.auto_play = true
	g.practice()
	g.rules.bots.rng.seed = 2481
	seed(142)
	started = true


func _physics_process(_dt):
	if not started:
		return false
	if g.mode != g.PLAY:
		if decisive:
			print("Full round passed ", mode)
		quit(0 if decisive else 2)
		return false
	var r = g.rules
	if g.elapsed > last + 20 or (r.finished and not decisive):
		var stats = [0, 0, 0, 0]
		for a in g.bodies.values():
			stats[0] += a.captures
			stats[1] += a.tags
			stats[2] += r.units[a.slot].revives
			stats[3] += r.units[a.slot].supplies
		print(
			roundi(g.elapsed),
			"   ",
			r.score,
			"   ",
			r.owners,
			"  cap/downs/revive/supply ",
			stats,
			" ",
			r.summary
		)
		if r.finished:
			decisive = (stats[0] > 0 or g.operation == 2) and stats[1] > 0 and not r.summary.is_empty()
		last = g.elapsed
	return false
