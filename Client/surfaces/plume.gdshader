shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform sampler2D noise_map : repeat_enable, filter_linear_mipmap;
uniform sampler2D scene_depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform float fraction;
uniform float phase;
uniform int kind;
uniform vec3 axis = vec3(0.,1.,0.);

void vertex() {
	// Project each jet's actual 3-D direction. Foreshorten jets pointing at the eye.
	vec3 right = INV_VIEW_MATRIX[0].xyz;
	vec3 up = INV_VIEW_MATRIX[1].xyz;
	float width = length(MODEL_MATRIX[0].xyz);
	float height = length(MODEL_MATRIX[1].xyz);
	if (kind == 3) {
		vec2 trail = vec2(dot(axis,right), dot(axis,up));
		float projected = length(trail);
		vec2 dir = projected > .001 ? trail / projected : vec2(0.,1.);
		up = right*dir.x + up*dir.y;
		right = cross(up, INV_VIEW_MATRIX[2].xyz);
		height *= max(.18, projected);
	}
	if (kind != 5) {
		MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(right*width, 0.), vec4(up*height, 0.),
			INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
	}
}

float fade_depth(vec2 uv, float z, mat4 projection) {
	float d = texture(scene_depth, uv).r;
	#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
		d = d*2.-1.;
	#endif
	vec4 point = projection * vec4(0.,0.,d,1.);
	float gap = z - point.z / max(point.w, .00001);
	return smoothstep(0., .43, gap) * smoothstep(.08, .83, -z);
}

void fragment() {
	float t = fraction;
	vec2 q = UV*2. - 1.;
	float soft = fade_depth(SCREEN_UV, VERTEX.z, INV_PROJECTION_MATRIX);
	vec3 shade;
	float opacity;
	if (kind == 5) {
		// An uneven advancing edge and settling wake, confined to the asphalt.
		float radius = length(q);
		float front = .831*(1.-exp(-6.2*t));
		vec2 wind = q*(1.32-.45*front) + vec2(phase*.23, t*.038);
		float eddy = texture(noise_map, wind*.6).r;
		float grit = texture(noise_map, wind*2.4+eddy*.17).r;
		float band = radius - front + .13*(eddy-.5) + .052*(grit-.5);
		float thickness = .078+.21*t;
		float crest = 1.-smoothstep(.0,thickness,abs(band));
		float wake = smoothstep(-.65,-.06,band)*(1.-smoothstep(-.05,.03,band));
		float pulse = exp(-t*9.);
		shade = mix(vec3(.079,.061,.051), vec3(.46,.37,.29), .58*eddy+.42*grit);
		shade += vec3(1.25,.48,.14)*pulse;
		opacity = (crest*.57+wake*.36)*smoothstep(.15,.79,eddy*.61+grit*.39);
		opacity *= (1.-smoothstep(.05,1.,t))*(1.-smoothstep(.82,1.,radius));
		soft = smoothstep(.05,.58,-VERTEX.z);
	} else if (kind == 4) {
		// The glare precedes the larger incandescent lobes.
		float flash = 1. - smoothstep(.0, .93, t);
		float r = length(q);
		shade = mix(vec3(3.,.37,.04), vec3(13.,7.5,2.8), exp(-r*4.));
		opacity = (1.-smoothstep(.02,1.,r))*flash*flash;
	} else {
		// Curl two noise fields around each lobe. Vary the centre as well as the rotation.
		float spin = phase + (kind == 3 ? 0. : sin(phase)*t*1.77);
		mat2 roll = mat2(vec2(cos(spin),sin(spin)),vec2(-sin(spin),cos(spin)));
		vec2 p = roll * (q * .192 + vec2(.037,.186)*t);
		vec2 uv = p + vec2(phase*.313,phase*.147);
		vec2 curl = vec2(texture(noise_map, uv*.73).r, texture(noise_map, uv*.73+.43).r) - .5;
		uv += vec2(curl.y,-curl.x)*.113;
		float body = texture(noise_map,uv).r;
		float detail = texture(noise_map,uv*2.75+.047*curl).r;
		float fine = texture(noise_map,uv*6.1-vec2(.037,.074)*t).r;
		float billow = .58*body+.28*detail+.14*fine;
		float radius = length(q);
		if (kind == 3) {
			radius = length(vec2(q.x*(1.46-.54*q.y), q.y));
		}
		float edge = radius + (0.5-billow)*.65 + .1*dot(q,curl);
		float mask = (1.-smoothstep(.46,1.,edge))*(1.-smoothstep(.79,1.,radius));
		float density = smoothstep(.17,.77, billow + mask*.31 - t*.225);
		float sun = texture(noise_map, uv+roll*vec2(.012,.019)).r;
		float light = clamp(.47 - q.y*.32 - q.x*.13 + (body-sun)*.62 + .31*(detail-.5),0.,1.);
		vec3 ash = mix(vec3(.009,.009,.011), vec3(.32,.303,.29), light*light);
		opacity = mask*density;
		shade = ash;
		if (kind == 0) {
			// Break up the white core early, keeping isolated pockets alive under the ash.
			float heat = .32 + .74*mask + (billow-.5)*2.13 - 2.66*t + .31*(fine-.5);
			heat += .17*exp(-t*32.) + .22*smoothstep(.53,.82,detail)*smoothstep(.14,.46,t);
			heat = clamp(heat,0.,1.);
			vec3 fire = mix(vec3(.23,.012,.002),vec3(2.73,.172,.007),smoothstep(.09,.55,heat));
			fire = mix(fire, vec3(5.,1.14,.043),smoothstep(.5,.84,heat));
			fire = mix(fire, vec3(7.,3.1,.48),smoothstep(.86,1.06,heat));
			shade = mix(ash*.72, fire, smoothstep(.045,.47,heat));
			opacity *= 1.-smoothstep(.37,1.,t);
		} else if (kind == 1) {
			float rim = smoothstep(.37,.76,billow)*(.43+.57*mask);
			shade += vec3(.79,.112,.009)*exp(-t*12.)*max(0.,q.y+.91)*rim;
			shade += vec3(.049,.054,.064)*light*(1.-mask);
			opacity *= smoothstep(.0,.075,t)*(1.-smoothstep(.23,1.,t))*.81;
		} else if (kind == 2) {
			shade = mix(vec3(.048,.039,.032),vec3(.33,.28,.22),light);
			shade += vec3(1.2,.39,.095)*exp(-t*19.)*mask;
			opacity *= smoothstep(.0,.034,t)*(1.-smoothstep(.10,1.,t))*.62;
		} else {
			shade = ash*.83 + vec3(2.55,.37,.041) * smoothstep(.34,.70,billow) * exp(-t*8.);
			opacity *= (1.-smoothstep(.06,1.,t))*.78;
		}
	}
	// Compatibility renders directly into an sRGB target.
	ALBEDO = OUTPUT_IS_SRGB ? pow(max(shade, vec3(0.)), vec3(.4545)) : shade;
	ALPHA = opacity * soft;
}
