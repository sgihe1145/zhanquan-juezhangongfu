shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform sampler2D noise_map : repeat_enable, filter_linear;
uniform float fraction;
uniform float phase;
uniform int kind;
void vertex(){
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0]*length(MODEL_MATRIX[0].xyz),INV_VIEW_MATRIX[1]*length(MODEL_MATRIX[1].xyz),INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
}
void fragment(){
	vec2 q = UV-.5;
	float a=phase+fraction*sin(phase)*1.2;
	vec2 p=mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)))*q;
	vec2 uv=.53*p+phase*.356+vec2(.041,.282)*fraction;
	vec2 swirl=vec2(texture(noise_map,uv).r,texture(noise_map,uv+.41).r)-.5;
	float n=texture(noise_map,uv+.171*swirl).r*.62+texture(noise_map,uv*2.25-.145*swirl).r*.38;
	float cloud=1.-smoothstep(.04,.488,length(q)+.23*(.5-n));
	float density=clamp(cloud*1.28+n*.56-.41-fraction*.39,0.,1.);
	float brightness=clamp(.42+n*.67-q.y*.59,0.,1.);
	vec3 shade=mix(vec3(.029,.024,.022),vec3(.24,.209,.18),brightness*brightness);
	if(kind==2){ shade*=1.53; }
	if(kind==0){
		float fire=clamp((n+cloud*.45-fraction*.53)*1.45-.17,0.,1.);
		vec3 cores=mix(vec3(.62,.041,.002),vec3(4.31,1.05,.056),smoothstep(.29,.78,fire));
		cores=mix(cores,vec3(7.4,4.1,1.22),smoothstep(.84,1.,fire));
		shade=mix(shade,cores,fire*fire);
	}else{
		shade+=vec3(.97,.27,.028)*cloud*exp(-fraction*19.);
	}
	ALBEDO=shade;
	ALPHA=cloud*density*(1.-smoothstep(.42,1.,fraction))*(kind==0?.98:.72);
}
