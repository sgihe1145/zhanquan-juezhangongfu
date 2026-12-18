extends SceneTree
var passed = true
var g


func _initialize():
	run.call_deferred()


func check(value, label):
	print("PASS " if value else "FAIL ", label)
	passed = passed and value


func run():
	g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene = g
	await process_frame
	g.preference = 1
	g.industrial = true
	g.operation = 1
	g.practice()
	await physics_frame
	var r = g.rules
	check(g.battle and g.bodies.size() == 12 and r.units[0].role == 1, "campaign roster")
	check(
		r.same_squad(0, 4) and not r.same_squad(0, 6) and not r.same_squad(0, 1), "squad boundaries"
	)
	g.set_physics_process(false)
	g.elapsed = 25.
	for a in g.bodies.values():
		a.feet_down = true
		a.position = Vector3(40., 0., -120. + a.slot)
	var a = g.bodies[0]
	var b = g.bodies[1]
	var ally = g.bodies[2]
	a.position = r.NODES[0]
	b.position = a.position + Vector3.RIGHT
	r.capture(0, 3.)
	check(r.meter[0] == 0. and r.owners[0] == -1, "equal presence freezes capture")
	ally.position = a.position + Vector3.BACK
	r.capture(0, 9.)
	check(r.owners[0] == 0 and a.captures == 1 and b.captures == 0, "majority and shared credit")
	r.income = 3.
	r.advance(.01)
	check(r.score == [155, 154], "ticket bleed from territorial advantage")
	a.position = r.NODES[1]
	ally.position = a.position + Vector3.RIGHT
	r.capture(0, 8.)
	check(r.owners[0] == -1, "neutralize before flipping")
	r.capture(0, 8.)
	check(r.owners[0] == 1, "flip after neutralization")
	g.order("point", 1)
	check(r.orders[0] == 1 and r.units[4].bot_goal == 1 and r.orders[1] == -1, "server squad order")
	r.command(0, "point", 12)
	check(r.orders[0] == 1, "invalid objective rejected")
	ally.down = 7.
	ally.health = 0.
	r.units[0].helping = true
	r.help_team(a, .65)
	check(r.units[0].hold > .3 and ally.down > 0., "revive in progress")
	ally.position = r.NODES[2]
	r.help_team(a, .2)
	check(r.units[0].hold == 0., "moving out of range interrupts revive")
	ally.position = a.position + Vector3.RIGHT
	r.help_team(a, 1.8)
	check(
		ally.down == 0. and ally.health == 86. and r.units[0].revives == 1 and r.score[0] == 155,
		"medic keeps ticket"
	)
	r.command(0, "kit", 0)
	r.supply()
	check(ally.health == 90. and r.units[0].kit > 0. and r.caches.has(0), "health crate")
	var old = r.caches[0].expires
	g.elapsed += 3.
	r.command(0, "kit", 0)
	check(r.caches[0].expires == old, "equipment cooldown")
	r.units[2].role = 2
	a.reserve = 50
	r.use_kit(ally)
	r.supply()
	check(a.reserve == 86 and r.units[2].supplies == 1, "ammo station")
	r.units[2].kit = 0.
	g.order("help")
	check(
		r.units[0].request == 2 and r.units[2].respond == 0 and r.bot_goal(ally) == a.position,
		"nearest supply bot responds"
	)
	r.bot_action(ally, {"seek": -1, "stuck": 0})
	check(r.units[2].kit > 0., "bot places its crate")
	a.reserve = 144
	r.requests()
	check(r.units[0].request == 0 and r.units[2].respond == -1, "fulfilled request expires")
	g.elapsed += 10.
	a.health = 61.
	g.bodies[8].position = a.position + Vector3.BACK * 5.
	g.order("help")
	check(r.units[0].request == 1 and r.units[8].respond == 0, "medic responds to injury")
	a.health = 100.
	r.requests()
	g.bodies[8].position = Vector3(40., 0., -117.)
	g.battle_key(KEY_M)
	g.battle_key(KEY_3)
	check(
		g.map_open and r.orders[0] == 2 and r.units[0].role == 1,
		"map hotkey issues order without changing class"
	)
	g.battle_key(KEY_ESCAPE)
	check(not g.map_open, "escape closes the map")
	b.position = a.position + Vector3.FORWARD * 3.
	a.facing = 0.
	a.tilt = 0.
	check(r.spot(a, false) > 0 and r.units[1].spotted > 0., "visible contact")
	r.credited(ally, b)
	b.health = 0.
	r.credited(a, b)
	check(r.units[2].assists == 1, "damage assist")
	b.position = Vector3(37., 0., -95.)
	r.owners[2] = 0
	r.counts[2] = [1, 0]
	r.command(0, "role", 3)
	check(r.units[0].role == 1 and r.units[0].pending == 3, "class locked until respawn")
	a.down = 2.
	a.health = 0.
	r.command(0, "spawn", -1)
	check(r.units[0].spawn == 5, "spawn carousel")
	r.units[0].spawn = 4
	r.reset_player(0)
	check(
		a.position.distance_to(r.NODES[2]) < 4. and r.score[0] == 154 and r.units[0].role == 3,
		"deploy at friendly point and consume one ticket"
	)
	b.position = r.NODES[2]
	check(r.deployment(0) == r.field_start(0), "enemy near spawn forces fallback")
	r.units[0].spawn = 5
	ally.since_hit = 6.
	ally.protect = 0.
	ally.feet_down = true
	check(r.deployment(0).distance_to(ally.position) < 4., "spawn near safe living squadmate")
	var message = r.contents()
	r.receive(message)
	check(
		r.units[0].role == 3 and r.caches.has(0) and r.owners[0] == 1, "compact snapshot round trip"
	)
	r.score = [1, 10]
	r.owners = [1, 1, 1]
	r.meter = [-1., -1., -1.]
	r.income = 3.
	r.advance(.016)
	check(r.finished and r.winner == 1, "zero tickets resolves conquest")
	g.exit_run()
	g.operation = 2
	g.practice()
	r = g.rules
	g.elapsed = 1.
	a = g.bodies[0]
	check(r.assault and r.active(0) and not r.active(1), "assault sectors locked in order")
	for slot in range(1, 12):
		g.bodies[slot].position = Vector3(35., 0., -120. + slot)
	for k in 2:
		a.position = r.NODES[k]
		r.capture(k, 34.)
		check(
			r.stage == k + 1 and r.unlock > g.elapsed and r.score[0] == 50 + (k + 1) * 12,
			"advance and replenish"
		)
		g.elapsed += 12.
	g.elapsed = r.LENGTH
	a.position = r.NODES[2]
	r.meter[2] = .35
	r.owners[2] = -1
	r.advance(.01)
	check(r.overtime and not r.finished, "last-sector overtime")
	r.capture(2, 20.)
	check(r.finished and r.winner == 0, "breakthrough victory")
	g.exit_run()
	g.operation = 2
	g.switch_side()
	g.practice()
	check(g.mine == 1 and g.bodies[g.mine].side == 1 and g.is_bot(0), "defend in solo breakthrough")
	check(g.seats() == [1, 0, 3, 2, 5] and not g.is_bot(1), "orange host lineup")
	g.elapsed = g.rules.LENGTH
	g.rules.advance(.01)
	check(g.rules.finished and g.rules.winner == 1, "defenders win on timeout")
	g.exit_run()
	g.cycle_map()
	g.operation = 0
	g.practice()
	check(not g.battle and g.yard == null and g.bodies.size() == 6, "campus sport CTF available")
	g.leave()
	if passed:
		print("Sector tests passed")
	quit(0 if passed else 2)
