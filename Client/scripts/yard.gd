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
		m.normal_scale = .74
		m.uv1_triplanar = true
		m.uv1_world_triplanar = true
		m.uv1_scale = Vector3.ONE * scale
		m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	m.roughness = .31 if shiny else .86
	m.metallic = .52 if shiny else .03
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


func panel(i, pos, angle):
	var finish = "brick" if i%2==0 else "chalk"
	var wall = solid(pos+Vector3.UP*1.8,Vector3(3.,3.6,.24),finish,angle)
	wall.set_meta("panel",panels.size())
	panels.append({"body":wall,"building":i,"finish":finish})
	piece(wall,Vector3(0,-1.6,0),Vector3(3.,.4,.31),"stone")
	piece(wall,Vector3(0,-.88,0),Vector3(3.,.12,.258),"paint")
	piece(wall,Vector3(-1.46,0,0),Vector3(.083,3.6,.29),"steel")
	piece(wall,Vector3(0,1.15,.138),Vector3(2.52,.76,.07),"steel")
	for k in 4:
		piece(wall,Vector3((k-1.5)*.61,1.15,.18),Vector3(.568,.654,.03),"window")
	piece(wall,Vector3(0,.746,.19),Vector3(2.61,.066,.18),"zinc")
	if live:
		var glyph = Label3D.new()
		wall.add_child(glyph)
		glyph.text = "%s-%02d" % [char(65+i),1+(panels.size()-1)%12]
		glyph.font = preload("res://art/Speed.ttf")
		glyph.font_size = 108
		glyph.pixel_size = .0048
		glyph.modulate = Color("e7ddbc")
		glyph.outline_size = 0
		glyph.position = Vector3(0,-.135,.126)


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
	damage.append(0)
	for side in [-1,1]:
		piece(roof,Vector3(0,.17,side*4.88),Vector3(15.74,.18,.11),"zinc")
		piece(roof,Vector3(side*7.81,.17,0),Vector3(.1,.18,9.7),"zinc")
		piece(roof,Vector3(side*4.,.53,1.6),Vector3(2.0,.78,1.36),"stone")
		for j in 6:
			piece(roof,Vector3(side*4.,.26+.103*j,2.3),Vector3(1.74,.056,.074),"steel")


func setup():
	live = DisplayServer.get_name() != "headless"
	if live:
		material("ground","world/asphalt_02","d9dadd",.19)
		material("brick","surfaces/painted_brick","c0c9cb",.47)
		material("chalk","surfaces/peeling_painted_wall","a88972",.35)
		material("stone","surfaces/cracked_concrete_wall","bbb8ad")
		material("steel","surfaces/rusty_painted_metal","595954",.47,true)
		material("zinc","world/dirty_concrete","c9cece",.27,true)
		material("paint","world/rough_plaster_03","f4a842")
		material("window","","405768",1.,true)
	solid(Vector3(-6,-.16,-44),Vector3(132,.32,235),"ground")
	for sign_x in [-1,1]:
		solid(Vector3(-6+sign_x*57,1.8,-44),Vector3(.3,3.6,221),"stone")
		solid(Vector3(-6,1.8,-44+sign_x*110),Vector3(114,3.6,.3),"stone")
		for j in 27:
			piece(self,Vector3(-5+sign_x*25,.003,-146+j*8),Vector3(.14,.008,4),"paint")
	for i in CENTRES.size():
		building(i,CENTRES[i])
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
	if live:
		scatter(p.body.global_transform,Vector2(3,3.6),p.finish,index,false)
		var light = OmniLight3D.new()
		add_child(light)
		light.position = p.body.position
		light.omni_range = 8.
		light.light_energy = 22.
		light.light_color = Color("ffd798")
		var tween = create_tween()
		tween.tween_property(light,"light_energy",0.,.24)
		tween.tween_callback(light.queue_free)
		dust(light.position)
	if damage[i] == 3:
		var roof = roofs[i]
		disable(roof)
		if live:
			var tr = roof.global_transform * Transform3D(Basis(Vector3.RIGHT,PI*.5),Vector3.ZERO)
			scatter(tr,Vector2(15.66,9.78),"steel",300+i,true)
			dust(roof.position)
	return true


func disable(body):
	body.visible = false
	body.collision_layer = 0


func dust(pos):
	var puff = CPUParticles3D.new()
	puff.one_shot = true
	puff.amount = 42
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
	falloff.gradient.colors = PackedColorArray([Color("d6beaab0"),Color("978e8000")])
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


func scatter(tr: Transform3D, size: Vector2, finish: String, index: int, roof: bool):
	var cutter = CUT.new(9083 + index)
	var fragments = cutter.fractureDelaunayRectangle(size,27 if roof else 15,.002)
	for shard in fragments:
		var st = SurfaceTool.new()
		st.begin(Mesh.PRIMITIVE_TRIANGLES)
		var tri = shard.centered_shape
		if (tri[1]-tri[0]).cross(tri[2]-tri[0]) > 0.:
			tri.reverse()
		for j in [0,1,2, 5,4,3, 0,3,4, 0,4,1, 1,4,5, 1,5,2, 2,5,3, 2,3,0]:
			var xy = tri[j%3]
			st.set_uv(xy)
			st.add_vertex(Vector3(xy.x,xy.y,.108 if j<3 else -.108))
		st.generate_normals()
		st.generate_tangents()
		var part = MeshInstance3D.new()
		part.mesh = st.commit()
		part.material_override = finishes[finish]
		add_child(part)
		var c = shard.centroid
		part.transform = tr * Transform3D(Basis.IDENTITY,Vector3(c.x,c.y,0.))
		var impulse = Vector3(randf_range(-1.,1.),randf_range(0.,2.8),randf_range(-4.8,4.8))
		if roof:
			impulse *= .22
		debris.append([part,tr.basis*impulse,Vector3(randf(),randf(),randf())*(1.1 if roof else 6.),0.])
	while debris.size()>240:
		debris.pop_front()[0].queue_free()


func _process(dt):
	for i in range(debris.size()-1,-1,-1):
		var a = debris[i]
		var m = a[0]
		a[3] += dt
		if a[3] >= 4.:
			m.queue_free()
			debris.remove_at(i)
			continue
		if a[3] > 3.:
			m.scale = Vector3.ONE*maxf(.001,4.-a[3])
		if m.position.y > .117 or a[1].y > 0.:
			a[1].y -= 14.*dt
			m.position += a[1]*dt
			m.rotation += a[2]*dt
			if m.position.y <= .116:
				m.position.y = .116
				m.rotation = Vector3(PI*.5, m.rotation.y, 0.)
				a[1] = Vector3.ZERO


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
