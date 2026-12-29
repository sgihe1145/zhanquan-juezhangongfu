using System;

namespace Northline
{
    // A self-contained single player timeline. No network slots, scoring or match damage.
    public sealed partial class StoryRun
    {
        public enum Set { Lesson, Classroom, Stairs, Bridge, Lab, Office, Yard, Van, Perimeter, Meeting, Lobby, Passage, Track, Vault, RadioRoom, Deck, Cloud, Cabin, Gallery, Yellow, Bank, Spire, Clinic, Field }
        public enum Action { Film, Hear, Walk, Interact, Hide, Cross, Struggle, Distract, Escape, Cover, Brace, Aid, Carry, Farewell, Defend, Free, Resist, Escort, End }
        public enum Sound { None, Bell, Blast, Boots, Radio, Glass, Knock, Clang, Shots, Crack, Door, Chime, Ring, Alarm, Rotor, Tracks, Fire, Wind, Rumble }
        public sealed class Beat
        {
            public readonly int part, art;
            public readonly Set room;
            public readonly Action action;
            public readonly string speaker, line, goal;
            public readonly float x,z,duration;
            public readonly Sound sound;
            public readonly Shot shot;
            public bool Scene => action==Action.Film || action==Action.Hear;
            public Beat(int part, Set room, Action action,string speaker,string line,string goal,
                float x,float z,float duration,int art,Sound sound,Shot shot=Shot.None)
            {
                this.part=part;this.room=room;this.action=action;this.speaker=speaker;this.line=line;
                this.goal=goal;this.x=x;this.z=z;this.duration=duration;this.art=art;this.sound=sound;this.shot=shot;
            }
        }
        public static readonly string[] Titles={"晴空霹雳","烟雾中的猎杀者","断梯与器材室","西侧连廊","教务处","二号院","红肠与格瓦斯"};
        public static readonly string[] Places={"数学课","教室废墟","东侧走廊","西侧连廊","化学实验室","教务处","二号院","车厢"};
        static Beat Scene(int n,Set s,string who,string text,float time,int art=-1,Sound sound=Sound.None)
            => new Beat(n,s,art<0?Action.Hear:Action.Film,who,text,"",0,0,time,art,sound);
        static Beat Play(int n,Set s,Action act,string task,float x,float z,float t,string who,string text,Sound sound=Sound.None,int art=-1)
            => new Beat(n,s,act,who,text,task,x,z,t,art,sound);

        public static readonly Beat[] Book={
            Scene(0,Set.Lesson,"哈尔滨    /    秋末","讲台上，半截粉笔敲了敲黑板。二次函数还没讲完。",5,0,Sound.Bell),
            Scene(0,Set.Lesson,"我","我把题往错题本上抄。斜对面那个高个子，扔了半块橡皮过来。",5.4f,0),
            Scene(0,Set.Lesson,"过道那头","下节体育课抢三号半场，别迟到。",4.5f,0),
            Scene(0,Set.Lesson,"我","我刚想问他，放学去不去买烤冷面。窗外响起一声尖啸。",3.8f,0),

            Scene(1,Set.Classroom,"我","窗外一片白。气浪把我掀到了教室后面。现在，我只能听见自己的心跳。",5.6f,-1,Sound.Blast),
            Scene(1,Set.Classroom,"我","一只手伸向我，随即一声闷响。那个男生倒了下来。烟里走进一队士兵。",5.8f,-1,Sound.Shots),
            Scene(1,Set.Classroom,"王越    /    特遣队首领","Oh, what a mess… 真是可惜了，多好的教学环境啊。",5,-1,Sound.Boots),
            Scene(1,Set.Classroom,"王越","别留下目击者。做这行，最要紧的就是 professionalism，专业精神。",4.8f,-1,Sound.Radio),
            Scene(1,Set.Classroom,"我","有人捂住了我的嘴。白头发，眼镜歪了一边。是刘浩翔。",5.4f,1),
            Scene(1,Set.Classroom,"刘浩翔","嘘……别出声。",3,1),
            Scene(1,Set.Classroom,"刘浩翔","想活命就跟我走。去二号院，那边有撤离点。",4.8f,1),
            Play(1,Set.Classroom,Action.Interact,"抓住刘浩翔的手",0,3.6f,.75f,"我","镜片后面，他的眼睛在发抖。"),
            Play(1,Set.Classroom,Action.Walk,"穿过倒下的课桌，离开教室",0,10.8f,0,"我","我跟着他爬了起来。"),

            Play(2,Set.Stairs,Action.Walk,"跟上刘浩翔，查看楼梯口",-.55f,12.4f,0,"走廊","水一滴一滴落在试卷上。",Sound.Glass),
            Scene(2,Set.Stairs,"刘浩翔","……路断了。整段楼梯都塌了。",2.8f,-1,Sound.Knock),
            Scene(2,Set.Stairs,"电台    /    A2","主楼梯坍塌。正在向二楼走廊推进。",3.5f,-1,Sound.Radio),
            Play(2,Set.Stairs,Action.Walk,"进入右侧器材室",4.51f,11.6f,0,"刘浩翔","快躲！",Sound.Boots),
            Play(2,Set.Stairs,Action.Hide,"在体操垫后蹲下，等脚步声离开",4.51f,11.6f,10,"我","手电的光从铁架上慢慢扫过。"),
            Scene(2,Set.Stairs,"门外","Clear.",2.6f,-1,Sound.Boots),
            Scene(2,Set.Stairs,"刘浩翔","主路走不通。走西侧连廊，穿过去就是实验楼。",4.8f),
            Play(2,Set.Stairs,Action.Walk,"返回走廊，转向西侧连廊",-1.8f,6.7f,0,"刘浩翔","实验楼后面有条小路，能绕到二号院。"),

            Play(3,Set.Bridge,Action.Cross,"蹲低穿过窗边，避开扫过的光",0,10.8f,0,"连廊","风从碎掉的窗框里灌进来。",Sound.Boots),
            Scene(3,Set.Bridge,"我","宣传栏的碎玻璃里，映出一个紧紧抱着书包的女生。",4.6f),
            Scene(3,Set.Bridge,"连廊尽头","两声轻响。书包滚落在地，几本复习指南散开。",4,-1,Sound.Shots),
            Play(3,Set.Bridge,Action.Cross,"沿矮墙到达实验楼",0,21.8f,0,"刘浩翔","别看……我们连枪都没有。"),
            Play(3,Set.Lab,Action.Walk,"在实验台之间寻找出路",0,7.9f,0,"我","药品柜倒在后门上。前门却开了。",Sound.Door),
            Scene(3,Set.Lab,"我","一个士兵走了进来。前后都没路了。他在桌边停住，只隔着三米。",5,-1,Sound.Boots),
            Scene(3,Set.Lab,"我","他刚转过桌角，刘浩翔就扑上去，两个人撞到了墙上。",4,-1,Sound.Knock),
            Play(3,Set.Lab,Action.Struggle,"上前帮刘浩翔挣脱",0,9.6f,2.3f,"刘浩翔","按住他的手！",Sound.Knock),
            Scene(3,Set.Lab,"我","他挣扎着去抓刀。我闭上眼，抡起手里的碎砖。",4,-1,Sound.Knock),
            Scene(3,Set.Lab,"我","实验室安静了。我杀了人。半小时前，我还在为一道数学题发愁。",6),
            Play(3,Set.Lab,Action.Interact,"捡起掉落的装备",.25f,10.5f,1.3f,"刘浩翔","别发呆……快拿装备。"),
            Play(3,Set.Lab,Action.Interact,"和刘浩翔一起推开药品柜",0,14.7f,2.6f,"我","枪沉得硌手。我们合力去推那扇门。"),

            Scene(4,Set.Office,"我","我们带着缴来的枪，沿着消防楼梯下到一楼。",4),
            Scene(4,Set.Office,"我","防火门外，大厅的玻璃门被堵死了。地上的无人机还在闪。",5,-1,Sound.Radio),
            Play(4,Set.Office,Action.Walk,"绕到教务处的档案柜旁",0,6.7f,0,"刘浩翔","走教务处！后窗正对着绿化带。"),
            Scene(4,Set.Office,"我","办公室里还有一个人，背对我们，在换电台的电池。",4.3f),
            Scene(4,Set.Office,"门外","Miller！检查一下办公室，我听到动静了！",3.8f,-1,Sound.Boots),
            Play(4,Set.Office,Action.Distract,"示意刘浩翔扔出保温杯",0,7.2f,.65f,"我","他捡起脚边那个被踩扁的杯子，等我点头。"),
            Scene(4,Set.Office,"我","杯子砸上窗户。他一回头，我开了枪。我们接住他，没让他重重摔在地上。",6,-1,Sound.Shots),
            Play(4,Set.Office,Action.Escape,"趁脚步声转向，从后窗离开",-.75f,14.4f,0,"刘浩翔","快走！外面的人马上就进来了！"),

            Scene(5,Set.Yard,"我","从教务处后窗翻出来，就是二号院。过了那扇黑铁门，就能离开这里。",5.5f),
            Play(5,Set.Yard,Action.Walk,"穿过院子，靠近铁门",0,15,0,"我","风吹散了烟。铁门就在前面。"),
            Play(5,Set.Yard,Action.Walk,"冲到花坛矮墙后面",0,24,0,"刘浩翔","被包围了！",Sound.Shots),
            Scene(5,Set.Yard,"刘浩翔","他们人太多了！打！不打就得死在这儿！",3.5f,-1,Sound.Shots),
            Play(5,Set.Yard,Action.Cover,"在矮墙后掩护刘浩翔",0,24,4.5f,"我","枪托一下一下撞着肩膀。我连手都稳不住。",Sound.Shots),
            Play(5,Set.Yard,Action.Brace,"扑倒刘浩翔，保持低姿",0,24,2.4f,"我","手雷！",Sound.Clang),
            Scene(5,Set.Yard,"我","花坛塌了半截。我刚听清他的呼吸，又是一声枪响。",4.8f,-1,Sound.Blast),
            Scene(5,Set.Yard,"我","刘浩翔倒在我脚边，手死死按着肚子。眼镜碎了一半。",5,-1,Sound.Crack),
            Play(5,Set.Yard,Action.Aid,"留在刘浩翔身边，按住伤口",1.75f,24.4f,4,"我","刘浩翔！"),
            Scene(5,Set.Yard,"我","门外涌进两团白烟。两个人冲了进来，是王鸣谦和黄梓轩。",4.8f,2),
            Scene(5,Set.Yard,"王鸣谦","哟，哥几个……赶紧起来！来接你们了！",4.6f,2,Sound.Shots),
            Scene(5,Set.Yard,"黄梓轩","鸣谦！我们必须立刻撤离！",3.2f,2,Sound.Radio),
            Play(5,Set.Yard,Action.Carry,"和黄梓轩架起刘浩翔，走向车灯",0,44,0,"王鸣谦","走！上车！"),

            Scene(6,Set.Van,"车厢内","车门锁死。子弹敲在外面，只剩下几声钝响。",4.5f,3,Sound.Door),
            Scene(6,Set.Van,"我","黄梓轩一层一层往上叠敷料。王鸣谦张了张嘴，没能说出一句玩笑。",6.4f,3),
            Scene(6,Set.Van,"刘浩翔","谦哥……梓轩……",3.8f,3),
            Scene(6,Set.Van,"刘浩翔","好想再吃一顿……红肠配格瓦斯啊……",6.8f,3),
            Scene(6,Set.Van,"我","攥着我衣角的手松开了。一声轻响，那副眼镜落在地板上。",5.5f,3,Sound.Glass),
            Play(6,Set.Van,Action.Farewell,"拾起眼镜",0,0,1.5f,"","",Sound.None,3),
            Scene(6,Set.Van,"我","车还在往前开。我们三个守着他，谁都没有说话。",6.8f,3),
            Play(6,Set.Van,Action.End,"",0,0,0,"","")
        };

        public int Index {get;private set;}
        public Beat Now => Script[Index];
        public float X {get;private set;}
        public float Z {get;private set;}
        public float Time {get;private set;}
        public float Progress {get;private set;}
        public float Alert {get;private set;}
        public int Failures {get;private set;}
        public bool Failed => Alert>=1;
        public bool Low {get;private set;}
        public bool Assist;
        // Let the player read the objective and the line before starting any movement or countdown.
        public bool Brief {get;private set;}
        public float GuideX => Second?PathX:Now.room==Set.Stairs && X>2.3f && Now.x<0 ? 1.7f :
            Now.action==Action.Carry && Z<27.55f ? 1.94f : Now.x;
        public float GuideZ => Second?PathZ:Now.room==Set.Stairs && X>2.3f && Now.x<0 ? 11.5f :
            Now.action==Action.Carry && Z<27.55f ? (X<1.45f && Z<25.55f?24.9f:28.6f) : Now.z;
        public float Distance => (float)Math.Sqrt((Now.x-X)*(Now.x-X)+(Now.z-Z)*(Now.z-Z));
        public bool Near => Fixed || Distance<=(Second?(Now.action==Action.Aid || Now.action==Action.Interact?.99f:1.11f):(Now.room==Set.Stairs && Now.x>3 ? .46f : 1.55f));
        public float Scan => Now.z-6+5.3f*(float)Math.Sin(Time*1.33f);
        public static int StartOf(int part) => Array.FindIndex(Book,b=>b.part==part);
        public StoryRun(int part=0,bool second=false,bool third=false,int episode=0)
        {
            Episode=episode>=1 && episode<=8?episode:third?3:second?2:1;Third=Episode==3;Second=Episode==2;
            int n=Math.Max(0,Math.Min(part,Sections.Length-1));
            Enter(Array.FindIndex(Script,b=>b.part==n),true);
        }
        void Enter(int index,bool reset)
        {
            bool transition=reset || Now.room!=Script[index].room;
            Index=index;
            Brief=!Now.Scene && Now.action!=Action.End && Now.action!=Action.Farewell && (!Second || Now.line.Length>0);
            Time=Progress=Alert=0;
            if(Extended)ResetShot(reset);else if(Third)PlaceShield(reset);
            else if(Second)PlaceDefence();
            else if(transition){X=0;Z=1;Low=false;}
        }
        public void Retry()
        {
            // Chapter two has a local retry before each timed action, including the
            // fixed-point struggle. Reconstruct the set at that shot without losing a section.
            if(Extended){Enter(Index,true);return;}if(Third){Enter(M==Moment.Door?(int)Moment.Escape:Index,true);return;}
            var room=Now.room;
            Enter(Second?Index:Array.FindIndex(Book,b=>b.room==room),true);
        }
        public void Next()
        {
            if(Index+1<Script.Length) Enter(Index+1,false);
        }
        static float Clamp(float x,float lo,float hi) => Math.Max(lo,Math.Min(x,hi));
        // Corridor bounds and furniture footprints, in the same local metres as StoryStage.
        public static float Width(Set s) => s==Set.Bridge ? 1.55f : s==Set.Yard ? 2.65f : s==Set.Stairs ? 2.4f : 1.05f;
        public static float Length(Set s)
        {
            switch(s){
                case Set.Classroom:return 11.9f;
                case Set.Stairs:return 14;
                case Set.Bridge:return 23;
                case Set.Yard:return 45.5f;
                default:return 15.6f;
            }
        }
        void Move(float x,float z)
        {
            if(Second){MoveDefence(x,z);return;}
            float w=Width(Now.room);
            float nextZ=Clamp(Z+z,.1f,Length(Now.room)-.5f);
            if(Now.room==Set.Stairs)
            {
                if(X>2.4f) nextZ=Clamp(nextZ,10.48f,12.74f);
                if(nextZ>=10.48f && nextZ<=12.74f)w=4.85f;
                X=Clamp(X+x,-2.4f,w);
            }
            else if(Now.room==Set.Yard)
            {
                // The planter has an open lane on its right.
                if(X<1.15f && nextZ>25.55f && nextZ<27.3f) nextZ=Z;
                X=Clamp(X+x,nextZ>25.55f && nextZ<27.3f?1.15f:-w,w);
            }
            else X=Clamp(X+x,-w,w);
            Z=nextZ;
        }
        public void Step(float dt,float right,float forward,bool sprint,bool toggleLow,bool interact,bool fire,bool advance,bool auto)
        {
            if(Extended){AdvanceFrame(dt,right,forward,interact,advance,auto);return;}
            if(Third){ShieldTick(dt,right,forward,0,0,sprint,toggleLow,interact,fire,advance,auto,false);return;}
            if(Failed || Now.action==Action.End) return;
            Time+=dt;
            var b=Now;
            if(Brief)
            {
                if(Time>.25f && (advance || (auto && Time>6.5f)))
                {Brief=false;Time=0;}
                return;
            }
            if(b.Scene)
            {
                if((advance && Time>.25f) || (auto && Time>=b.duration)) Next();
                return;
            }
            if(toggleLow && b.action!=Action.Escort && b.action!=Action.Free && b.action!=Action.Resist)Low=!Low;
            if(!Fixed)
            {
                float speed=b.action==Action.Carry||b.action==Action.Escort?1.87f:Low?1.68f:sprint?5.45f:3.45f;
                Move(right*speed*dt,forward*speed*dt);
            }
            bool risk=false,working=false;
            switch(b.action)
            {
                case Action.Hide:case Action.Brace:
                    working=Low; risk=!Low && Time>1.5f;break;
                case Action.Cross:
                    risk=!Low && Math.Abs(Z-Scan)<2.4f;break;
                case Action.Struggle:case Action.Distract:
                    risk=Time>6 && !interact;working=Near && interact;break;
                case Action.Escape:risk=Time>6;break;
                case Action.Cover:working=fire;break;
                case Action.Free:working=interact;break;
                case Action.Resist:working=interact;risk=Time>2.7f && !working;break;
                case Action.Defend:
                    working=WantsLow?Low:!Low && fire;
                    risk=(WantsLow && !Low) || (!WantsLow && !working && Time>2.8f);
                    break;
                default:working=Near && interact;break;
            }
            if(!Assist)
                Alert=Clamp(Alert+dt*(risk?(b.action==Action.Cross?1.55f:.55f):-.24f),0,1);
            if(Failed){Failures++;return;}
            if(b.duration==0){if(Near)Next();return;}
            if(working) Progress+=dt;
            else if(b.action!=Action.Hide && b.action!=Action.Cover && b.action!=Action.Defend) Progress=Math.Max(0,Progress-dt*.66f);
            if(Progress>=b.duration) Next();
        }
    }
}
