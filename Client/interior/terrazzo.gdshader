shader_type spatial;
uniform sampler2D tile:source_color,filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grain:hint_normal,filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
	vec2 uv=wp.xz/1.6;
	vec2 line=abs(fract(wp.xz/.8+.5)-.5);
	float groove=1.-smoothstep(.0006,.003+min(.009,fwidth(uv.x)),min(line.x,line.y));
	vec3 stone=texture(tile,uv).rgb;
	vec3 tone=dot(stone,vec3(.299,.587,.114))*vec3(.72,.689,.659);
	float edge=1.-smoothstep(.142,.316,abs(abs(wp.x)-1.79));
	ALBEDO=mix(tone*.96+vec3(.073),vec3(.032,.034,.039),edge)*(1.-.71*groove);
	ROUGHNESS=.208+.15*stone.r+groove*.31;
	SPECULAR=.59;
	NORMAL_MAP=texture(grain,uv).rgb;
	NORMAL_MAP_DEPTH=.101;
}
