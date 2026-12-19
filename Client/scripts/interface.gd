extends CanvasLayer

const CN = preload("res://art/Arena.otf")
const BOLD = preload("res://art/Speed.ttf")
const MARK = preload("res://art/mark.svg")
const NAVY = Color("0a1721ed")
const CARD = Color("203341")
const MUTE = Color("b4c8d4")
const BRIGHT = Color("ffc178")
const TEAL = Color("88ddef")
const PAPER = Color("f6f6ee")
const ALERT = Color("ffbd7c")
const COLORS = [Color("64d3ff"), Color("ff994f"), Color("64d3ff"), Color("ff994f"), Color("64d3ff")]
var hit_time = 0.
var readout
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
	s.set_corner_radius_all(mini(4, r))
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
	el.add_theme_stylebox_override("normal", style(BRIGHT if accent else Color("263b49e0"), 3,
		Color.TRANSPARENT if accent else Color("9ab8c23d")))
	el.add_theme_stylebox_override(
		"hover", style(Color("ffda9e") if accent else Color("365469"), 3, Color("c2e5f178"))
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
		var f = style(Color("111c23d9"), 11, TEAL if k == "focus" else Color("3b506b"))
		f.content_margin_left = 17
		f.content_margin_right = 14
		el.add_theme_stylebox_override(k, f)
	el.placeholder_text = placeholder
	el.max_length = limit
	el.text = t
	return el


func mark(p, x, y):
	for j in 3:
		var line = card(p, x + 6 + j * 11, y + 10, 7, 24, BRIGHT if j == 2 else PAPER, 0)
		line.rotation = .36
	label(p, "W A R   D O G", x + 48, y, 245, 40, 18, PAPER, true)
	card(p, x+248, y+20, 112, 1, Color("aec6ce5a"), 0)
	label(p, "0.9", x+372, y, 52, 40, 16, BRIGHT, true, 2)


func footer():
	var p = card(ui, view_size.x - 399, view_size.y - 109, 352, 68, Color("0a1721de"), 2)
	card(p, 0, 0, 3, 68, BRIGHT, 0)
	label(p, "02" if game.industrial else "01", 18, 0, 55, 68, 27, BRIGHT, true)
	card(p, 74, 14, 1, 40, Color("c1dce343"), 0)
	label(p, game.map_title(), 94, 7, 170, 31, 19, PAPER)
	label(p, "货场黄昏" if game.industrial else "冬日午后", 94, 35, 160, 26, 14, MUTE)
	label(p, game.mode_title(), 196, 0, 136, 68, 17, PAPER, false, 2)


func home(text := ""):
	reset()
	var grad = Gradient.new()
	grad.offsets = PackedFloat32Array([0, .29, .56, 1])
	grad.colors = PackedColorArray(
		[Color("08141afc"), Color("0c1a25f0"), Color("0c182218"), Color("030a1100")]
	)
	var tex = GradientTexture2D.new()
	tex.width = 512
	tex.height = 2
	tex.gradient = grad
	var shade = TextureRect.new()
	shade.texture = tex
	shade.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	frame(shade, ui, 0, 0, view_size.x, view_size.y)
	footer()
	var war = game.operation != 0
	panel = frame(Control.new(), ui, view_size.x * .064, (view_size.y - 740) / 2, 480, 740)
	mark(panel,0,0)
	label(panel,ProjectSettings.get_setting("application/config/name"),0,38,475,104,59)
	label(panel,"6 对 6    /    小队作战    /    人机补位" if war else "3 对 3    /    第一人称    /    人机补位",3,137,455,32,19,BRIGHT)
	button(panel, "地图   " + game.map_title() + "   ›", 3, 183, 207, 47, game.cycle_map)
	button(panel, "外观   " + ["运动服","先锋","冬装"][game.kit] + "   ›", 218, 183, 207, 47, game.cycle_kit)
	button(panel,"模式   "+game.mode_title()+"   ›",3,238,207,47,game.cycle_mode)
	if war:
		button(panel,"兵种   "+game.Operations.CLASSES[game.preference]+"   ›",218,238,207,47,game.cycle_role)
	else:
		label(panel,"先得 3 分获胜",236,238,193,47,18,MUTE)
	label(panel,["带回敌旗，同时保证己方旗在基地。" if game.industrial else "触碰对手，带回敌旗。得分时己方旗须在基地。","占领多数据点，消耗对方兵力。救援可保留增援。","蓝队逐区进攻，橙队坚守。最后一区可进入加时。"][game.operation],3,291,468,36,16,MUTE)
	card(panel,3,331,422,1,Color("c9d8e567"),0)
	if war:
		var detail=card(ui,view_size.x-399,52,352,173,Color("0b1822e7"),3)
		card(detail,0,0,4,173,TEAL)
		label(detail,"LV  %02d" % (1+int(game.total_xp/2000)),23,11,99,33,19,TEAL,true)
		label(detail,"%d / 2000  XP" % (game.total_xp%2000),126,11,202,33,15,PAPER,true,2)
		card(detail,23,50,304,3,CARD)
		card(detail,23,50,304*(game.total_xp%2000)/2000.,3,TEAL)
		label(detail,game.Operations.CLASSES[game.preference]+"   /   "+game.Operations.KITS[game.preference],23,61,315,43,23)
		label(detail,["受伤后可使用急救绷带" if game.industrial else "使用急救绷带恢复自身生命","快速救起队友，部署医疗箱","部署弹药箱，为附近队友补给","用观察镜标记视野中的敌人"][game.preference],23,103,312,28,16,MUTE)
		var gear = preload("res://scripts/loadout.gd")
		var kit_id = gear.ROLE[game.preference]
		label(detail,gear.KIND[kit_id]+"  "+gear.LABEL[kit_id]+"    /    XD 手枪" if game.industrial else "X  使用装备     Q  标记     M  地图",23,133,310,25,15,BRIGHT)
		var side_name = ["蓝队","橙队"][game.preferred_side]
		if game.operation==2:
			side_name += " · 进攻" if game.preferred_side==0 else " · 防守"
		button(ui,"单人或房主    /    "+side_name+"   ›",view_size.x-399,236,352,48,game.switch_side)
	label(panel, "玩家昵称", 3, 340, 382, 35, 16, MUTE)
	nick = field(panel, 3, 384, 422, game.nickname, "输入昵称", 10)
	nick.text_changed.connect(func(t): game.nickname = t)
	button(panel, "人机对战", 3, 453, 204, 61, game.practice, true)
	button(panel, "创建房间", 221, 453, 204, 61, game.host)
	label(panel, "加入局域网房间", 3, 532, 382, 35, 16, MUTE)
	ip = field(panel, 3, 576, 290, game.address, "房主的 IPv4 地址", 32)
	ip.text_changed.connect(func(t): game.address = t.strip_edges())
	ip.text_submitted.connect(func(_t): game.join_room())
	button(panel, "加入", 306, 576, 119, 54, game.join_room)
	message = label(panel, "", 3, 633, 455, 46, 16, ALERT)
	message.text = text
	button(panel, "自由漫游", 3, 689, 125, 44, game.tour)
	button(panel, "退出", 141, 689, 80, 44, game.shutdown)
	label(panel, "F3  画质     F11  全屏", 221, 687, 205, 48, 16, MUTE, false, 2)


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
	label(panel, "联机大厅  /  "+game.mode_title(), 34, 76, 349, 69, 29)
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
		var seat = game.seats().find(slot)
		var row = card(players, 0, seat * 68, 440, 59, CARD, 11)
		label(row, "蓝" if slot % 2 == 0 else "橙", 15, 0, 53, 59, 18, COLORS[slot%2], false)
		label(row, a.nick + ("  (我)" if i == mine else ""), 77, 0, 245, 59, 18)
		var status = "房主" if i == 1 else ("已准备" if a.ready else "等待中")
		label(row, status, 324, 0, 96, 59, 16, BRIGHT if a.ready else MUTE, false, 2)
		labels[seat] = a.nick
	for i in 5:
		if labels[i] == "":
			var row = card(players, 0, i * 68, 440, 59, Color("182329"), 11)
			label(row, "%02d" % (i + 1), 15, 0, 53, 59, 21, Color("52657b"), true)
			label(row, "待加入  /  开局由人机补位", 77, 0, 270, 59, 17, Color("8092a5"))
	if host_mode:
		actions.text = "开始"+game.mode_title()
		actions.disabled = not game.can_begin()
		message.text = "至少 2 人，其他玩家准备后即可开始" if actions.disabled else "所有人已就绪"
	else:
		actions.text = "取消准备" if game.people.get(mine, {}).get("ready", false) else "准备"
		message.text = "准备好后，等待房主开始"


func hud():
	reset()
	readout = preload("res://scripts/operations_hud.gd").new() if game.battle else preload("res://scripts/readout.gd").new()
	readout.game = game
	frame(readout, ui, 0, 0, view_size.x, view_size.y)
	note = label(ui, "", view_size.x * .5 - 386, 137, 772, 54, 22, PAPER, false, 1)
	note.add_theme_constant_override("outline_size", 7)
	note.add_theme_color_override("font_outline_color", NAVY)
	roster = card(
		ui, view_size.x * .5 - 335, view_size.y * .5 - 235, 670, 470, Color("0d161df6"), 3
	)
	roster.visible = false
	if game.battle:
		note.position.y=105
	elif not game.exploring:
		update_hud_roster()
	else:
		readout.visible = false
		note.position = Vector2(view_size.x*.5-336, view_size.y-82)
		note.size = Vector2(672,44)
		note.add_theme_constant_override("outline_size",0)
		note.add_theme_font_size_override("font_size",17)
		var strip = style(Color("091721da"),3)
		strip.border_width_left=3
		strip.border_color=BRIGHT
		note.add_theme_stylebox_override("normal",strip)
	overlay = frame(Control.new(), ui, 0, 0, view_size.x, view_size.y)
	card(overlay, 0, 0, view_size.x, view_size.y, Color("060d1796"), 0)
	var pop = card(overlay, view_size.x * .5 - 304, view_size.y * .5 - 270, 608, 540, NAVY, 4)
	label(pop, "自由漫游" if game.exploring else "对局菜单", 34, 24, 524, 61, 34)
	label(pop, "WASD 移动    Shift 疾跑    空格跳跃    鼠标转向", 35, 100, 550, 33, 18)
	label(
		pop,
		"8 室内漫游     9 下一处     E 就近参观     0 回到室外" if game.exploring else ("左键射击　右键瞄准　F 检视　R 换弹" + ("　V 切枪　G 投掷" if game.yard else "") if game.equipped else "左键触碰对手    右键聚焦    Tab 记分板    F3 画质"),
		35,
		139,
		550,
		33,
		18
	)
	label(
		pop,
		"1–2 操场　3 球场　4 篮架　5 蓝顶楼　6 校门　7 草坪　0 漫游" if game.exploring else ("E 救援   X 装备   H 求援   Q 标记   M 地图   Tab 战绩" if game.battle else "靠近队旗自动拾取。夺旗得分需要己方旗在基地。"),
		35,
		184,
		545,
		37,
		18,
		BRIGHT
	)
	button(pop, "继续", 34, 248, 540, 56, game.toggle_menu, true)
	button(
		pop, "回到起点" if game.exploring else ("重新部署  /  消耗本次增援" if game.battle else "重新入场  /  4 秒后返回基地"), 34, 318, 540, 56, game.request_reset
	)
	var msg = "返回首页" if game.offline else ("结束本局，回到大厅" if game.is_host() else "离开房间")
	button(pop, msg, 34, 388, 540, 56, game.exit_run)
	label(pop, "联机时菜单不会暂停对局" if not game.offline else "已暂停", 34, 466, 540, 46, 16, MUTE, false, 1)
	overlay.visible = false


var rows = []


func update_hud_roster():
	if game.battle:
		return
	for n in roster.get_children():
		roster.remove_child(n)
		n.queue_free()
	rows.clear()
	label(roster, "队伍与战绩", 32, 18, 270, 58, 25)
	label(roster, "得手          夺旗", 445, 20, 196, 56, 17, MUTE)
	for s in 6:
		var y = 91 + (s % 2) * 182 + (s >> 1) * 55
		var r = card(roster, 25, y, 620, 49, CARD, 2)
		label(r, "蓝队" if s % 2 == 0 else "橙队", 18, 0, 61, 49, 17, COLORS[s % 2])
		label(r, game.player_name(s) + ("   /  我" if s == game.mine else ""), 103, 0, 284, 49, 18)
		var tags = label(r, "", 405, 0, 62, 49, 18, PAPER, true, 1)
		var points = label(r, "", 500, 0, 62, 49, 18, BRIGHT, true, 1)
		rows.append([tags, points])


func hud_tick(dt):
	hit_time = maxf(hit_time - dt, 0.)
	readout.queue_redraw()
	if game.battle:
		note.visible = not (game.rules.finished or game.map_open or Input.is_key_pressed(KEY_TAB) or game.bodies[game.mine].down>0.)
	roster.visible = not game.battle and not game.exploring and Input.is_key_pressed(KEY_TAB) and not overlay.visible
	if roster.visible:
		for s in 6:
			rows[s][0].text = str(game.bodies[s].tags)
			rows[s][1].text = str(game.bodies[s].captures)
	toast_left -= dt
	if toast_left <= 0:
		note.text = ""
	if game.exploring:
		note.visible = toast_left > 0. and not overlay.visible
		note.modulate.a = clampf(toast_left * 3.,0.,1.)


func toast(s: String):
	if is_instance_valid(note):
		note.text = s
		toast_left = 2.5
