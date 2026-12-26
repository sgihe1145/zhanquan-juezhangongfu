Shader "Northline/Surface"
{
    Properties
    {
        _BaseMap("Surface", 2D) = "gray" {}
        _Grain("Normal RGB", 2D) = "bump" {}
        _Patina("Weathering", 2D) = "gray" {}
        _Reflection("Winter reflection", 2D) = "black" {}
        _Surface("Tile, midpoint, contrast, roughness", Vector) = (1,0.5,1,0.75)
        _Detail("Relief, finish, curtain", Vector) = (0,0,0,0)
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            TEXTURE2D(_Reflection); SAMPLER(sampler_Reflection);
            TEXTURE2D(_Patina); SAMPLER(sampler_Patina);
            // Bound during Defusal only. The other modes share the original materials.
            TEXTURE2D(_NLOverlayMap); SAMPLER(sampler_NLOverlayMap);
            float4 _NLOverlay;
            CBUFFER_START(UnityPerMaterial)
                float4 _Surface, _Detail;
            CBUFFER_END
            struct A { float3 pos:POSITION; float3 normal:NORMAL; float4 tan:TANGENT; float3 color:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1;
                       half4 t:TEXCOORD2; float2 uv:TEXCOORD3; half3 paint:COLOR; half fog:TEXCOORD4; };
            V Vert(A v)
            {
                V o;
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.t = half4(TransformObjectToWorldDir(v.tan.xyz), v.tan.w);
                o.paint = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V v) : SV_Target
            {
                float2 uv = v.uv / _Surface.x;
                half3 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                half3 grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv).rgb * 2 - 1;
                half dust = SAMPLE_TEXTURE2D(_Patina, sampler_Patina, v.uv*.064).g - .50;
                half lightness = dot(surface, half3(.28,.58,.14));
                int kind = (int)_Detail.y;
                half3 tint = v.paint;
                half rough = _Surface.w;
                half modulation = clamp(1+(lightness-_Surface.y)*_Surface.z, .39,1.65);
                if(kind == 2) modulation *= lerp(.60,1,smoothstep(0,1.8,v.world.y));
                if(kind == 6) tint *= lerp(half3(.69,.74,.78), half3(1.06,1.01,.85),surface.g);
                if(kind == 7)
                {
                    float2 tile = v.uv*3.125;
                    float2 fw = max(fwidth(tile),.0001);
                    float2 seams = 1-smoothstep(.003-fw*.5,.003+fw*.5,abs(frac(tile+.5)-.5));
                    modulation *= 1-.46*max(seams.x,seams.y)*(1-smoothstep(.02,.14,max(fw.x,fw.y)));
                    rough = .73;
                }
                half3 bitangent = cross(v.n,v.t.xyz)*v.t.w;
                half3 n = normalize(v.n + (grain.x*v.t.xyz + grain.y*bitangent)*_Detail.x);
                half3 eye = GetWorldSpaceNormalizeViewDir(v.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(v.world));
                half3 incident = sun.color*sun.shadowAttenuation;
                half3 ambient = lerp(half3(.135,.151,.205),half3(.285,.37,.53),saturate(n.y*.5+.5));
                half3 direct = incident * saturate(dot(n,sun.direction));
                half3 reflection = 0;
                if(kind==3 || kind==4)
                {
                    float3 r = reflect(-eye,n);
                    float2 st = float2(.5+atan2(r.x,r.z)/6.283185,.5+asin(clamp(r.y,-1,1))/3.141593);
                    float fresnel = pow(1-saturate(abs(dot(eye,n))),3);
                    reflection = SAMPLE_TEXTURE2D_LOD(_Reflection, sampler_Reflection, st+dust*.006,1.45).rgb
                        *half3(.83,.93,.96)*(.23+.50*fresnel);
                    reflection += half3(.38,.236,.106)*pow(saturate(dot(sun.direction,r)),24);
                    reflection *= lerp(1,.645,_Detail.z);
                    tint *= .37;
                }
                half spec = pow(saturate(dot(normalize(eye+sun.direction),n)),lerp(110,12,rough));
                half rim = pow(1-saturate(dot(n,eye)),4);
                half3 rgb = tint * modulation * (1+dust*.52) * (ambient+direct) + reflection;
                rgb += incident * spec * (1-rough) * (kind==5 ? .42 : .095);
                // Broad response of worn paint and paving when viewed towards the low sun.
                if(kind==7 || kind==1 || kind==0)
                    rgb += incident * pow(saturate(dot(reflect(-eye,n),sun.direction)),30)
                        * (0.03 + .26*rim) * saturate(n.y);
                if(_NLOverlay.y>.5 && abs(v.world.y)<.13)
                {
                    float2 p=v.world.xz-float2(_NLOverlay.x,0);
                    float2 st=(p+float2(34,28))/float2(64,56);
                    float3 field=SAMPLE_TEXTURE2D_LOD(_NLOverlayMap,sampler_NLOverlayMap,saturate(st),0).rgb;
                    float within=step(0,min(st.x,st.y))*step(max(st.x,st.y),1);
                    float dirt=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p*.54).r;
                    float grunge=saturate(.67+.67*dirt+.48*(dust+.5));
                    float scorch=min(length(p-float2(-27,0))*.087,length(p-float2(16,0))*.22);
                    float stain=.56+.44*smoothstep(.12,1,scorch+dirt*.81);
                    float3 localLight=ambient+direct*field.y;
                    float3 painted=rgb*grunge*stain;
                    float d=length(p-float2(11,0));
                    float ringMask=1-smoothstep(.064,.085+fwidth(d),abs(d-3.52));
                    painted=lerp(painted,float3(.97,.54,.073)*(ambient+direct),ringMask*saturate(.53+dirt*2.3));
                    painted*=localLight/max(ambient+direct,.03)*(.26+.74*field.r*field.r);
                    rgb=lerp(rgb,painted,within);
                }
                rgb = MixFog(rgb,v.fog);
                return half4(rgb/(1+.34*rgb),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
