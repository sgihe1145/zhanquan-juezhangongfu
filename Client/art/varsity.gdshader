shader_type spatial;
render_mode cull_disabled,diffuse_burley,specular_schlick_ggx;
uniform bool orange;
uniform bool coat;
uniform bool white;
uniform sampler2D relief:hint_normal,filter_linear_mipmap_anisotropic;
uniform sampler2D weave:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D creases:filter_linear_mipmap_anisotropic;
void fragment(){
 vec2 cut=UV2;
 vec3 blue=orange?vec3(.402,.052,.022):vec3(.026,.091,.216);
 vec3 navy=orange?vec3(.084,.027,.029):vec3(.018,.035,.066);
 vec3 cloud=vec3(.788,.794,.745);
 vec3 dye=white?cloud:navy;
 float cloth=texture(weave,UV*5.).g;
 if(coat){
   float x=abs(cut.x);
   float z=cut.y;
   float seam=1.335+.24*x;
   float panel=smoothstep(-.001,.001,z-seam);
   float piping=1.-smoothstep(.003,.005,abs(z-seam+.018));
   float sleeve=1.-smoothstep(.019,.022,abs(x-(.203+.153*(1.46-z))));
   dye=mix(blue,cloud,max(panel,piping));
   if(x>.188 && z<1.39 && z>.99)dye=mix(blue,cloud,.96*sleeve);
   if(z>1.482 || z<1.009)dye=navy;
   if(x<.0065)dye=navy;
   if(x<.0017)dye=vec3(.43);
   if(cut.x>.074 && cut.x<.125 && z>1.394 && z<1.438){
     float d=length((cut-vec2(.0995,1.416))*vec2(1.,1.09));
     if(d<.022 && (d>.0178 || abs(cut.x-.0995+.4*(z-1.416))<.004))dye=navy;
   }
   dye*=clamp(.59+texture(creases,UV).g*4.7,.42,1.21);
 }
 ALBEDO=dye*clamp(.925+(cloth-.134)*2.75,.51,1.27);
 // Break up the highlight on the jacket without changing team colours.
 ROUGHNESS=clamp(.77+(cloth-.134)*.52,.63,.87);
 RIM=coat?.22:.13;
 RIM_TINT=.54;
 NORMAL_MAP=texture(relief,UV).rgb;
 NORMAL_MAP_DEPTH=coat?.68:.43;
}
