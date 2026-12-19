Shader "Northline/Pane"
{
    // Cheap stand-in for the window panes: a tinted transparent sheet with one pre-baked
    // sky lookup for the reflection. No PBR, no reflection probes, no shadows.
    Properties
    {
        _Color("Tint", Color) = (0.64,0.81,0.83,0.195)
        _Reflection("Winter reflection", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Reflection); SAMPLER(sampler_Reflection);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; };
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half fog:TEXCOORD2; };
            V Vert(A v)
            {
                V o;
                o.world=TransformObjectToWorld(v.pos.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.normal);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V v):SV_Target
            {
                half3 n=normalize(v.n);
                half3 eye=GetWorldSpaceNormalizeViewDir(v.world);
                float3 r=reflect(-eye,n);
                float2 st=float2(.5+atan2(r.x,r.z)/6.283185,.5+asin(clamp(r.y,-1,1))/3.141593);
                half fresnel=pow(1-saturate(abs(dot(eye,n))),3);
                half3 refl=SAMPLE_TEXTURE2D_LOD(_Reflection,sampler_Reflection,st,1.6).rgb*half3(.83,.93,.96)*(.20+.42*fresnel);
                Light sun=GetMainLight();
                refl+=sun.color*sun.distanceAttenuation*.22*pow(saturate(dot(sun.direction,r)),24);
                half3 rgb=_Color.rgb*(.62+.38*fresnel)+refl;
                half alpha=saturate(_Color.a+fresnel*.30);
                rgb=MixFog(rgb,v.fog);
                return half4(rgb,alpha);
            }
            ENDHLSL
        }
    }
}
