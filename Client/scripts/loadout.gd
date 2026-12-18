extends RefCounted
## Arcade tuning for the fictional freight arena. All timings are animation/game values.
const RIFLE = 0
const SMG = 1
const SCOUT = 2
const SIDE = 3
const ROLE = [RIFLE, SMG, RIFLE, SCOUT]
const LABEL = ["HK416 A7", "SMG-9", "SCOUT", "XD"]
const KIND = ["步枪", "冲锋枪", "狙击步枪", "手枪"]
const MAGS = [30, 36, 6, 15]
const POOL = [120, 144, 30, 60]
const LOAD = [2.42, 1.85, 2.95, 1.49]
const BEAT = [.135, .087, 1.14, .235]
const POWER = [34., 23., 94., 32.]
const LIMIT = [59., 35., 108., 30.]
const ZOOM = [53., 57., 22., 50.]
const KICK = [1., .66, 2.56, 1.32]
const SOUND = [1., 1.24, .71, 1.13]
const MODELS = [preload("res://equipment/HK416.glb"), preload("res://equipment/Compact.glb"),
	preload("res://equipment/Scout.glb"),preload("res://equipment/Pistol.glb")]
const CLIP = "Armature|FPS_Pistol_"
const ARMS = ["Object_51", "Object_7", "Object_7", "Object_9"]


static func make(id, external):
	var rig = MODELS[id].instantiate()
	var anim = rig.get_node("AnimationPlayer")
	anim.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	anim.play(["Scene", "allanims", "allanims", CLIP+"Idle"][id])
	anim.seek(2.04 if id == 0 else 0., true)
	for ob in rig.find_children("*", "MeshInstance3D", true, false):
		if external and ob.name == ARMS[id]:
			ob.hide()
		if not external:
			ob.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			ob.extra_cull_margin = 2.
		if id == 0 and ob.name == ARMS[id]:
			var skin = ob.mesh.surface_get_material(0).duplicate()
			skin.albedo_color = Color("d5c3b2")
			skin.roughness = .72
			ob.material_override = skin
	return rig


static func optics(hud,game,actor):
	if not game.fx.live or actor.down > 0 or game.fx.hand.ads < .87:
		return
	var c = hud.size*.5
	var r = minf(c.x,c.y) * .91
	var dark = Color(.018,.023,.021,.986)
	if actor.weapon == SCOUT:
		var span = hud.size.length()
		hud.draw_arc(c,r+span*.5,0.,TAU,128,dark,span)
		hud.draw_arc(c,r-3.,0.,TAU,128,Color("211f1d"),7.,true)
		for n in 4:
			var dir = Vector2.RIGHT.rotated(n*PI*.5)
			hud.draw_line(c,c+dir*r,dark,1.3,true)
			hud.draw_line(c+dir*r*.55,c+dir*r,dark,4.)
			for j in range(1,6):
				var x = c+dir*r*.086*j
				var cross = dir.orthogonal()*(5. if j%2 else 8.)
				hud.draw_line(x-cross,x+cross,dark,1.4)
	hud.draw_circle(c,2.8,Color("440e09"))
	hud.draw_circle(c,1.65,Color("ff7251"))
