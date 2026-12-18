extends SceneTree
var passed = true


func _initialize():
	run.call_deferred()


func check(ok, tag):
	print("PASS " if ok else "FAIL ", tag)
	passed = passed and ok


func run():
	var g = load("res://Main.tscn").instantiate()
	root.add_child(g)
	g.operation = 0
	current_scene = g
	await process_frame
	g.industrial=true
	g.practice()
	for i in 5:
		await physics_frame
	var depot = g.yard
	var player = g.bodies[0]
	var idx = depot.target(player)
	print("Observed panels ", idx,"  ",depot.target(g.bodies[1])," total ",depot.panels.size())
	check(idx==7 and depot.panels.size()==96, "depot spawn and front wall")
	g.request_burst()
	check(depot.broken.is_empty(), "countdown rejects burst")
	g.elapsed = .5
	g.rules.attempt(player)
	check(player.rounds==29 and player.reserve==120,"one round consumed")
	g.request_reload()
	g.rules.attempt(player)
	check(player.rounds==29 and player.reloading>0.,"blocked during reload")
	player.reloading=.008
	g.rules.advance(.016)
	check(player.rounds==30 and player.reserve==119 and player.reloading==0.,"magazine accounting")
	player.rounds=1
	g.rules.attempt(player)
	check(player.reloading>0. and player.rounds==0,"auto reload")
	check(g.rules.bots.grid.is_point_solid(Vector2i(8,1)), "route blocked before breach")
	g.request_burst()
	check(depot.broken.size()==1, "authoritative wall removed")
	g._breach(g.round_id,idx,0,.6)
	g._breach(g.round_id-1,idx+1,0,.7)
	check(depot.damage[0]==1, "duplicate event and stale event ignored")
	await physics_frame
	await physics_frame
	check(depot.target(player)!=idx, "sightline across same wall")
	check(not g.rules.bots.grid.is_point_solid(Vector2i(8,1)), "new route available")
	g.request_burst()
	check(depot.broken.size()==1, "cooldown")
	for id in [4,6]:
		g._breach(g.round_id,id,0,1.)
	check(depot.roofs[0].collision_layer==0 and depot.roofs[1].collision_layer==1, "independent structure collapse")
	var shards = preload("res://vendor/fracture.gd").new(800).fractureDelaunayRectangle(Vector2(3.,3.6),15,0.)
	var total = 0.
	for s in shards:
		total+=s.area
	check(shards.size()>25 and absf(total-10.8)<.01, "fragment area conservation")
	var cache = preload("res://vendor/snapshots.gd").new()
	cache.push(1.,[Vector3.ZERO,Vector3.ZERO,3.1,0.])
	cache.push(1.05,[Vector3.RIGHT,Vector3.RIGHT,-3.1,.4])
	cache.push(.95,[Vector3.LEFT,Vector3.LEFT,0.,0.])
	cache.current_client_time=1.125
	cache.advance(g.bodies[1],0.)
	check(absf(g.bodies[1].position.x-.5)<.01 and absf(g.bodies[1].rotation.y)>3., "remote position, yaw and late packet")
	g.exit_run()
	g.tour()
	await physics_frame
	check(g.yard==null and g.get_node("Campus/Collision").collision_layer==1, "campus restored")
	g.exit_run()
	g.practice()
	check(g.yard.broken.is_empty(), "full restoration")
	g.exit_run()
	g.cycle_map()
	g.practice()
	var a = g.bodies[0]
	var b = g.bodies[1]
	a.position = Vector3(0,0,0)
	a.facing = 0.
	b.position = Vector3(0,0,-4)
	g.rules.attempt(a)
	check(b.health==100 and a.rounds==30 and not g.yard,"no ranged play on campus")
	b.position = Vector3(0,0,-1.35)
	g.rules.attempt(a)
	check(b.down>0. and a.rounds==30,"campus contact tag")
	g.leave()
	if passed:print("Depot checks passed")
	quit(0 if passed else 1)
