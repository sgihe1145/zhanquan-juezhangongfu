shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform sampler2D grain:repeat_enable, filter_linear;
void fragment(){
	vec2 q=UV*2.-1.;
	float n=texture(grain,UV*1.6).r;
	float grit=texture(grain,UV*8.).r;
	float fall=1.-smoothstep(.09,.89,length(q)+.43*(n-.5)+.17*(grit-.5));
	ALBEDO=mix(vec3(.016,.011,.009),vec3(.076,.052,.039),grit);
	ALPHA=fall*(.87-.34*grit);
}
