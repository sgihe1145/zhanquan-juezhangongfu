shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D color_map:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex:hint_normal,filter_linear_mipmap_anisotropic;
uniform sampler2D detail:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D environment:source_color,filter_linear_mipmap,repeat_enable;
uniform bool amber;
uniform bool visor;
void fragment(){
 vec3 c=texture(color_map,UV).rgb;
 float l=dot(c,vec3(.25,.61,.14));
 float micro=texture(detail,UV*14.).r;
 float soil=texture(detail,UV*3.7).g;
 float enamel=smoothstep(.073,.21,c.r-c.b)*smoothstep(.08,.29,c.g);
 float mark=smoothstep(.092,.25,c.r-2.25*c.g)*(1.-smoothstep(.027,.132,c.g));
 vec3 hue=amber?vec3(.73,.38,.143):vec3(.236,.451,.635);
 vec3 shell=mix(vec3(.107,.119,.132),hue,.62)*l*1.16;
 c=mix(c*.92,shell,enamel);
 c=mix(c,amber?vec3(1.,.351,.047):vec3(.053,.522,.88),mark);
 float worn=clamp((soil-.5)*.95+(micro-.52)*.93,-.58,.66);
 c*=1.+worn;
 c+=vec3(.091,.079,.068)*smoothstep(.31,.59,worn);
 ALBEDO=c;
 METALLIC=mix(.06,.38,enamel);
 ROUGHNESS=clamp(.71-.26*enamel+.35*worn,.23,.89);
 NORMAL_MAP=texture(normal_tex,UV).rgb;
 NORMAL_MAP_DEPTH=.93;
 if(visor){
  vec3 r=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
  vec2 v=vec2(.5+atan(r.x,-r.z)/6.2831853,.5-asin(clamp(r.y,-1.,1.))/3.141592);
  EMISSION=textureLod(environment,v,1.24).rgb*hue*.51;
  ROUGHNESS=.142;
  METALLIC=.68;
 }
}
