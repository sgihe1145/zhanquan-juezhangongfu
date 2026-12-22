Shader "Northline/StoryCharacter"
{
 Properties
 {
  _MainTex("Shared atlas",2D)="white" {}
  _Studio("Studio framing",Vector)=(.5,.1,1,1)
  _Silver("Silver strands",Float)=0
  _Weather("Ash, fire, shock",Vector)=(0,0,0,0)
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ CAST_CLOTH CAST_HAIR CAST_SHOE CAST_STUDIO
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    float _Silver;
    float4 _Studio, _Weather;
   CBUFFER_END
   struct V
   {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    half3 normal:TEXCOORD1;
    float2 uv:TEXCOORD2;
    half mask:TEXCOORD3;
   };
   V vert(float3 p:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0,float2 detail:TEXCOORD1)
   {
    V o;
    o.world=TransformObjectToWorld(p);
    o.pos=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(normal);
    o.uv=uv;
    o.mask=detail.x;
    return o;
   }
   // Wrap the key around the face. The stage and the viewer share the same
   // response even in the interiors far above the campus light probes.
   half4 frag(V i):SV_Target
   {
    half3 n=normalize(i.normal);
    half3 eye=normalize(_WorldSpaceCameraPos-i.world);
    half3 key=normalize(half3(-.63,.74,-.51));
    half facing=saturate(.4+.6*dot(n,key));
    half rim=1-saturate(dot(n,eye));
    half3 light=half3(.44,.49,.57)+facing*half3(.67,.60,.535);
    half3 color;
    #if defined(CAST_STUDIO)
     float2 q=i.uv-float2(_Studio.x,.52);
     q.x*=_Studio.z;
     float2 foot=float2(q.x,i.uv.y-_Studio.y)*_Studio.w*float2(2.2,15);
     half halo=saturate(1.0-dot(q,q)*1.69);
     color=lerp(half3(.012,.024,.037),half3(.155,.222,.26),halo*halo);
     color*=1-.76*exp(-dot(foot,foot));
    #elif defined(CAST_HAIR)
     half4 strand=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
     // The fitted scalp sits underneath the cutout cards (UV1.x = 1).
     clip(max(strand.a,i.mask)-.32);
     half yarn=.71+.76*sqrt(saturate(strand.r));
     color=lerp(half3(.011,.012,.017),half3(.63,.67,.71),_Silver)*yarn*light;
     color+=.039*rim*rim*(.38+.62*facing);
    #elif defined(CAST_SHOE)
     color=lerp(half3(.094,.102,.119),half3(.017,.022,.029),smoothstep(.25,.68,i.mask))*light;
    #elif defined(CAST_CLOTH)
     half3 fabric=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
     color=fabric*light*(.83+.09*saturate(n.y))+.016*rim*rim;
    #else
     half3 skin=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
     // Only the two long-fringe meshes use this feathered temple mask.
     skin=lerp(skin,half3(.49,.27,.187),saturate(i.mask));
     half soft=saturate(dot(n,normalize(eye+key)));
     color=skin*(.46+.65*light)+.018*pow(soft,22)+.026*rim*rim;
    #endif
    half side=saturate(.45-.55*n.x);
    color*=lerp(half3(1,1,1),half3(.65,.62,.59),_Weather.x);
    color+=color*(half3(.84,.27,.052)*side*_Weather.y+_Weather.z*.52);
    return half4(color,1);
   }
   ENDHLSL
  }
 }
}
