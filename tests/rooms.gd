extends SceneTree
var passed = true
var g


func _initialize():
	run.call_deferred()


func check(ok,label):
	if not ok:
		print("FAIL ",label)
		passed=false


func run():
	g=load("res://Main.tscn").instantiate()
	root.add_child(g)
	current_scene=g
	g.tour()
	g.set_physics_process(false)
	var me=g.bodies[0]
	var outside=me.position
	for n in g.TourSpaces.NAMES.size():
		g.exhibit(n)
		for step in 12:
			await physics_frame
			me.simulate(Vector3.ZERO,false,1./60.,false)
		check(me.is_on_floor() and absf(me.position.y-22.)<.03,"floor "+str(n))
		check(g.interior.room==n and not g.equipped and not g.yard,"tour separation")
		if n!=15:
			me.position=Vector3(-.52,22.02,-4.14)
			for k in 32:
				await physics_frame
				me.simulate(Vector3.LEFT,false,1./60.,false)
			check(me.position.x< -2.28 and absf(me.position.y-22.)<.03,"door "+str(n))
	g.close_exhibit()
	check(me.position.is_equal_approx(outside),"return")
	g.leave()
	g.industrial=true
	g.operation=1
	g.practice()
	g.set_physics_process(false)
	var a=g.bodies[g.mine]
	g.exhibit(4)
	check(not g.interior,"isolated exhibits")
	for role in [0,1,2,3]:
		g.elapsed=-.5
		g.rules.command(g.mine,"role",role)
		check(a.weapon==a.Gear.ROLE[role],"class")
		g.elapsed=2.
		var left=a.rounds-1
		g.rules.attempt(a)
		check(a.rounds==left,"shot")
		a.cooldown=0.
		g.request_reload()
		g.request_swap()
		check(a.weapon==3 and a.rounds==15 and a.reloading==0.,"cancel")
		a.change=0.
		a.cooldown=0.
		a.rounds=9
		g.request_swap()
		check(a.rounds==left and a.stowed==9,"storage")
		g.rules.reset_player(g.mine)
		check(a.grenades==2 and a.rounds==a.CAPACITY,"restore")
	g.leave()
	if passed:print("Rooms passed")
	quit(0 if passed else 1)
