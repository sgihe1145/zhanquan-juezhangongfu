shader_type spatial;
render_mode cull_disabled;
uniform vec3 tone:source_color;
void vertex(){
 float x=UV.x;
 VERTEX.z+=x*(sin(TIME*3.9-x*7.+UV.y*.6)*.14+sin(TIME*6.8-x*12.+UV.y)*.046);
 VERTEX.y+=x*(sin(x*5.-TIME*2.)*.052-.13);
 NORMAL=normalize(vec3(x*(cos(TIME*3.9-x*7.+UV.y*.6)+cos(TIME*6.8-x*12.+UV.y)*.45),0.,1.));
}
void fragment(){
 vec2 xy=UV;
 float k=abs(xy.x-.48+.54*abs(xy.y-.50));
 vec2 fw=max(fwidth(xy),vec2(.0001))*.5;
 float logo=1.-smoothstep(.065-fw.x,.065+fw.x,k);
 logo+=1.-smoothstep(.049-fw.x,.049+fw.x,abs(xy.x-.71+.54*abs(xy.y-.50)));
 logo*=1.-smoothstep(.32-fw.y,.32+fw.y,abs(xy.y-.5));
 float stripe=1.-smoothstep(.081-fw.x,.081+fw.x,xy.x)+smoothstep(.949-fw.x,.949+fw.x,xy.x);
 ALBEDO=mix(tone,vec3(.94),clamp(logo+stripe,0.,1.));
 EMISSION=ALBEDO*.15;
 BACKLIGHT=ALBEDO*.31;
 RIM=.18;
 RIM_TINT=.68;
 ROUGHNESS=.8;
}
