extends SceneTree
## Offline VFX screen test. Empty fictional arts building, no map, players or input.
## Run in Client with --fixed-fps 24 --script ../Tools/ScreenTest.gd -- output_directory [preview]
class SetPiece extends Node3D:
	var offline=false
	var fx=self
	func cue(_name,_level,_rate,_p):
		pass # soundtrack mixed separately

const Yard = preload("res://scripts/yard.gd")
const Room = preload("res://scripts/tour_spaces.gd")
var stage
var y
var h
var cam
var folder
var quick
var breakables=[]
var lead = 27
var index=0

func _initialize():
	go.call_deferred()

func lighting():
	var env=Environment.new()
	var we=WorldEnvironment.new()
	var sky=Sky.new()
	var pan=PanoramaSkyMaterial.new()
	pan.panorama=preload("res://world/sky.hdr")
	pan.energy_multiplier=1.08
	sky.sky_material=pan
	env.sky=sky
	env.background_mode=Environment.BG_SKY
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("d4e0f5")
	env.ambient_light_energy=.5
	env.reflected_light_source=Environment.REFLECTION_SOURCE_SKY
	env.tonemap_mode=Environment.TONE_MAPPER_ACES
	env.tonemap_exposure=.9
	env.tonemap_white=5.68
	env.ssao_enabled=true
	env.ssao_intensity=3.6
	env.ssao_radius=1.16
	env.ssao_power=1.6
	env.ssao_light_affect=.48
	env.glow_enabled=true
	env.glow_intensity=.43
	env.glow_strength=.77
	env.glow_hdr_threshold=1.22
	we.environment=env
	root.add_child(we)
	var sun=DirectionalLight3D.new()
	sun.rotation_degrees=Vector3(-29.,42.,0.)
	sun.light_color=Color("ffdfb6")
	sun.light_energy=1.87
	sun.shadow_enabled=true
	sun.directional_shadow_max_distance=32.
	sun.shadow_blur=1.33
	sun.shadow_normal_bias=.62
	root.add_child(sun)
	cam=Camera3D.new()
	root.add_child(cam)
	cam.current=true
	root.msaa_3d=Viewport.MSAA_DISABLED
	root.screen_space_aa=Viewport.SCREEN_SPACE_AA_FXAA
	RenderingServer.directional_shadow_atlas_set_size(2048,true)

func text_board(title,x,cy,z,scale_m,yaw=0.):
	var label=Label3D.new()
	h.add_child(label)
	label.font=preload("res://art/Speed.ttf")
	label.text=title
	label.outline_size=0
	label.position=Vector3(x,cy,z)
	label.rotation.y=yaw
	label.font_size=84
	label.pixel_size=scale_m
	label.modulate=Color("fff7e2")

func bay(cx,cy,brittle):
	var base=Vector3(cx,cy+.61,0)
	var low=y.solid(base,Vector3(3.,1.22,.24),"terra")
	var pane=y.solid(Vector3(cx,cy+2.254,0),Vector3(2.728,2.03,.039),"window")
	if brittle:
		var id=y.register(pane,"glass",Vector3(1.364,1.015,.021))
		y.panels.append({"body":low,"building":0,"pane":id,"finish":"terra","extent":Vector2(3.,1.22)})
	y.piece(low,Vector3(0,-.49,0),Vector3(3.,.24,.293),"stone")
	y.piece(low,Vector3(0,.616,0),Vector3(3.,.082,.466),"sill")
	for side in [-1.,1.]:
		y.piece(low,Vector3(side*1.42,1.663,0),Vector3(.16,2.08,.28),"terra")
		y.piece(low,Vector3(side*1.312,1.648,0),Vector3(.062,2.04,.128),"trim")
		y.piece(low,Vector3(side*.42,1.648,0),Vector3(.052,2.04,.123),"trim")
	for k in [.681,2.085,2.625]:
		y.piece(low,Vector3(0,k,0),Vector3(2.665,.062,.133),"trim")
	y.piece(low,Vector3(0,2.44,-.134),Vector3(2.64,.45+randf()*.33,.067),"blind")

func classroom():
	h.box("floor",0,-.107,-4.32,9.1,.214,8.64)
	h.box("plaster",0,1.89,-8.61,9.,3.78,.193)
	h.box("cream",0,.72,-8.46,9.,1.44,.146)
	h.box("skirt",0,.1,-8.36,9.,.2,.086)
	h.box("tile",0,3.555,-4.32,9.,.089,8.64)
	for n in 15:
		h.box("seam",0,3.497,-.6*n,9.,.035,.019)
		h.box("seam",.6*n-4.5,3.497,-4.32,.018,.035,8.64)
	for sign_x in [-1.,1.]:
		h.box("plaster",4.56*sign_x,1.875,-4.38,.154,3.75,8.7)
		for sign_z in [-1.,1.]:
			h.box("lamp",2.55*sign_x,3.406,-4.32+sign_z*2.03,1.45,.078,.28)
			h.box("metal",2.55*sign_x,3.46,-4.32+sign_z*2.03,1.52,.076,.32)
		h.light(2.9*sign_x,-3.81,1.55)
	h.box("metal",-4.438,1.69,-4.61,.102,1.62,4.83)
	h.box("board",-4.36,1.69,-4.61,.07,1.52,4.715)
	h.box("metal",-4.318,.89,-4.61,.193,.046,4.81)
	h.box("blue",-4.411,2.97,-4.61,.116,.315,3.29)
	text_board("N O R T H L I N E     /     A R T S",-4.33,2.97,-4.61,.00228,PI/2.)
	h.box("oak",-3.29,.455,-4.62,.81,.91,1.926)
	h.box("wood",-3.29,.944,-4.62,.88,.068,2.01)
	h.bookcase(-3.985,-7.54)
	h.palm(-3.88,-1.05,2.)
	for i in 5:
		for j in 4:
			var desk=Room.DESK.instantiate()
			h.add_child(desk)
			desk.position=Vector3(-1.626+1.338*j,.002,-2.26-i*1.272)
			desk.rotation.y=-PI*.5+randf_range(-.06,.06)
			if i>0 and (i+j)%3==0:
				h.box("blue" if i%2 else "white",desk.position.x-.12,.79,desk.position.z,.233,.023,.303,false,randf_range(-.22,.22))
			if i==0:
				breakables.append([desk,desk.position,float(j)])
	h.finish()

func construct():
	stage=SetPiece.new()
	root.add_child(stage)
	y=Yard.new()
	stage.add_child(y)
	y.palette()
	y.damage=[0]
	h=Room.new()
	y.add_child(h)
	h.solids=StaticBody3D.new()
	h.add_child(h.solids)
	h.rng.seed=264
	h.visuals=true
	h.palette()
	y.material("terra","surfaces/painted_brick","f1ac85",.46)
	y.finishes.terra.albedo_color=Color(1.34,.51,.31)
	y.material("sill","world/dirty_concrete","f2e8d9",.41)
	y.material("trim","","3f494b",1.,true)
	y.material("blind","","7a948f")
	y.material("path","world/concrete_pavement_02","bbb4ae",.18)
	y.finishes.window.albedo_color=Color("6188a257")
	y.piece(y,Vector3(0,-.14,11.2),Vector3(71,.28,22.4),"path")
	for j in range(-5,6):
		var cx=j*3.
		for floor_id in 3:
			var cy=floor_id*3.82
			bay(cx,cy,abs(j)<=1 and floor_id==0)
			y.piece(y,Vector3(cx,cy+3.54,.013),Vector3(3.,.568,.353),"terra")
			y.piece(y,Vector3(cx,cy+3.68,.157),Vector3(3.,.194,.354),"sill")
			if abs(j)>1 or floor_id>0:
				y.piece(y,Vector3(cx,cy+2.,-1.25),Vector3(3.01,3.9,.22),"trim")
		y.piece(y,Vector3(cx,1.9,16.),Vector3(3.,4.9,.31),"terra")
		y.piece(y,Vector3(cx,4.39,16.),Vector3(3.,.246,.51),"sill")
		if j%2==0:
			y.piece(y,Vector3(cx,2.1,15.7),Vector3(4.98,2.5,.131),"window")
			for w in range(-3,4):
				y.piece(y,Vector3(cx+w*.832,2.1,15.54),Vector3(.059,2.66,.172),"sill")
	for j in range(-2,3):
		y.piece(y,Vector3(4.5+j*9.,5.64,.1),Vector3(.43,11.3,.498),"sill")
		y.piece(y,Vector3(4.5+j*9.,.345,.125),Vector3(.478,.69,.564),"stone")
	y.piece(y,Vector3(-6.036,1.68,.147),Vector3(2.72,3.36,.34),"trim")
	for sx in [-1.,1.]:
		y.piece(y,Vector3(-6.036+sx*.57,1.369,.36),Vector3(1.102,2.64,.09),"stone")
		y.piece(y,Vector3(-6.036+sx*.57,1.704,.419),Vector3(.92,1.716,.039),"window")
		y.piece(y,Vector3(-6.036+sx*.17,1.239,.521),Vector3(.056,.45,.076),"sill")
	y.piece(y,Vector3(-6.03,3.508,.907),Vector3(3.836,.21,1.86),"trim")
	text_board("A R T S     /     0 4",-6.012,3.014,.321,.00218)
	h.palm(-7.76,1.,2.8)
	h.palm(5.47,.914,2.59)
	classroom()

func blast():
	seed(4087)
	var p=Vector3(0,.93,.05)
	y.launch(5,0,p,Vector3.ZERO)
	y.finish_throw(5,p)
	for id in y.affected(p):
		if id>=1000:y.destroy_prop(id-1000)
		else:y.fracture(id)

func animate(t,inside):
	var k=0. if t<0. else exp(-t*5.)
	var x=Vector3(.053*sin(64.*t),.11*cos(53.*t),.21*cos(32.*t))*k
	var a=clampf((t+1.25)/5.5,0.,1.)
	if inside:
		cam.position=Vector3(3.61-a*.41,1.49,-6.32+a*.48)+x
		cam.look_at(Vector3(-1.18,1.365,-1.42))
		cam.fov=59.
	else:
		cam.position=Vector3(-6.15+a*4.31,1.86-a*.38,10.82-3.54*a)+x
		cam.look_at(Vector3(-.75+.49*a,2.31-a*.84,0))
		cam.fov=47.-a*3.5
	cam.rotate_object_local(Vector3.BACK,k*.021*sin(t*37.))
	if t<=0.:return
	for d in breakables:
		var f=1.-exp(-t*(4.-abs(d[2]-1.45)))
		var v=Vector3((d[2]-1.5)*.326, .44*(1.-abs(d[2]-1.5)*.47)*abs(sin(t*7.))*exp(-t*3.41),-.51+abs(d[2]-1.5)*.188)
		d[0].position=d[1]+v*f
		d[0].rotation.y=-PI*.5+(1.5-d[2])*.302*f
		d[0].rotation.x=sin(t*9.)*.45*exp(-3.*t)

func go():
	var args=OS.get_cmdline_user_args()
	folder=args[0]
	quick=args.has("preview")
	lighting()
	for shot in 2:
		seed(920)
		breakables.clear()
		construct()
		animate(-1.,shot==1)
		await process_frame
		await process_frame
		var t=-lead/24. if shot==0 else -.625
		var lit=false
		var count=126 if shot==0 else 132
		for frame in (6 if quick else count):
			if quick:
				t=[-.05,0.,.12,.24,.56,2.48][frame]
			if t>=-.00001 and not lit:
				blast()
				lit=true
			var speed=1. if (shot==0 or t<-.05) else (.333333 if t<.95 else .85)
			Engine.time_scale=speed if not quick else 1.
			animate(t,shot==1)
			await RenderingServer.frame_post_draw
			var file=folder.path_join("%04d.jpg"%index)
			if root.get_texture().get_image().save_jpg(file,.97)!=OK:
				printerr("write failed: "+file)
				quit(1)
				return
			if index%12==0 or quick:print("frame ",index," t=",t,"  ",Time.get_ticks_msec())
			index+=1
			t+=speed/24.
			await process_frame
		stage.queue_free()
		Engine.time_scale=1.
		await process_frame
	quit()
