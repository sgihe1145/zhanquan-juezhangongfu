extends RefCounted
## Only the host advances contest rules. Clients consume a compact snapshot.
const BASE = [Vector3(13, 0, 7), Vector3(-23, 0, -104)]
const TEAM = ["蓝队", "橙队"]
const LIMIT = 3
const RANGE = 38.
var g
var flags = BASE.duplicate()
var holders = [-1, -1]
var dropped = [0., 0.]
var score = [0, 0]
var finished = false
var until_exit = 0.
var summary = ""
var bots


func init(game):
	g = game
	if g.is_host():
		bots = preload("res://scripts/bots.gd").new()
		bots.setup(game)


func contents():
	return [flags, holders, dropped, score, finished, summary, until_exit]


func receive(v):
	flags = v[0]
	holders = v[1]
	dropped = v[2]
	score = v[3]
	finished = v[4]
	summary = v[5]
	until_exit = v[6]


func home(t):
	return holders[t] < 0 and dropped[t] <= 0


func carrying(slot):
	return slot in holders


func put_back(t):
	flags[t] = BASE[t]
	holders[t] = -1
	dropped[t] = 0.


func lose(s):
	if not carrying(s):
		return
	var t = holders.find(s)
	var p = g.bodies[s].position
	flags[t] = Vector3(p.x, 0, p.z)
	holders[t] = -1
	dropped[t] = 12.
	g.report(TEAM[t] + "旗已掉落")


func reset_player(s):
	var a = g.bodies[s]
	lose(s)
	a.position = deployment(s)
	a.target_pos = a.position
	a.velocity = Vector3.ZERO
	a.active_input = Vector3.ZERO
	a.health = 100.
	a.rounds = a.CAPACITY
	a.reserve = 120
	if g.yard:
		a.deploy_gear(units_role(s))
	a.reloading = 0.
	a.down = 0.
	a.protect = 2.
	a.since_hit = 0.
	a.pressing = false
	a.facing = g.start_yaw(s)
	a.tilt = 0.
	bots.reset(s)
	g.snap(s, a.position)


func units_role(s):
	return g.rules.units[s].role if g.battle else 0


func deployment(s):
	return g.start_point(s)


func finish():
	if finished:
		return
	finished = true
	summary = "平局" if score[0] == score[1] else TEAM[0 if score[0] > score[1] else 1] + "获胜"
	until_exit = 6.
	g.report(summary + "    %d   –   %d" % [score[0], score[1]])


func interact():
	for t in 2:
		if holders[t] >= 0:
			flags[t] = g.bodies[holders[t]].position
		elif dropped[t] > 0:
			for a in g.bodies.values():
				if a.side == t and a.down <= 0 and a.position.distance_to(flags[t]) < 2.2:
					put_back(t)
					g.report(TEAM[t] + "已追回队旗")
					break
		if holders[t] < 0:
			for a in g.bodies.values():
				if a.side == t or a.down > 0 or a.position.distance_to(flags[t]) > 2.12:
					continue
				holders[t] = a.slot
				a.protect = 0
				dropped[t] = 0.
				g.report(g.player_name(a.slot) + "  取得" + TEAM[t] + "旗")
				break
	for t in 2:
		if holders[t] < 0:
			continue
		var a = g.bodies[holders[t]]
		var side = a.side
		if home(side) and a.position.distance_to(BASE[side]) <= 2.8:
			a.captures += 1
			score[side] += 1
			put_back(t)
			g.report(TEAM[side] + "夺旗成功    %d   –   %d" % [score[0], score[1]])
			if score[side] >= LIMIT:
				finish()


func advance(dt):
	if finished:
		until_exit -= dt
		return
	if g.elapsed >= g.DURATION:
		finish()
		return
	for t in 2:
		if dropped[t] > 0:
			dropped[t] -= dt
			if dropped[t] <= 0:
				put_back(t)
				g.report(TEAM[t] + "旗自动归位")
	actors(dt)
	interact()


func actors(dt):
	for a in g.bodies.values():
		if a.down > 0:
			a.down -= dt
			if a.down <= 0:
				reset_player(a.slot)
			continue
		a.cooldown = maxf(a.cooldown - dt, 0.)
		a.since_hit += dt
		if g.yard:
			a.change = maxf(0.,a.change-dt)
			a.toss = maxf(0.,a.toss-dt)
			a.heat = maxf(0.,a.heat-dt*2.2)
			if not a.pressing:
				a.trigger_held = false
		a.protect = maxf(a.protect - dt, 0.)
		if a.reloading>0.:
			a.reloading = maxf(0.,a.reloading-dt)
			if a.reloading<=0.:
				var qty = mini(a.CAPACITY-a.rounds,a.reserve)
				a.rounds += qty
				a.reserve -= qty
		if a.since_hit > 5.:
			a.health = minf(100, a.health + dt * 16)
		if g.is_bot(a.slot):
			bots.think(a, dt)
	for a in g.bodies.values():
		if a.down <= 0 and a.pressing and a.cooldown <= 0:
			attempt(a)


func clear(p, q):
	return (
		g
		. get_world_3d()
		. direct_space_state
		. intersect_ray(PhysicsRayQueryParameters3D.create(p, q, 1))
		. is_empty()
	)


func begin_reload(a):
	if not g.equipped or finished or g.elapsed<0. or a.down>0. or a.reloading>0.:
		return
	if a.rounds<a.CAPACITY and a.reserve>0 and a.change<=0. and a.toss<=0.:
		a.reloading = a.RELOAD_TIME


func credited(_source,_target):
	pass


func knock_time():
	return 4.


func attempt(a):
	if a.reloading>0. or a.down>0. or a.change>0. or a.toss>0.:
		return
	if g.yard and a.weapon >= 2 and a.trigger_held and not g.is_bot(a.slot):
		return
	if g.equipped:
		if a.rounds<=0:
			begin_reload(a)
			return
		a.rounds -= 1
	var automated = g.is_bot(a.slot)
	a.cooldown = (.88 + randf() * .42) if automated else (.135 if g.equipped else .48)
	a.protect = 0.
	var dir = -Basis.from_euler(Vector3(a.tilt, a.facing, 0), EULER_ORDER_YXZ).z
	var source = a.position + Vector3.UP * 1.63
	var limit = RANGE if g.equipped else 1.85
	if g.yard:
		limit = a.Gear.LIMIT[a.weapon]
		a.trigger_held = true
		if not automated:
			a.cooldown = a.Gear.BEAT[a.weapon]
			var spread = (.003 + a.heat*.018 + .0016*a.velocity.length()) * (.18 if a.focus else 1.)
			dir = (dir + Vector3(randf_range(-spread,spread),randf_range(-spread,spread),randf_range(-spread,spread))).normalized()
			a.heat = minf(1., a.heat + .34)
		else:
			a.cooldown = maxf(a.cooldown,a.Gear.BEAT[a.weapon])
	var end = source + dir * limit
	var hit = g.get_world_3d().direct_space_state.intersect_ray(
		PhysicsRayQueryParameters3D.create(source, end, 1)
	)
	if hit:
		end = hit.position
	var range_left = end.distance_to(source)
	var target = null
	for other in g.bodies.values():
		if other.side == a.side or other.down > 0 or other.protect > 0:
			continue
		var center = other.position + Vector3.UP * 1.04
		var along = dir.dot(center - source)
		if along < 0 or along > range_left:
			continue
		var near = source + dir * along
		var point = other.position + Vector3.UP * clampf(near.y - other.position.y, .38, 1.57)
		if near.distance_to(point) > .43 + .012 * along or not clear(source, point):
			continue
		target = other
		end = point
		range_left = along
	if target:
		var amount = (34 if automated else 50) if g.equipped else 100
		if g.yard:
			amount = a.Gear.POWER[a.weapon] * (.72 if automated else 1.)
		apply_hit(a,target,amount)
	elif g.yard and hit and hit.collider.has_meta("fragile"):
		g.break_prop(hit.collider.get_meta("fragile"))
	if g.equipped and a.rounds==0:
		begin_reload(a)
	g.action_event(a.slot, source, end, target.slot if target else -1)


func apply_hit(a,target,amount):
	if target.down > 0 or target.protect > 0 or a.side == target.side:
		return
	target.health = maxf(0, target.health - amount)
	target.since_hit = 0
	credited(a,target)
	if target.health <= 0:
		a.tags += 1
		lose(target.slot)
		target.down = knock_time()
		target.velocity = Vector3.ZERO
		target.active_input = Vector3.ZERO
		target.pressing = false
