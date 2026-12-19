shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform sampler2D base_tex:filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D micro:hint_normal,filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D patina:filter_linear_mipmap, repeat_enable;
uniform sampler2D reflected:source_color,filter_linear_mipmap, repeat_enable;
uniform sampler2D reflected_north:source_color,filter_linear_mipmap, repeat_enable;
uniform sampler2D defects:filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D damage:filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rough_tex:filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D winter_tar:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D winter_grain:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D melt:filter_linear_mipmap_anisotropic,repeat_enable;
uniform int layer;
uniform float tile;
uniform float midpoint;
uniform float variation;
uniform float roughness;
uniform float relief;
uniform int finish;
uniform vec3 sun_dir;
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
 float roughgrain=texture(rough_tex,p).r;
 vec3 chips=texture(defects,UV*.49+vec2(.47,.037)).rgb;
 float runoff=texture(damage,UV*vec2(.37,.14)).g;
 float flaky=dot(chips,vec3(.28,.58,.14));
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
   diffuse*=1.-groove*.46-perforation*.51+(fade-.5)*.85;
   float wear=smoothstep(.53,.74,stain*.52+runoff*.48);
   tint=mix(tint,vec3(.22,.206,.163),wear*.315);
   diffuse*=.98+.5*(flaky-.45);
   r+=.29*(runoff-.47);
   r+=.1*groove+weather*.21;
   // The rubber finish scatters the low sun, even where the paint is worn.
   r=max(r,.71);
   spec=.19;
 } else if(finish==2){
   float drip=texture(patina,UV*vec2(.118,.036)).x;
   float soil=(1.-smoothstep(.0,1.55+drip,h))*.45;
   diffuse*=1.-soil+min(0.,drip-.54)*.59;
   diffuse*=1.-.09*smoothstep(.71,.84,stain);
   float salts=smoothstep(.57,.71,flaky*.5+stain*.5);
   float water=(.13+.77*soil)*smoothstep(.55,.704,1.-runoff*.82);
   float crack=1.-smoothstep(.09,.265,flaky);
   tint=mix(tint,vec3(.42,.39,.34),min(.75,salts*.71+crack*.54));
   diffuse*=clamp(.999-.45*water-.14*soil+(flaky-.457)*.42,.45,1.21);
   if(layer==1){
    float mortar=1.-smoothstep(.28,.467,lightness);
    tint=mix(tint,vec3(.18,.167,.134),mortar*.44);
    r+=.5*(roughgrain-.54);
   }
 } else if(finish==3 || finish==4){
   vec3 reflected_ray=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
   float fog=texture(patina,UV*.41).g-.5;
   vec2 direction=vec2(.5+atan(reflected_ray.x,-reflected_ray.z)/6.2831853,.5-asin(clamp(reflected_ray.y,-1.,1.))/3.141592);
   vec2 bend=vec2(sin(7.3*UV.x+fog)*.0019,sin(4.33*UV.y)*.0012+fog*.007);
   vec3 sky=pos.z< -57.?textureLod(reflected_north,direction+bend,1.49).rgb:textureLod(reflected,direction+bend,1.38).rgb;
   float fresnel=pow(1.-abs(dot(VIEW,NORMAL)),3.);
   float panel=texture(patina,vec2(UV.x*.87,.69)).r;
   float cloth=sin(UV.x*47.1+sin(UV.y*2.15)*.61);
   float grime=clamp(.22+fog+.34*(flaky-.47),.0,.61);
   tint*=layer==2?.43+cloth*.135:.247+panel*.27;
   float glint=pow(max(0.,dot(reflected_ray,sun_dir)),24.);
   EMISSION=(sky*vec3(.83,.93,.96)*(.23+.5*fresnel+grime*.156)
       +vec3(1.,.62,.28)*glint*.38)*(layer==2?.645:1.);
   tint+=vec3(.046,.043,.039)*grime;
   spec=.33;
   r=.19+.36*grime;
   metal=.28;
   weather*=.21;
 } else if(finish==5){
   metal=.45;
   float pat=smoothstep(.58,.76,texture(damage,UV*.86).r*.64+stain*.36);
   tint=mix(tint,vec3(.152,.074,.034),pat*.48);
   r+=pat*.26;
 } else if(finish==6){
   tint*=mix(vec3(.69,.74,.78),vec3(1.06,1.01,.85),d.g);
 }
 if(finish==8){
   tint=COLOR.rgb*vec3(.91,.96,1.);
   weather*=.16;
   spec=.27;
 } else if(finish==9){
   float dust=1.-smoothstep(.3,1.3,h);
   float shade=1.-smoothstep(.0,.51,5.14-h);
   diffuse*=1.-dust*.16-shade*.146-.095*(1.-smoothstep(.0,.05,abs(h-.415)));
   weather*=.16;
 } else if(finish==10){
   float patina_roof=texture(damage,UV*vec2(.72,.16)).g;
   diffuse*=.98+.25*(patina_roof-.48);
   metal=.33;
   spec=.42;
   r=.39+.14*weather+.093*patina_roof;
   weather*=.14;
 } else if(h<.255 && layer==0){
   float scuff=smoothstep(.56,.74,.42*stain+.58*flaky);
   tint=mix(tint,vec3(.155,.148,.12),scuff*.42);
   diffuse*=1.+(stain-.51)*.47;
 }
 ALBEDO=clamp(tint*diffuse*(1.+weather*.53),vec3(.005),vec3(.95));
 ROUGHNESS=clamp(r+weather*.18,.09,.97);
 METALLIC=metal;
 SPECULAR=spec;
 NORMAL_MAP=texture(micro,p).rgb;
 NORMAL_MAP_DEPTH=relief;
 if(finish==0 && h<.004 && pos.x>4. && pos.z< -78. && pos.z> -156.){
   float amount=smoothstep(4.,19.,pos.x)*smoothstep(78.,83.,-pos.z)*(1.-smoothstep(150.,155.,-pos.z));
   vec2 uv=pos.xz*.294;
   float grit=texture(winter_tar,uv).g;
   float fine=texture(winter_tar,uv.yx*2.05).b;
   float frost=texture(melt,uv*.58).r;
   float wet=smoothstep(.39,.69,stain*.43+dirt*.57);
   vec3 ground=vec3(.099,.109,.122)*clamp(1.+(grit-.29)*1.457+(fine-.245)*.835+.86*weather+(frost-.46)*.34,.5,1.65);
   ALBEDO=mix(ALBEDO,ground*(1.-.32*wet),amount);
   ROUGHNESS=mix(ROUGHNESS,.89-.25*wet,amount);
   NORMAL_MAP=mix(NORMAL_MAP,texture(winter_grain,uv).rgb,amount);
   NORMAL_MAP_DEPTH=mix(relief,.61,amount);
 }
}
