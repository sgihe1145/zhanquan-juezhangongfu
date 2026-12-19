extends Node3D
## Stand-alone, non-combat exhibits. The virtual interiors do not encode a real floor plan.
const DESK = preload("res://interior/Desk.glb")
const PLANT = preload("res://interior/Palm.glb")
const FINISH = preload("res://interior/terrazzo.gdshader")
const NAMES = ["穹顶楼", "北连廊", "北楼", "东翼", "南楼", "南侧翼", "南连廊", "西楼", "西南翼", "中央门厅", "活动楼", "活动楼门厅", "侧厅", "礼堂", "蓝顶楼", "保安亭"]
const THEMES = [0,1,0,2,3,0,4,2,3,1,4,1,2,5,4,6]
const TYPES = ["普通教室","阅览室","美术室","自习室","活动室","报告厅","值班室"]
const CENTRES = [Vector2(-18, -38),Vector2(3,-48),Vector2(6,-71),Vector2(24,-72),Vector2(-18,36),
	Vector2(6,55),Vector2(7,38),Vector2(-48,-31),Vector2(-48,31),Vector2(-47,0),
	Vector2(43,-10),Vector2(35,-14),Vector2(34,8),Vector2(30,39),Vector2(34,-124),Vector2(-62,-65)]
const HEIGHT = 3.54
var visuals
var room = 0
var theme = 0
var solids
var batches = {}
var finishes = {}
var length = 0.
var origin = Vector3.ZERO
var eye = Vector3.ZERO
var rot = Vector2.ZERO
var rng = RandomNumberGenerator.new()


func material(key, colour, rough=.67, glow=0.,metal=0.):
	var mat = StandardMaterial3D.new()
	mat.albedo_color = Color(colour)
	mat.roughness = rough
	mat.metallic = metal
	if glow>0.:
		mat.emission_enabled = true
		mat.emission = mat.albedo_color
		mat.emission_energy_multiplier = glow
	finishes[key] = mat


func palette():
	material("plaster","f0e7d9",.81)
	material("cream","cfc9ba",.48)
	material("tile","eae7db")
	material("seam","777873")
	material("skirt","262629",.29)
	material("door","382d27",.39)
	material("panel","2a201d",.43)
	material("metal","adaea5",.27,.0,.79)
	material("white","fdfbf0")
	material("blue","255672")
	material("poster","42799a")
	material("board","24453f",.59)
	material("lamp","fff1d5",.3,1.84)
	material("wood","bb9063",.41)
	material("oak","734a31",.39)
	material("amber","ba6337")
	material("blind","708eaa",.67)
	material("leaf","2f5328")
	material("leaf2","486930")
	material("leaf3","67813e")
	material("glass","b7daeb20",.14)
	finishes.glass.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
	finishes.glass.metallic=.19
	var stone = ShaderMaterial.new()
	stone.shader=FINISH
	stone.set_shader_parameter("tile",preload("res://interior/tile_diff.jpg"))
	stone.set_shader_parameter("grain",preload("res://interior/tile_nor_gl.jpg"))
	finishes.floor=stone
	for mat in [finishes.plaster,finishes.tile]:
		mat.normal_enabled=true
		mat.normal_texture=preload("res://world/rough_plaster_03_nor_gl.jpg")
		mat.normal_scale=.18
		mat.uv1_triplanar=true
		mat.uv1_world_triplanar=true


func box(key,x,y,z,w,h,d,solid=false,angle=0.):
	var size=Vector3(w,h,d)
	var tr=Transform3D(Basis(Vector3.UP,angle),Vector3(x,y,z))
	if solid:
		var obstacle=CollisionShape3D.new()
		obstacle.shape=BoxShape3D.new()
		obstacle.shape.size=size
		obstacle.transform=tr
		solids.add_child(obstacle)
	if visuals and key:
		if not batches.has(key):
			batches[key]=[]
		batches[key].append(tr.scaled_local(size))


func finish():
	for key in batches:
		var node=MultiMeshInstance3D.new()
		var mm=MultiMesh.new()
		mm.transform_format=MultiMesh.TRANSFORM_3D
		mm.mesh=BoxMesh.new()
		mm.mesh.material=finishes[key]
		mm.instance_count=batches[key].size()
		for i in mm.instance_count:
			mm.set_instance_transform(i,batches[key][i])
		node.multimesh=mm
		if key=="glass":
			node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(node)
	batches.clear()


func ceiling_light(x,z):
	if not visuals:
		return
	for n in 2:
		var obj=MeshInstance3D.new()
		var ring=CylinderMesh.new()
		ring.top_radius=.232-.023*n
		ring.bottom_radius=.232-.023*n
		ring.height=.054-.024*n
		obj.mesh=ring
		obj.material_override=finishes.metal if n==0 else finishes.lamp
		obj.position=Vector3(x,3.48-.037*n,z)
		add_child(obj)


func light(x,z,energy):
	if not visuals:return
	var source=OmniLight3D.new()
	source.position=Vector3(x,2.81,z)
	source.light_color=Color("ffe5c8")
	source.omni_range=5.7
	source.omni_attenuation=.78
	source.light_energy=energy*.93
	add_child(source)


func hall_wall(x,mid,span):
	box("plaster",x,1.77,mid,.22,HEIGHT,span,true)
	for s in [-1.,1.]:
		box("cream",x+.121*s,.64,mid,.025,1.27,span)
		box("skirt",x+.143*s,.082,mid,.046,.164,span)
		box("skirt",x+.142*s,1.28,mid,.027,.035,span)
		box("metal",x+.149*s,1.302,mid,.021,.012,span)
		for j in int(span/.755):
			box("seam",x+.135*s,.69,mid-span/2.+(j+1)*.755,.006,1.076,.004)


func leaf_door(x,z,n):
	# The glazed leaf stands open into the room. Its collision follows the panel.
	for side in [-1,1]:
		box("door",x,1.17,z+.716*side,.285,2.34,.105)
		box("metal",x+.147,1.17,z+.717*side,.018,2.34,.019)
	box("door",x,2.344,z,.285,.09,1.53)
	box("glass",x,2.553,z,.036,.334,1.35)
	box("door",x,2.757,z,.26,.068,1.53)
	box("plaster",x,3.167,z,.22,.754,1.53)
	box("skirt",x,.008,z,.288,.016,1.4)
	var dx=x-.654
	var dz=z-.628
	box("",dx,1.16,dz,1.314,2.31,.084,true)
	box("door",dx,.457,dz,1.32,.91,.09)
	box("door",dx,2.049,dz,1.32,.52,.09)
	for s in [-1.,1.]:
		box("door",dx+.472*s,1.35,dz,.377,.91,.09)
		for y in [.451,2.047]:
			box("panel",dx+.301*s,y,dz+.049,.514,.58 if y<1 else .312,.012)
		box("metal",dx+.285*s,1.35,dz+.05,.019,.9,.016)
	box("glass",dx,1.35,dz,.56,.912,.017)
	box("metal",dx-.519,1.024,dz+.061,.076,.272,.034)
	box("metal",dx-.46,1.093,dz+.137,.194,.027,.037)
	for h in [.25,1.09,2.04]:
		box("metal",x-.127,h,dz,.052,.116,.073)
	box("blue",x+.334,2.285,z+.814,.47,.318,.052)
	if visuals:
		var label=Label3D.new()
		label.text="%d%02d" % [1+room,n+1]
		label.position=Vector3(x+.345,2.292,z+.848)
		label.pixel_size=.0021
		label.font_size=61
		label.outline_size=0
		label.modulate=Color("fff9e8")
		label.font=preload("res://art/Speed.ttf")
		add_child(label)


func framed(x,z):
	box("metal",x,1.964,z,.067,1.128,.894)
	box("white",x+.039,1.964,z,.023,1.063,.836)
	box("blue",x+.055,2.418,z,.011,.123,.804)
	box("poster",x+.055,1.543,z,.011,.148,.804)
	for i in 9:
		box("blue",x+.059,2.179-.053*i,z+.017,.01,.012,.3+rng.randf()*.367)


func glass_wall(x,z,w):
	box("cream",x,.434,z,.237,.864,w,true)
	box("skirt",x,.093,z,.26,.186,w)
	box("plaster",x,3.254,z,.21,.568,w)
	box("white",x,.869,z,.41,.067,w)
	box("glass",x,1.955,z,.02,2.098,w,true)
	for k in 4:
		box("white",x,1.965,z+w*(float(k)/3.-.5),.142,2.146,.076)
	for y in [.93,2.47,2.976]:
		box("white",x,y,z,.15,.077,w)
	box("blind",x-.088*signf(x),2.933,z,.077,.278,w-.041)


func palm(x,z,h):
	box("",x,.301,z,.53,.595,.53,true)
	if not visuals:return
	var tree=PLANT.instantiate()
	add_child(tree)
	tree.scale=Vector3.ONE*h/254.28
	tree.position=Vector3(x,0,z)
	tree.rotation.y=rng.randf()*PI
	# Additional feathered fronds at corridor height.
	var st=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in 12:
		var phi=2.4*i
		var v=Vector3(cos(phi),0,sin(phi))
		var side=v.cross(Vector3.UP)
		var scale_h=h*rng.randf_range(.59,1.03)
		var prev=Vector3(x,.33*h,z)
		for k in range(1,23):
			var t=k/22.
			var mid=Vector3(x,.33*h+scale_h*(t-.324*t*t),z)+v*.44*h*t*t
			var w=side*.009
			for q in [prev-w,prev+w,mid+w,prev-w,mid+w,mid-w]:
				st.set_color(Color("466032"))
				st.add_vertex(q)
			if k>8:
				for s in [-1.,1.]:
					var end=mid+v*.33+side*s*.312*sin(PI*t)-Vector3.UP*.269
					var u=mid.lerp(end,.46)+Vector3.UP*.126
					var shade=Color(["264329","496431","304f2a","415a2a"][rng.randi()%4])
					var delta=Vector3.UP*.027+v*.024
					for q in [mid,u-delta,u+delta,u+delta,u-delta,end]:
						st.set_color(shade)
						st.add_vertex(q)
			prev=mid
	st.generate_normals()
	var leaves=MeshInstance3D.new()
	leaves.mesh=st.commit()
	var m=StandardMaterial3D.new()
	m.cull_mode=BaseMaterial3D.CULL_DISABLED
	m.vertex_color_use_as_albedo=true
	leaves.material_override=m
	add_child(leaves)


func bookcase(x,z):
	box("oak",x,1.117,z,.38,2.234,2.08,true)
	for n in 5:
		for k in 22:
			var colour=["blue","amber","paper","cream","door","poster","board"][rng.randi()%7]
			var height=rng.randf_range(.234,.35)
			box("white" if colour=="paper" else colour,x+.191,.17+.395*n+height*.5,z-.92+.087*k,.24,height,.076)
		box("wood",x+.16,.128+.395*n,z,.32,.052,2.04)


func classroom(z,n):
	var kind=theme if n==0 else (theme+n)%5
	var width=7.8
	var front=z-width*.5+.13
	box("plaster",-5.621,HEIGHT*.5,z-width*.5,7.67,HEIGHT,.16,true)
	for k in [-1,1]:
		box("skirt",-5.616,.087,z+k*3.786,7.56,.172,.056)
	box("metal",-5.63,1.71,front,4.63,1.494,.102)
	box("board" if kind!=2 else "white",-5.63,1.71,front+.061,4.526,1.402,.042)
	box("metal",-5.63,.973,front+.121,4.629,.047,.211)
	for k in [-1,1]:
		box("white",-5.63+2.128*k,1.691,front+.099,.013,1.28,.016)
	box("blue",-5.61,2.812,front,1.84,.276,.061)
	if visuals:
		var lab=Label3D.new()
		lab.text="W A R   D O G     /     %02d"%(n+1)
		lab.font=preload("res://art/Speed.ttf")
		lab.pixel_size=.00193
		lab.font_size=52
		lab.outline_size=0
		lab.position=Vector3(-5.61,2.813,front+.035)
		add_child(lab)
	box("oak",-5.54,.477,front+1.,1.844,.94,.753,true)
	box("wood",-5.54,.965,front+1.,1.941,.061,.832)
	box("white",-5.17,1.017,front+1.,.321,.049,.253)
	for col in [-1,0,1]:
		var dx=-5.6+col*1.93
		for k in [-1,1]:
			box("lamp",dx,3.419,z+1.83*k,.228,.072,1.363)
	for step in range(3):
		glass_wall(-9.4,z+(step-1)*2.6,2.6)
	light(-5.38,z,1.61)
	if kind==1:
		bookcase(-8.91,z+.29)
		for k in [-1.,1.]:
			box("oak",-5.52,.381,z+1.34*k,2.791,.762,.885,true)
			box("wood",-5.52,.781,z+1.34*k,2.98,.071,.961)
			for j in [-1,0,1]:
				box("blue",-5.52+j*.991,.356,z+1.34*k+.931,.491,.711,.421,true)
				for r in 3:box(["amber","blue","white"][r],-5.52+j*.991,.845+r*.045,z+1.34*k,.226,.041,.309)
	elif kind==4:
		for k in [-1.,1.]:
			box("blue",-5.92,.811,z+1.42*k,2.74,.087,1.525,true)
			box("white",-5.92,.939,z+1.42*k,.033,.171,1.563)
			for j in [-1,1]:box("skirt",-5.92+j*.92,.392,z+1.42*k,.104,.784,1.31)
		bookcase(-8.935,z+1.213)
	else:
		var cols=6 if kind==5 else (3 if kind==2 else 5)
		for row in range(4):
			for col in cols:
				var px=-5.59+(col-(cols-1)*.5)*(5.05/(cols-1))
				var pz=front+2.68+row*1.205
				box("",px,.38,pz,.71,.762,.783,true)
				if visuals:
					var desk=DESK.instantiate()
					add_child(desk)
					desk.position=Vector3(px,.001,pz-.094)
					desk.rotation.y=PI+rng.randf_range(-.026,.026)
				if (row+col+n)%3==1:
					box("blue" if kind==3 else "white",px,.789,pz-.149,.244,.022,.194,false,rng.randf_range(-.17,.17))
				if kind==2:
					box("wood",px,.981,pz-.18,.365,.432,.065)
					box("white",px,1.,pz-.144,.31,.356,.02)
	palm(-8.816,front+.82,1.65)


func build(index):
	room=posmod(index,NAMES.size())
	theme=THEMES[room]
	visuals=DisplayServer.get_name()!="headless"
	rng.seed=7823+room
	solids=StaticBody3D.new()
	add_child(solids)
	if visuals:palette()
	# Exhibits use the same free-walk controls, in a separate, elevated scene.
	if theme==6:
		box("floor",0,-.083,0,4.6,.166,4.6,true)
		box("tile",0,3.175,0,4.62,.166,4.62,true)
		for k in [-1,1]:
			glass_wall(k*2.23,0,4.46)
			box("plaster",0,1.5,2.19*k,4.51,3.,.18,true)
		box("oak",.1,.397,-.72,2.89,.794,.81,true)
		box("wood",.1,.814,-.72,3.03,.056,.942)
		box("skirt",0,1.16,-.89,.641,.431,.051)
		box("blue",0,1.16,-.861,.61,.399,.009)
		box("metal",0,.947,-.89,.128,.214,.057)
		box("skirt",0,.865,-.496,.441,.027,.191)
		bookcase(-1.91,-.67)
		palm(1.51,-1.55,1.61)
		light(0.,.63,2.1)
		eye=Vector3(.3,.052,1.52)
		finish()
		return
	var count=[3,2,3,2,2,1][theme]
	length=7.8*count
	eye=Vector3(-.36,.052,-.93)
	box("floor",-3.86,-.113,-length*.5,11.36,.226,length,true)
	box("tile",-3.86,HEIGHT+.06,-length*.5,11.36,.122,length,true)
	box("plaster",-3.86,1.77,.01,11.36,HEIGHT,.178,true)
	box("plaster",-3.86,1.77,-length,11.36,HEIGHT,.178,true)
	box("panel",-4.69,1.18,-length+.1,1.41,2.36,.147)
	for x in range(20):
		box("seam",1.79-x*.6,HEIGHT-.014,-length*.5,.016,.032,length)
	for z in range(13*count):
		box("seam",-3.86,HEIGHT-.014,-.6*z,11.36,.032,.016)
	for n in count:
		var z=-7.8*n
		hall_wall(-1.8,z-1.69,3.38)
		hall_wall(-1.8,z-6.34,2.92)
		leaf_door(-1.8,z-4.13,n)
		framed(-1.79,z-2.26)
		framed(-1.79,z-5.88)
		for k in range(3):
			glass_wall(1.79,z-1.3-2.6*k,2.6)
		for k in range(2):
			ceiling_light(0,z-1.95-k*3.9)
		light(.04,z-3.47,1.31)
		for k in [-1,1]:
			box("plaster",1.59*k,1.77,z-.2,.34,HEIGHT,.36,true)
			box("cream",1.59*k,.64,z-.2,.36,1.28,.38)
			box("skirt",1.59*k,.073,z-.2,.4,.15,.41)
			box("skirt",1.59*k,1.294,z-.2,.387,.045,.4)
		palm(1.214,z-3.124,2.43 if n==0 else 2.06)
		classroom(z-3.9,n)
	box("door",0.,1.26,-length+.138,2.83,2.52,.11)
	for k in [-1,1]:
		box("glass",k*.618,1.57,-length+.2,1.03,1.33,.057)
		box("metal",k*.12,1.19,-length+.23,.036,.491,.086)
	box("blue",0.,2.91,-length+.14,1.14,.292,.14)
	box("lamp",0.,2.91,-length+.22,.69,.043,.013)
	finish()
