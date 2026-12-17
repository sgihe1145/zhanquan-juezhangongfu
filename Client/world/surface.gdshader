shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform sampler2D base_tex:filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D micro:hint_normal,filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D patina:filter_linear_mipmap, repeat_enable;
uniform float tile;
uniform float midpoint;
uniform float variation;
uniform float roughness;
uniform float relief;
uniform int finish;
varying vec3 pos;
void vertex(){
 pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
 vec2 p=UV/tile;
 vec3 d=texture(base_tex,p).rgb;
 float lightness=dot(d,vec3(.28,.58,.14));
 float dirt=dot(texture(patina,UV*.064).rgb,vec3(.33));
 float stain=dot(texture(patina,UV*.19+vec2(.38,.17)).rgb,vec3(.33));
 float weather=clamp((dirt-.5)*1.35+(stain-.5)*.98,-.46,.37);
 vec3 tint=COLOR.rgb;
 float h=pos.y;
 float r=roughness;
 float spec=.34;
 float metal=0.;
 float diffuse=clamp(1.+(lightness-midpoint)*variation,.39,1.65);
 if(finish==1){
   float worn=smoothstep(.42,.75,stain*.48+dirt*.52);
   tint=mix(tint,vec3(.18,.163,.14),worn*.22);
   r+=weather*.44;
 } else if(finish==7){
   // Moulded floor tiles with filtered seams. Reduce the sub-pixel pattern at grazing angles.
   vec2 tile_uv=UV*3.125;
   vec2 fw=max(fwidth(tile_uv),vec2(.0001));
   vec2 dist=abs(fract(tile_uv+.5)-.5);
   vec2 seams=1.-smoothstep(.003-fw*.5,.003+fw*.5,dist);
   float groove=max(seams.x,seams.y)*(1.-smoothstep(.02,.14,max(fw.x,fw.y)));
   vec2 lattice=UV*69.;
   float detail=1.-smoothstep(.08,.45,max(fwidth(lattice.x),fwidth(lattice.y)));
   float perforation=(1.-smoothstep(.14,.285,length(fract(lattice)-.5)))*detail;
   float fade=dot(texture(patina,UV*.041).rgb,vec3(.333));
   diffuse*=1.-groove*.24-perforation*.44+(fade-.5)*.45;
   r+=.1*groove+weather*.21;
 } else if(finish==2){
   float drip=texture(patina,UV*vec2(.118,.036)).x;
   float soil=(1.-smoothstep(.0,1.55+drip,h))*.45;
   diffuse*=1.-soil+min(0.,drip-.54)*.59;
   diffuse*=1.-.09*smoothstep(.71,.84,stain);
 } else if(finish==3 || finish==4){
   float fresnel=pow(1.-abs(dot(VIEW,NORMAL)),3.);
   float blind=smoothstep(.06,.10,fract(UV.y*9.0))*(1.-smoothstep(14.,26.,length(VERTEX)));
   float panel=texture(patina,vec2(UV.x*.87,.69)).r;
   tint*=.54+panel*.55+blind*.24;
   tint+=vec3(.06,.083,.105)*fresnel;
   spec=.62;
   r=finish==3 ? .19 : .30;
   metal=.62;
   float wave=texture(patina,UV*vec2(.63,.14)).r;
   float sky=clamp(dot(reflect(-VIEW,NORMAL),mat3(VIEW_MATRIX)*vec3(0.,1.,0.))+.17,0.,1.);
   tint*=.46+wave*.66+sky*.4;
   spec=.26;
   r+=.07;
   weather*=.38;
 } else if(finish==5){
   metal=.32;
 } else if(finish==6){
   tint*=mix(vec3(.69,.74,.78),vec3(1.06,1.01,.85),d.g);
 }
 ALBEDO=clamp(tint*diffuse*(1.+weather*.53),vec3(.005),vec3(.95));
 ROUGHNESS=clamp(r+weather*.18,.09,.97);
 METALLIC=metal;
 SPECULAR=spec;
 NORMAL_MAP=texture(micro,p).rgb;
 NORMAL_MAP_DEPTH=relief;
}
