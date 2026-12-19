shader_type spatial;
uniform sampler2D tile:source_color,filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grain:hint_normal,filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
	vec2 uv=wp.xz/1.6;
	vec2 line=abs(fract(wp.xz/.8+.5)-.5);
	vec2 fw=max(fwidth(wp.xz/.8),vec2(.00001));
	vec2 seams=(1.-smoothstep(vec2(.001),.003+.5*fw,line))*min(vec2(1.),.009/fw);
	float groove=max(seams.x,seams.y);
	vec3 stone=texture(tile,uv).rgb;
	vec3 tone=dot(stone,vec3(.299,.587,.114))*vec3(.72,.689,.659);
	float edge=1.-smoothstep(.142,.316,abs(abs(wp.x)-1.79));
	ALBEDO=mix(tone*.96+vec3(.073),vec3(.032,.034,.039),edge)*(1.-.71*groove);
	float polish=texture(tile,uv*.29+vec2(.3,.6)).r;
	ROUGHNESS=.168+.13*stone.r+.18*polish+groove*.39;
	SPECULAR=.51;
	NORMAL_MAP=texture(grain,uv).rgb;
	NORMAL_MAP_DEPTH=.068;
}
