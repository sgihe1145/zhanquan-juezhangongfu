extends Control
const CN = preload("res://art/Arena.otf")
const NUMBER = preload("res://art/Speed.ttf")
const SIDES = preload("res://scripts/runner.gd").SIDES
const INK = Color("0b131cda")
const WHITE = Color("f6fafb")
const AMBER = Color("ffca72")
var game


func text_at(s, p, fs, c = WHITE, latin = false):
	var font = NUMBER if latin else CN
	var offset = Vector2(
		-.5 * font.get_string_size(s, HORIZONTAL_ALIGNMENT_LEFT, -1, fs).x, fs * .34
	)
	draw_string_outline(
		font, p + offset, s, HORIZONTAL_ALIGNMENT_LEFT, -1, fs, 4, Color("03080d90")
	)
	draw_string(font, p + offset, s, HORIZONTAL_ALIGNMENT_LEFT, -1, fs, c)


func block(x, y, w, h, c):
	draw_rect(Rect2(x, y, w, h), c)


func badge(p, c, side):
	var d = Vector2(0, 18)
	var h = Vector2(18, 0)
	draw_colored_polygon(PackedVector2Array([p - d, p + h, p + d, p - h]), INK)
	draw_polyline(PackedVector2Array([p - d, p + h, p + d, p - h, p - d]), c, 2.1, true)
	draw_line(p + Vector2(-4, 7), p + Vector2(-4, -7), c, 1.85)
	draw_colored_polygon(
		PackedVector2Array([p + Vector2(-4, -7), p + Vector2(7, -4), p + Vector2(-4, 0)]), c
	)


func mark(position3d, col, caption):
	var pos = game.cam.to_local(position3d)
	var distance = pos.length()
	if distance < 1.:
		return
	var p = Vector2.ZERO
	if pos.z > -.1:
		p = Vector2(size.x if pos.x > 0 else 0, size.y * .51)
	else:
		p = game.cam.unproject_position(position3d)
		p.y = clampf(p.y, 207, size.y - 186)
	p.x = clampf(p.x, 77, size.x - 77)
	badge(p, col, 0)
	text_at(caption + "  " + str(roundi(distance)) + "m", p + Vector2(0, 36), 15, col)


func _draw():
	if game.mode != game.PLAY or not game.rules:
		return
	var r = game.rules
	var m = game.bodies[game.mine]
	if game.yard:
		m.Gear.optics(self,game,m)
	var show_controls = not game.yard or not game.fx.live or (game.fx.hand.inspect_left<=0. and game.fx.hand.ads<.1 and m.reloading<=0.)
	var t = m.side
	var c = size * .5
	var x = c.x
	var h = size.y
	var w = size.x
	var cool = SIDES[t]
	if game.flash > 0:
		for i in 11:
			draw_rect(
				Rect2(Vector2.ONE * i * 5, size - Vector2.ONE * i * 10),
				Color(1, .19, .06, (1. - i * .09) * .44 * game.flash),
				false,
				6.
			)
	# score and clock
	block(x - 198, 24, 396, 57, INK)
	for k in 2:
		var xx = x + (k * 2 - 1) * 139
		block(xx - 59, 24, 118, 4, SIDES[k])
		text_at(str(r.score[k]), Vector2(xx, 54), 31, SIDES[k], true)
		text_at("蓝" if not k else "橙", Vector2(xx + (k * 2 - 1) * 33, 54), 15, SIDES[k])
		for j in 3:
			block(xx - 23 + j * 17, 73, 13, 3, SIDES[k] if j < r.score[k] else Color("6b777d"))
	var secs = ceili(clampf(game.DURATION - game.elapsed, 0, game.DURATION))
	text_at("%02d:%02d" % [secs / 60, secs % 60], Vector2(x, 54), 25, WHITE, true)
	var order = "夺取对方队旗"
	if r.carrying(game.mine):
		order = "带旗返回基地" if r.home(t) else "等待己方队旗归位"
	elif r.holders[1 - t] >= 0:
		order = "护送带旗队友"
	if not r.home(t) and not r.carrying(game.mine):
		order = "追回己方队旗"
	block(x - 128, 87, 256, 37, INK)
	text_at(order, Vector2(x, 105), 18, AMBER if not r.home(t) else WHITE)
	if not r.finished and m.down <= 0:
		for j in 2:
			var same = j == t
			var label = "我方旗" if same else "夺旗"
			var flag = r.flags[j]
			if r.holders[j] >= 0:
				label = "追回" if same else "护送"
			elif r.dropped[j] > 0:
				label = "落旗 " + str(ceili(r.dropped[j])) + "s"
			if r.holders[j] != game.mine:
				mark(flag + Vector3.UP * 3.97, SIDES[j], label)
			if same and r.carrying(game.mine) and not r.home(j):
				mark(r.BASE[t] + Vector3.UP * 2.7, cool, "基地")
		for s in 6:
			if s % 2 != t or s == game.mine or r.carrying(s):
				continue
			var other = game.bodies[s]
			var p = other.position + Vector3.UP * 2.16
			if other.down > 0 or game.cam.is_position_behind(p) or m.position.distance_to(p) > 45:
				continue
			var pt = game.cam.unproject_position(p)
			if pt.y < 167 or pt.y > h - 128:
				continue
			draw_circle(pt, 4.4, cool)
			text_at(game.player_name(s), pt - Vector2(0, 16), 14, cool)
		if show_controls:
			for i in 4:
				var d = Vector2.RIGHT.rotated(i * PI * .5)
				draw_line(c + d * 6, c + d * 13, INK, 3., true)
				draw_line(c + d * 6, c + d * 13, WHITE, 1.4, true)
				if game.menu.hit_time > 0:
					d = d.rotated(PI * .25)
					draw_line(c + d * 8, c + d * 18, AMBER, 3., true)
			draw_circle(c, 1.61, WHITE)
	block(37, h - 118, 279, 82, INK)
	block(37, h - 118, 4, 82, cool)
	text_at("蓝队" if t == 0 else "橙队", Vector2(81, h - 89), 18, cool)
	text_at("生命" if game.yard else "状态", Vector2(184, h - 89), 15)
	if game.yard:
		text_at(str(ceili(m.health)), Vector2(261, h - 90), 29, WHITE, true)
	else:
		text_at("离场" if m.down>0. else "在场",Vector2(261,h-89),16,cool)
	for j in 10:
		block(60 + 23 * j, h - 63, 20, 7, cool if j * 10 < m.health else Color("48545e"))
	block(w - 280, h - 118, 243, 82, INK)
	if game.yard:
		text_at(m.Gear.LABEL[m.weapon],Vector2(w-214,h-92),17,WHITE,true)
		text_at("%02d / %03d" % [m.rounds,m.reserve],Vector2(w-99,h-92),20,cool,true)
		var hint = "V 切枪     G 手榴弹 ×%d" % m.grenades
		if m.reloading>0.:
			hint = "换弹中      %.1f 秒" % m.reloading
		elif m.rounds==0:
			hint = "弹药耗尽"
		text_at(hint,Vector2(w-159,h-60),16)
		if game.elapsed < 12. and show_controls:
			block(x-121,h-136,242,36,INK)
			text_at("V   切换主副武器   G   投掷",Vector2(x,h-118),16,AMBER)
	else:
		text_at("近身触碰",Vector2(w-202,h-90),19)
		text_at("左键",Vector2(w-80,h-90),15,cool)
		block(w-258,h-63,199*clampf(1.-m.cooldown/.48,0,1),7,cool)
	if game.elapsed < 12. and not r.finished and show_controls:
		block(x - 332, h - 81, 664, 44, INK)
		text_at(
			"WASD 移动    Shift 疾跑    左键射击    右键瞄准    F 检视    R 换弹    Esc 菜单" if game.yard else "WASD 移动    Shift 疾跑    空格跳跃    左键近身触碰    Tab 记分板    Esc 菜单",
			Vector2(x, h - 59),
			15
		)
	if game.elapsed < 0:
		text_at(str(ceili(-game.elapsed)), c - Vector2(0, 94), 77, WHITE, true)
	elif r.finished or m.down > 0:
		block(0, 0, w, h, Color("04101a80"))
		block(x - 235, c.y - 97, 470, 194, INK)
		var header = r.summary if r.finished else "信号中断"
		var sub = (
			("%d   –   %d      %d 秒后结算" % [r.score[0], r.score[1], maxi(1, ceili(r.until_exit))])
			if r.finished
			else ("%d 秒后重新入场" % ceili(m.down))
		)
		text_at(header, c - Vector2(0, 32), 42, WHITE)
		text_at(sub, c + Vector2(0, 38), 23, cool)
