extends Node3D
## First-person CC BY animation by BURNER, model by r4m. Source and edits in legal/Library.txt.
const Gear = preload("res://scripts/loadout.gd")
var rigs = {}
var which = -1
var impulse = Vector2.ZERO
var recoil = Vector2.ZERO
var switching = 0.
var scope
var reticle
const IDLE = 2.04
const CHECK_START = 2.32
const CHECK_END = 7.98
const MAG_START = 8.31
const MAG_END = 14.53
const CHECK_TIME = 3.85
var g
var rig
var animation
var inspect_left := 0.
var kick_left := 0.
var draw_left := 0.
var ads := 0.
var last_load := 0.
var light: OmniLight3D


func setup(game):
	g = game
	equip(0)
	# A soft skylight on the first-person meshes only. It never lights the map.
	var bounce = OmniLight3D.new()
	bounce.light_cull_mask = 1 << 7
	bounce.light_color = Color("c0dfff")
	bounce.light_energy = .34
	bounce.omni_range = 1.7
	bounce.position = Vector3(-.47,.37,-.31)
	add_child(bounce)
	light = OmniLight3D.new()
	add_child(light)
	light.omni_range = 2.3
	light.position = Vector3(.04,-.041,-.45)
	light.light_color = Color("ffd29c")
	light.visible = false
	visible = false


func equip(id):
	if rig:
		rig.hide()
	which = id
	if not rigs.has(id):
		rigs[id] = Gear.make(id,false)
		for part in rigs[id].find_children("*","MeshInstance3D",true,false):
			part.layers = 1 | (1 << 7)
		add_child(rigs[id])
	rig = rigs[id]
	rig.show()
	rig.scale = Vector3.ONE * [.086,.003,.003,.39][which]
	animation = rig.get_node("AnimationPlayer")
	inspect_left = 0.
	ads = 0.
	kick_left = 0.
	switching = .34


func reset():
	recoil = Vector2.ZERO
	impulse = Vector2.ZERO
	visible = false
	inspect_left = 0.
	kick_left = 0.
	draw_left = .8
	ads = 0.
	last_load = 0.
	if light:
		light.visible = false


func inspect():
	if not g.equipped or g.mode != g.PLAY or g.menu.overlay.visible or g.rules.finished:
		return
	var m = g.bodies[g.mine]
	if m.toss>0. or switching>0. or m.down > 0. or m.reloading > 0. or kick_left > 0. or draw_left > 0.:
		return
	inspect_left = CHECK_TIME if inspect_left <= 0. else 0.
	if inspect_left>0.:
		g.fx.cue("cloth",-10.)


func fired():
	inspect_left = 0.
	kick_left = .123
	if g.yard:
		impulse += Vector2(.034,randf_range(-.009,.009))*Gear.KICK[which]*(1.-.38*ads)


func update(dt,focused):
	var m = g.bodies[g.mine]
	visible = g.equipped and not g.rules.finished and m.down<=0.
	if not visible:
		inspect_left = 0.
		draw_left = .8
		ads = 0.
		return
	if g.offline and g.menu.overlay.visible:
		return
	if m.weapon != which:
		equip(m.weapon)
		g.fx.cue("cloth",-7.)
		g.fx.cue("latch",-13.,1.3)
	switching = maxf(0., switching-dt)
	impulse *= exp(-12.*dt)
	recoil = recoil.lerp(impulse,1.-exp(-24.*dt))
	if m.toss>0. or switching>0.:
		focused = false
	if m.reloading>0. or m.pressing or focused or m.toss>0.:
		inspect_left = 0.
	inspect_left = maxf(0.,inspect_left-dt)
	draw_left = maxf(0.,draw_left-dt)
	kick_left = maxf(0.,kick_left-dt)
	ads = move_toward(ads,1. if focused and m.reloading<=0. and draw_left<=0. else 0.,dt*6.)
	var sight = smoothstep(0.,1.,ads)
	var stamp = IDLE
	var present := 0.
	if m.reloading>0.:
		var t = 1.-m.reloading/m.RELOAD_TIME
		stamp = lerpf(MAG_START,MAG_END,t)
		present = smoothstep(0.,.18,t)*smoothstep(0.,.16,1.-t)
		for cue_at in [.79,.43,.17]:
			if last_load > m.RELOAD_TIME*cue_at and m.reloading <= m.RELOAD_TIME*cue_at:
				g.fx.cue("latch",-5.,1.15-cue_at*.46)
	elif inspect_left>0.:
		var t = 1.-inspect_left/CHECK_TIME
		stamp = lerpf(CHECK_START,CHECK_END,t)
		present = smoothstep(0.,.14,t)*smoothstep(0.,.12,1.-t)
	elif draw_left>0.:
		stamp = lerpf(.25,1.97,1.-draw_left/.8)
	elif kick_left>0. and sight<.8:
		stamp = lerpf(22.05,22.48,1.-kick_left/.123)
	last_load = m.reloading
	if which == 0:
		animation.seek(stamp,true)
	var free = (1.-sight)*(1.-present)
	var walk = g.walk*free
	var sway = sin(g.time_in_motion)*walk
	var bob = cos(g.time_in_motion*2.)*walk
	var breath = sin(g.bgclock+Time.get_ticks_msec()*.0021)*.005*free
	var kick = sin(PI*kick_left/.123)
	var hold = Vector3(-.024+.019*sway,-.273+.014*bob+breath,-.072)
	hold.y -= (g.sprint*.05 + clampf(m.velocity.y,-6.,6.)*.004)*free
	hold = hold.lerp(Vector3(-.064,-.129,-.163),present)
	hold = hold.lerp(Vector3(-.21834,-.1217,-.088),sight)
	hold.z += .04*kick
	rig.position = hold*.086
	rig.rotation = Vector3(.004*sight-.012*kick+.035*g.sprint*free,PI+.015*sway+.019*free,-.026*sway+.032*free)
	if which != 0:
		custom_rig(m,sight,present,walk,sway,bob,breath,kick)
	var dip = pow(switching/.34,2.) + pow(m.toss/.61,2.)
	rig.position.y -= dip * (.075 if which==0 else .18)
	rig.rotation.x += dip*.47
	rig.visible = which != Gear.SCOUT or ads < .87
	light.visible = kick_left > .081
	light.light_energy = 1.5*kick_left/.123


func custom_rig(m,sight,present,walk,sway,bob,breath,kick):
	var pistol = which == Gear.SIDE
	var sniper = which == Gear.SCOUT
	var reload_t = 1.-m.reloading/m.RELOAD_TIME
	if pistol:
		var clip = "Reload_full" if m.reloading>0 else ("Fire" if kick_left>0 else "Idle")
		var take = Gear.CLIP + clip
		if animation.current_animation != take:
			animation.play(take)
		animation.seek(reload_t*1.65 if m.reloading>0 else (.23*(1.-kick_left/.123) if kick_left>0 else 0.),true)
	else:
		var t = 0.
		if m.reloading>0.:
			t = lerpf(1.33,3.15,reload_t) if sniper else lerpf(.27,3.08,reload_t)
		elif sniper and m.cooldown>0. and m.cooldown<=1.14 and m.change<=0.:
			t = 1.22*(1.-m.cooldown/1.14)
		animation.seek(t,true)
	var free = 1.-sight
	var offset = Vector3(.153,-.306,-.193)
	var aiming = Vector3(.004,-.188,-.196)
	if pistol:
		offset = Vector3(.091,-.259,.111)
		aiming = Vector3(-.056,-.145,.15)
	elif sniper:
		offset = Vector3(.167,-.29,-.35)
		aiming = Vector3(0,-.179,-.25)
	var turn = 0.
	if inspect_left>0.:
		var f = 1.-inspect_left/CHECK_TIME
		turn = present * (.89-.54*smoothstep(.44,.84,f))
		offset = offset.lerp(Vector3(.077,-.199,-.36) if not pistol else Vector3(.078,-.15,-.038),present)
	var a = offset.lerp(aiming,sight)
	a += Vector3(.018*sway,.011*bob+breath-.055*g.sprint-.003*clampf(m.velocity.y,-6,6),0)*free
	a.z += .033*kick*Gear.KICK[which]
	a.y -= .28*maxf(0.,draw_left-.4)
	rig.position = a*(.39 if pistol else .3)
	rig.rotation = Vector3(-.053*kick*Gear.KICK[which]+.031*walk,PI+.015*sway+.025*free+turn,-.025*sway+.04*free-.34*turn)
