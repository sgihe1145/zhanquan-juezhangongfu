Shader "Northline/Plume"
{
    Properties { _MainTex("Turbulence", 2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Vary {float4 pos:SV_POSITION; float4 data:TEXCOORD0; float3 info:TEXCOORD1;};
            Vary vert(float4 p:POSITION,float4 uv:TEXCOORD0,float2 mode:TEXCOORD1)
            {
                Vary o;
                o.pos=TransformWorldToHClip(p.xyz);
                o.data=uv;
                o.info=float3(mode,p.y);
                return o;
            }
            float noiseAt(float2 uv){return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).r;}
            half4 frag(Vary i):SV_Target
            {
                float2 q=i.data.xy;
                float t=i.data.z, seed=i.data.w;
                float r=length(q);
                float kind=i.info.x, fade=i.info.y*smoothstep(.04,.76,i.pos.w);
                if(kind==5) // Short, tapered incandescent streak.
                {
                    float core=saturate(1-abs(q.x))*saturate(1-q.y*q.y);
                    return half4(lerp(float3(5,2.6,.48),float3(1.1,.13,.015),t),core*fade*(1-t));
                }
                if(kind==4) return half4(7,2.8,.47,fade*pow(saturate(1-r),2)*(1-t));
                float sine,cosine;
                sincos(seed*17+t*1.65*sin(seed*6),sine,cosine);
                float2x2 turn=float2x2(cosine,-sine,sine,cosine);
                float2 uv=mul(turn,q*.252-float2(.03,.15)*t)+seed;
                float2 curl=float2(noiseAt(uv*.72),noiseAt(uv*.72+.57))-.5;
                uv+=float2(-curl.y,curl.x)*.165;
                float a=noiseAt(uv), b=noiseAt(uv*2.85+t*.049), c=noiseAt(uv*6.78-curl*.06);
                float n=a*.56+b*.28+c*.16;
                float edge=r+(.5-n)*.75+dot(q,curl)*.16;
                float mask=(1-smoothstep(.42,1,edge))*(1-smoothstep(.78,1,r));
                if(kind==6) return half4(.035,.026,.023,mask*fade*(1-smoothstep(.48,1,t)));
                if(kind==3)
                {
                    float band=abs(edge-(.08+.74*(1-exp(-t*6.4))));
                    return half4(.42,.34,.23,(1-smoothstep(.01,.11+.20*t,band))*fade*n*(1-t)*(1-smoothstep(.83,1,r)));
                }
                float light=saturate(.42+q.y*.34-q.x*.16+(a-noiseAt(uv+mul(turn,float2(.02,-.024))))*.88+.41*(b-.5));
                float3 soot=lerp(float3(.008,.009,.012),float3(.34,.317,.286),light*light);
                float opacity=mask*smoothstep(.13,.74,n+.34*mask-.24*t)*fade*smoothstep(-.02,.23,i.info.z);
                float3 color=soot;
                if(kind==0)
                {
                    float heat=saturate(.34+.73*mask+(n-.5)*2.38+.39*(c-.5)-2.64*t+.17*exp(-32*t)+.15*smoothstep(.55,.81,b));
                    float3 fire=lerp(float3(.27,.011,.001),float3(2.82,.153,.005),smoothstep(.12,.56,heat));
                    fire=lerp(fire,float3(4.1,.91,.028),smoothstep(.53,.83,heat));
                    fire=lerp(fire,float3(5,2.79,.51),smoothstep(.82,1.06,heat));
                    color=lerp(soot*.65,fire,smoothstep(.045,.47,heat));
                    opacity*=1-smoothstep(.36,1,t);
                }
                else if(kind==1)
                {
                    color+=float3(.69,.097,.005)*exp(-t*14)*saturate(.83-q.y)*smoothstep(.31,.73,n);
                    opacity*=smoothstep(0,.09,t)*(1-smoothstep(.15,1,t));
                }
                else
                {
                    color=lerp(float3(.046,.035,.028),float3(.4,.33,.25),light)+float3(.8,.32,.048)*exp(-t*20)*mask;
                    opacity*=(1-smoothstep(.06,1,t));
                }
                return half4(color,opacity);
            }
            ENDHLSL
        }
    }
}
