Shader "Northline/RelayHall"
{
    Properties
    {
        _Case("Portable marker", Color)=(0,0,0,0)
        _LightField("Occlusion, sun, sky", 2D)="white" {}
        _Type("Stencils",2D)="black" {}
        _Dirt("Mineral deposits",2D)="gray" {}
        _Crack("Chipped stone",2D)="gray" {}
        _Stone("Worn floor",2D)="gray" {}
        _Grain("Concrete relief",2D)="bump" {}
        _Track("Track",2D)="gray" {}
        _Rubber("Track relief",2D)="bump" {}
        _Brick("Exposed brick",2D)="gray" {}
        _Rust("Oxide",2D)="gray" {}
        _Peel("Flaking paint",2D)="gray" {}
        _Scan("Object albedo",2D)="gray" {}
        _ARM("Object surface",2D)="white" {}
        _Detail("Object relief",2D)="bump" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_LightField); SAMPLER(sampler_LightField);
            TEXTURE2D(_Type); TEXTURE2D(_Dirt); SAMPLER(sampler_Dirt);
            TEXTURE2D(_Crack); TEXTURE2D(_Stone); TEXTURE2D(_Grain);
            TEXTURE2D(_Track); TEXTURE2D(_Rubber); TEXTURE2D(_Brick);
            TEXTURE2D(_Rust); TEXTURE2D(_Peel);
            TEXTURE2D(_Scan); TEXTURE2D(_ARM); TEXTURE2D(_Detail);
            CBUFFER_START(UnityPerMaterial)
            float4 _Case;
            float4 _Feet[6];
            CBUFFER_END
            #define READ(tex,coord) SAMPLE_TEXTURE2D(tex,sampler_Dirt,coord)
            struct Varying
            {
                float4 clipPos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 norm:TEXCOORD1;
                float4 uv:TEXCOORD2;
                float4 tint:COLOR;
            };
            Varying vert(float3 vertex:POSITION,float3 normal:NORMAL,float4 tint:COLOR,float2 uv:TEXCOORD0,float2 aux:TEXCOORD1)
            {
                Varying o;
                float3 world=TransformObjectToWorld(vertex);
                o.clipPos=TransformWorldToHClip(world);
                o.p=world-float3(600,0,0);
                o.norm=TransformObjectToWorldNormal(normal);
                o.tint=tint;o.uv=float4(uv,aux);
                return o;
            }
            float stripe(float dist,float width)
            {
                float spread=max(.001,fwidth(dist)*.64);
                return 1-smoothstep(width-spread,width+spread,abs(dist));
            }
            float2 closestSeam(float2 p)
            {
                return abs(frac(p+.5)-.5);
            }
            float4 frag(Varying i):SV_Target
            {
                float3 n=normalize(i.norm);
                if(_Case.a>.5)return float4(_Case.rgb*(.75+.3*n.y),1);
                float3 p=i.p,eye=normalize(_WorldSpaceCameraPos-p-float3(600,0,0));
                float3 sun=normalize(float3(.81,.47,.35));
                float id=floor(32*i.uv.x+.5);
                float2 aux=i.uv.zw;
                float lower=1-smoothstep(-3.85,-.68,p.y);
                float2 uv=abs(n.y)>.62?p.xz:abs(n.z)>.62?p.xy:p.zy;
                float fogdist=length(_WorldSpaceCameraPos-p-float3(600,0,0));
                float3 tint=pow(max(.001,i.tint.rgb),2.2);
                float3 field=SAMPLE_TEXTURE2D_LOD(_LightField,sampler_LightField,aux,0).rgb;
                if(id>=16 || id==13 || aux.x<.0001)field=float3(i.tint.a,i.uv.y,.74);
                float ao=saturate(field.x),vis=field.y;
                float grime=READ(_Dirt,uv*.143).r;
                float grit=READ(_Dirt,uv*.88).r;
                float fleck=READ(_Dirt,uv*3.16).r;
                float3 stone=READ(_Stone,uv*.317).rgb;
                float3 chip=READ(_Crack,uv*.56).rgb;
                float2 relief=READ(_Grain,uv*.317).rg*2-1;
                float3 tang=abs(n.y)>.62?float3(1,0,0):abs(n.z)>.62?float3(1,0,0):float3(0,0,1);
                float3 bitan=abs(n.y)>.62?float3(0,0,1):float3(0,1,0);
                float baseHeight=abs(p.y+lower*6);
                float foot=1-smoothstep(0,.45+grime*1.4,baseHeight);
                float damage=saturate((.20-grime)*3.7+(.16-grit)*2.4+foot*.34);
                float rough=.83,wet=0;
                float3 emission=0;
                float3 albedo=tint*(.8+grit*.45+fleck*.47);
                if(id==0 || id==11 || id==12 || id==14)
                {
                    albedo=tint*clamp(stone.g*3.15+chip.r*1.6+grit*.58,.28,1.65);
                    if(id==0 && lower>.5 && abs(n.y)<.7)
                    {
                        float band=1-smoothstep(-4.46,-4.42,p.y);
                        albedo*=lerp(float3(1,1,1),float3(.28,.52,.48),band*(1-damage*.59));
                        float drip=READ(_Rust,uv*float2(.82,.12)).r;
                        albedo*=.65+drip*.74+grime*.68;
                    }
                    if(id==14)
                    {
                        float2 gap=closestSeam(p.xz/2.8)*2.8;
                        albedo*=1-.55*stripe(min(gap.x,gap.y),.011);
                        float lane=stripe(abs(p.z)-5.3,.043);
                        albedo=lerp(albedo,float3(.54,.35,.095),lane*saturate((grit-.08)*6));
                        wet=1-smoothstep(.12,.168,.68*grime+.32*stone.r+fleck*.043);
                        albedo*=1-.52*wet;
                    }
                    if(id==12)
                    {
                        float ridges=stripe(closestSeam(uv*float2(1,5)).y,.046);
                        albedo*=1-.39*ridges;
                        if(abs(p.x+12)>2.58)albedo=lerp(albedo,float3(.54,.36,.09),.73*(1-damage));
                    }
                }
                if(id==4)
                {
                    float3 oxide=READ(_Rust,uv*float2(.58,.4)).rgb;
                    float rust=saturate((oxide.r-oxide.g-.078)*2+.57*damage);
                    albedo=lerp(tint*(.77+grit+fleck*.4),oxide*.65,rust*.72);
                    rough=.34+rust*.5;
                }
                if(id==5 || id==6)
                {
                    float3 masonry=READ(_Brick,uv*float2(.51,.58)).rgb;
                    float3 paint=READ(_Peel,uv*.48).rgb;
                    float peel=saturate((paint.g-paint.r+.125)*6+.69*damage);
                    float joint=clamp(masonry.g*2.12,.19,1.52);
                    float2 brick=uv/float2(.278,.093);
                    brick.x+=frac(floor(brick.y)*.5);
                    float2 row=closestSeam(brick)*float2(.278,.093);
                    float mortar=stripe(min(row.x,row.y),.0045)*(1-smoothstep(6,23,fogdist));
                    joint=lerp(joint,1.35,mortar*.73);
                    float3 exposed=float3(.34,.116,.055)*joint;
                    albedo=id==6?tint*joint:lerp(tint*(.65+paint.r*.73+grit*.48),exposed,peel*.84);
                    albedo=lerp(albedo,float3(.28,.24,.19),mortar*(id==6?.71:.36*peel));
                    // Irregular bands of soot around the two exposed floor plates.
                    float endWall=1-smoothstep(1,4,abs(abs(p.z)-30.3));
                    float dx=abs(p.x-(p.z<0?14:-10));
                    float soot=(1-smoothstep(1,7,dx+grit*3+grime*5))*endWall;
                    float trails=READ(_Dirt,uv*float2(.9,.19)+float2(.37,.16)).r;
                    float deposits=saturate((.27-trails)*2.59+(.23-grit)*2.1);
                    albedo*=1-.5*damage;
                    albedo*=1-.22*deposits-.62*soot*(.32+.68*deposits);
                    relief*=.45;
                }
                if(id==7)
                {
                    float canvas=READ(_Crack,uv*2.5).g;
                    albedo*=.58+canvas*1.64+stone.g*.26;
                }
                if(id==8 || id==9 || id==1)
                {
                    albedo*=.69+.85*grit+.63*grime;
                    if(id==9)emission=albedo*.21;
                }
                if(id==10)return float4(tint*2.6,1);
                if(id==13)
                {
                    float printMask=READ(_Type,aux).r;
                    clip(printMask-.18-grit*.7);
                    albedo=float3(.84,.77,.55)*(.46+grit+grime);
                    ao=.9;
                }
                if(id==15)
                {
                    // Oval track and the old practice court share the same aggregate.
                    float2 court=p.xz-float2(6,0);
                    float radius=length(float2(court.x,max(0,abs(court.y)-11)));
                    float track=step(10.5,radius)*step(radius,15.6);
                    float3 rubber=READ(_Track,p.xz*.56).rgb;
                    relief=READ(_Rubber,p.xz*.56).rg*2-1;
                    albedo=lerp(float3(.045,.163,.132),float3(.295,.084,.057),track);
                    albedo*=clamp(rubber.r*4.8,.48,1.52);
                    if(radius>15.6 || p.x< -9)albedo=stone*.84;
                    float lanes=stripe(abs(frac((radius-10.5)/1.02+.5)-.5),.036)*track;
                    float2 b=abs(court)-float2(7.5,14);
                    float mark=max(lanes,max(stripe(max(b.x,b.y),.046),
                       max(stripe(length(court)-1.8,.042),stripe(court.y,.041)*step(b.x,0))));
                    float lacquer=saturate(4.7*grit+2.3*fleck-.18)*(1-damage*.67);
                    albedo=lerp(albedo,float3(.7,.66,.55),mark*lacquer*.84);
                    float scars=1-smoothstep(.04,.178,grime*.7+stone.r*.3+fleck*.049);
                    albedo=lerp(albedo,chip*.7,scars*.78);
                    float smoke=length(p.xz-float2(16,0))*.17;
                    smoke=min(smoke,length(float2(p.x-6.5,abs(p.z)-12))*.165);
                    smoke=min(smoke,length(float2(p.x,abs(p.z)-19))*.152);
                    albedo*=.32+.68*smoothstep(0,.94,smoke+grime*.8);
                    wet=.35*(1-smoothstep(.09,.126,grime*.54+stone.g*.46));
                }
                if(id==14 || id==15)
                {
                    float dist=length(p.xz-(id==15?float2(11,0):float2(-6,0)));
                    float paintMask=stripe(dist-3.52,.084)*saturate((grit+fleck)*3.24-.23);
                    albedo=lerp(albedo,id==15?float3(.71,.41,.103):float3(.48,.68,.64),paintMask*.87);
                    [unroll] for(int k=0;k<6;k++)
                    {
                        float3 d=p-_Feet[k].xyz;
                        ao*=1-.61*_Feet[k].w*exp(-dot(d,d)*5.8);
                    }
                }
                if(id>=16)
                {
                    float3 arm=READ(_ARM,aux).rgb;
                    albedo=READ(_Scan,aux).rgb;
                    ao*=.19+.81*arm.r;
                    rough=arm.g;
                    relief=READ(_Detail,aux).rg*2-1;
                }
                if(id==3)
                {
                    float3 ray=reflect(-eye,n);
                    float fres=pow(1-saturate(dot(eye,n)),3);
                    emission=(.46+.52*vis)*lerp(float3(.055,.076,.084),float3(.22,.32,.42),saturate(ray.y*2+.15))*(.62+fres);
                    albedo*=.19;rough=.21;relief*=.051;
                }
                albedo*=clamp(.76+.77*grime+.29*fleck,.56,1.39);
                if(abs(n.y)<.7)albedo*=1-foot*(.36+.38*damage);
                n=normalize(n+(tang*relief.x+bitan*relief.y)*lerp(.53,.09,wet));
                float3 reflected=reflect(-eye,n);
                float3 sky=lerp(float3(.37,.32,.27),float3(.43,.544,.719),saturate(.52+.55*n.y));
                float3 daylight=sky*(.38+.62*field.z)*ao*ao;
                float key=saturate(dot(n,sun));
                daylight+=float3(1.48,1.174,.796)*vis*key*(.56+.44*ao);
                float3 r=float3((frac((p.x+3)/6)-.5)*6,p.y+1.79,abs(p.z)-3.1);
                float glow=1/(1+.17*dot(r,r));
                float ceiling=saturate(dot(n,normalize(-r+float3(0,.001,0))));
                float3 interior=(float3(.106,.145,.17)+glow*float3(1.24,1.51,1.56)*(.22+.78*ceiling))*ao*ao;
                float3 light=lerp(daylight,interior,lower);
                float3 result=albedo*light+emission;
                float highlight=pow(saturate(dot(reflected,sun)),lerp(85,16,rough));
                result+=float3(1,.78,.58)*highlight*vis*(1-rough)*.28*(1-lower);
                float rim=pow(1-saturate(dot(n,eye)),3);
                float3 reflPos=p+reflected*((-1.79-p.y)/max(.01,reflected.y));
                float streak=exp(-24*pow(abs(frac((reflPos.x+3)/6)-.5),2)-.4*pow(abs(abs(reflPos.z)-3.1),2));
                result+=wet*(.08+.61*rim)*lerp(sky,float3(.14,.22,.24)+streak*.72,lower)*ao;
                float haze=1-exp(-.006*max(0,fogdist-3));
                result=lerp(result,lerp(float3(.56,.59,.625),float3(.18,.23,.24),lower),haze);
                return float4(result/(1+.28*result),1);
            }
            ENDHLSL
        }
    }
}
