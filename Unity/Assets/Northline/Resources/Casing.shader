Shader "Northline/Casing"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 clip:SV_POSITION; float3 norm:TEXCOORD0; float3 dir:TEXCOORD1; float h:TEXCOORD2; };
            Varyings vert(float3 pos:POSITION,float3 normal:NORMAL)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(pos);
                o.clip=TransformWorldToHClip(world);
                o.dir=GetWorldSpaceViewDir(world);
                o.norm=TransformObjectToWorldNormal(normal);
                o.h=pos.y;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 refl=reflect(-normalize(i.dir),normalize(i.norm));
                half glint=pow(saturate(1-abs(refl.y-.42)),7);
                half3 brass=half3(.73,.41,.115)*(.25+.65*saturate(.52+.63*refl.y))+glint*half3(.97,.8,.49);
                if(i.h>-.94 && i.h<-.84) brass*=.34;
                if(i.h>.999) brass*=.13;
                return half4(brass,1);
            }
            ENDHLSL
        }
    }
}
