extends Node3D
## A separate fictional freight depot. Only panel ids cross the network.
const CUT = preload("res://vendor/fracture.gd")
const CENTRES = [Vector3(8,0,-3), Vector3(-18,0,-94), Vector3(-10,0,-42),
	Vector3(10,0,-58), Vector3(-27,0,-23), Vector3(23,0,-74),
	Vector3(6,0,-26), Vector3(-16,0,-73)]
var panels = []
var roofs = []
var damage = []
var broken = {}
var live := false
var finishes := {}
var debris = []


func material(key, path, tint, scale = .45, shiny = false):
	var m = StandardMaterial3D.new()
	m.albedo_color = Color(tint)
	if path:
		m.albedo_texture = load("res://" + path + "_diff.jpg")
		m.normal_enabled = true
		m.normal_texture = load("res://" + path + "_nor_gl.jpg")
		m.normal_scale = .54 if shiny else .69
		m.uv1_triplanar = true
		m.uv1_world_triplanar = true
		m.uv1_scale = Vector3.ONE * scale
		m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	m.roughness = .395 if shiny else .83
	m.metallic = .57 if shiny else .015
	if path in ["surfaces/rusty_painted_metal", "surfaces/cracked_concrete_wall", "surfaces/peeling_painted_wall"]:
		m.roughness_texture = load("res://" + path + "_rough.jpg")
		m.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_RED
		m.roughness = .88
	finishes[key] = m


func piece(parent, pos, size, finish):
	if not live:
		return
	var inst = MeshInstance3D.new()
	var mesh = BoxMesh.new()
	mesh.size = size
	inst.mesh = mesh
	inst.material_override = finishes[finish]
	parent.add_child(inst)
	inst.position = pos
	return inst


func solid(pos, size, finish, angle := 0.):
	var wall = StaticBody3D.new()
	add_child(wall)
	wall.position = pos
	wall.rotation.y = angle
	var collision = CollisionShape3D.new()
	var shape = BoxShape3D.new()
	shape.size = size
	collision.shape = shape
	wall.add_child(collision)
	piece(wall,Vector3.ZERO,size,finish)
	return wall


const Blast = preload("res://scripts/blast.gd")
const BALL = preload("res://equipment/Frag.glb")
var props = []
var falling = []
var soot = []
var throws = {}
var frame = []
var gates = {}


func register(body,kind,half,extra=null):
	var id = props.size()
	props.append({"body":body, "kind":kind, "half":half,"extra":extra, "gone":false})
	body.set_meta("fragile",id)
	return id


func launch(uid,slot,p,v):
	var model = null
	if live:
		model = BALL.instantiate()
		add_child(model)
		model.position = p
		model.scale = Vector3.ONE*.012
	throws[uid] = {"slot":slot,"p":p,"v":v,"life":1.72,"model":model}


func update_throws(g,dt):
	var space = get_world_3d().direct_space_state
	for uid in throws.keys():
		var a = throws[uid]
		a.life -= dt
		if a.life<=0. and g.is_host():
			g.explode(uid,a.slot,a.p)
			continue
		a.v.y -= 16.*dt
		var b = a.p+a.v*dt
		var hit = space.intersect_ray(PhysicsRayQueryParameters3D.create(a.p,b,1))
		if hit:
			b = hit.position+hit.normal*.054
			if hit.collider.has_meta("fragile") and props[hit.collider.get_meta("fragile")].kind=="glass":
				if g.is_host():
					g.break_prop(hit.collider.get_meta("fragile"))
				b = hit.position-hit.normal*.14
				a.v *= .77
			else:
				if live and a.v.length()>2.2:
					g.fx.cue("latch",-8.,1.4,b)
				a.v = a.v.bounce(hit.normal)*.41
				if a.v.length()<.65:
					a.v = Vector3.ZERO
		a.p = b
		if live:
			a.model.position = b
			a.model.rotate_x(dt*minf(14.,a.v.length()))


func finish_throw(uid,p):
	if not throws.has(uid):
		return false
	if live:
		throws[uid].model.queue_free()
		var burst = Blast.new()
		add_child(burst)
		burst.position = p
		burst.ignite()
		# Short-lived visual residue on the yard floor, without changing its collision.
		if p.y < 1.6:
			var stain=MeshInstance3D.new()
			stain.mesh=PlaneMesh.new()
			stain.mesh.size=Vector2(6.4,5.57)
			var mat=ShaderMaterial.new()
			mat.shader=preload("res://surfaces/scorch.gdshader")
			mat.set_shader_parameter("grain",Blast.texture())
			stain.material_override=mat
			stain.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			add_child(stain)
			stain.position=Vector3(p.x,.007,p.z)
			stain.rotation.y=randf_range(0.,TAU)
			soot.append(stain)
			if soot.size()>16:
				soot.pop_front().queue_free()
	throws.erase(uid)
	return true


func affected(p):
	var ids = PackedInt32Array()
	for k in panels.size():
		if broken.has(k):
			continue
		var q = panels[k].body.to_local(p).abs()
		if (q-Vector3(1.5,1.8,.12)).max(Vector3.ZERO).length()<3.42:
			ids.append(k)
	for k in props.size():
		var obj = props[k]
		if obj.gone:
			continue
		var q = obj.body.to_local(p).abs()
		var reach = 5.8 if obj.kind=="glass" else 3.54
		if (q-obj.half).max(Vector3.ZERO).length()<reach:
			ids.append(1000+k)
	return ids


func destroy_prop(id):
	if id<0 or id>=props.size() or props[id].gone:
		return false
	var o = props[id]
	o.gone = true
	var body = o.body
	if o.kind=="hoop":
		body.collision_layer = 0
		falling.append({"hinge":body,"rate":.29,"angle":.0,"bounces":0})
		return true
	disable(body)
	if live:
		var thin = o.kind=="glass"
		scatter(body.global_transform,Vector2(o.half.x,o.half.y)*2.,"window" if thin else "wood",id+530)
		if thin:
			get_parent().fx.cue("glass",-4.,randf_range(.86,1.14),body.position)
		else:
			dust(body.position)
	return true


func fixture(p,dir):
	# The upright pivots as one unit. Only its foot stays anchored.
	var root = StaticBody3D.new()
	add_child(root)
	root.position = p
	root.rotation.y = dir
	solid(p+Vector3.UP*.055,Vector3(.84,.11,.77),"stone")
	var cs = CollisionShape3D.new()
	cs.shape = BoxShape3D.new()
	cs.shape.size = Vector3(.27,3.41,.25)
	cs.position.y=1.75
	root.add_child(cs)
	var head = CollisionShape3D.new()
	head.shape = BoxShape3D.new()
	head.shape.size = Vector3(.125,1.14,1.8)
	head.position=Vector3(1.35,3.44,0)
	root.add_child(head)
	register(root,"hoop",Vector3(.32,1.75,.35))
	piece(root,Vector3(0,1.79,0),Vector3(.18,3.48,.18),"hoop")
	piece(root,Vector3(.64,3.37,0),Vector3(1.34,.15,.14),"hoop")
	if live:
		for t in [-1,1]:
			var brace = piece(root,Vector3(.655,3.05,.31*t),Vector3(.05,.05,1.7),"hoop")
			brace.look_at(root.to_global(Vector3(1.35,3.45,.64*t)))
		var board = get_parent().get_node("Campus/Exterior").find_child("Competition board 01",true,false)
		if board:
			var copy = board.duplicate()
			root.add_child(copy)
			copy.visible = true
			copy.position = Vector3(1.35,3.05,0)
		else:
			piece(root,head.position,head.shape.size,"window")


func swing(dt):
	for b in falling.duplicate():
		b.rate += dt*6.5*sin(b.angle+.12)
		b.angle += dt*b.rate
		if b.angle>1.54:
			b.angle=1.54
			b.rate *= -.216
			if b.bounces==0 and live:
				dust(b.hinge.position+b.hinge.basis.x*3.)
				get_parent().fx.cue("latch",-1.,.49,b.hinge.position)
			b.bounces+=1
			if b.bounces>=3:
				falling.erase(b)
		b.hinge.rotation.z = b.angle


func panel(i,pos,angle):
	var finish = "brick" if i%2==0 else "chalk"
	var wall = solid(pos+Vector3.UP*1.12,Vector3(3.,2.24,.24),finish,angle)
	wall.set_meta("panel",panels.size())
	var pane = solid(pos+Vector3.UP*2.852,Vector3(2.72,1.18,.043),"window",angle)
	var id = register(pane,"glass",Vector3(1.36,.59,.022))
	panels.append({"body":wall,"building":i,"finish":finish,"pane":id,"extent":Vector2(3,2.24)})
	piece(wall,Vector3(0,-.92,0),Vector3(3.,.4,.31),"stone")
	piece(wall,Vector3(0,-.23,0),Vector3(3.,.12,.258),"paint")
	piece(wall,Vector3(0,2.4,0),Vector3(3.,.16,.26),"steel")
	for j in [-1,1]:
		piece(wall,Vector3(j*1.425,1.72,0),Vector3(.15,1.23,.26),"steel")
		piece(wall,Vector3(j*.454,1.72,0),Vector3(.055,1.23,.08),"zinc")
	piece(wall,Vector3(0,1.12,0),Vector3(2.95,.067,.35),"zinc")
	if live:
		var glyph = Label3D.new()
		wall.add_child(glyph)
		glyph.text = "%s-%02d" % [char(65+i),1+(panels.size()-1)%12]
		glyph.font = preload("res://art/Speed.ttf")
		glyph.font_size = 108
		glyph.pixel_size = .0048
		glyph.modulate = Color("e7ddbc")
		glyph.outline_size = 0
		glyph.position = Vector3(0,.47,.126)


func fitout(centre,i):
	for sign_x in [-1.,1.]:
		for sign_z in [-1.,1.]:
			var post = solid(centre+Vector3(sign_x*7.42,1.81,sign_z*4.46),Vector3(.32,3.62,.32),"steel")
			frame.append(post)
			piece(post,Vector3(0,-1.48,0),Vector3(.39,.66,.39),"paint")
		piece(self,centre+Vector3(0,3.435,sign_x*4.28),Vector3(15.,.28,.16),"steel")
	for j in [-1.,0.,1.]:
		piece(self,centre+Vector3(j*5.1,3.47,0),Vector3(.155,.26,9.),"steel")
		piece(self,centre+Vector3(j*5.1,3.31,0),Vector3(.37,.06,9.),"zinc")
		piece(self,centre+Vector3(j*5.1,3.24,0),Vector3(.24,.082,2.3),"lamp")
	var flip = 1. if i%2 else -1.
	for k in [-1.,1.]:
		var partition = solid(centre+Vector3(3.9*flip,1.49,k*2.79),Vector3(3.16,2.98,.13),"chalk",PI*.5)
		register(partition,"partition",Vector3(1.58,1.49,.065))
		piece(partition,Vector3(0,-1.41,0),Vector3(3.16,.16,.15),"steel")
		var desk = solid(centre+Vector3(5.89*flip,.8,2.73*k),Vector3(2.03,.089,.88),"wood")
		register(desk,"desk",Vector3(1.015,.045,.44))
		for l in [-1.,1.]:
			piece(desk,Vector3(l*.914,-.42,0),Vector3(.086,.77,.743),"steel")
		piece(desk,Vector3(0,.082,0),Vector3(.54,.065,.336),"paper")
		piece(desk,Vector3(-.77,.188,.1),Vector3(.19,.284,.25),"paint")


func building(i, centre):
	for side in [-1,1]:
		for j in range(-2,3):
			if j == -2*side:
				continue
			panel(i,centre+Vector3(j*3,0,side*4.5),0. if side==1 else PI)
		for j in [-1,1]:
			panel(i,centre+Vector3(side*7.5,0,j*3),side*PI*.5)
	var roof = solid(centre+Vector3.UP*3.75,Vector3(15.66,.31,9.78),"steel")
	roofs.append(roof)
	fitout(centre,i)
	damage.append(0)
	for side in [-1,1]:
		piece(roof,Vector3(0,.17,side*4.88),Vector3(15.74,.18,.11),"zinc")
		piece(roof,Vector3(side*7.81,.17,0),Vector3(.1,.18,9.7),"zinc")
		piece(roof,Vector3(side*4.,.53,1.6),Vector3(2.0,.78,1.36),"stone")
		for j in 6:
			piece(roof,Vector3(side*4.,.26+.103*j,2.3),Vector3(1.74,.056,.074),"steel")


func palette():
	live = DisplayServer.get_name() != "headless"
	if live:
		material("ground","world/asphalt_02","c5cbd2",.19)
		finishes.ground.roughness=.68
		finishes.ground.normal_scale=.47
		material("brick","surfaces/painted_brick","c0c9cb",.47)
		material("chalk","surfaces/peeling_painted_wall","a88972",.35)
		material("stone","surfaces/cracked_concrete_wall","bbb8ad")
		material("steel","surfaces/rusty_painted_metal","595954",.47,true)
		material("zinc","world/dirty_concrete","c9cece",.27,true)
		material("paint","world/rough_plaster_03","f4a842")
		material("window","","82a8c47a",1.,true)
		finishes.window.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
		finishes.window.roughness=.14
		material("wood","world/bark_brown_02","c09973",.3)
		material("lamp","","fff2d1")
		finishes.lamp.emission_enabled=true
		finishes.lamp.emission=Color("ffdeac")
		finishes.lamp.emission_energy_multiplier=3.15
		material("paper","","cdcac1")
		material("hoop","","356b57",1.,true)


func setup():
	palette()
	solid(Vector3(-6,-.16,-44),Vector3(132,.32,235),"ground")
	for sign_x in [-1,1]:
		solid(Vector3(-6+sign_x*57,1.8,-44),Vector3(.3,3.6,221),"stone")
		solid(Vector3(-6,1.8,-44+sign_x*110),Vector3(114,3.6,.3),"stone")
		for j in 27:
			piece(self,Vector3(-5+sign_x*25,.003,-146+j*8),Vector3(.14,.008,4),"paint")
	for i in CENTRES.size():
		building(i,CENTRES[i])
	fixture(Vector3(-4.,0.,6.),0.)
	fixture(Vector3(-15.,0.,-106.),PI)
	for base in [Vector3(13,0,7),Vector3(-23,0,-104)]:
		for d in [-1,1]:
			piece(self,base+Vector3(3*d,.003,0),Vector3(.12,.008,6.1),"paint")
			piece(self,base+Vector3(0,.003,3*d),Vector3(6.1,.008,.12),"paint")


func target(actor):
	var origin = actor.position+Vector3.UP*1.63
	var aim = -Basis.from_euler(Vector3(actor.tilt,actor.facing,0),EULER_ORDER_YXZ).z
	var query = PhysicsRayQueryParameters3D.create(origin,origin+aim*32.,1)
	var hit = get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty() or not hit.collider.has_meta("panel"):
		return -1
	return int(hit.collider.get_meta("panel"))


func fracture(index: int):
	if index < 0 or index >= panels.size() or broken.has(index):
		return false
	var p = panels[index]
	var i = p.building
	broken[index] = true
	damage[i] += 1
	disable(p.body)
	destroy_prop(p.pane)
	if live:
		scatter(p.body.global_transform,p.extent,p.finish,index)
		dust(p.body.position)
	return true


func disable(body):
	body.visible = false
	body.collision_layer = 0


func dust(pos):
	var puff = CPUParticles3D.new()
	puff.one_shot = true
	puff.amount = 32
	puff.lifetime = 1.52
	puff.explosiveness = .96
	puff.direction = Vector3.UP
	puff.spread = 132.
	puff.gravity = Vector3.UP*.59
	puff.initial_velocity_min = .35
	puff.initial_velocity_max = 3.8
	puff.scale_amount_min = .3
	puff.scale_amount_max = 1.8
	var mat = StandardMaterial3D.new()
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mat.vertex_color_use_as_albedo = true
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	var falloff = GradientTexture2D.new()
	falloff.fill = GradientTexture2D.FILL_RADIAL
	falloff.fill_from = Vector2(.5,.5)
	falloff.fill_to = Vector2(.98,.5)
	falloff.gradient = Gradient.new()
	falloff.gradient.colors = PackedColorArray([Color("d6beaa5a"),Color("978e8000")])
	mat.albedo_texture = falloff
	puff.color_ramp = Gradient.new()
	puff.color_ramp.colors = PackedColorArray([Color.WHITE,Color(1,1,1,0)])
	var quad = QuadMesh.new()
	quad.size = Vector2.ONE*2.
	quad.material = mat
	puff.mesh = quad
	add_child(puff)
	puff.position = pos
	puff.finished.connect(puff.queue_free)
	puff.restart()


func scatter(tr: Transform3D, size: Vector2, finish: String, index: int):
	var cutter = CUT.new(9083 + index)
	var fragments = cutter.fractureDelaunayRectangle(size,17 if finish=="window" else 24,.004)
	for shard in fragments:
		var st = SurfaceTool.new()
		st.begin(Mesh.PRIMITIVE_TRIANGLES)
		var tri = shard.centered_shape
		if (tri[1]-tri[0]).cross(tri[2]-tri[0]) > 0.:
			tri.reverse()
		for j in [0,1,2, 5,4,3, 0,3,4, 0,4,1, 1,4,5, 1,5,2, 2,5,3, 2,3,0]:
			var xy = tri[j%3]
			st.set_uv(xy)
			st.add_vertex(Vector3(xy.x,xy.y,(.011 if finish=="window" else .108)*(1. if j<3 else -1.)))
		st.generate_normals()
		st.generate_tangents()
		var part = MeshInstance3D.new()
		part.mesh = st.commit()
		part.material_override = finishes[finish]
		add_child(part)
		var c = shard.centroid
		part.transform = tr * Transform3D(Basis.IDENTITY,Vector3(c.x,c.y,0.))
		var glass = finish=="window"
		var speed = (1.24 if glass else .98) * clampf(.42/sqrt(shard.area),.68,1.45)
		var impulse = Vector3(c.x*.79+randf_range(-1.,1.),randf_range(.25,3.15),randf_range(-4.45,5.54))
		var spin = Vector3(randf_range(-1.,1.),randf_range(-1.,1.),randf_range(-1.,1.))*7.
		var level = randf_range(.014,.041) if glass else randf_range(.098,.18)
		debris.append([part,tr.basis*impulse*speed,spin,0.,level,0,randf_range(6.,10.)])
	while debris.size()>392:
		debris.pop_front()[0].queue_free()


func _process(dt):
	if get_parent().offline and get_parent().menu.overlay and get_parent().menu.overlay.visible:
		return
	swing(dt)
	for i in range(debris.size()-1,-1,-1):
		var a = debris[i]
		var m = a[0]
		a[3] += dt
		if a[3] >= a[6]:
			m.queue_free()
			debris.remove_at(i)
			continue
		if a[3] > a[6]-1.:
			m.scale = Vector3.ONE*maxf(.001,a[6]-a[3])
		if a[5] == 3:
			continue
		a[1].y -= 14.*dt
		m.position += a[1]*dt
		m.rotation += a[2]*dt
		if m.position.y <= a[4]:
			m.position.y = a[4]
			a[5] += 1
			a[1] *= Vector3(.56,-.25,.56)
			a[2] *= .38
			m.rotation = Vector3(PI*.5, m.rotation.y, 0.)
			if a[1].y < .38:
				a[5] = 3


# Shipping lanes and overhead lifting frames, exclusive to the two sector modes.
const FREIGHT = [
	Vector3(-16,0,-12),Vector3(6,0,-14),Vector3(15,0,-14),Vector3(-17,0,-33),
	Vector3(20,0,-36),Vector3(8,0,-45),Vector3(-21,0,-53),Vector3(-10,0,-62),
	Vector3(14,0,-68),Vector3(13,0,-86),Vector3(-7,0,-87),Vector3(26,0,-49),
	Vector3(-35,0,-65),Vector3(-29,0,-81),Vector3(30,0,-26),Vector3(-27,0,-40)
]


func cargo():
	if live:
		for pair in [["indigo","335872"],["oxide","ad5436"],["moss","536651"]]:
			material(pair[0],"surfaces/rusty_painted_metal",pair[1],.35)
	for j in FREIGHT.size():
		var shade=["oxide","indigo","moss","indigo"][j%4]
		var count=2 if j in [2,4,11,12,13,14,15] else 1
		var h=2.58*count
		var cargo_box=solid(FREIGHT[j]+Vector3.UP*h*.5,Vector3(6.08,h,2.44),shade,PI*.5 if j%3==0 else 0.)
		if not live:
			continue
		for k in count:
			var y=(k+.5)*2.58-h*.5
			for side in [-1,1]:
				for i in 18:
					piece(cargo_box,Vector3((i-8.5)*.324,y,1.226*side),Vector3(.156,2.36,.068),shade)
				for d in [-1,1]:
					piece(cargo_box,Vector3(0,y+d*1.23,side*1.21),Vector3(6.12,.12,.115),"steel")
					piece(cargo_box,Vector3(d*3.,y,side*1.21),Vector3(.12,2.52,.13),"steel")
					piece(cargo_box,Vector3(d*3.05,y,side*.62),Vector3(.06,2.32,1.16),shade)
					piece(cargo_box,Vector3(d*3.115,y,side*.37),Vector3(.048,2.28,.063),"zinc")
				var glyph=Label3D.new()
				glyph.font=preload("res://art/Speed.ttf")
				glyph.text="N L    ·    %04d" % (1841+j*7+k)
				glyph.font_size=58
				glyph.pixel_size=.005
				glyph.outline_size=0
				glyph.modulate=Color("eee7cd")
				cargo_box.add_child(glyph)
				glyph.position=Vector3(-1.51*side,y+.51,side*1.267)
				glyph.rotation.y=0. if side==1 else PI
	for z in [-33.,-65.]:
		for x in [-36.,32.]:
			solid(Vector3(x,8.,z),Vector3(1.2,16.,1.4),"paint")
			piece(self,Vector3(x,1.,z),Vector3(1.36,2.,1.56),"steel")
		piece(self,Vector3(-2,16.,z),Vector3(69.8,.58,1.67),"paint")
		piece(self,Vector3(-2,18.1,z),Vector3(69.8,.27,1.6),"paint")
		if live:
			for i in 34:
				piece(self,Vector3(-35+i*2,17.,z),Vector3(.17,2.87,.31),"paint").rotation.z=.8 if i%2 else -.8
			var x=-24 if z==-33. else 20
			piece(self,Vector3(x,15.,z),Vector3(4.2,1.66,2.44),"steel")
			for d in [-1,1]:
				piece(self,Vector3(x+d*1.24,12.,z),Vector3(.046,4.6,.046),"steel")
			piece(self,Vector3(x,9.71,z),Vector3(3.6,.55,1.2),"paint")
