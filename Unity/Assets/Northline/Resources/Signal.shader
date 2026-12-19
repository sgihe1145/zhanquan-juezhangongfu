Shader "Northline/Signal"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Color;
            float4 vert(float4 pos:POSITION):SV_POSITION {return TransformObjectToHClip(pos.xyz);}
            half4 frag():SV_Target {return _Color;}
            ENDHLSL
        }
    }
}
