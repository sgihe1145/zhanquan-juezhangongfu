extends CanvasLayer

const CN = preload("res://art/Arena.otf")
const BOLD = preload("res://art/Speed.ttf")
const MARK = preload("res://art/mark.svg")
const NAVY = Color("0c1729f7")
const CARD = Color("1b2b42")
const MUTE = Color("a7bace")
const BRIGHT = Color("c7fc56")
const TEAL = Color("5ef1d1")
const PAPER = Color("f6f9ff")
const ALERT = Color("ffbd7c")
const COLORS = preload("res://scripts/runner.gd").COLORS
var game
var ui: Control
var panel: Control
var message: Label
var nick: LineEdit
var ip: LineEdit
var timer: Label
var count: Label
var members: Label
var roster: Control
var overlay: Control
var note: Label
var actions: Button
var players: Control
var stage: Label
var toast_left = 0.
var view_size: Vector2


func build(owner_node):
	game = owner_node
	ui = Control.new()
	add_child(ui)
	ui.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	ui.mouse_filter = Control.MOUSE_FILTER_IGNORE
	view_size = get_viewport().get_visible_rect().size


func reset():
	for c in ui.get_children():
		ui.remove_child(c)
		c.queue_free()
	message = null
	overlay = null
	toast_left = 0.
	view_size = get_viewport().get_visible_rect().size


func frame(c: Control, p: Control, x, y, w, h):
	p.add_child(c)
	c.position = Vector2(x, y)
	c.size = Vector2(w, h)
	c.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return c


func style(col: Color, r := 14, edge := Color.TRANSPARENT) -> StyleBoxFlat:
	var s = StyleBoxFlat.new()
	s.bg_color = col
	s.set_corner_radius_all(r)
	if edge.a > 0:
		s.set_border_width_all(1)
		s.border_color = edge
	return s


func card(p: Control, x, y, w, h, col := NAVY, r := 16, edge := Color.TRANSPARENT) -> Panel:
	var el = Panel.new()
	frame(el, p, x, y, w, h)
	el.add_theme_stylebox_override("panel", style(col, r, edge))
	return el


func label(
	p: Control, t: String, x, y, w, h, fs: int, col := PAPER, latin := false, align := 0
) -> Label:
	var el = Label.new()
	frame(el, p, x, y, w, h)
	el.add_theme_font_override("font", BOLD if latin else CN)
	el.add_theme_font_size_override("font_size", fs)
	el.add_theme_color_override("font_color", col)
	el.text = t
	el.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	el.horizontal_alignment = align
	el.clip_text = true
	return el


func button(p: Control, t: String, x, y, w, h, fn: Callable, accent := false) -> Button:
	var el = Button.new()
	frame(el, p, x, y, w, h)
	el.mouse_filter = Control.MOUSE_FILTER_STOP
	el.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	el.text = t
	el.add_theme_font_override("font", CN)
	el.add_theme_font_size_override("font_size", 19)
	var ink = NAVY if accent else PAPER
	for k in [
		"font_color",
		"font_pressed_color",
		"font_hover_color",
		"font_focus_color",
		"font_hover_pressed_color"
	]:
		el.add_theme_color_override(k, ink)
	el.add_theme_stylebox_override("normal", style(BRIGHT if accent else Color("263c55"), 11))
	el.add_theme_stylebox_override(
		"hover", style(Color("dbff93") if accent else Color("345171"), 11)
	)
	el.add_theme_stylebox_override("pressed", style(TEAL if accent else Color("142334"), 11))
	el.add_theme_stylebox_override("disabled", style(CARD, 11))
	el.add_theme_stylebox_override("focus", style(Color.TRANSPARENT, 11, TEAL))
	el.add_theme_color_override("font_disabled_color", MUTE)
	el.pressed.connect(fn)
	return el


func field(p: Control, x, y, w, t, placeholder, limit) -> LineEdit:
	var el = LineEdit.new()
	frame(el, p, x, y, w, 54)
	el.mouse_filter = Control.MOUSE_FILTER_STOP
	el.add_theme_font_override("font", CN)
	el.add_theme_font_size_override("font_size", 18)
	el.add_theme_color_override("font_color", PAPER)
	el.add_theme_color_override("font_placeholder_color", MUTE)
	for k in ["normal", "focus"]:
		var f = style(Color("142439"), 11, TEAL if k == "focus" else Color("3b506b"))
		f.content_margin_left = 17
		f.content_margin_right = 14
		el.add_theme_stylebox_override(k, f)
	el.placeholder_text = placeholder
	el.max_length = limit
	el.text = t
	return el


func mark(p: Control, x, y):
	var icon = TextureRect.new()
	icon.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	frame(icon, p, x, y, 43, 43)
	icon.texture = MARK
	label(p, "CAMPUS  RUSH", x + 53, y, 280, 43, 21, BRIGHT, true)


func footer():
	var p = card(ui, view_size.x - 363, view_size.y - 74, 320, 44, Color("0c1729da"), 12)
	card(p, 15, 18, 8, 8, TEAL, 4)
	label(p, "哈工大附中   /   篮球场      ·      原型  0.1", 36, 0, 284, 44, 15)


func home(text := ""):
	reset()
	footer()
	panel = card(
		ui, view_size.x * .066, (view_size.y - 682) / 2, 466, 682, NAVY, 26, Color("ffffff29")
	)
	mark(panel, 35, 32)
	label(panel, "超能乱斗", 35, 80, 400, 96, 62)
	label(panel, "校园试跑     /     1 人练习  ·  2–5 人联机", 37, 170, 408, 39, 18, MUTE)
	card(panel, 36, 230, 394, 1, Color("2f435c"), 0)
	label(panel, "玩家昵称", 36, 243, 300, 37, 16, TEAL)
	nick = field(panel, 36, 285, 394, game.nickname, "输入昵称", 10)
	nick.text_changed.connect(func(t): game.nickname = t)
	button(panel, "单人试跑", 36, 359, 185, 62, game.practice)
	button(panel, "创建房间", 234, 359, 196, 62, game.host, true)
	label(panel, "加入局域网房间", 36, 450, 340, 32, 16, TEAL)
	ip = field(panel, 36, 493, 264, game.address, "房主的 IPv4 地址", 32)
	ip.text_changed.connect(func(t): game.address = t.strip_edges())
	ip.text_submitted.connect(func(_t): game.join_room())
	button(panel, "加入", 313, 493, 117, 54, game.join_room)
	message = label(panel, "", 36, 554, 400, 48, 16, ALERT)
	message.text = text
	button(panel, "退出游戏", 36, 604, 133, 46, get_tree().quit)
	label(panel, "F11   全屏", 220, 605, 207, 46, 15, MUTE, false, 2)


func notice(t: String):
	if is_instance_valid(message):
		message.text = t


func connecting():
	reset()
	panel = card(ui, view_size.x * .066, (view_size.y - 300) / 2, 466, 300, NAVY, 22)
	mark(panel, 32, 25)
	label(panel, "正在加入房间", 36, 80, 400, 60, 30)
	label(panel, game.address, 36, 141, 396, 35, 19, TEAL)
	button(panel, "取消连接", 36, 207, 394, 55, game.leave)


func lobby():
	reset()
	footer()
	panel = card(ui, view_size.x * .066, (view_size.y - 732) / 2, 510, 732, NAVY, 26)
	mark(panel, 30, 23)
	label(panel, "组队大厅", 34, 76, 349, 69, 41)
	members = label(panel, "", 370, 87, 105, 53, 24, BRIGHT, true, 2)
	label(panel, "房主地址    UDP " + str(game.PORT), 35, 152, 418, 26, 15, MUTE)
	var addr = label(panel, game.lobby_address, 35, 181, 244, 43, 21, TEAL)
	addr.tooltip_text = game.lobby_address
	addr.mouse_filter = Control.MOUSE_FILTER_PASS
	if game.is_host() and game.local_addresses.size() > 1:
		button(panel, "切换", 287, 180, 85, 43, switch_ip)
	button(panel, "复制", 385, 180, 90, 43, copy_ip)
	players = frame(Control.new(), panel, 35, 244, 440, 340)
	message = label(panel, "", 34, 583, 448, 45, 16, ALERT)
	button(panel, "离开房间", 35, 642, 156, 58, game.leave)
	actions = button(panel, "准备", 205, 642, 270, 58, game.room_action, true)
	lobby_update()


func switch_ip():
	var ips = game.local_addresses
	game.lobby_address = ips[(ips.find(game.lobby_address) + 1) % ips.size()]
	lobby()
	notice("请使用和朋友在同一局域网的地址")


func copy_ip():
	DisplayServer.clipboard_set(game.lobby_address)
	notice("已复制房主地址")


func lobby_update():
	if not is_instance_valid(players):
		return
	for k in players.get_children():
		players.remove_child(k)
		k.queue_free()
	members.text = "%d / 5" % game.people.size()
	var host_mode = game.is_host()
	var mine = game.local_id()
	var labels = ["", "", "", "", ""]
	for i in game.people:
		var a = game.people[i]
		var slot: int = a.slot
		var row = card(players, 0, slot * 68, 440, 59, CARD, 11)
		label(row, "%02d" % (slot + 1), 15, 0, 53, 59, 21, COLORS[slot], true)
		label(row, a.nick + ("  (我)" if i == mine else ""), 77, 0, 245, 59, 18)
		var status = "房主" if i == 1 else ("已准备" if a.ready else "等待中")
		label(row, status, 324, 0, 96, 59, 16, BRIGHT if a.ready else MUTE, false, 2)
		labels[slot] = a.nick
	for i in 5:
		if labels[i] == "":
			var row = card(players, 0, i * 68, 440, 59, Color("142339"), 11)
			label(row, "%02d" % (i + 1), 15, 0, 53, 59, 21, Color("52657b"), true)
			label(row, "等待玩家加入", 77, 0, 270, 59, 17, Color("8092a5"))
	if host_mode:
		actions.text = "开始试跑"
		actions.disabled = not game.can_begin()
		message.text = "至少 2 人，其他玩家准备后即可开始" if actions.disabled else "所有人已就绪"
	else:
		actions.text = "取消准备" if game.people.get(mine, {}).get("ready", false) else "准备"
		message.text = "准备好后，等待房主开始"


func hud():
	reset()
	panel = card(ui, 26, 26, 248, 75, Color("0c1729e9"), 15)
	label(panel, "CAMPUS  RUSH", 18, 8, 212, 28, 16, BRIGHT, true)
	members = label(panel, "", 18, 34, 218, 31, 17)
	var bar = card(ui, (view_size.x - 188) / 2, 25, 188, 77, NAVY, 16)
	stage = label(bar, "", 0, 5, 188, 27, 14, TEAL, false, 1)
	timer = label(bar, "", 0, 25, 188, 47, 29, PAPER, true, 1)
	var help = card(ui, (view_size.x - 676) / 2, view_size.y - 67, 676, 44, Color("0c1729d9"), 12)
	label(
		help,
		"WASD 移动     Shift 加速     空格 跳跃     鼠标 转向     Tab 玩家     Esc 菜单",
		0,
		0,
		676,
		44,
		16,
		PAPER,
		false,
		1
	)
	count = label(ui, "", (view_size.x - 220) / 2, view_size.y * .26, 220, 142, 90, BRIGHT, true, 1)
	count.add_theme_constant_override("outline_size", 12)
	count.add_theme_color_override("font_outline_color", NAVY)
	note = label(ui, "", view_size.x * .5 - 300, 125, 600, 55, 23, PAPER, false, 1)
	note.add_theme_constant_override("outline_size", 7)
	note.add_theme_color_override("font_outline_color", NAVY)
	roster = card(ui, view_size.x - 320, 26, 293, 276, NAVY, 16)
	roster.visible = false
	update_hud_roster()
	overlay = frame(Control.new(), ui, 0, 0, view_size.x, view_size.y)
	card(overlay, 0, 0, view_size.x, view_size.y, Color("0a13266e"), 0)
	var pop = card(overlay, view_size.x * .5 - 196, view_size.y * .5 - 197, 392, 394, NAVY, 23)
	label(pop, "试跑菜单", 28, 18, 336, 58, 28, PAPER, false, 1)
	button(pop, "继续", 32, 93, 328, 56, game.toggle_menu, true)
	button(pop, "回到起点", 32, 163, 328, 56, game.request_reset)
	var txt = "返回首页" if game.offline else ("结束试跑，回到大厅" if game.is_host() else "离开房间")
	button(pop, txt, 32, 233, 328, 56, game.exit_run)
	label(
		pop,
		"联机时菜单不会暂停游戏" if not game.offline else "F11    切换全屏",
		12,
		312,
		368,
		38,
		15,
		MUTE,
		false,
		1
	)
	overlay.visible = false


func update_hud_roster():
	members.text = "单人试跑" if game.offline else "联机试跑     %d / 5" % game.people.size()
	for c in roster.get_children():
		c.queue_free()
	label(roster, "本局玩家", 18, 10, 248, 42, 19)
	var y = 54
	for id in game.people:
		var a = game.people[id]
		label(
			roster,
			"%02d   " % (a.slot + 1) + a.nick + ("  (我)" if id == game.local_id() else ""),
			16,
			y,
			266,
			40,
			17,
			COLORS[a.slot]
		)
		y += 40
	roster.size.y = y + 12


func hud_tick(dt):
	var seconds = int(
		game.elapsed if game.offline else ceil(maxf(game.DURATION - maxf(game.elapsed, 0.), 0.))
	)
	timer.text = "%02d:%02d" % [seconds / 60, seconds % 60]
	count.text = (
		str(ceili(-game.elapsed))
		if game.elapsed < 0
		else ("GO" if game.elapsed < .7 and not game.offline else "")
	)
	stage.text = "已用时间" if game.offline else "剩余时间"
	roster.visible = Input.is_key_pressed(KEY_TAB) and not overlay.visible
	toast_left -= dt
	if toast_left <= 0:
		note.text = ""


func toast(s: String):
	note.text = s
	toast_left = 2.4
