Shader "Northline/Glow"
{
    Properties { _MainTex ("Mask", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Pass
        {
            Cull Off
            Blend SrcAlpha One
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; float4 _Color; CBUFFER_END
            struct V2F { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V2F vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                V2F o;
                o.pos=TransformObjectToHClip(vertex.xyz);
                o.uv=uv;
                return o;
            }
            half4 frag(V2F i):SV_Target
            {
                half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                half a=_Color.a*t.a;
                return half4(_Color.rgb*a,a);
            }
            ENDHLSL
        }
    }
}
