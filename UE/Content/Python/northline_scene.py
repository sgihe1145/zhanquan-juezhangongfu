"""UE 5.5 editor only. Builds (or opens) a level using files shipped next to the uproject."""
from pathlib import Path
import json
import unreal as ue

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Import'
BASE = '/Game/Generated'
MAP = BASE + '/WinterCourt'
LIB = ue.EditorAssetLibrary
TOOLS = ue.AssetToolsHelpers.get_asset_tools()
MEL = ue.MaterialEditingLibrary
PROP = ue.MaterialProperty
def set_props(obj, **values):
    for key, value in values.items():
        obj.set_editor_property(key, value)
    return obj

def load_import(path, folder, options=None):
    destination = BASE + '/' + folder
    target = destination + '/' + path.stem
    if LIB.does_asset_exist(target):
        return LIB.load_asset(target)
    task = set_props(ue.AssetImportTask(), filename=str(path), destination_path=destination,
                     destination_name=path.stem, automated=True, save=True, replace_existing=False)
    if options is not None:
        set_props(task, options=options)
    TOOLS.import_asset_tasks([task])
    if LIB.does_asset_exist(target):
        return LIB.load_asset(target)
    for ref in task.get_editor_property('imported_object_paths'):
        asset = LIB.load_asset(ref)
        if isinstance(asset, (ue.Texture2D, ue.StaticMesh)):
            return asset
    raise RuntimeError('No asset created for ' + str(path))

def texture(name):
    tex = load_import(SOURCE / 'Textures' / (name + '.jpg'), 'Surfaces')
    if name.endswith('_nor_gl'):
        set_props(tex, compression_settings=ue.TextureCompressionSettings.TC_NORMALMAP,
                  srgb=False, flip_green_channel=True)
    else:
        set_props(tex, compression_settings=ue.TextureCompressionSettings.TC_DEFAULT, srgb=False)
    LIB.save_loaded_asset(tex, False)
    return tex

def make_material(key, specs, textures):
    name = 'M_' + key
    folder = BASE + '/Materials'
    if LIB.does_asset_exist(folder + '/' + name):
        return LIB.load_asset(folder + '/' + name)
    mat = TOOLS.create_asset(name, folder, ue.Material, ue.MaterialFactoryNew())
    def node(type_name, x, y, **props):
        klass = getattr(ue, 'MaterialExpression' + type_name)
        return set_props(MEL.create_material_expression(mat, klass, x, y), **props)
    def wire(src, dst, pin, output=''):
        if not MEL.connect_material_expressions(src, output, dst, pin):
            raise RuntimeError('Could not wire ' + key + '/' + pin)
    def finish(src, prop):
        if not MEL.connect_material_property(src, '', prop):
            raise RuntimeError('Could not wire ' + key + ' material property ' + str(prop))
    def scalar(parameter, value, y):
        return node('ScalarParameter',-340,y,parameter_name=parameter,default_value=float(value))
    vertex = node('VertexColor',-865,-460)
    set_props(mat,two_sided=key in ('Twig', 'Acrylic', 'Metal', 'Timber', 'Plain', 'Roof', 'Powder'))
    if key == 'Acrylic':
        set_props(mat,blend_mode=ue.BlendMode.BLEND_TRANSLUCENT)
        finish(scalar('Opacity',0.195,630),PROP.MP_OPACITY)
    if key not in specs:
        finish(vertex,PROP.MP_BASE_COLOR)
        finish(scalar('Roughness',.86 if key=='Twig' else .12,315),PROP.MP_ROUGHNESS)
    else:
        tex, tile, mean, strength, roughness, relief, kind = specs[key]
        uv = node('TextureCoordinate',-1920,0,u_tiling=1./tile,v_tiling=1./tile)
        def sample(suffix, sampler, y):
            a = node('TextureSample',-1650,y,texture=textures[tex+suffix],sampler_type=sampler)
            wire(uv,a,'UVs')
            return a
        diffuse=sample('_diff',ue.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR,-215)
        normal=sample('_nor_gl',ue.MaterialSamplerType.SAMPLERTYPE_NORMAL,335)
        # Preserve per-face paint tint and map the average photographed luminance to 1.
        amp=node('Multiply',-1290,-115,const_b=float(strength))
        wire(diffuse,amp,'A','G')
        bias=node('Add',-1040,-115,const_b=float(1.0-mean*strength))
        wire(amp,bias,'A')
        shade=node('Multiply',-560,-260)
        wire(vertex,shade,'A')
        wire(bias,shade,'B')
        finish(shade, PROP.MP_BASE_COLOR)
        finish(scalar('Roughness',roughness,65),PROP.MP_ROUGHNESS)
        metal = .46 if kind in (3,4) else .28 if kind in (5,10) else .0
        finish(scalar('Metallic',metal,240),PROP.MP_METALLIC)
        flat=node('Constant3Vector',-1250,700,constant=ue.LinearColor(0.,0.,1.,1.))
        lerp=node('LinearInterpolate',-758,460,const_alpha=float(relief))
        wire(flat,lerp,'A')
        wire(normal,lerp,'B')
        finish(lerp,PROP.MP_NORMAL)
    MEL.recompile_material(mat)
    LIB.save_loaded_asset(mat,False)
    return mat

def static_mesh(item, materials):
    ui = set_props(ue.FbxImportUI(),automated_import_should_detect_type=False,
        mesh_type_to_import=ue.FBXImportType.FBXIT_STATIC_MESH,
        import_mesh=True,import_as_skeletal=False,import_animations=False,
        import_textures=False,import_materials=False)
    settings = ui.get_editor_property('static_mesh_import_data')
    set_props(settings,combine_meshes=True,auto_generate_collision=False,convert_scene=True,
              force_front_x_axis=False,convert_scene_unit=True,generate_lightmap_u_vs=False,
              transform_vertex_to_absolute=True,build_nanite=False,
              vertex_color_import_option=ue.VertexColorImportOption.REPLACE,
              reorder_material_to_fbx_order=True,import_uniform_scale=1.0)
    mesh=load_import(SOURCE/'Meshes'/(item['name']+'.fbx'), 'Meshes', ui)
    slots=mesh.get_editor_property('static_materials')
    if len(slots)!=len(item['slots']):
        ue.log_warning('Check material slot order on '+item['name'])
    for i,slot in enumerate(slots):
        key=str(slot.get_editor_property('material_slot_name'))
        if key not in materials:
            key=item['slots'][i]
        mesh.set_material(i,materials[key])
    body=mesh.get_editor_property('body_setup')
    if body:
        set_props(body,collision_trace_flag=ue.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
    LIB.save_loaded_asset(mesh,False)
    return mesh

def spawn(cls,label,p=(0.,0.,0.),r=None):
    actors=ue.get_editor_subsystem(ue.EditorActorSubsystem)
    actor=actors.spawn_actor_from_class(cls, ue.Vector(*p), r or ue.Rotator())
    if not actor:
        raise RuntimeError('Could not spawn '+label)
    actor.set_actor_label(label)
    return actor

def daylight():
    spawn(ue.SkyAtmosphere,'Winter | Atmosphere')
    sun=spawn(ue.DirectionalLight,'Winter | Sun',(0.,0.,1800.),ue.Rotator(pitch=-32.,yaw=59.,roll=0.))
    comp=sun.get_component_by_class(ue.DirectionalLightComponent)
    comp.set_mobility(ue.ComponentMobility.MOVABLE)
    comp.set_intensity(6.7)
    comp.set_atmosphere_sun_light(True)
    comp.set_light_source_angle(4.5)
    set_props(comp, use_temperature=True,temperature=5360.)
    sky=spawn(ue.SkyLight,'Winter | Skylight',(0.,0.,2000.))
    capture=sky.get_component_by_class(ue.SkyLightComponent)
    capture.set_mobility(ue.ComponentMobility.MOVABLE)
    capture.set_intensity(1.22)
    haze=spawn(ue.ExponentialHeightFog,'Winter | Haze',(0.,0.,125.))
    fog=haze.get_component_by_class(ue.ExponentialHeightFogComponent)
    set_props(fog,fog_density=.032,fog_height_falloff=.19,start_distance=1350.)
    capture.recapture_sky()

def open_or_build():
    level = ue.get_editor_subsystem(ue.LevelEditorSubsystem)
    if (ROOT / 'Content/Generated/WinterCourt.umap').exists() or LIB.does_asset_exist(MAP):
        if not level.load_level(MAP):
            ue.log_warning('Northline | Open '+MAP+' in Content Browser.')
        return
    data=json.loads((SOURCE/'manifest.json').read_text(encoding='utf-8'))
    specs=data['finishes']
    names={f[0]+end for f in specs.values() for end in ('_diff','_nor_gl')}
    inputs=[SOURCE/'Textures'/(key+'.jpg') for key in names]
    inputs.extend(SOURCE/'Meshes'/(m['name']+'.fbx') for m in data['geometry'])
    for f in inputs:
        if not f.is_file():
            raise FileNotFoundError(str(f))
    for folder in ['Surfaces','Meshes','Materials']:
        LIB.make_directory(BASE+'/'+folder)
    textures={key:texture(key) for key in sorted(names)}
    materials={k:make_material(k,specs,textures) for k in sorted(set(specs)|{'Twig','Acrylic'})}
    entries=[(row['name'],static_mesh(row,materials)) for row in data['geometry']]
    if not level.new_level(MAP):
        raise RuntimeError('Unable to create '+MAP)
    for label,mesh in entries:
        actor=spawn(ue.StaticMeshActor,label)
        component=actor.get_component_by_class(ue.StaticMeshComponent)
        component.set_static_mesh(mesh)
    spawn(ue.PlayerStart,'Courtyard | Start',(0.,0.,170.),ue.Rotator(yaw=-55.))
    try:
        daylight()
        ue.EditorLevelLibrary.set_level_viewport_camera_info(
            ue.Vector(540.,-3660.,398.),ue.Rotator(yaw=77.6,pitch=-.4))
    finally:
        if not level.save_current_level():
            ue.log_error('Please save '+MAP+' manually.')
    ue.log('Northline | Built '+MAP+' with '+str(len(entries))+' static meshes.')
