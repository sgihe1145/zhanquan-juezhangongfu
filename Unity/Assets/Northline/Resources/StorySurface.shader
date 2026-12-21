Shader "Northline/StorySurface"
{
 Properties
 {
  _ClothMap("Source texture",2D)="white" {}
  _SurfaceTex("Stone",2D)="white" {}
  _Vista("Campus",2D)="white" {}
  _Tint("Albedo and emission",Color)=(1,1,1,0)
  _Mist("Sweep, glow, exterior, time",Vector)=(0,0,0,0)
  _Room("Width, surface, length, lighting",Vector)=(4,0,12,0)
  _Contact("Feet and shade",Vector)=(0,0,0,0)
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ STORY_HAIR STORY_JACKET
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_ClothMap); SAMPLER(sampler_ClothMap);
   TEXTURE2D(_SurfaceTex); SAMPLER(sampler_SurfaceTex);
   TEXTURE2D(_Vista); SAMPLER(sampler_Vista);
   CBUFFER_START(UnityPerMaterial)
    float4 _Tint, _Mist, _Room, _Contact;
   CBUFFER_END
   struct V { float4 clip:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;float2 uv:TEXCOORD2;float2 cloth:TEXCOORD3; };
   V vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float2 uv2:TEXCOORD1)
   {
    V o;o.uv=uv;o.cloth=uv2;o.world=TransformObjectToWorld(p.xyz);
    o.norm=TransformObjectToWorldNormal(n);o.clip=TransformWorldToHClip(o.world);return o;
   }
   float pane(float a,float b)
   {
    float z=abs(frac(a/3)-.5)*3;
    float edge=smoothstep(1.07,1.18,z)+1-smoothstep(.0,.12,abs(z-.38));
    return saturate(1-edge)*smoothstep(1.12,1.25,b)*(1-smoothstep(3.05,3.16,b))*smoothstep(0,.1,abs(b-2.7));
   }
   float3 outsideView(float3 look)
   {
    float2 tc=float2(.5+atan2(look.x,look.z)*.159155,.5+asin(clamp(look.y,-.999,.999))*.31831);
    return SAMPLE_TEXTURE2D(_Vista,sampler_Vista,tc).rgb;
   }
   half4 frag(V i):SV_Target
   {
    float3 p=i.world;p.y-=1200*(1-_Mist.z);
    float3 n=normalize(i.norm), eye=normalize(_WorldSpaceCameraPos-i.world);
    float2 uv=abs(n.y)>.64?p.xz:abs(n.z)>.64?p.xy:p.zy;
    float grain=SAMPLE_TEXTURE2D(_SurfaceTex,sampler_SurfaceTex,uv*.52).r;
    float detail=SAMPLE_TEXTURE2D(_SurfaceTex,sampler_SurfaceTex,uv*3.71).r;
    float dirt=.86+.36*grain+.18*detail;
    float facing=saturate(dot(n,normalize(float3(-.85,.64,.22))));
    float x=p.x+_Room.x;
    float z=p.z+x*.54;
    float beam=pane(z,p.y+x*.487)*facing*(1-_Room.w);
    float wash=saturate(1-x/(_Room.x*2));
    float ao=(.65+.35*smoothstep(0,.42,p.y))*(.71+.29*smoothstep(0,.28,_Room.x-abs(p.x)));
    float3 diffuse=float3(.28,.335,.394)+float3(.44,.52,.62)*facing*(.54+.46*wash);
    diffuse+=float3(1.04,.734,.433)*beam+float3(.14,.106,.065)*saturate(n.y);
    float3 spot=float3(p.z-_Mist.x+.16*p.x,p.y-1.15,0);
    float3 lamp=float3(1,.81,.53)*(_Mist.y+1.45*exp(-dot(spot,spot)*1.75));
    float kind=_Room.y;
    float3 base=_Tint.rgb;
    if(kind==1)
    {
     float3 vista=outsideView(normalize(-eye+float3(0,-.075,0)));
     float frame=abs(frac(p.z*1.333)-.5);
     float grime=saturate((frame-.39)*5+(.20-grain)*1.3);
     return half4(lerp(vista*1.4+float3(.115,.147,.19),float3(.66,.75,.79),grime*.29),1);
    }
    if(kind==3)base*=.82+.18*sin(uv.y*186+4*detail+12*grain)+grain*.22;
    if(kind>=4)base=SAMPLE_TEXTURE2D(_ClothMap,sampler_ClothMap,i.uv).rgb;
    float3 lit=base*(lerp(diffuse*ao+lamp,.64+facing.xxx,_Mist.z)*dirt+_Tint.a);
    if(kind==5)lit=base*(.77+.38*facing+.22*lamp);
    if(kind==2 && n.y>.8)
    {
     float2 seam=abs(frac(uv/.78+.5)-.5);
     float grout=smoothstep(0,.008+min(.008,fwidth(uv.x)),min(seam.x,seam.y));
     float3 stone=base*(.65+.75*grain+.35*detail)*(.59+.41*grout);
     float t=(p.x+_Room.x)/max(.02,eye.x);
     float reflectPane=eye.x>0?pane(p.z-t*eye.z,t*eye.y):0;
     float3 reflection=float3(.31,.36,.43)*reflectPane*(.45+grain)*pow(1-saturate(eye.y),2);
     float3 bounced=lerp(diffuse,1+diffuse,.14);
     float2 foot=p.xz-_Contact.xy;
     float soft=exp(-dot(foot,foot)*3.7);
     float occlusion=(1-.71*soft*_Contact.z)*(.57+.43*smoothstep(.07,.74,_Room.x-abs(p.x)));
     lit=(stone*(bounced+lamp)+reflection)*occlusion;
    }
    #ifdef STORY_HAIR
     half4 strand=SAMPLE_TEXTURE2D(_ClothMap,sampler_ClothMap,i.uv);
     clip(strand.a-.32);
     lit*=(.415+sqrt(saturate(strand.r))*1.32)*(.79+.28*facing);
    #elif defined(STORY_JACKET)
     float seam=SAMPLE_TEXTURE2D(_ClothMap,sampler_ClothMap,i.uv).g;
     float2 f=i.cloth;
     float zip=(1-smoothstep(.005,.009,abs(f.x)))*step(0,f.y);
     float badge=distance(f,float2(.105,1.355));
     float navy=max(max(zip,smoothstep(.035,.2,seam)),1-smoothstep(.032,.034,badge));
     float3 fabric=lerp(float3(.9,.93,.965),float3(.018,.052,.14),navy);
     fabric+=.53*(1-smoothstep(.0007,.002,abs(badge-.026)));
     fabric+=zip*.14*step(.62,frac(186*f.y));
     float seams=1-.095*(1-smoothstep(.001,.004,abs(abs(f.x)-.011)))*step(0,f.y);
     float weave=.971+.029*sin(i.uv.y*850)*cos(i.uv.x*1050);
     lit=fabric*(.322+.46*facing+.087*max(n.y,0)+lamp+.16*beam)*(.86+.14*dirt)*seams*weave;
    #endif
    float fog=1-exp(-distance(i.world,_WorldSpaceCameraPos)*lerp(.03,.008,_Mist.z));
    return half4(lerp(lit,float3(.25,.31,.37),fog*.81),1);
   }
   ENDHLSL
  }
 }
}
