using System;

namespace Northline
{
    public sealed partial class StoryRun
    {
        public readonly bool Third;
        public static readonly string[] ShieldTitles={"稳态","大堂","铁塔断后","最后两百米","门的另一边"};
        public enum Moment
        {
            Chalk, Balance, Blind, Dive, White, Ringing, Slab, Hand, Up, Orders,
            Descent, Steps, Contact, Flash, Screen, SecondLine, Tracks, Barrage, Four, Call, Answer,
            Short, Offer, Refuse, Promise, Yes, Turn, Escape, Door,
            Silence, Cost, RunOut, Rear, Fall, Leave, Back, Lift, Warm, Pace, Cold, Coach, Sprint, Welcome,
            Aid, Thanks, Trust, Seal, Why, Gauze, Sorry, Drop, Rage, Steel, Lie, Outside, Ash, Black, End
        }
        public Moment M=>(Moment)Index;
        sealed class ShieldSequence
        {
            readonly System.Collections.Generic.List<Beat> list=new System.Collections.Generic.List<Beat>();
            void Cue(Moment m,string name,string line,float sec,Sound sound=Sound.None,Action act=Action.Hear,string goal="")
            {
                if((int)m!=list.Count)throw new InvalidOperationException("Missing scene before "+m);
                int part=m<Moment.Descent?0:m<Moment.Short?1:m<Moment.Silence?2:m<Moment.Aid?3:4;
                var set=part==0?Set.Meeting:m<Moment.Escape?Set.Lobby:part==2?Set.Passage:
                    part==3?Set.Track:Set.Vault;
                list.Add(new Beat(part,set,act,name,line,goal,0,0,sec,-1,sound));
            }
            public Beat[] Script()
            {
                Cue(Moment.Chalk,"迟洪渤","各位，看一眼这个苯环。还记得我上课怎么画的吗？",4,Sound.Bell);
                Cue(Moment.Balance,"迟洪渤","王帮想打破我们维持了十几年的化学平衡。可咱们守着这片圣土，讲究的是稳态。",7);
                Cue(Moment.Blind,"李鹏宇","不对……外围高频雷达全盲了。电子压制！",3.3f,Sound.Radio);
                Cue(Moment.Dive,"李鹏宇","防空警报没响！迟主席！趴下！！",2.1f,Sound.Rotor);
                Cue(Moment.White,"","",1.65f,Sound.Blast);
                Cue(Moment.Ringing,"我","咳咳……迟主席……",3.6f,Sound.Ring);
                Cue(Moment.Slab,"任禹翰","迟主席！迟主席你在哪儿啊！",3.8f,Sound.Knock);
                Cue(Moment.Hand,"闫铭一","骨头没断吧？还能走吗？快起来！",1.65f,Sound.Glass,Action.Free,"抓住闫铭一的手，挣脱窗框");
                Cue(Moment.Up,"闫铭一","门外只剩四个了，正在楼梯口集结。拿着，手枪火力不够！",4.9f,Sound.Clang);
                Cue(Moment.Orders,"李鹏宇","王帮已经突破西门，直奔迟主席来的。走一楼大堂，穿过二号院，撤进四号楼地下安全屋！",7,Sound.Radio);

                Cue(Moment.Descent,"任禹翰","同学们靠墙走！别堵在楼梯中间！",3.1f,Sound.Boots);
                Cue(Moment.Steps,"","",0,Sound.None,Action.Walk,"跟着警卫队下到一楼");
                Cue(Moment.Contact,"警卫","一楼已经接敌了！敌人在大堂！",0,Sound.Shots,Action.Defend,"保护队伍通过大堂");
                Cue(Moment.Flash,"闫铭一","左边花坛！两个！",2.3f,Sound.Knock);
                Cue(Moment.Screen,"","",0,Sound.Crack,Action.Walk,"趁闪光冲到大理石接待台后");
                Cue(Moment.SecondLine,"李鹏宇","反击！掩护迟主席！",0,Sound.Shots,Action.Defend,"挡住第二批追兵");
                Cue(Moment.Tracks,"我","装甲车！！快趴下！！",2.8f,Sound.Tracks);
                Cue(Moment.Barrage,"","",6.6f,Sound.Blast,Action.Brace,"蹲在接待台后，等炮火停下");
                Cue(Moment.Four,"李鹏宇","警卫班报告伤亡！",4,Sound.Ring);
                Cue(Moment.Call,"李鹏宇","总部，这里是苍穹一号！护卫队只剩我们四个了。请求立刻支援！",5.3f,Sound.Radio);
                Cue(Moment.Answer,"总部","四号院……派不出重装部队。你们必须自己突围。张子牧的机动连正在往二号院赶……",6.7f,Sound.Radio);

                Cue(Moment.Short,"我","我冲锋枪也只剩半个弹匣。走廊三十米，我们一走，谁拦住后面的人？",5.8f,Sound.Boots);
                Cue(Moment.Offer,"任禹翰","迟主席，你走吧。那些化学公式，我听着就头疼。但俺力气大，身板厚，耐打。",7.2f);
                Cue(Moment.Refuse,"迟洪渤","禹翰，你……不行！我们一起走！",3.8f);
                Cue(Moment.Promise,"任禹翰","一起走谁也走不了，这账我还是算得清的。宇哥，你带他们走。这门口我堵着。",7.1f,Sound.Tracks);
                Cue(Moment.Yes,"李鹏宇","好。",2.5f);
                Cue(Moment.Turn,"任禹翰","来啊！爷爷在这儿呢！！",3.2f,Sound.Shots);
                Cue(Moment.Escape,"李鹏宇","走！！",30,Sound.Shots,Action.Escape,"跟上队伍，穿过东侧走廊");
                Cue(Moment.Door,"","",.85f,Sound.None,Action.Interact,"推开防火门");

                Cue(Moment.Silence,"","身后的枪声停了。",3.3f,Sound.Crack);
                Cue(Moment.Cost,"李鹏宇","任禹翰拿命换出来的三十秒，别让他白死！继续跑！",4.47f,Sound.Wind);
                Cue(Moment.RunOut,"","",0,Sound.None,Action.Walk,"穿过二号院，护送迟主席");
                Cue(Moment.Rear,"我","冲锋枪空了！",0,Sound.Shots,Action.Defend,"用手枪掩护队友过中线");
                Cue(Moment.Fall,"我","趴下！别管我！带迟主席走！",3.3f,Sound.Crack);
                Cue(Moment.Leave,"李鹏宇","迟主席，你自己顺着墙根往四号楼门洞跑！别回头！",4.6f);
                Cue(Moment.Back,"闫铭一","你想得美，丢下你我回去怎么跟大伙儿交代！",3.8f,Sound.Boots);
                Cue(Moment.Lift,"李鹏宇","抓紧！",1.1f,Sound.None,Action.Aid,"搭上两人的肩膀");
                Cue(Moment.Warm,"闫铭一","哥们儿撑住，别掉链子！",3.5f,Sound.Bell);
                Cue(Moment.Pace,"李鹏宇","两步一呼，两步一吸，跟着我的节奏。",0,Sound.None,Action.Carry,"跟着同伴的脚步往前跑");
                Cue(Moment.Cold,"","",0,Sound.Blast,Action.Carry,"别松手，跟住两个人");
                Cue(Moment.Coach,"林立","别停！都给我把头抬起来！最后这两百米，拼的是骨头里那口气！",5.8f,Sound.Wind);
                Cue(Moment.Sprint,"林立","相互架着点！谁也别松手！冲过去！！",0,Sound.None,Action.Carry,"冲过终点线");
                Cue(Moment.Welcome,"张子牧","快！接应迟主席！把伤员抬进来！",4.6f,Sound.Door);

                Cue(Moment.Aid,"张子牧","救护员！先稳住血压，别让他休克了！",4.5f,Sound.Door);
                Cue(Moment.Thanks,"迟洪渤","子牧啊，今天多亏你来得及时……尤其是这三个拼死护着我的孩子，一定要照顾好……",7.5f);
                Cue(Moment.Trust,"张子牧","迟主席您放心，交给我。",3,Sound.Chime);
                Cue(Moment.Seal,"","",3,Sound.Door);
                Cue(Moment.Why,"李鹏宇","张子牧……你干什么？",3.4f);
                Cue(Moment.Gauze,"闫铭一","张哥，咱们是不是该把门再加固一下？外面王帮的人很快就会……",4.8f);
                Cue(Moment.Sorry,"张子牧","抱歉，你们知道得太多了。而且……迟主席身边，以后不需要这么多碍眼的“功臣”。",7);
                Cue(Moment.Drop,"李鹏宇","闫铭一！！",2.9f,Sound.Crack);
                Cue(Moment.Rage,"张子牧","清理干净。",1.9f);
                Cue(Moment.Steel,"","匕首落了地。李鹏宇最后回头看了我一眼。",4,Sound.Shots);
                Cue(Moment.Lie,"张子牧","这个也快死了，省颗子弹吧。把这三个都丢出去。对外就说……他们为了掩护迟主席，全部壮烈牺牲在二号院了。",9.7f);
                Cue(Moment.Outside,"我","铁门关上了。纸灰落在我们三个身上，像下了雪。",5.8f,Sound.Door);
                Cue(Moment.Ash,"林立","别停……冲过去……",5.7f,Sound.Wind);
                Cue(Moment.Black,"","",2.1f);
                Cue(Moment.End,"","",0,Sound.None,Action.End);
                return list.ToArray();
            }
        }
        public static readonly Beat[] ShieldBook=new ShieldSequence().Script();
        public string ShieldPlace=>Now.room==Set.Meeting?"二号楼  ·  顶层会议室":Now.room==Set.Lobby?"二号楼  ·  一楼大堂":
            Now.room==Set.Passage?"东侧走廊":Now.room==Set.Track?(Memory?"回忆  ·  初三体育模拟考":"二号院  ·  操场"):
            M>=Moment.Outside?"四号楼  ·  门外":"四号楼  ·  地下安全屋";
        public bool Memory=>M==Moment.Warm || M==Moment.Pace || M==Moment.Coach || (M==Moment.Sprint && Z<36);
        public bool Combat=>Now.action==Action.Defend;
        public bool Running=>Now.action==Action.Carry;
        public bool Armed=>Combat || M==Moment.Screen;
        public float TargetZ=>M==Moment.Steps?4.2f:M==Moment.Screen?8:M==Moment.Escape?30:M==Moment.RunOut?14:
            M==Moment.Pace?26:M==Moment.Cold?32:39;
        public float Elevation=>M==Moment.Steps || M==Moment.Descent?Math.Max(0,(4-Z)*.34f):0;
        public float Eye=>Elevation+(Low?.84f:1.59f);
        public float Reload {get;private set;}
        public float Hit {get;private set;}
        public float Hurt {get;private set;}
        public bool Fired {get;private set;}
        public int Rounds {get;private set;}
        public int Capacity=>M==Moment.Rear?8:18;
        public int Opponents=>M==Moment.SecondLine?3:2;
        public readonly int[] Strength=new int[3];
        public readonly float[] Vanish=new float[3];
        public float Exposure {get;private set;}
        public float Rhythm {get;private set;}
        public float EscapeLeft {get;private set;}
        public float Breath=>Z*1.56f;
        public bool Exhale=>(int)(Breath*.5f)%2==0;
        float cooldown,clearTime;
        public float FoeX(int i)=>(i==0?-1:i==1?1:.27f)*(M==Moment.Rear?2.7f:2.42f)+.54f*(float)Math.Sin(i*3.1f+Time*1.37f);
        public float FoeZ(int i)=>M==Moment.Rear?4+i*1.5f:15+i*1.3f-Math.Min(3,Time*.4f);
        public float AimYaw(int i)=>(float)(Math.Atan2(FoeX(i)-X,FoeZ(i)-Z)*180/Math.PI);
        public float AimPitch(int i)=>(float)(Math.Atan2(Eye-1.16f,Math.Sqrt(Math.Pow(FoeX(i)-X,2)+Math.Pow(FoeZ(i)-Z,2)))*180/Math.PI);
        public int Sight(float yaw,float pitch,bool forgiving)
        {
            if(!Combat || Low && M==Moment.SecondLine)return -1;
            float best=1;int id=-1;
            for(int i=0;i<Opponents;i++)
            {
                if(Strength[i]<=0)continue;
                float d=Math.Abs(FoeZ(i)-Z);
                float radius=(float)(Math.Atan2(forgiving?.83:.42,d)*180/Math.PI);
                float u=((yaw-AimYaw(i)+540)%360-180)/radius;
                float v=(pitch-AimPitch(i))/(radius*1.75f);
                float err=u*u+v*v;
                if(err<best){best=err;id=i;}
            }
            return id;
        }
        void PlaceShield(bool reset)
        {
            Brief=false;
            if(reset || M==Moment.Steps || M==Moment.Screen || M==Moment.Escape || M==Moment.Silence || M==Moment.Aid)
                X=0;
            if(reset || M!=Moment.Door)Low=false;
            Z=M<Moment.Contact?0:M<=Moment.Screen?4.2f:M<Moment.Escape?8:M==Moment.Escape?0:M==Moment.Door?30:
                M<=Moment.RunOut?1:M==Moment.Rear?14:M<=Moment.Pace?20:M==Moment.Cold?26:M<=Moment.Sprint?32:M==Moment.Welcome?39:0;
            if(M==Moment.Escape || reset)EscapeLeft=30;
            if(M==Moment.Pace || reset)Rhythm=0;
            Fired=false;Hit=Hurt=cooldown=Reload=clearTime=Exposure=0;Rounds=Capacity;
            for(int i=0;i<3;i++){Strength[i]=Combat && i<Opponents?2:0;Vanish[i]=0;}
        }
        void Pressure(float value)
        {
            Alert=Clamp(Alert+value,0,Assist?.9f:1);
            if(Failed)Failures++;
        }
        void Firefight(float dt,float yaw,float pitch,bool fire,bool forgiving)
        {
            cooldown=Math.Max(0,cooldown-dt);
            if(Reload>0){Reload=Math.Max(0,Reload-dt);if(Reload==0)Rounds=Capacity;}
            int live=0;
            for(int i=0;i<Opponents;i++)
            {
                Vanish[i]=Math.Max(0,Vanish[i]-dt);
                if(Strength[i]>0)live++;
            }
            if(live==0){if((clearTime+=dt)>.64f)Next();return;}
            bool safe=Low && M==Moment.SecondLine;
            if(fire && !safe && cooldown<=0 && Reload<=0)
            {
                int id=Sight(yaw,pitch,forgiving || Assist);
                cooldown=M==Moment.Rear?.24f:.125f;Fired=true;
                if(--Rounds==0)Reload=1.48f;
                if(id>=0){Hit=.16f;if(--Strength[id]==0)Vanish[id]=.57f;}
            }
            Exposure+=dt;
            if(safe)Pressure(-dt*.32f);
            if(Exposure>(forgiving?2.25f:1.76f)){
                Exposure=0;
                if(!safe){Hurt=.34f;Pressure(.10f+.039f*live);}
            }
        }
        public void ShieldTick(float dt,float side,float forward,float yaw,float pitch,bool sprint,bool crouch,
            bool use,bool fire,bool advance,bool auto,bool touch)
        {
            if(!Third || Failed || M==Moment.End)return;
            dt=Clamp(dt,0,.1f); Time+=dt;Fired=false;
            Hurt=Math.Max(0,Hurt-dt);Hit=Math.Max(0,Hit-dt);
            if(Now.Scene)
            {
                if((auto || Now.line.Length==0) && Time>=Now.duration || advance && Time>.38f)Next();
                return;
            }
            if(crouch && (M==Moment.SecondLine || M==Moment.Barrage))Low=!Low;
            if(Combat)
            {
                X=Clamp(X+side*dt*2.9f,-1.22f,1.22f);
                Firefight(dt,yaw,pitch,fire,touch);return;
            }
            if(M==Moment.Barrage)
            {
                Progress=Time/Now.duration;
                if(!Low && Time>1)Pressure(dt*.38f);
                else if(Low)Pressure(-dt*.24f);
                if(!Failed && Progress>=1)Next();
                return;
            }
            if(M==Moment.Escape || M==Moment.Door)
            {
                EscapeLeft=Math.Max(0,EscapeLeft-dt);
                if(!Assist && EscapeLeft<=0){Pressure(1);return;}
            }
            if(M==Moment.Hand || M==Moment.Lift || M==Moment.Door)
            {
                Progress=Clamp(Progress+(use?dt:-dt*.52f)/Now.duration,0,1);
                if(Progress>=1)Next();return;
            }
            float speed=sprint?5.6f:3.75f;
            if(Running)
            {
                bool sync=use==Exhale;
                Rhythm=Clamp(Rhythm+(sync?dt*.84f:-dt*.58f),0,1);
                speed=.89f+Rhythm*.67f;
            }
            float width=Running?.52f:M==Moment.Escape?1.05f:1.24f;
            X=Clamp(X+side*dt*speed,-width,width);
            float start=M==Moment.Cold?26:M==Moment.Sprint?32:M==Moment.Pace?20:M==Moment.Screen?4.2f:M==Moment.RunOut?1:0;
            Z=Clamp(Z+forward*dt*speed,start,TargetZ);
            Progress=(Z-start)/(TargetZ-start);
            if(Z>=TargetZ)Next();
        }
    }
}
