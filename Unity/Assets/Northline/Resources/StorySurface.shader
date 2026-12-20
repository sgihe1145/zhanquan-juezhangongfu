Shader "Northline/StorySurface"
{
 Properties { _ClothMap("Source texture",2D)="white" {}  _Tint("Albedo and emission",Color)=(1,1,1,0) _Mist("Sweep, glow, exterior, time",Vector)=(0,0,0,0) }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ STORY_HAIR STORY_JACKET
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #if defined(STORY_HAIR) || defined(STORY_JACKET)
    TEXTURE2D(_ClothMap);
    SAMPLER(sampler_ClothMap);
   #endif
   CBUFFER_START(UnityPerMaterial)
    float4 _Tint, _Mist;
   CBUFFER_END
   struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 norm:TEXCOORD1;float2 uv:TEXCOORD2; };
   V vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
   {
    V o; o.uv=uv; o.world=TransformObjectToWorld(p.xyz); o.norm=TransformObjectToWorldNormal(n);
    o.clip=TransformWorldToHClip(o.world);return o;
   }
   float hash(float2 p) { float3 h=frac(p.xyx*.1031);h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z); }
   float noise(float2 p)
   {
    float2 q=floor(p), f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
   }
   half4 frag(V i):SV_Target
   {
    float3 p=i.world; p.y-=1200*(1-_Mist.z);
    float3 n=normalize(i.norm);
    float2 uv=p.xz+p.y*float2(.61,.87);
    float dirt=.76+.21*noise(uv*3)+.12*noise(uv*31)+.07*hash(i.clip.xy);
    float bands=smoothstep(.15,.34,abs(sin((p.z+p.y*.45+p.x*.23)*1.047)));
    float sky=saturate(dot(n,normalize(float3(-.65,.62,.31))));
    float3 ambient=float3(.25,.34,.46)+sky*float3(.46,.61,.75)*(.22+.78*bands);
    float d=length(float2(p.z-_Mist.x+.16*p.x,(p.y-1.15)*.74));
    float3 lamp=float3(1,.81,.53)*(_Mist.y+1.4*exp(-d*d*1.25));
    float3 lit=_Tint.rgb*(lerp(ambient+lamp,.63+sky.xxx,_Mist.z)*dirt+_Tint.a*(.93+.07*sin(31*_Mist.w)));
    #ifdef STORY_HAIR
     half4 strand=SAMPLE_TEXTURE2D(_ClothMap,sampler_ClothMap,i.uv);
     clip(strand.a-.35);
     lit*=.72+min(1.0,strand.r)*.7;
    #elif defined(STORY_JACKET)
     // Preserve the UV-mapped shoulder stripes, piping and zip, with the uniform colours reversed.
     float seam=SAMPLE_TEXTURE2D(_ClothMap,sampler_ClothMap,i.uv).g;
     float3 fabric=lerp(float3(.91,.95,1),float3(.023,.05,.14),smoothstep(.035,.2,seam));
     lit=fabric*(.48+.39*sky+.1*max(n.y,0)+lamp)*(.9+.1*dirt);
    #endif
    float fog=1-exp(-distance(i.world,_WorldSpaceCameraPos)*lerp(.065,.014,_Mist.z));
    return half4(lerp(lit,float3(.13,.18,.23),fog*.87),1);
   }
   ENDHLSL
  }
 }
}
