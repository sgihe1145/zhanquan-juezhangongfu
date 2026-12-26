Shader "Northline/RelayHall"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct F { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; };
            F vert(V v)
            {
                F o; o.world=TransformObjectToWorld(v.p.xyz);
                o.p=TransformWorldToHClip(o.world);o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c;return o;
            }
            float hash(float2 p) { return frac(52.982*frac(dot(p,float2(.06711,.005837)))); }
            float seam(float x,float width)
            {
                float d=max(.001,fwidth(x));
                return 1-smoothstep(width,width+d,abs(frac(x+.5)-.5));
            }
            float4 frag(F i):SV_Target
            {
                float3 p=i.world-float3(600,0,0);
                float3 c=i.c.rgb;
                float id=round(i.c.a*255);
                float2 uv=abs(i.n.y)>.5?p.xz:float2(abs(i.n.x)>.5?p.z:p.x,p.y);
                float noise=hash(floor(uv*170))-.5;
                float lower=1-smoothstep(-4,-.4,p.y);
                float3 ambient=lerp(float3(.86,.85,.85),float3(.71,.88,.98),lower);
                ambient*=.82+.18*max(i.n.y,0)+.12*i.n.x+.06*i.n.z;
                float2 sunUV=float2(p.z-.46*p.x,p.x+p.y*3.4);
                float sun=(1-seam(sunUV.x/4,.042))*(1-seam(sunUV.y/7,.042))*smoothstep(-3,1,p.y+2)*smoothstep(4,11,sunUV.y)*(1-smoothstep(17,23,sunUV.y));
                if((id==1 || id==2) && i.n.y>.8)
                {
                    if(id==1)
                    {
                        float row=floor(uv.x*5);
                        float end=uv.y*.43+hash(float2(row,7));
                        c*=.94+.12*hash(float2(row,floor(end)));
                        c-=.082*max(seam(uv.x*5,.012),seam(end,.0015));
                        c+=.02*sin(uv.x*260+sin(uv.y*4)+row);
                        float2 court=abs(uv-float2(6,0));
                        float courtMark=min(abs(max(court.x-12,court.y-20)),min(court.y,abs(length(court)-3)));
                        c=lerp(c,float3(.98,.94,.84),1-smoothstep(.055,.055+fwidth(courtMark),courtMark));
                        float2 wall=abs(float2(p.x,abs(p.z)-19))-float2(4,.5);
                        c*=.68+.32*saturate(length(max(wall,0))*.72);
                    }
                    else c*=1-.23*max(seam(p.x*.5,.006),seam(p.z*.5,.006));
                    float radius=length(uv-float2(id==1?11:-6,0));
                    float3 accent=id==1?float3(1,.49,.1):float3(.2,.87,1);
                    c=lerp(c,accent,.26*(1-smoothstep(3.47,3.6,radius)));
                    float ring=min(abs(radius-3.53),abs(radius-3.24));
                    c=lerp(c,accent,1-smoothstep(.07,.07+fwidth(radius),ring));
                    c*=.65+.35*saturate(min(21-abs(p.x),(id==1?30:8)-abs(p.z))*.6);
                }
                if(id==5)
                {
                    c*=1-.22*seam(uv.y*3,.11);
                    if(abs(uv.x+12)>2.45)c=lerp(float3(.08,.14,.17),float3(.99,.65,.12),step(.5,frac(uv.y+uv.x)));
                }
                if(id==0 && abs(i.n.y)<.5)
                {
                    c*=1-.06*max(seam(uv.x*.5,.002),seam(uv.y*.5,.002));
                    c*=.66+.34*saturate(abs(p.y+(p.y<-.5?6:0))*1.65);
                }
                c=(c+noise*.055)*ambient+sun*float3(.22,.16,.075);
                if(id==3)c=lerp(float3(1,.89,.71),float3(.69,.86,1),saturate((p.y-4)*.23));
                if(id==4)c=i.c.rgb*1.12;
                c=lerp(c,float3(.81,.81,.8),min(.18,length(i.world-_WorldSpaceCameraPos)*.003));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(max(0,c));
                #endif
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}
