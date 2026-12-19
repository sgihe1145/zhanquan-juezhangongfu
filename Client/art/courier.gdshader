shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform vec3 pigment:source_color;
uniform sampler2D weave:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D normal_fiber:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D reflection:source_color,filter_linear_mipmap,repeat_enable;
uniform int kind=0;
uniform bool warm=false;
varying vec3 loc;
varying vec3 n;
void vertex(){loc=VERTEX;n=NORMAL;}
void fragment(){
 vec3 a=abs(n);
 vec2 u=a.z>max(a.x,a.y)?loc.xy:(a.x>a.y?loc.zy:loc.xz);
 u+=UV*.057;
 vec3 grime=texture(stain,u*3.1).rgb;
 float patina=clamp(grime.r*.6+texture(stain,u*7.7).r*.4,.13,.87);
 vec3 fab=texture(weave,u*4.7).rgb;
 float thread=dot(fab,vec3(.333));
 float grit=texture(grain,u*4.7).g;
 vec3 color=pigment*(1.+(patina-.5)*1.04);
 float material=kind==2?.63:0.;
 float gloss=.71;
 if(kind==3){
  vec3 r=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
  vec2 uv=vec2(.5+atan(r.x,-r.z)/6.2831853,.5-asin(clamp(r.y,-1.,1.))/3.141592);
  vec3 sky=textureLod(reflection,uv,.85).rgb;
  color=pigment*.135;
  gloss=.147;
  material=.52;
  float fresnel=pow(1.-clamp(abs(dot(VIEW,NORMAL)),0.,1.),3.);
  EMISSION=pow(sky,vec3(1.35))*(warm?vec3(.88,.36,.145):vec3(.34,.58,.82))*(.42+patina*.21+fresnel*.39);
 }else{
  vec3 bump=texture(normal_fiber,u*4.7).rgb;
  NORMAL_MAP=bump;
  if(kind==0){
    float pattern=texture(stain,vec2(u.x*.95,u.y*2.1)).r;
    color*=clamp(.96+3.5*(thread-.134)+(grit-.66)*.3,.26,1.7);
    color=mix(color,color*vec3(.54,.615,.62),smoothstep(.512,.566,pattern)*.83);
    color+=vec3(.055,.045,.029)*smoothstep(.60,.78,patina);
    NORMAL_MAP_DEPTH=.54;
    gloss=.52+.31*grit;
    RIM=.175;
    RIM_TINT=.62;
  }else{
    NORMAL_MAP_DEPTH=kind==2?.18:.39;
    gloss=(kind==2?.36:.54)+(patina-.5)*.95;
    color*=clamp(.98+(thread-.134)*1.9,.47,1.51);
    color+=vec3(.048)*smoothstep(.65,.76,patina);
  }
 }
 ALBEDO=clamp(color,vec3(.002),vec3(1.));
 ROUGHNESS=clamp(gloss,.1,.93);
 METALLIC=material;
}
