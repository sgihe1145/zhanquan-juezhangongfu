shader_type spatial;
uniform vec3 tint:source_color;
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bump:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform bool fabric;
uniform float rough;
uniform float alloy;
varying vec3 v;
varying vec3 n;
void vertex(){v=VERTEX;n=NORMAL;}
void fragment(){
 vec3 a=abs(n);
 vec2 p=a.y>max(a.x,a.z)?v.xz:(a.x>a.z?v.zy:v.xy);
 vec2 uv=p*(fabric?4.2:10.5);
 float d=dot(texture(grain,uv).rgb,vec3(.333));
 float d2=texture(grain,uv*2.8+.2).g;
 float wear=clamp(.58*d+.42*d2,0.,1.);
 ALBEDO=tint*(fabric?1.31:1.02)*clamp(1.+(wear-.46)*2.72,.42,1.74);
 ALBEDO+=vec3(.045)*smoothstep(.59,.71,d2);
 METALLIC=alloy;
 ROUGHNESS=clamp(rough+(wear-.46)*.8,.16,.92);
 NORMAL_MAP=texture(bump,uv).rgb;
 NORMAL_MAP_DEPTH=fabric?.96:.082;
}
