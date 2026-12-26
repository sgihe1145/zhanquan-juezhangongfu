Shader "Northline/BrushedSteel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
            struct V { float4 clip:SV_POSITION; float3 n:TEXCOORD0; float3 eye:TEXCOORD1; float4 tone:COLOR; float2 p:TEXCOORD2; };
            V vert(A v)
            {
                V o;
                o.clip=TransformObjectToHClip(v.pos);
                o.n=TransformObjectToWorldNormal(v.normal);
                o.eye=GetWorldSpaceViewDir(TransformObjectToWorld(v.pos));
                o.tone=v.color;o.p=v.pos.zy;
                return o;
            }
            half4 frag(V v):SV_Target
            {
                float3 eye=normalize(v.eye),n=normalize(v.n);
                float3 r=reflect(-eye,n);
                float metal=v.tone.w;
                float edge=pow(1-saturate(abs(dot(eye,n))),3);
                float grain=frac(52.982*frac(dot(floor(v.p*float2(430,3600)),float2(.06711,.00584))))-.5;
                float3 env=lerp(float3(.29,.22,.16),float3(.65,.83,1.04),smoothstep(-.12,.18,r.y));
                float gleam=pow(saturate(dot(r,normalize(float3(-.4,.7,-.54)))),23);
                float3 base=v.tone.rgb*(.58+.47*abs(n.y)+.12*grain);
                float3 rgb=base+metal*(env*(.25+edge*.55+grain*.042)+gleam*.62);
                return half4(rgb+edge*.027,1);
            }
            ENDHLSL
        }
    }
}
