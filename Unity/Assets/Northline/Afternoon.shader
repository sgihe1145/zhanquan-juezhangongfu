Shader "Northline/Afternoon"
{
    Properties
    {
        _Winter("Winter light", 2D) = "gray" {}
        _Cirrus("Haze", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Winter); SAMPLER(sampler_Winter);
            TEXTURE2D(_Cirrus); SAMPLER(sampler_Cirrus);
            struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            V Vert(float4 pos:POSITION)
            {
                V v;
                v.pos = TransformObjectToHClip(pos.xyz);
                v.ray = pos.xyz;
                return v;
            }
            half4 Frag(V v) : SV_Target
            {
                float3 ray = normalize(v.ray);
                Light key = GetMainLight();
                float3 sun = key.direction;
                float up = saturate(ray.y);
                float alignment = saturate(dot(sun,ray));
                float2 uv = float2(.5+atan2(ray.x,ray.z)/6.283185,.5+asin(clamp(ray.y,-1.,1.))/3.141593);
                float3 sky = lerp(float3(.085,.225,.51),float3(.40,.65,1.),exp(-up*2.9));
                float3 horizon = lerp(float3(1.16,1.16,1.21),float3(2.3,1.24,.65),pow(alignment,3));
                sky = lerp(sky,horizon,exp(-up*6.8));
                float2 p = ray.xz/(.2+up)*float2(.060,.074);
                float veil = SAMPLE_TEXTURE2D_LOD(_Cirrus,sampler_Cirrus,p,4.1).g*.61
                             + SAMPLE_TEXTURE2D_LOD(_Cirrus,sampler_Cirrus,p*2.14+float2(.18,.54),2.7).r*.39;
                sky = lerp(sky,float3(1.5,1.36,1.28),.21*smoothstep(.502,.665,veil)*smoothstep(.025,.17,up));
                sky = lerp(sky,min(SAMPLE_TEXTURE2D(_Winter,sampler_Winter,uv).rgb*1.72,2.3),.24);
                float d = length(ray-sun);
                sky += float3(1,.60,.29)*(.19*pow(alignment,6)+.74*exp(-d*10)+.061/(.025+d)*pow(alignment,12));
                sky += float3(11,8.3,5.2)*(1-smoothstep(.007,.009,d));
                sky = lerp(float3(.29,.32,.39),sky,smoothstep(-.21,-.01,ray.y));
                return half4(sky/(1+.48*sky),1);
            }
            ENDHLSL
        }
    }
}
