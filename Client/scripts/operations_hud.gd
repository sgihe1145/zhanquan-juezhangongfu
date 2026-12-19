extends "res://scripts/readout.gd"
## Tactical overlay. The overview and locator share one projection per map.
const SQUAD_COLOR = Color("9ce5a2")
const MUTED = Color("b3c6d0")
const FILL = Color("0a1924e8")
const RED = Color("ff9175")
const DEPOT = preload("res://scripts/yard.gd")
var r
var m
var u
var center
var team
var own
var mid
var clock_text
var awarded = 0
var latest = 0
var fade_at = -1.


func color_for(side):
	return SIDES[side] if side >= 0 else Color("d8dede")


func node_icon(p, j, rad, selected = false):
	var col = color_for(r.owners[j])
	if selected:
		draw_circle(p, rad + 5, AMBER, false, 2., true)
	draw_circle(p, rad, FILL)
	draw_circle(p, rad, col, false, 1.65, true)
	if r.active(j):
		var gain = SIDES[0] if r.meter[j] > 0 else SIDES[1]
		if absf(r.meter[j]) > .005:
			draw_arc(p, rad - 2, -PI * .5, TAU * absf(r.meter[j]) - PI * .5, 42, gain, 3., true)
	if r.counts[j][0] > 0 and r.counts[j][1] > 0 and r.active(j):
		draw_arc(p, rad + 3, PI * .17, PI * .83, 12, RED, 2.4, true)
	text_at(r.LETTERS[j], p, roundi(rad * 1.08), col, true)


func header():
	var x = mid
	block(x - 259, 17, 518, 79, INK)
	block(x - 259, 17, 518, 1, Color("d6ebf03d"))
	for dx in [-96,96]:
		block(x+dx,31,1,51,Color("c5e1ef30"))
	for t in 2:
		var sign_t = 2 * t - 1
		var px = x + sign_t * 180
		var side = SIDES[t]
		var fraction = float(r.score[t]) / r.TICKETS
		if r.assault:
			fraction = float(r.score[0]) / 74. if t == 0 else 1. - float(r.stage) / 3.
		block(px - 67, 28, 134, 4, Color("44505a"))
		block(px - 67 if t == 0 else px + 67 - 134 * fraction, 28, 134 * fraction, 4, side)
		text_at(r.counter(t), Vector2(px, 56), 27, side, true)
		var title = "蓝队兵力" if t == 0 else "橙队兵力"
		if r.assault:
			title = "进攻增援" if t == 0 else "已失守区域"
		text_at(title, Vector2(px, 80), 13, MUTED)
	text_at(clock_text, Vector2(x, 36), 19, AMBER if r.overtime else WHITE, not r.overtime)
	for j in 3:
		node_icon(
			Vector2(x - 49 + 49 * j, 71), j, 16, j == r.orders[team] or (r.assault and r.active(j))
		)
	if r.assault and game.elapsed < r.unlock:
		text_at("集结   %d 秒后解锁下一目标" % ceili(r.unlock - game.elapsed), Vector2(x, 166), 19, AMBER)


func world_marks():
	for j in 3:
		if not r.active(j):
			continue
		var pos = r.NODES[j] + Vector3.UP * 4.9
		var dist = m.position.distance_to(r.NODES[j])
		var local = game.cam.to_local(pos)
		if dist <= r.RADIUS:
			if not r.assault or game.elapsed >= r.unlock:
				var count = r.counts[j]
				var state = (
					"争夺中" if count[0] and count[1] else ("已控制" if r.owners[j] == m.side else "占领中")
				)
				if r.owners[j] == 1 - m.side and count[1 - m.side] == 0:
					state = "解除控制"
				block(mid - 150, 170, 300, 58, INK)
				text_at(
					(
						"%s   %s   /   %s     %d 对 %d"
						% [r.LETTERS[j], r.LABELS[j], state, count[m.side], count[1 - m.side]]
					),
					Vector2(mid, 193),
					16
				)
				block(mid - 128, 214, 256, 4, Color("687787"))
				block(
					mid - 128,
					214,
					256 * absf(r.meter[j]),
					4,
					SIDES[0] if r.meter[j] > 0 else SIDES[1]
				)
			continue
		if local.z > -.1:
			continue
		var p = game.cam.unproject_position(pos)
		if p.x < 42 or p.x > size.x - 42:
			continue
		p.y = clampf(p.y, 170., size.y - 210.)
		# Offset coincident flags in the long view down the yard.
		for other in j:
			if not r.active(other):
				continue
			var prior = r.NODES[other] + Vector3.UP * 4.9
			if (
				not game.cam.is_position_behind(prior)
				and abs(game.cam.unproject_position(prior).x - p.x) < 64.
			):
				p.y += 60.
		node_icon(p, j, 18, j == r.orders[team])
		text_at("%dm" % roundi(dist), p + Vector2(0, 32), 14, WHITE, true)
	for a in game.bodies.values():
		if a == m:
			continue
		var mate = a.side == m.side
		var hurt = a.down > 0.
		var unit = r.units[a.slot]
		if not mate and (unit.spotted <= 0. or hurt):
			continue
		var pt = a.position + Vector3.UP * (.78 if hurt else 2.18)
		if game.cam.is_position_behind(pt) or pt.distance_to(m.position) > 64.:
			continue
		var p = game.cam.unproject_position(pt)
		if p.y < 125 or p.y > size.y - 103 or p.x < 5 or p.x > size.x - 5:
			continue
		var col = SQUAD_COLOR if r.same_squad(a.slot, m.slot) else own
		if not mate:
			draw_colored_polygon(
				PackedVector2Array([p, p + Vector2(-7, -11), p + Vector2(7, -11)]), RED
			)
		elif hurt and not unit.withdrew:
			draw_circle(p, 13, INK)
			text_at("+", p, 22, SQUAD_COLOR, true)
			text_at(str(ceili(a.down)) + "s", p + Vector2(0, 24), 13, WHITE, true)
		elif not hurt:
			draw_circle(p, 4, col)
			if unit.request:
				text_at("需要医疗" if unit.request == 1 else "需要弹药", p - Vector2(0, 16), 15, AMBER)
			elif pt.distance_to(m.position) < 25.:
				text_at(game.player_name(a.slot), p - Vector2(0, 16), 14, col)
	for s in r.caches:
		if s % 2 != m.side:
			continue
		var cache = r.caches[s]
		var pos = cache.pos + Vector3.UP
		if pos.distance_to(m.position) < 18. and not game.cam.is_position_behind(pos):
			text_at(r.KITS[cache.role], game.cam.unproject_position(pos), 15, SQUAD_COLOR)


func draw_depot(origin, scale_m, big):
	for i in DEPOT.CENTRES.size():
		var b = DEPOT.CENTRES[i]
		var xy = origin + Vector2(b.x, b.z) * scale_m
		var rect = Rect2(xy - Vector2(7.5, 4.5) * scale_m, Vector2(15, 9) * scale_m)
		draw_rect(rect, Color("465565") if game.yard.damage[i] < 3 else Color("2d3942"))
		if big:
			for j in range(12 * i, 12 * (i + 1)):
				if game.yard.broken.has(j):
					continue
				var wall = game.yard.panels[j].body
				var f = origin + Vector2(wall.position.x, wall.position.z) * scale_m
				var d = Vector2.RIGHT.rotated(-wall.rotation.y) * scale_m * 1.44
				draw_line(f - d, f + d, MUTED, 1.8)
	for j in DEPOT.FREIGHT.size():
		var b = DEPOT.FREIGHT[j]
		var xy = origin + Vector2(b.x, b.z) * scale_m
		var v = Vector2(2.44, 6.) if j % 3 == 0 else Vector2(6., 2.44)
		draw_rect(Rect2(xy - v * scale_m * .5, v * scale_m), Color("826957"))


# Draw the actual campus collision footprints, including rotation of the blue wing.
func draw_campus(origin, scale_m, big):
	var bounds = Rect2(origin + Vector2(-65, -155) * scale_m, Vector2(117, 222) * scale_m)
	draw_rect(bounds, Color("23323b"))
	draw_rect(bounds, Color("768795"), false)
	var courts = origin + Vector2(-22.3, -109) * scale_m
	draw_rect(Rect2(courts - Vector2(20, 32) * scale_m, Vector2(40, 64) * scale_m), Color("295450"))
	for k in [-1, 0, 1]:
		var at = courts + Vector2(0, 20.5 * k) * scale_m
		var lines = Rect2(at - Vector2(14, 7.5) * scale_m, Vector2(28, 15) * scale_m)
		draw_rect(lines, Color("87ada3"), false)
		if big:
			var dy = Vector2.DOWN * 7.5 * scale_m
			draw_line(at - dy, at + dy, Color("87ada3"))
			draw_circle(at, 1.8 * scale_m, Color("87ada3"), false)
	for radius in [23.3, 16.4]:
		var color = Color("86564e") if radius > 20. else Color("295450")
		var px = radius * scale_m
		var stride = Vector2.RIGHT * 9.2 * scale_m
		draw_circle(origin - stride, px, color)
		draw_circle(origin + stride, px, color)
		draw_rect(Rect2(origin - stride - Vector2.DOWN * px, 2 * (stride + Vector2.DOWN * px)), color)
	for ob in game.get_node("Campus/Collision").get_children():
		if not ob is CollisionShape3D or not ob.shape is BoxShape3D:
			continue
		var dims = ob.shape.size
		if dims.y < 2. or minf(dims.x, dims.z) < 3.:
			continue
		var at = origin + Vector2(ob.position.x, ob.position.z) * scale_m
		var dx = Vector2.RIGHT.rotated(-ob.rotation.y) * dims.x * scale_m * .5
		var dz = Vector2.DOWN.rotated(-ob.rotation.y) * dims.z * scale_m * .5
		var polygon = PackedVector2Array([at - dx - dz, at + dx - dz, at + dx + dz, at - dx + dz])
		draw_colored_polygon(polygon, Color("476c95") if absf(ob.rotation.y) > .2 else Color("576774"))
		if big:
			polygon.append(polygon[0])
			draw_polyline(polygon, Color("8595a2"), 1., true)


func tactical(p, width, big):
	var scale_m = width / (157. if game.yard else 240.)
	var origin = p + (Vector2(5., 49.) if game.yard else Vector2(6.5, 44.)) * scale_m
	block(p.x - width * .5, p.y - width * .5, width, width, FILL)
	for i in range(-3, 4):
		var v = Vector2(0, width * .5)
		var shift = Vector2(i * width / 8, 0)
		draw_line(p + shift - v, p + shift + v, Color("47627344"))
		draw_line(
			p + shift.orthogonal() - v.orthogonal(),
			p + shift.orthogonal() + v.orthogonal(),
			Color("47627344")
		)
	if game.yard:
		draw_depot(origin, scale_m, big)
	else:
		draw_campus(origin, scale_m, big)
	for j in 3:
		var n = r.NODES[j]
		var pos = origin + Vector2(n.x, n.z) * scale_m
		var tint = color_for(r.owners[j])
		if r.active(j):
			draw_circle(pos, r.RADIUS * scale_m, Color(tint, .17))
		node_icon(pos, j, 15 if big else 10, r.orders[team] == j or (r.assault and r.active(j)))
		if big:
			text_at(r.LABELS[j], pos + Vector2(58, 0), 14, tint)
	for s in r.caches:
		if s % 2 == m.side:
			var ch = r.caches[s]
			var xy = origin + Vector2(ch.pos.x, ch.pos.z) * scale_m
			if absf(xy.y - p.y) < width * .5 - 8:
				draw_rect(Rect2(xy - Vector2.ONE * 5, Vector2.ONE * 10), SQUAD_COLOR, false, 1.5)
				if big:
					text_at(
						"+" if ch.role == 1 else "=", xy + Vector2(0, -13), 16, SQUAD_COLOR, true
					)
	for a in game.bodies.values():
		if a == m or (a.side != m.side and (a.down > 0. or r.units[a.slot].spotted <= 0.)):
			continue
		var xy = origin + Vector2(a.position.x, a.position.z) * scale_m
		if absf(xy.y - p.y) > width * .5 - 6.:
			continue
		if a.down > 0.:
			if not r.units[a.slot].withdrew:
				text_at("+", xy, 17, SQUAD_COLOR, true)
			continue
		if a.side == m.side and r.units[a.slot].request:
			draw_circle(xy, 10., AMBER, false, 2.)
		var col = SQUAD_COLOR if r.same_squad(a.slot, m.slot) else SIDES[a.side]
		draw_circle(xy, 6. if big else 4., Color("04101b"))
		draw_circle(xy, 4.5 if big else 3., col if a.side == m.side else RED)
	var here = origin + Vector2(m.position.x, m.position.z) * scale_m
	here = here.clamp(p - Vector2.ONE * (width * .5 - 10.), p + Vector2.ONE * (width * .5 - 10.))
	var fwd = Vector2.UP.rotated(-game.yaw)
	var right = fwd.orthogonal()
	draw_colored_polygon(
		PackedVector2Array(
			[
				here + fwd * 10,
				here - fwd * 6 + right * 6,
				here - fwd * 3,
				here - fwd * 6 - right * 6
			]
		),
		WHITE
	)
	text_at("N", p + Vector2(width * .5 - 17, -width * .5 + 18), 13, MUTED, true)
	draw_rect(Rect2(p - Vector2.ONE * width * .5, Vector2.ONE * width), Color("738d9c66"), false)


func command_map(down):
	block(0, 0, size.x, size.y, Color("030b13af"))
	var area = minf(610., size.y - 172.)
	var p = center - Vector2(206, 0)
	tactical(p, area, true)
	var sx = p.x + area * .5 + 16.
	var top = p.y - area * .5
	block(sx, top, 396, area, FILL)
	text_at(game.map_title(), p + Vector2(64, 29) - Vector2.ONE * area * .5, 18, WHITE)
	var x = sx + 198
	text_at("等待救援" if down else "小队指挥", Vector2(x, top + 49), 30, own)
	var caption = (
		("自动部署  %.1f 秒" % m.down) if down else ("一队" if team < 2 else "二队") + "    /    M 关闭地图"
	)
	text_at(caption, Vector2(x, top + 94), 18)
	if down:
		text_at("Z   ‹    " + r.spawn_text(m.slot) + "    ›   C", Vector2(x, top + 150), 18, AMBER)
		text_at("不可用时返回后方基地", Vector2(x, top + 186), 15, MUTED)
		text_at("选择下次部署的兵种", Vector2(x, top + 250), 18)
		for j in 4:
			var bx = x - 126 + j * 84
			block(bx - 39, top + 281, 78, 47, own if u.pending == j else Color("283944"))
			text_at(
				str(j + 1) + " " + r.CLASSES[j],
				Vector2(bx, top + 304),
				16,
				INK if u.pending == j else WHITE
			)
		var hint = "空格  放弃等待" if m.down <= 7. else "可由队友救援"
		if u.withdrew:
			hint = "正在重新部署"
		for q in r.units:
			if q.patient == m.slot and q.hold > 0.:
				hint = "正在救援   %d%%" % roundi(q.hold * 100.)
		text_at(hint, Vector2(x, top + area - 82), 20, SQUAD_COLOR)
		text_at("救起后保留兵力和当前兵种", Vector2(x, top + area - 44), 14, MUTED)
	else:
		text_at("数字键下达集合指令", Vector2(x, top + 144), 17, AMBER)
		for j in 3:
			var y = top + 204 + 58 * j
			block(x - 163, y - 24, 326, 48, Color("253543"))
			text_at(
				"%d     %s   %s" % ([j + 1, r.LETTERS[j], r.LABELS[j]]),
				Vector2(x - 58, y),
				17,
				color_for(r.owners[j])
			)
			text_at(
				(
					(
						"争夺中"
						if r.counts[j][0] and r.counts[j][1]
						else ("中立" if r.owners[j] < 0 else r.TEAM[r.owners[j]])
					)
					if r.active(j)
					else "锁定"
				),
				Vector2(x + 104, y),
				16
			)
		text_at("绿色  小队     红色  已标记对手", Vector2(x, top + area - 80), 16, SQUAD_COLOR)
		text_at("指令持续 26 秒，队内人机会响应", Vector2(x, top + area - 42), 15, MUTED)


func scoreboard():
	var top = center.y - 355.
	block(0, 0, size.x, size.y, Color("06121db9"))
	block(mid - 477, top, 954, 710, FILL)
	text_at(
		(
			r.summary + "   ·   " + r.result_reason
			if r.finished
			else game.mode_title() + "   /   " + game.map_title()
		),
		Vector2(mid, top + 43),
		27
	)
	var cols = [-229, -129, -62, 8, 78, 151, 223, 293, 389]
	var fields = ["兵种", "击倒", "阵亡", "助攻", "占领", "救援", "补给", "小队", "得分"]
	text_at("玩家", Vector2(mid - 369, top + 96), 16, MUTED)
	for j in cols.size():
		text_at(fields[j], Vector2(mid + cols[j], top + 96), 15, MUTED)
	for side in 2:
		var team_list = []
		for a in game.bodies.values():
			if a.side == side:
				team_list.append(a.slot)
		team_list.sort_custom(func(i, j): return r.units[i].points > r.units[j].points)
		for k in team_list.size():
			var s = team_list[k]
			var a = game.bodies[s]
			var y = top + 136 + 42 * k + side * 266
			var v = r.units[s]
			block(mid - 451, y - 19, 902, 38, Color(SIDES[side], .22 if s == m.slot else .07))
			block(mid - 451, y - 19, 4, 38, SIDES[side])
			text_at(
				("› " if s == game.mine else "") + game.player_name(s).left(10),
				Vector2(mid - 352, y),
				15,
				SIDES[side]
			)
			var numbers = [
				r.CLASSES[v.role],
				a.tags,
				v.deaths,
				v.assists,
				a.captures,
				v.revives,
				v.supplies,
				1 + (s / 6),
				v.points
			]
			for j in cols.size():
				text_at(
					str(numbers[j]),
					Vector2(mid + cols[j], y),
					17,
					AMBER if j == 8 else WHITE,
					j > 0
				)
	text_at(
		(
			"本局  +%d XP     /     %d 秒后返回" % [u.points, ceili(r.until_exit)]
			if r.finished
			else "占领 +200    指令占领 +250    救援 +120    助攻 +50    补给 +15"
		),
		Vector2(mid, top + 674),
		17,
		AMBER
	)


func instruments():
	var w = size.x
	var h = size.y
	var x = w - 185
	var map_center = Vector2(142, h - 155)
	tactical(map_center, 212., false)
	block(36, h - 49, 212, 26, INK)
	text_at("M   战术地图     /     " + ("一队" if team < 2 else "二队"), Vector2(142, h - 36), 14)
	var y = h - 41
	for a in game.bodies.values():
		if a.slot == m.slot or not r.same_squad(a.slot, m.slot):
			continue
		block(259, y - 17, 202, 31, INK)
		text_at(r.CLASSES[r.units[a.slot].role], Vector2(287, y - 2), 14, SQUAD_COLOR)
		text_at(game.player_name(a.slot).left(7), Vector2(367, y - 2), 14)
		text_at(
			"+" if a.down > 0. else str(ceili(a.health)),
			Vector2(437, y - 2),
			14,
			RED if a.down > 0 else SQUAD_COLOR,
			true
		)
		y -= 35
	block(x - 151, h - 172, 302, 148, INK)
	block(x - 151, h - 172, 4, 148, own)
	text_at(r.CLASSES[u.role], Vector2(x - 109, h - 146), 18, own)
	text_at(m.Gear.LABEL[m.weapon], Vector2(x - 22, h - 146), 16, WHITE, true)
	text_at("%02d / %03d" % [m.rounds, m.reserve], Vector2(x + 85, h - 146), 21, WHITE, true)
	block(x - 128, h - 117, 206, 6, Color("455766"))
	block(x - 128, h - 117, 206 * m.health * .01, 6, own)
	text_at("+ %d" % ceili(m.health), Vector2(x + 106, h - 115), 16, WHITE, true)

	text_at(
		"X  " + r.KITS[u.role] + ("   %ds" % ceili(u.kit) if u.kit > 0 else ""),
		Vector2(x - 61, h - 83),
		16,
		MUTED if u.kit > 0 else WHITE
	)
	text_at(
		("G  手榴弹 ×%d" % m.grenades) if game.yard else "E  救援",
		Vector2(x + 81, h - 83),
		16,
		MUTED if game.yard and m.grenades == 0 else WHITE
	)
	text_at("V 切枪   F 检视   R 换弹   Q 标记" if game.yard else "F 检视    R 换弹    Q 标记    H 求援", Vector2(x, h - 49), 15, MUTED)
	for i in game.feed.size():
		var msg = game.feed[i]
		text_at(msg.message, Vector2(w - 200, 49 + 28 * i), 15, SIDES[msg.actor % 2])
	var hint = ""
	if u.patient >= 0:
		hint = "救援中   %d%%" % roundi(u.hold * 100.)
	elif m.reloading > 0.:
		hint = "换弹中   %.1f 秒" % m.reloading
	elif r.patient_for(m) >= 0:
		hint = "按住 E 救援队友"
	elif m.rounds == 0:
		hint = "弹药耗尽   寻找支援兵"
	elif r.orders[team] >= 0:
		hint = (
			"小队集合    "
			+ r.LETTERS[r.orders[team]]
			+ "   %ds" % ceili(r.expires[team] - game.elapsed)
		)
	elif game.elapsed < 14.:
		hint = "E  救援     M  指挥地图     Tab  战绩"
	if hint != "":
		block(mid - 167, h - 85, 334, 43, INK)
		text_at(hint, Vector2(mid, h - 64), 17, AMBER)
	if u.points > awarded:
		latest = u.points - awarded
		awarded = u.points
		fade_at = game.elapsed + 1.85
	if game.elapsed < fade_at:
		text_at(
			"+%d  XP" % latest,
			center + Vector2(0, 77),
			21,
			Color(AMBER, minf(1., (fade_at - game.elapsed) * 2.)),
			true
		)
	if game.flash > 0.:
		var vec = game.cam.to_local(game.last_damage)
		var a = Vector2(vec.x, vec.z).angle()
		draw_arc(center, 93, a - .4, a + .4, 20, Color(RED, game.flash), 6., true)
	if (
		not game.fx.live
		or (game.fx.hand.ads < .1 and game.fx.hand.inspect_left <= 0 and m.reloading <= 0.)
	):
		for i in 4:
			var d = Vector2.RIGHT.rotated(i * PI * .5)
			var gap = 5. + game.walk * 4. + game.viewkick * 6.
			draw_line(center + d * gap, center + d * (gap + 8), INK, 3.)
			draw_line(center + d * gap, center + d * (gap + 8), WHITE, 1.5)
			if game.menu.hit_time > 0.:
				d = d.rotated(PI * .25)
				draw_line(center + d * 8, center + d * 16, AMBER, 2.5)


func _draw():
	if game.mode != game.PLAY or not game.rules or not game.battle:
		return
	r = game.rules
	m = game.bodies[game.mine]
	u = r.units[m.slot]
	team = r.squad(m.slot)
	own = SIDES[m.side]
	center = size * .5
	if game.yard:
		m.Gear.optics(self,game,m)
	mid = center.x
	var seconds = ceili(clampf(r.LENGTH - game.elapsed, 0., r.LENGTH))
	clock_text = "加时" if r.overtime else "%02d:%02d" % [seconds / 60, seconds % 60]
	if r.finished or Input.is_key_pressed(KEY_TAB):
		scoreboard()
		return
	if m.down > 0. or game.map_open:
		command_map(m.down > 0.)
		return
	header()
	if game.elapsed < 0.:
		var y = center.y
		block(mid - 369, y - 154, 738, 310, FILL)
		text_at(
			(
				game.MODES[game.operation]
				+ "    /    "
				+ r.TEAM[m.side]
				+ "    ·    "
				+ str(ceili(-game.elapsed))
			),
			center - Vector2(0, 105),
			31,
			own
		)
		var task = "控制多数据点，耗尽对手兵力"
		if r.assault:
			task = "按 A、B、C 依次占领区域" if m.side == 0 else "守住区域，消耗对手的增援"
		text_at(task, center - Vector2(0, 53), 19)
		for i in 4:
			var x = mid - 252 + 168 * i
			block(x - 79, y - 11, 158, 82, own if i == u.role else Color("243440"))
			text_at(
				"%d   %s" % [i + 1, r.CLASSES[i]],
				Vector2(x, y + 12),
				19,
				INK if i == u.role else WHITE
			)
			text_at(r.KITS[i], Vector2(x, y + 47), 15, INK if i == u.role else MUTED)
		text_at("数字键选择兵种     /     E 救援    X 装备    M 地图", center + Vector2(0, 112), 17, AMBER)
		return
	world_marks()
	instruments()
