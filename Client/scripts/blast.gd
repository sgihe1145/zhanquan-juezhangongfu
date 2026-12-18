extends Node3D
## A short light pulse, independently rolling fire/smoke cards, dust and hot debris.
const CLOUD = preload("res://surfaces/plume.gdshader")
static var grain
var layers = []
var lamp
var age = 0.


static func texture():
	if grain:
		return grain
	var noise = FastNoiseLite.new()
	noise.seed = 4061
	noise.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	noise.frequency=.023
	noise.fractal_octaves=5
	noise.fractal_gain=.585
	grain = ImageTexture.create_from_image(noise.get_image(256,256))
	return grain


func ignite():
	lamp=OmniLight3D.new()
	add_child(lamp)
	lamp.omni_range=14
	lamp.position.y=.94
	lamp.light_color=Color("ffb461")
	lamp.light_energy=51.
	for i in 35:
		var hot = i<=12
		var flat = i>=25
		var a=i*2.39996
		var v=Vector3(cos(a),randf_range(.18,1.39),sin(a))
		if flat:
			v.y=.07
		var card=MeshInstance3D.new()
		card.mesh=QuadMesh.new()
		card.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		card.extra_cull_margin=10.
		var mat=ShaderMaterial.new()
		mat.shader=CLOUD
		mat.set_shader_parameter("noise_map",texture())
		mat.set_shader_parameter("phase",a)
		mat.set_shader_parameter("kind",0 if hot else (2 if flat else 1))
		card.material_override=mat
		add_child(card)
		layers.append([card,mat,v,randf_range(.34,.72) if hot else randf_range(2.35,3.64),randf_range(1.95,3.4)])
	sparks(true)
	sparks(false)
	advance(0.)


func sparks(hot):
	var sparks_node=CPUParticles3D.new()
	sparks_node.amount=95 if hot else 42
	sparks_node.lifetime=1.19 if hot else 1.75
	sparks_node.one_shot=true
	sparks_node.explosiveness=.986
	sparks_node.direction=Vector3.UP
	sparks_node.spread=86
	sparks_node.gravity=Vector3.DOWN*14.
	sparks_node.initial_velocity_min=3.6
	sparks_node.initial_velocity_max=18. if hot else 10.
	sparks_node.scale_amount_min=.6
	sparks_node.scale_amount_max=1.65
	sparks_node.particle_flag_align_y=hot
	sparks_node.angular_velocity_max=360. if not hot else 0.
	sparks_node.scale_amount_curve=Curve.new()
	sparks_node.scale_amount_curve.add_point(Vector2(0,1))
	sparks_node.scale_amount_curve.add_point(Vector2(.63,.51))
	sparks_node.scale_amount_curve.add_point(Vector2(1,0))
	var mesh=BoxMesh.new()
	mesh.size=Vector3(.014,.24,.014) if hot else Vector3(.073,.087,.045)
	var mat=StandardMaterial3D.new()
	mat.albedo_color=Color("ffce80" if hot else "4d3f35")
	mat.emission_enabled=hot
	mat.emission=Color("ff8a27")
	mat.emission_energy_multiplier=9.
	mesh.material=mat
	sparks_node.mesh=mesh
	add_child(sparks_node)
	sparks_node.position.y=.19
	sparks_node.restart()


func advance(dt):
	age+=dt
	lamp.light_energy=44.*exp(-age*9.6)
	for layer in layers:
		var t=age/layer[3]
		var card=layer[0]
		card.visible=t<1.
		if t>=1.:
			continue
		var vel=layer[2]
		var hot=layer[3]<1.
		var flat=vel.y<.1
		var f=1.-exp(-age*(8. if hot else 3.8))
		card.position=vel*f*(1.16 if hot else (4.34 if flat else 1.31))
		card.position.y+=.17+age*(.13 if flat else 1.32)
		card.position.x+=age*age*.21
		card.scale=Vector3.ONE*layer[4]*(.37+.76*f+(.65*t if not hot else -.22*t))
		if flat:
			card.scale.y*=.41
		layer[1].set_shader_parameter("fraction",t)
	if age>3.68:
		queue_free()


func _process(dt):
	advance(dt)
