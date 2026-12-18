extends RefCounted
## Build a 2D navigation grid from collision shapes in world space, once per round.
var grid = AStarGrid2D.new()
var plans = []
var g
var rng = RandomNumberGenerator.new()


func setup(game):
	g = game
	plans.clear()
	grid.clear()
	grid.region = Rect2i(-64, -154, 116, 221)
	grid.cell_size = Vector2.ONE
	grid.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	grid.default_compute_heuristic = AStarGrid2D.HEURISTIC_OCTILE
	grid.default_estimate_heuristic = AStarGrid2D.HEURISTIC_OCTILE
	grid.update()
	var zone = g.yard if g.yard else g.get_node("Campus")
	for ob in zone.find_children("*", "CollisionShape3D", true, false):
		if ob.get_parent().collision_layer == 0:
			continue
		var size = ob.shape.size
		if ob.global_position.y + size.y * .5 < .08 or ob.global_position.y - size.y * .5 > 1.78:
			continue
		var c = Vector2(ob.global_position.x, ob.global_position.z)
		var half = Vector2(size.x, size.z) * .5 + Vector2.ONE * .78
		var ang = ob.global_rotation.y
		var radius = half.length()
		var lo = Vector2i((c - Vector2.ONE * radius).floor())
		var hi = Vector2i((c + Vector2.ONE * radius).ceil())
		for j in range(maxi(-154, lo.y), mini(66, hi.y) + 1):
			for i in range(maxi(-64, lo.x), mini(51, hi.x) + 1):
				var delta = (Vector2(i, j) - c).rotated(ang).abs()
				if delta.x < half.x and delta.y < half.y:
					grid.set_point_solid(Vector2i(i, j))
	for i in g.bodies.size():
		plans.append({})
		reset(i)


func reset(i):
	plans[i] = {
		"route": PackedVector2Array(),
		"until": 0.,
		"seek": -1,
		"check": 0.,
		"last": Vector3.ZERO,
		"stuck": 0.,
		"phase": rng.randf_range(-2.8, 2.8),
		"accuracy": .06
	}


func cell(p):
	var c = Vector2i(roundi(p.x), roundi(p.z))
	for r in range(7):
		for x in range(-r, r + 1):
			for y in range(-r, r + 1):
				var n = c + Vector2i(x, y)
				if grid.is_in_boundsv(n) and not grid.is_point_solid(n):
					return n
	return c


func plan(from, to):
	return grid.get_point_path(cell(from), cell(to), true)


func goal(a):
	if g.battle:
		return g.rules.bot_goal(a)
	var f = g.rules
	var s = a.side
	var t = 1 - s
	var role = a.slot >> 1
	var origin = f.BASE[s]
	if f.carrying(a.slot):
		return origin
	# When both flags are out, avoid leaving both carriers indefinitely waiting with escorts.
	if not f.home(s) and f.holders[t] >= 0 and f.flags[t].distance_to(origin) < 13.:
		return f.flags[s]
	if (
		not f.home(s)
		and (role == 2 or f.dropped[s] > 0. or a.position.distance_to(f.flags[s]) < 47.)
	):
		return f.flags[s]
	if f.holders[t] >= 0:
		return f.flags[t].lerp(origin, .1) + Vector3(-3 if role == 1 else 3, 0, 2)
	if role == 2 and f.home(s):
		var p = origin.lerp(f.BASE[t], .18)
		return p + Vector3(9. * sin(g.elapsed * .25), 0, 5. * cos(g.elapsed * .19))
	# One player winds through an intermediate part of the playable court to avoid stacking.
	if role == 1 and f.home(t) and a.position.distance_to(origin) < 46.:
		return origin.lerp(f.BASE[t], .50) + Vector3(36., 0, 0)
	return f.flags[t]


func think(a, dt):
	var p = plans[a.slot]
	var r = g.rules
	p.check -= dt
	p.until -= dt
	var here = a.position
	var dest = goal(a)
	if p.until <= 0:
		p.until = .53 + rng.randf() * .34
		if here.distance_to(p.last) < .55 and here.distance_to(dest) > 3.:
			p.stuck += 1
			a.trigger_jump = true
		else:
			p.stuck = 0
		p.last = here
		# A soft cost for cells in a teammate's path encourages alternate approaches.
		var occupied: Array[Vector2i] = []
		if (a.slot >> 1) == 1 and not r.carrying(a.slot):
			for v in plans[a.side].route:
				var cell_id = Vector2i(v)
				grid.set_point_weight_scale(cell_id, 3.1)
				occupied.append(cell_id)
		p.route = plan(here, dest)
		for n in occupied:
			grid.set_point_weight_scale(n, 1.0)
		if p.stuck > 1:
			p.stuck = 0
			p.route = plan(
				here, here + Vector3(rng.randf_range(-4., 4.), 0, rng.randf_range(-4., 4.))
			)
	var pt = Vector2(here.x, here.z)
	var delta = Vector2(dest.x, dest.z) - pt
	while p.route.size() > 0 and p.route[0].distance_to(pt) < .86:
		p.route.remove_at(0)
	if p.route.size() > 0:
		delta = p.route[0] - pt
	var direction = Vector3(delta.x, 0, delta.y).normalized()
	var push = Vector3.ZERO
	for b in g.bodies.values():
		if b.slot == a.slot or b.side != a.side or b.down > 0:
			continue
		var away = here - b.position
		away.y = 0
		if away.length() < 2.6:
			push += away.normalized() * (2.6 - away.length()) * .41
	if here.distance_to(dest) < 1.65:
		direction = Vector3.ZERO
	else:
		direction = (direction + push).limit_length()
	a.active_input = direction
	a.active_input.y = 1. if here.distance_to(dest) > 6 else 0.
	if p.check <= 0:
		p.check = .18 + rng.randf() * .13
		var best = 34.
		var chosen = -1
		for b in g.bodies.values():
			if b.down > 0 or b.protect > 0 or b.side == a.side:
				continue
			var dist = here.distance_to(b.position)
			if dist > (34. if g.equipped else 2.4):
				continue
			if r.carrying(b.slot):
				dist *= .32
			if dist < best and r.clear(here + Vector3.UP * 1.6, b.position + Vector3.UP * 1.22):
				best = dist
				chosen = b.slot
		if p.seek != chosen:
			a.cooldown = maxf(a.cooldown, .48)
		p.seek = chosen
		p.accuracy = rng.randfn(0, .041)
	var yaw = a.facing if direction.length() < .08 else atan2(-direction.x, -direction.z)
	var pitch = 0.
	a.pressing = false
	if p.seek >= 0:
		var opponent = g.bodies[p.seek]
		var offset = opponent.position - here + Vector3.DOWN * .46
		yaw = atan2(-offset.x, -offset.z) + p.accuracy
		pitch = asin(clampf(offset.normalized().y, -1, 1))
		a.pressing = (
			opponent.down <= 0
			and absf(angle_difference(a.facing, yaw)) < .07
			and absf(a.tilt - pitch) < .12
		)
	a.facing = lerp_angle(a.facing, yaw, minf(1., dt * 11))
	a.tilt = lerpf(a.tilt, pitch, minf(1., dt * 9))
	if g.battle:
		r.bot_action(a,p)
