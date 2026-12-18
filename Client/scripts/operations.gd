extends "res://scripts/flags.gd"
## Shared six-a-side rules. All game decisions run on the listen server.
const CLASSES = ["突击", "医疗", "支援", "侦察"]
const KITS = ["急救绷带", "医疗箱", "弹药箱", "观察镜"]
var NODES = [Vector3(-5., 0., -20.), Vector3(0., 0., -49.), Vector3(0., 0., -78.)]
var LABELS = ["南货场", "中转站", "北站台"]
const LETTERS = "ABC"
const RADIUS = 8.5
const LENGTH = 420.
const TICKETS = 155
const DOWN = 9.
const MAX_STAGE = 3
const AUTO = 0
const BASE_ONLY = 1
const SQUAD = 5
var assault := false
var stage := 0
var overtime := false
var owners := [-1, -1, -1]
var meter := [0., 0., 0.]
var counts := [[0, 0], [0, 0], [0, 0]]
var units := []
var orders := [-1, -1, -1, -1]
var expires := [0., 0., 0., 0.]
var income := 0.
var unlock := 0.
var winner := -1
var update_time := 0.
var caches := {}
var result_reason := ""


const CAMPUS_STARTS = [
	[Vector3(-2, 0, 24), Vector3(-5, 0, -23)],
	[Vector3(12, 0, -28), Vector3(41, 0, -64)],
	[Vector3(-21, 0, -86), Vector3(-29, 0, -132)]
]


func init(game):
	if not game.yard:
		NODES = [Vector3(-6, 0, 0), Vector3(24, 0, -53), Vector3(-22.3, 0, -109)]
		LABELS = ["环形跑道", "中央广场", "三联球场"]
	assault = game.operation == 2
	score = [50, 0] if assault else [TICKETS, TICKETS]
	if assault:
		meter = [-1., -1., -1.]
		owners = [1, 1, 1]
	for s in game.bodies.size():
		var role = [0, 1, 2, 3, 1, 0][s >> 1]
		if not game.is_bot(s):
			role = game.people[game.human_slots[s]].get("role", 0)
		units.append(
			{
				"role": role,
				"pending": role,
				"spawn": AUTO,
				"points": 0,
				"deaths": 0,
				"assists": 0,
				"revives": 0,
				"supplies": 0,
				"helping": false,
				"patient": -1,
				"hold": 0.,
				"kit": 0.,
				"spotted": 0.,
				"spotter": -1,
				"last_mark": -100.,
				"request": 0,
				"request_until": -100.,
				"respond": -1,
				"damage": {},
				"resupplied": -100.,
				"treated": -100.,
				"bot_goal": 0,
				"rescue": -1,
				"withdrew": false
			}
		)
	super.init(game)
	if game.is_host():
		assign()


func squad(s):
	return (s / 6) * 2 + s % 2


func same_squad(a, b):
	return squad(a) == squad(b)


func sector_for(s):
	return mini(stage, 2) if assault else (s % 2) * 2


func field_yaw(s):
	var direction = NODES[sector_for(s)] - field_start(s)
	return atan2(-direction.x, -direction.z)


func field_start(s):
	var side = s % 2
	var sector = sector_for(s)
	var centres = CAMPUS_STARTS if not g.yard else [
		[Vector3(-6, 0, 4), Vector3(4, 0, -39)],
		[Vector3(-8, 0, -29), Vector3(1, 0, -69)],
		[Vector3(-5, 0, -57), Vector3(1, 0, -102)]
	]
	var centre = centres[sector][side]
	var slot = s >> 1
	return (
		centre
		+ Vector3(float(slot % 3 - 1) * 3., .01, (1. if side == 0 else -1.) * (slot / 3) * 3.2)
	)


func active(j):
	return not assault or j == stage


func points_held(side):
	return owners.count(side)


func counter(t):
	return str(stage) + "/3" if assault and t == 1 else str(score[t])


func knock_time():
	return DOWN


func credited(a, b):
	var u = units[b.slot]
	u.damage[a.slot] = g.elapsed
	u.hold = 0.
	if b.health > 0.:
		return
	var killer = units[a.slot]
	killer.points += 100
	for j in 3:
		if active(j) and b.position.distance_to(NODES[j]) < RADIUS:
			killer.points += 50
			break
	if u.spotted > 0. and u.spotter >= 0:
		u.damage[u.spotter] = g.elapsed
	for s in u.damage:
		if s != a.slot and g.elapsed - u.damage[s] <= 7.:
			units[s].points += 50
			units[s].assists += 1
	u.damage.clear()
	u.spotted = 0.
	u.patient = -1
	u.withdrew = false
	b.reloading = 0.
	g.dispatch(a.slot, g.player_name(a.slot) + "   ›   " + g.player_name(b.slot))


func withdraw(s):
	units[s].withdrew = true
	units[s].damage.clear()
	units[s].spotted = 0.
	g.bodies[s].reloading = 0.


func command(s, action, value):
	if finished or s < 0 or s >= units.size():
		return
	var a = g.bodies[s]
	var u = units[s]
	if action == "role" and value >= 0 and value < 4:
		u.pending = value
		if g.elapsed < 0.:
			u.role = value
			if g.yard:
				a.deploy_gear(value)
		if g.human_slots.has(s):
			g.people[g.human_slots[s]].role = value
		return
	if g.elapsed < 0.:
		return
	if a.down > 0.:
		if action == "spawn" and abs(value) == 1:
			u.spawn = posmod(u.spawn + value, 6)
		elif action == "skip" and a.down <= DOWN - 2. and a.down > .4:
			a.down = .4
			u.withdrew = true
		return
	if action == "help":
		if g.elapsed >= u.request_until - 4. and (a.health < 100. or a.reserve < a.Gear.POOL[a.weapon]):
			u.request = 1 if a.health < 100. else 2
			u.request_until = g.elapsed + 12.
			g.dispatch(s, g.player_name(s) + ("   需要医疗" if u.request == 1 else "   需要弹药"), a.side)
			assign()
	elif action == "kit":
		use_kit(a)
	elif action in ["point", "mark"] and g.elapsed - u.last_mark >= .85:
		u.last_mark = g.elapsed
		if action == "mark":
			if spot(a, false) > 0:
				return
			value = pointed(a)
		if value < 0 or value > 2 or not active(value):
			return
		var team = squad(s)
		orders[team] = value
		expires[team] = g.elapsed + 26.
		g.dispatch(s, g.player_name(s) + "   集合  " + LETTERS[value] + "  " + LABELS[value], a.side)
		assign()


func pointed(a):
	if assault:
		return stage
	var look = -Basis(Vector3.UP, a.facing).z
	var best = -2.
	var which = 0
	for j in 3:
		var align = look.dot((NODES[j] - a.position).normalized())
		if align > best:
			best = align
			which = j
	return which


func spot(a, wide):
	var dir = -Basis.from_euler(Vector3(a.tilt, a.facing, 0), EULER_ORDER_YXZ).z
	var origin = a.position + Vector3.UP * 1.63
	var n = 0
	for b in g.bodies.values():
		if b.side == a.side or b.down > 0.:
			continue
		var end = b.position + Vector3.UP * 1.24
		if origin.distance_to(end) > (80. if wide else 51.):
			continue
		if dir.dot((end - origin).normalized()) < (.79 if wide else .985) or not clear(origin, end):
			continue
		var u = units[b.slot]
		u.spotted = maxf(u.spotted, 9. if wide else 4.)
		u.spotter = a.slot
		n += 1
	if n > 0 and not g.is_bot(a.slot):
		g.dispatch(a.slot, "标记目标  × " + str(n), a.side)
	return n


func use_kit(a):
	var u = units[a.slot]
	if u.kit > 0. or a.down > 0.:
		return
	match u.role:
		0:
			if a.health >= 100.:
				return
			a.health = minf(100., a.health + 38.)
			u.kit = 25.
		1, 2:
			if not a.feet_down:
				return
			caches[a.slot] = {"pos": a.position, "role": u.role, "expires": g.elapsed + 19.}
			u.kit = 27.
			if not g.is_bot(a.slot):
				g.dispatch(a.slot, g.player_name(a.slot) + "   放置" + KITS[u.role], a.side)
		3:
			spot(a, true)
			u.kit = 16.


func supply():
	for s in caches.keys():
		var cache = caches[s]
		if cache.expires <= g.elapsed:
			caches.erase(s)
			continue
		for a in g.bodies.values():
			if a.side != s % 2 or a.down > 0. or a.position.distance_to(cache.pos) > 5.2:
				continue
			var u = units[a.slot]
			if not clear(a.position + Vector3.UP, cache.pos + Vector3.UP * .3):
				continue
			if cache.role == 1 and a.health < 100.:
				a.health = minf(100., a.health + 4.)
			elif cache.role == 2 and a.reserve < a.Gear.POOL[a.weapon] and g.elapsed - u.resupplied > 2.:
				a.reserve = mini(a.reserve + a.CAPACITY, a.Gear.POOL[a.weapon])
			else:
				continue
			var record = "resupplied" if cache.role == 2 else "treated"
			if g.elapsed - u[record] > 2.:
				u[record] = g.elapsed
				if s != a.slot:
					units[s].points += 15
					units[s].supplies += 1


func patient_for(a, reach = 3.15):
	var best = -1
	for b in g.bodies.values():
		if b.side != a.side or b.down <= 0. or b.slot == a.slot or units[b.slot].withdrew:
			continue
		var dist = a.position.distance_to(b.position)
		if dist < reach and clear(a.position + Vector3.UP, b.position + Vector3.UP * .45):
			best = b.slot
			reach = dist
	return best


func help_team(a, dt):
	var u = units[a.slot]
	var patient = (
		patient_for(a)
		if a.down <= 0. and u.helping and not a.pressing and a.reloading <= 0.
		else -1
	)
	if patient != u.patient or patient == -1:
		u.patient = patient
		u.hold = 0.
	if patient < 0:
		return
	u.hold += dt / (1.65 if u.role == 1 else 3.2)
	if u.hold < 1.:
		return
	var b = g.bodies[patient]
	b.health = 86. if u.role == 1 else 55.
	b.since_hit = 0.
	b.down = 0.
	b.protect = 1.
	b.velocity = Vector3.ZERO
	b.active_input = Vector3.ZERO
	b.pressing = false
	bots.reset(patient)
	u.revives += 1
	u.points += 120
	u.patient = -1
	u.hold = 0.
	g.dispatch(a.slot, g.player_name(a.slot) + "  救起  " + g.player_name(patient), a.side)


func safe(pos, side):
	for b in g.bodies.values():
		if b.down <= 0. and b.side != side and pos.distance_squared_to(b.position) < 12. * 12.:
			return false
	return true


func anchor(s, choice):
	var side = s % 2
	if choice == SQUAD:
		var forward = null
		for b in g.bodies.values():
			if (
				b.slot == s
				or not same_squad(b.slot, s)
				or b.down > 0.
				or b.since_hit < 4.
				or b.protect > 0.
				or not b.feet_down
			):
				continue
			if (
				safe(b.position, side)
				and (
					forward == null
					or b.position.distance_to(BASE[side]) > forward.distance_to(BASE[side])
				)
			):
				forward = b.position
		return forward
	if choice >= 2 and choice <= 4:
		var j = choice - 2
		if owners[j] == side and counts[j][1 - side] == 0 and safe(NODES[j], side):
			return NODES[j]
	return null


func spawn_text(s):
	var choice = units[s].spawn
	var caption = ["自动部署", "后方基地", "A  " + LABELS[0], "B  " + LABELS[1], "C  " + LABELS[2], "随小队"][choice]
	if choice > BASE_ONLY and anchor(s, choice) == null:
		caption += "  ·  不可用"
	return caption


func deployment(s):
	var choice = units[s].spawn
	var origin = anchor(s, choice)
	if choice == AUTO:
		origin = anchor(s, SQUAD)
		if origin == null:
			for j in [4, 3, 2] if s % 2 == 0 else [2, 3, 4]:
				origin = anchor(s, j)
				if origin != null:
					break
	if origin != null:
		# Resolve the final placement against current, destructible geometry.
		for i in 8:
			var p = origin + Vector3.RIGHT.rotated(Vector3.UP, (i + s) * PI * .25) * 2.35
			var cell = Vector2i(roundi(p.x), roundi(p.z))
			if not bots.grid.is_in_boundsv(cell) or bots.grid.is_point_solid(cell):
				continue
			var candidate = Vector3(cell.x, .01, cell.y)
			if safe(candidate, s % 2) and clear(origin + Vector3.UP, candidate + Vector3.UP):
				return candidate
	return field_start(s)


func reset_player(s):
	var u = units[s]
	if g.bodies[s].health <= 0.:
		u.deaths += 1
		if not assault or s % 2 == 0:
			score[s % 2] = maxi(0, score[s % 2] - 1)
	u.role = u.pending
	u.hold = 0.
	u.patient = -1
	u.helping = false
	u.withdrew = false
	u.request = 0
	u.respond = -1
	u.spotted = 0.
	u.damage.clear()
	u.rescue = -1
	super.reset_player(s)


func conclude(side, reason):
	if finished:
		return
	finished = true
	winner = side
	result_reason = reason
	summary = "平局" if side < 0 else TEAM[side] + "获胜"
	until_exit = 12.
	for s in units.size():
		units[s].points += 200 if s % 2 == side else 60
	g.report(summary + "   ·   " + reason)


func capture(j, dt):
	if finished or not active(j) or g.elapsed < unlock:
		return
	var inside = []
	var strength = [0, 0]
	for a in g.bodies.values():
		if a.down > 0. or a.position.distance_squared_to(NODES[j]) > RADIUS * RADIUS:
			continue
		inside.append(a)
		strength[a.side] += 1
	counts[j] = strength
	var diff = strength[0] - strength[1]
	if diff == 0:
		if inside.is_empty():
			var goal = [1., -1., 0.][owners[j] if owners[j] >= 0 else 2]
			meter[j] = move_toward(meter[j], goal, dt * .065)
		return
	var side = 0 if diff > 0 else 1
	var old = owners[j]
	var direction = 1. if side == 0 else -1.
	var rate = (1. + .20 * mini(3, abs(diff) - 1)) / (16. if assault else 8.)
	if assault:
		rate *= 1.32 if side == 0 else .81
	meter[j] = move_toward(meter[j], direction, dt * rate)
	if old == 1 - side and direction * meter[j] >= 0.:
		owners[j] = -1
		g.report(LETTERS[j] + "   " + LABELS[j] + "    已中立")
	if old == side or meter[j] != direction:
		return
	owners[j] = side
	for a in inside:
		if a.side == side:
			a.captures += 1
			units[a.slot].points += 250 if orders[squad(a.slot)] == j else 200
	g.report(TEAM[side] + "   控制  " + LETTERS[j] + "   " + LABELS[j])
	if assault and side == 0:
		stage += 1
		score[1] = stage
		orders.fill(-1)
		if stage == MAX_STAGE:
			conclude(0, "全部区域已突破")
			return
		if overtime:
			conclude(1, "进攻时间耗尽")
			return
		unlock = g.elapsed + 10.
		score[0] += 12
		g.report("占领成功   增援 +12    下一目标  " + LETTERS[stage])
	assign()


func advance(dt):
	if finished:
		until_exit -= dt
		return
	for i in 4:
		if g.elapsed >= expires[i]:
			orders[i] = -1
	update_time -= dt
	if update_time <= 0.:
		update_time = .25
		assign()
		supply()
	for a in g.bodies.values():
		var u = units[a.slot]
		u.spotted = maxf(0., u.spotted - dt)
		u.kit = maxf(0., u.kit - dt)
		help_team(a, dt)
	actors(dt)
	if assault:
		if g.elapsed >= unlock:
			capture(stage, dt)
		if finished:
			return
		if g.elapsed >= LENGTH or score[0] <= 0:
			overtime = stage == 2 and counts[stage][0] > 0 and meter[stage] > -1.
			if not overtime:
				conclude(1, "防线守住")
		return
	for j in 3:
		capture(j, dt)
	income += dt
	if income >= 3.:
		income -= 3.
		var lead = points_held(0) - points_held(1)
		if lead != 0:
			var losing = 1 if lead > 0 else 0
			score[losing] = maxi(0, score[losing] - abs(lead))
	if g.elapsed >= LENGTH or mini(score[0], score[1]) == 0:
		var result = -1 if score[0] == score[1] else (0 if score[0] > score[1] else 1)
		conclude(result, "兵力耗尽" if mini(score[0], score[1]) == 0 else "时间结束")


func requests():
	# Ask a single available bot per caller, so the rest can stay on the objective.
	for u in units:
		u.respond = -1
	for a in g.bodies.values():
		var u = units[a.slot]
		if not u.request:
			continue
		if (
			a.down > 0.
			or g.elapsed >= u.request_until
			or (u.request == 1 and a.health >= 100.)
			or (u.request == 2 and a.reserve >= a.Gear.POOL[a.weapon])
		):
			u.request = 0
			continue
		var best = -1
		var radius = 36.
		for b in g.bodies.values():
			var v = units[b.slot]
			if (
				b.side != a.side
				or not g.is_bot(b.slot)
				or b.down > 0.
				or v.role != u.request
				or v.kit > 0.
				or v.respond >= 0
			):
				continue
			var dist = a.position.distance_to(b.position)
			if dist < radius:
				best = b.slot
				radius = dist
		if best >= 0:
			units[best].respond = a.slot


func assign():
	requests()
	# Assign lanes per fireteam. Keep a defender on contested ground while the other squad pushes.
	for a in g.bodies.values():
		if not g.is_bot(a.slot) or a.down > 0.:
			continue
		var u = units[a.slot]
		var team = squad(a.slot)
		var side = a.side
		u.rescue = patient_for(a, 15. if u.role == 1 else 4.5)
		if assault:
			u.bot_goal = mini(stage, 2)
		elif orders[team] >= 0:
			u.bot_goal = orders[team]
		else:
			var lane = side * 2 if team >= 2 else 1
			if owners[lane] == side and counts[lane][1 - side] == 0 and (a.slot >> 1) != 4:
				lane = 1 if owners[1] != side else (1 - side) * 2
			if owners[side * 2] == side and counts[side * 2][1 - side] > 0 and team >= 2:
				lane = side * 2
			u.bot_goal = lane


func bot_goal(a):
	var u = units[a.slot]
	if u.rescue >= 0 and g.bodies[u.rescue].down > 0.:
		return g.bodies[u.rescue].position
	if u.respond >= 0:
		return g.bodies[u.respond].position
	var angle = float(a.slot >> 1) * 2.4 + PI * a.side + floor(g.elapsed / 13.) * .81
	return NODES[u.bot_goal] + Vector3(cos(angle), 0., sin(angle)) * (3.1 + (a.slot % 3) * 1.35)


func bot_action(a, plan):
	var u = units[a.slot]
	u.helping = (
		u.rescue >= 0
		and g.bodies[u.rescue].down > 0.
		and a.position.distance_to(g.bodies[u.rescue].position) < 3.1
	)
	if u.helping:
		a.pressing = false
		a.active_input = Vector3.ZERO
		return
	if u.respond >= 0 and u.kit <= 0.:
		var mate = g.bodies[u.respond]
		if (
			mate.down <= 0.
			and mate.position.distance_to(a.position) < 3.5
			and clear(a.position + Vector3.UP, mate.position + Vector3.UP)
		):
			use_kit(a)
	elif u.kit <= 0.:
		if (u.role == 0 and a.health < 55.) or (u.role == 3 and plan.seek >= 0):
			use_kit(a)
		elif u.role in [1, 2] and a.position.distance_to(NODES[u.bot_goal]) < 9.:
			use_kit(a)
	if a.rounds < mini(8, a.CAPACITY) and plan.seek < 0:
		begin_reload(a)
	if g.yard and u.role == 0 and plan.stuck > 0 and g.tick % 30 == a.slot and g.elapsed >= 0.:
		g._try_burst(a.slot)


# One 32-byte actor record. Position precision stays below the prediction correction threshold.
func pack_actors(rows):
	var bytes = PackedByteArray()
	bytes.resize(rows.size() * 32)
	for i in rows.size():
		var q = rows[i]
		var offset = i * 32
		for k in 3:
			bytes.encode_s16(offset + 2 * k, roundi(q[0][k] * 100.))
			bytes.encode_s16(offset + 6 + 2 * k, roundi(q[1][k] * 100.))
		bytes.encode_s16(offset + 12, roundi(wrapf(q[2], -PI, PI) * 10000))
		bytes.encode_s16(offset + 14, roundi(q[3] * 10000))
		bytes[offset + 16] = int(q[4])
		bytes[offset + 17] = ceili(q[5])
		bytes.encode_u16(offset + 18, ceili(q[6] * 100.))
		bytes[offset + 20] = ceili(q[7] * 100.)
		bytes.encode_u16(offset + 21, q[8])
		bytes[offset + 23] = q[9]
		bytes[offset + 24] = ceili(q[10] * 100.)
		bytes[offset + 25] = q[11]
		bytes[offset + 26] = q[12]
		bytes.encode_u16(offset + 27, ceili(q[13] * 100.))
		if q.size() > 14:
			bytes[offset + 29] = q[14]
			bytes[offset + 30] = q[15]
			bytes[offset + 31] = q[16]
	return bytes


func unpack_actors(bytes):
	var rows = []
	for i in units.size():
		var offset = i * 32
		var p = Vector3.ZERO
		var v = Vector3.ZERO
		for k in 3:
			p[k] = bytes.decode_s16(offset + 2 * k) * .01
			v[k] = bytes.decode_s16(offset + 6 + 2 * k) * .01
		rows.append(
			[
				p,
				v,
				bytes.decode_s16(offset + 12) * .0001,
				bytes.decode_s16(offset + 14) * .0001,
				bytes[offset + 16] != 0,
				bytes[offset + 17],
				bytes.decode_u16(offset + 18) * .01,
				bytes[offset + 20] * .01,
				bytes.decode_u16(offset + 21),
				bytes[offset + 23],
				bytes[offset + 24] * .01,
				bytes[offset + 25],
				bytes[offset + 26],
				bytes.decode_u16(offset + 27) * .01, bytes[offset+29], bytes[offset+30], bytes[offset+31]
			]
		)
	return rows


func contents():
	var data = PackedByteArray()
	for j in 3:
		data.append_array(
			PackedByteArray(
				[owners[j] + 1, roundi(100. + 100. * meter[j]), counts[j][0], counts[j][1]]
			)
		)
	for j in 4:
		data.append(orders[j] + 1)
		data.append(clampi(ceili(expires[j] - g.elapsed), 0, 26))
	for u in units:
		data.append_array(
			PackedByteArray(
				[
					u.role,
					u.pending,
					u.spawn,
					u.deaths,
					u.assists,
					u.revives,
					u.supplies,
					u.patient + 1,
					roundi(u.hold * 200.),
					ceili(u.kit),
					ceili(u.spotted * 10.),
					int(u.withdrew)
				]
			)
		)
		data.append(u.points & 255)
		data.append((u.points >> 8) & 255)
		data.append(u.request)
	for s in caches:
		var cache = caches[s]
		var i = data.size()
		data.resize(i + 7)
		data[i] = s
		data[i + 1] = cache.role
		data.encode_s16(i + 2, roundi(cache.pos.x * 100.))
		data.encode_s16(i + 4, roundi(cache.pos.z * 100.))
		data[i + 6] = maxi(0, ceili(cache.expires - g.elapsed))
	return [
		score, stage, overtime, finished, summary, until_exit, result_reason, winner, data, unlock
	]


func receive(v):
	score = v[0]
	stage = v[1]
	overtime = v[2]
	finished = v[3]
	summary = v[4]
	until_exit = v[5]
	result_reason = v[6]
	winner = v[7]
	var data = v[8]
	unlock = v[9]
	for j in 3:
		owners[j] = data[4 * j] - 1
		meter[j] = data[4 * j + 1] * .01 - 1.
		counts[j] = [data[4 * j + 2], data[4 * j + 3]]
	for j in 4:
		orders[j] = data[12 + 2 * j] - 1
		expires[j] = g.elapsed + data[13 + 2 * j]
	var i = 20
	for u in units:
		u.role = data[i]
		u.pending = data[i + 1]
		u.spawn = data[i + 2]
		u.deaths = data[i + 3]
		u.assists = data[i + 4]
		u.revives = data[i + 5]
		u.supplies = data[i + 6]
		u.patient = data[i + 7] - 1
		u.hold = data[i + 8] * .005
		u.kit = data[i + 9]
		u.spotted = data[i + 10] * .1
		u.withdrew = data[i + 11] != 0
		u.points = data.decode_u16(i + 12)
		u.request = data[i + 14]
		i += 15
	caches.clear()
	while i + 7 <= data.size():
		caches[data[i]] = {
			"pos": Vector3(data.decode_s16(i + 2) * .01, 0., data.decode_s16(i + 4) * .01),
			"role": data[i + 1],
			"expires": g.elapsed + data[i + 6]
		}
		i += 7
