Shader "Northline/DefenceSurface"
{
    Properties
    {
        _Grain("Worn stone",2D)="white" {}
        _LightField("Courtyard occlusion",2D)="white" {}
        _Plate("Number plate",2D)="white" {}
        _Atmosphere("Clock, rubble, warmth, flare",Vector)=(0,0,0,0)
        _Relief("Relief vehicle and heat",Vector)=(-32,0,4,0)
        _FootA("Actors A and B",Vector)=(-100,0,-100,0)
        _FootB("Actors C and D",Vector)=(-100,0,-100,0)
        _Column("Head vehicle",Vector)=(-100,0,40,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            TEXTURE2D(_LightField); SAMPLER(sampler_LightField);
            TEXTURE2D(_Plate); SAMPLER(sampler_Plate);
            CBUFFER_START(UnityPerMaterial)
            float4 _Atmosphere,_Relief,_FootA,_FootB,_Column;
            CBUFFER_END
            struct V
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                float4 tint:COLOR0;
                float3 local:TEXCOORD3;
            };
            V vert(float3 vtx:POSITION,float3 normal:NORMAL,float4 tint:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.world=TransformObjectToWorld(vtx);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.local=vtx;
                o.uv=uv;
                o.tint=tint;
                return o;
            }
            float randomCell(float2 a)
            {
                float3 q=frac(a.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float footOcclusion(float2 pos,float4 points)
            {
                float2 a=pos-points.xy, b=pos-points.zw;
                return exp(-min(dot(a,a),dot(b,b))*4.8);
            }
            float textureGrain(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv).r;
            }
            float3 sky(float3 ray,float ash)
            {
                float x=saturate(ray.y);
                float2 cloudUV=ray.xz/(max(.032,x)+.19)*.32+float2(.003*_Atmosphere.x,0);
                float cloud=textureGrain(cloudUV*.53)*.72+textureGrain(cloudUV*.98)*.28;
                float3 skyLight=lerp(float3(.78,.725,.62),float3(.172,.34,.527),smoothstep(-.06,.70,x));
                skyLight+=float3(.159,.147,.14)*smoothstep(.166,.32,cloud);
                float sun=pow(saturate(dot(ray,normalize(float3(.61,.674,-.42)))),29);
                return lerp(skyLight,float3(.32,.308,.29)+cloud*.31,ash*.83)+float3(.91,.68,.40)*sun*(1-ash*.85);
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal), eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 p=i.world-float3(0,1200,0);
                float3 l=i.local;
                float kind=floor(i.uv.x*16+.5);
                float ash=_Atmosphere.y, hot=_Atmosphere.z, clock=_Atmosphere.x;
                if(kind==15)return half4(sky(-eye,ash),1);
                float3 key=normalize(float3(.61,.674,-.42));
                float2 uv=abs(n.y)>.64?l.xz:abs(n.z)>.64?l.xy:l.zy;
                float g=textureGrain(uv*.246);
                float h=textureGrain(uv*1.62);
                float detail=textureGrain(uv*6.7);
                float3 base=pow(max(i.tint.rgb,.001),2.2);
                float ao=i.tint.a, visibility=i.uv.y;
                float shine=0;
                if(kind==2)
                {
                    float2 lightUV=(p.xz+float2(24,18))/float2(48,64);
                    float2 lm=SAMPLE_TEXTURE2D(_LightField,sampler_LightField,lightUV).rg;
                    ao=lm.r;
                    visibility=lm.g;
                    float2 tileEdge=abs(frac(uv/3.65+.5)-.5);
                    float seam=smoothstep(.008,.022+min(.1,fwidth(uv.x)),min(tileEdge.x,tileEdge.y)*3.65);
                    float stain=saturate((.29-g)*4);
                    base*=seam*.33+.67;
                    base*=.83+.57*g+.86*(detail-.2);
                    base*=1-ash*.64*saturate(stain+.54);
                    float wet=1-smoothstep(.098,.142,.84*g+.16*h);
                    base=lerp(base,base*.26+float3(.15,.156,.17)*pow(1-saturate(eye.y),2),wet);
                    float scorch=exp(-.46*abs(p.z-8.8))*saturate((13-abs(p.x))/5);
                    float relief=dot((p.xz-_Relief.xz)*float2(.3,.42),(p.xz-_Relief.xz)*float2(.3,.42));
                    float lead=dot((p.xz-_Column.xz)*float2(.52,.29),(p.xz-_Column.xz)*float2(.52,.29));
                    ao*=1-.65*saturate(footOcclusion(p.xz,_FootA)+footOcclusion(p.xz,_FootB));
                    ao*=1-.77*saturate(scorch+exp(-relief)+exp(-lead));
                    shine=.25*wet;
                }
                if(kind==1)base*=.92+.07*sin(uv.x*164+4*g+8*h);
                if(kind==3)
                {
                    float3 ray=reflect(-eye,n);
                    base=base*.39+sky(ray,ash)*(.11+.14*saturate(ray.y)+.29*pow(1-saturate(dot(n,eye)),3));
                    shine=.61;
                }
                if(kind==4 || kind==12)
                {
                    shine=.145;
                    base*=.81+.67*h;
                    if(kind==12)
                    {
                        float cover=randomCell(floor(l.xz*float2(4.2,5.7)+l.y*5));
                        base=lerp(base,base*float3(.44,.55,.51),step(.52,cover));
                        base=lerp(base,base*float3(1.56,1.54,1.6),step(.847,cover));
                    }
                }
                if(kind==5)base*=.83+.89*g+.27*h;
                if(kind==6)
                {
                    float2 cell=uv*float2(3.19,7.51);
                    cell.x+=.5*frac(floor(cell.y)*.5)*2;
                    float2 brick=abs(frac(cell)-.5);
                    float mortar=smoothstep(.436,.491,max(brick.x,brick.y));
                    base*=.72+.56*randomCell(floor(cell))+.21*h;
                    base=lerp(base,float3(.281,.248,.196),mortar*.81);
                }
                if(kind==7)base*=.89+.39*g+.16*h;
                if(kind==8)base*=.63+.84*textureGrain(uv*float2(5,.52));
                if(kind==9)base*=1.32+.21*sin(uv.y*63);
                if(kind==11)
                {
                    float2 edge=abs(frac(uv/.657)-.5);
                    base*=1-.48*smoothstep(.483,.497,max(edge.x,edge.y));
                }
                if(kind==13)
                {
                    float2 signUV=float2(.5-(l.x-1.45)/1.76,.5+(l.y-3.84)/.646);
                    float ink=SAMPLE_TEXTURE2D(_Plate,sampler_Plate,signUV).r;
                    return half4(lerp(float3(.023,.067,.117),float3(.87,.834,.703),ink),1);
                }
                bool indoor=p.z< -8.47 && abs(p.x-1.45)<2.1 && p.y<3.48;
                float3 ambient=lerp(float3(.367,.412,.49),float3(.289,.299,.327),ash);
                float3 sunlight=float3(.99,.756,.479)*saturate(dot(key,n))*(1-.82*ash)*visibility;
                ambient*=.59+.41*saturate(.46+.54*n.y);
                if(indoor)ambient=float3(.46,.532,.594)*(.62+.38*saturate(n.y));
                float grit=.78+.48*g+.44*h+.19*detail;
                float3 light=ambient+sunlight;
                float2 d=p.xz-_Relief.xz;
                float2 e=p.xz-float2(-3.3,9.95);
                float fire=hot*exp(-.078*dot(e,e))+_Relief.w*exp(-.073*dot(d,d));
                light+=float3(1,.35,.058)*(_Atmosphere.w+fire*(1.1+.18*sin(clock*27)+.17*sin(clock*19)));
                float3 color=base*light*grit*lerp(.17,1,ao);
                float specular=pow(saturate(dot(n,normalize(eye+key))),35);
                color+=shine*specular*visibility*(1-.9*ash);
                if(kind==10 || kind==14)color+=base*(kind==14?.67:.93);
                float fog=1-exp(-length(_WorldSpaceCameraPos-i.world)*(.0082+.018*ash));
                float3 smoke=lerp(float3(.542,.535,.514),float3(.222,.194,.174),ash);
                return half4(lerp(color,smoke,fog*.97),1);
            }
            ENDHLSL
        }
    }
}
