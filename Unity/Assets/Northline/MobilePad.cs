using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.EnhancedTouch;
using FingerTouch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase=UnityEngine.InputSystem.TouchPhase;
#endif

namespace Northline
{
    // Finger ownership lasts until release, including when a finger crosses another control.
    // All geometry is in the same 1280 x 720 reference space as the existing HUD.
    internal static partial class MobilePad
    {
        internal enum Page { Menu, Tour, Album, Reading, Story, Match, Sport, Down, Narrative }
        internal enum Key { None, Move, Look, Menu, Continue, Pause, Next, Jump, Crouch, Fire, Aim, Reload, Swap, Grenade, Aid, Kit, Mark, Request, Inspect, Role, More, Table, Knife, Drop }
        const int N=12;
        static readonly Key[] owners=new Key[N];
        static readonly Vector2[] starts=new Vector2[N];
        static readonly Vector2[] previous=new Vector2[N];
        static Vector2 end,origin;
        static Page mode;
        static int held,pressed,released,stamp=-1;
        static bool tap;
        static float w,h,scale;
        public static readonly bool Active=Application.isMobilePlatform;
        public static Vector2 Move {get;private set;}
        public static Vector2 Look {get;private set;}
        public static bool Sprint=>Move.sqrMagnitude>.92f;
        public static bool Held(Key k)=>(held&(1<<(int)k))!=0;
        public static bool Down(Key k)=>(pressed&(1<<(int)k))!=0;
        public static bool Up(Key k)=>(released&(1<<(int)k))!=0;
        struct Button
        {
            public Key key;
            public string name;
            public Rect box;
        }
        static readonly Button[] keys=new Button[20];
        static int count;
        static GUIStyle label;
        static void Add(Key key,string name,float x,float y,float d=69)
        {
            keys[count++]=new Button{key=key,name=name,box=new Rect(x-d*.5f,y-d*.5f,d,d)};
        }
        static bool expanded,rescue,canGiveUp,defuse,armed;
        public static bool Expanded=>expanded;
        static Texture2D atlas;
        internal static void Icon(int id,float x,float y,float size,Color color)
        {
            if(!atlas)atlas=Resources.Load<Texture2D>("TouchAtlas");
            GUI.color=color;
            GUI.DrawTextureWithTexCoords(new Rect(x-size/2,y-size/2,size,size),atlas,
                new Rect((id%4)*.25f,(3-id/4)*.25f,.25f,.25f));
            GUI.color=Color.white;
        }
        static void Box(Key key,string name,float x,float y,float width,float height)
        {
            keys[count++]=new Button{key=key,name=name,box=new Rect(x,y,width,height)};
        }
        internal static void Context(MatchState state,Member me)
        {
            defuse=state.Defuse;
            if(defuse)
            {
                canGiveUp=false;
                armed=state.mission.phase==DefusalRound.Phase.Armed;
                rescue=me.Up && (state.mission.worker==me.slot || state.mission.CanUse(me)>=0);
                return;
            }
            rescue=false;
            canGiveUp=!state.Sport && !me.Up && me.down<7 && me.rescuer<0;
            if(me.Up && !state.Sport)
                foreach(var q in state.players)
                    if(q.Side==me.Side && !q.Up && !q.staging && (q.position-me.position).sqrMagnitude<=10)
                    {rescue=true;break;}
        }
        static void Layout()
        {
            Defaults();
            if(!checking && Active && mode==Page.Match)ApplyLayout();
        }
        static void Defaults()
        {
            count=0;
            if(mode==Page.Menu || mode==Page.Album)return;
            Add(Key.Pause,"暂停",w-65,62,72);
            if(mode==Page.Reading)return;
            if(mode==Page.Tour)
            {
                Add(Key.Next,"机位",w-64,161);
                Add(Key.Jump,"跳跃",w-104,h-161,94);
                return;
            }
            if(mode==Page.Narrative){Add(Key.Aid,"互动",w-151,h-143,118);return;}
            if(mode==Page.Story)
            {
                Add(Key.Crouch,"蹲起",w-285,h-140,88);
                Add(Key.Aid,"互动",w-169,h-140,101);
                Add(Key.Fire,"掩护",w-86,h-249,100);
                return;
            }
            if(defuse && (mode==Page.Match || mode==Page.Down))
                Box(Key.Table,"战绩",w-212,35,104,54);
            if(mode==Page.Down)
            {
                if(canGiveUp)Box(Key.Jump,"重新部署",w*.5f-100,h*.5f+190,200,54);
                return;
            }
            bool sport=mode==Page.Sport;
            Add(Key.Fire,sport?"触碰":"",w-153,h-266,124);
            Add(Key.Crouch,"",w-158,h-102,92);
            Add(Key.Jump,"",w-55,h-150,86);
            if(sport)return;
            Add(Key.Fire,"",102,h-(defuse?440:452),96);
            Add(Key.Aim,"",w-74,h-382,92);
            Add(Key.Reload,"",w-267,h-163,86);
            Add(Key.Grenade,"",w-361,h-85,84);
            Box(Key.Knife,"切刀",w-108,h-77,97,60);
            if(defuse)Box(Key.Drop,"丢枪 / 拾取",300,h-99,112,65);
            if(defuse)
            {
                if(rescue)Box(Key.Aid,armed?"长按拆除":"长按安装",w-372,h-321,150,83);
                Box(Key.Swap,"",w/2-162,h-93,324,74);
                Box(Key.Inspect,"检视",w-324,35,102,54);
                return;
            }
            Add(Key.Kit,"",362,h-85,84);
            if(rescue)Add(Key.Aid,"",w-297,h-277,93);
            Box(Key.Swap,"",w/2-162,h-93,324,74);
            Add(Key.More,"",w-151,62,68);
            if(expanded)
            {
                Box(Key.Mark,"标记",w-390,109,111,54);
                Box(Key.Request,"请求",w-272,109,111,54);
                Box(Key.Inspect,"检视",w-390,169,111,54);
                Box(Key.Role,"兵种",w-272,169,111,54);
            }
        }
        public static void Reset()
        {
            expanded=false;System.Array.Clear(owners,0,N);
            held=pressed=released=0;tap=false;Look=Move=Vector2.zero;
        }
        static void Frame(Page page,int width,int height)
        {
            if(mode!=page){Reset();mode=page;}
            scale=Mathf.Min(width/1280f,height/720f);
            w=width/scale;h=height/scale;Layout();
            pressed=held=released=0;Move=Look=Vector2.zero;tap=false;
        }
        static void Input(int i,Vector2 p,bool begin,bool finish,bool cancel)
        {
            if(i<0 || i>=N)return;
            if(Bindings.open && EditTouch(i,p,begin,finish,cancel))return;
            if(begin)
            {
                starts[i]=previous[i]=p;
                Key key=mode==Page.Menu?Key.Menu:mode==Page.Reading?Key.Continue:
                    mode!=Page.Album && p.x<w*.38f && p.y>h*.40f?Key.Move:Key.Look;
                for(int j=0;j<count;j++)if(keys[j].box.Contains(p)){key=keys[j].key;break;}
                if(key==Key.More)expanded=!expanded;
                else if(key!=Key.Move)expanded=false;
                owners[i]=key;pressed|=1<<(int)key;
            }
            var k=owners[i];if(k==Key.None)return;
            if(cancel || finish)
            {
                if(!cancel)
                {
                    released|=1<<(int)k;
                    if(k==Key.Menu || (k==Key.Look && mode==Page.Album && (p-starts[i]).sqrMagnitude<400))
                    {tap=true;end=p;origin=starts[i];}
                }
                owners[i]=Key.None;return;
            }
            held|=1<<(int)k;
            var delta=p-previous[i];previous[i]=p;
            if(k==Key.Move)
            {
                var v=p-starts[i];v.y=-v.y;
                Move=v.sqrMagnitude<36?Vector2.zero:Vector2.ClampMagnitude(v/91,1);
            }
            // The secondary trigger is fire-only. Finger drift must not move the right thumb's aim.
            bool leftTrigger=k==Key.Fire && mode==Page.Match && starts[i].x<w*.5f;
            if(!leftTrigger && (k==Key.Look || k==Key.Fire || k==Key.Aim || k==Key.Grenade))
                Look+=new Vector2(delta.x,-delta.y)*.169f;
        }
        public static void Sample(Page page)
        {
            if(!Active || stamp==Time.frameCount)return;
            stamp=Time.frameCount;
            Frame(page,Screen.width,Screen.height);
#if ENABLE_INPUT_SYSTEM
            if(!EnhancedTouchSupport.enabled)EnhancedTouchSupport.Enable();
            var touches=FingerTouch.activeTouches;
            for(int i=0;i<touches.Count;i++)
            {
                var t=touches[i];var p=t.screenPosition;
                Input(t.finger.index,new Vector2(p.x,Screen.height-p.y)/scale,
                    t.phase==Phase.Began,t.phase==Phase.Ended,t.phase==Phase.Canceled);
            }
#endif
        }
        public static bool ButtonAt(Rect rect,GUIContent content,GUIStyle style)
        {
            if(!Active)return GUI.Button(rect,content,style);
            if(!tap || stamp!=Time.frameCount || Event.current.type!=EventType.Repaint ||
                !rect.Contains(origin) || !rect.Contains(end))return false;
            tap=false;return true;
        }
        static void Disc(Rect r,Color c)
        {
            GUI.color=Color.white;
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,r.width*.5f);
            GUI.color=Color.white;
        }
        static int Glyph(Key k)
        {
            switch(k)
            {
                case Key.Fire:return 0;
                case Key.Aim:return 1;
                case Key.Jump:return 2;
                case Key.Crouch:return 3;
                case Key.Reload:return 4;
                case Key.Grenade:return 5;
                case Key.Kit:return 6;
                case Key.Aid:return 7;
                case Key.Pause:return 8;
                case Key.More:return 9;
                default:return -1;
            }
        }
        public static void Draw(Font font,Member me=null,bool aimed=false,string transfer=null,bool canDraw=true)
        {
            if(!Active || mode==Page.Menu || mode==Page.Album || Event.current.type!=EventType.Repaint)return;
            if(label==null)label=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter,fontSize=19,padding=new RectOffset()};
            for(int j=0;j<count;j++)
            {
                var key=keys[j];var r=key.box;
                bool active=Held(key.key) || (me!=null && (key.key==Key.Aim && aimed ||
                    key.key==Key.Crouch && me.Low>.4f || key.key==Key.More && expanded));
                if(me!=null && key.key==Key.Swap)continue; // Weapon strip is the hit target.
                if(me!=null && r.width!=r.height)
                {
                    bool empty=key.key==Key.Knife && !canDraw;
                    string action=key.key==Key.Drop?transfer??"丢枪":key.key==Key.Knife && me.blade?(empty?"短刀":"收刀"):key.name;
                    FieldUI.RectAt(r.x,r.y,r.width,r.height,active?FieldUI.Amber:FieldUI.Navy);
                    label.normal.textColor=empty || key.key==Key.Drop && transfer==null?Color.gray:active?FieldUI.Navy:Color.white;
                    GUI.Label(r,action,label);continue;
                }
                int icon=me!=null && !(mode==Page.Sport && key.key==Key.Fire)?Glyph(key.key):-1;
                bool main=key.key==Key.Fire && r.width>100;
                var edge=active?FieldUI.Amber:main?new Color(1,.84f,.56f,.9f):new Color(.89f,.95f,1,.48f);
                Disc(r,edge);
                if(!active)
                {
                    float inset=main?3:1.5f;
                    Disc(new Rect(r.x+inset,r.y+inset,r.width-2*inset,r.height-2*inset),new Color(.02f,.05f,.08f,.76f));
                }
                Color tone=active?FieldUI.Navy:Color.white;
                if(icon<0){label.normal.textColor=tone;GUI.Label(r,key.name,label);continue;}
                bool badge=key.key==Key.Grenade || key.key==Key.Kit && me.kit>0;
                if(badge && !active && (key.key==Key.Kit || me.grenades==0))tone.a=.45f;
                Icon(icon,r.center.x,r.center.y,r.width*.58f,tone);
                if(badge)
                {
                    var counter=new Rect(r.xMax-27,r.yMax-27,34,32);
                    Disc(counter,FieldUI.Navy);label.normal.textColor=FieldUI.Amber;
                    GUI.Label(counter,(key.key==Key.Grenade?me.grenades:Mathf.CeilToInt(me.kit)).ToString(),label);
                }
            }
            if(mode==Page.Reading || mode==Page.Down)return;
            var center=new Vector2(161,h-211);
            for(int i=0;i<N;i++)if(owners[i]==Key.Move){center=starts[i];break;}
            if(Sprint)Icon(12,center.x,center.y-117,42,FieldUI.Amber);
            Disc(new Rect(center.x-94,center.y-94,188,188),new Color(.02f,.043f,.07f,.32f));
            var knob=center+new Vector2(Move.x,-Move.y)*68;
            Disc(new Rect(knob.x-35,knob.y-35,70,70),Sprint?FieldUI.Amber:new Color(.86f,.91f,.94f,.53f));
        }
        public static string Hint(string value)
        {
            if(string.IsNullOrEmpty(value))return value;
            if(value.Contains("（K 切换）"))return value.Replace("（K 切换）","");
            if(value.StartsWith("WASD"))return "左侧滑动移动，右侧滑动转向";
            if(value.Contains("1–4 切换兵种"))return "点兵种切换    /    按住投掷，松手投出";
            if(value.Contains("左键 触碰"))return "触碰对手，摇杆推满疾跑";
            if(value.Contains("Esc 暂停，可回看"))return "每章独立存档。点暂停可回看对白、选章或重试。";
            if(value.Contains("按住 E") || value.Contains("按 C") || value.Contains("左键") ||
                value.Contains("WASD") || value.Contains("Shift") || value.Contains("用鼠标"))
                return value.Replace("按住 E","按住互动").Replace("按 C","点蹲起").Replace("用 C","用蹲起按钮").Replace("用鼠标","右侧滑动")
                    .Replace("鼠标左键","掩护").Replace("左键","掩护").Replace("WASD","摇杆").Replace("按住 Shift","推满摇杆");
            if(value.Contains(" [") || value.Contains(" ]") || value.Contains("松开 G"))
                return value.Replace("[ R ]","").Replace("[ V ]","").Replace("[ X ]","").Replace("[ G ]","投掷").Replace("松开 G","松开按键");
            if(value.EndsWith("  Esc") || value.EndsWith("  Enter") || value.EndsWith("  K") ||
               value.EndsWith("  R") || value.EndsWith("  H") || value.EndsWith("  J") || value.EndsWith("  0"))
                return value.Substring(0,value.LastIndexOf(' ')).TrimEnd();
            return value;
        }
        static bool checking;
        public static void Verify()
        {
            checking=true;
            foreach(int width in new[]{1280,1440,1600,1728})
            {
                expanded=rescue=true;
                Frame(Page.Match,width,720);expanded=true;Layout();
                for(int i=0;i<count;i++)
                {
                    var r=keys[i].box;
                    if(r.x<0 || r.y<0 || r.xMax>w || r.yMax>h)throw new System.Exception("Control out of bounds");
                    for(int j=0;j<i;j++)if(r.Overlaps(keys[j].box))
                        throw new System.Exception("Touch overlap "+keys[i].key+"/"+keys[j].key);
                }
            }
            defuse=true;rescue=true;
            Frame(Page.Match,1280,720);
            Input(0,new Vector2(980,440),true,false,false);
            if(!Held(Key.Aid) || Held(Key.Fire))throw new System.Exception("Touch defusal action");
            Frame(Page.Menu,1280,720);
            if(Held(Key.Aid))throw new System.Exception("Touch carried across round");
            defuse=expanded=rescue=false;
            Frame(Page.Match,1600,720);
            Input(0,new Vector2(160,480),true,false,false);
            Input(1,new Vector2(1445,428),true,false,false);
            Input(2,new Vector2(910,310),true,false,false);
            if(!Down(Key.Fire))throw new System.Exception("Touch press");
            Frame(Page.Match,1600,720);
            Input(0,new Vector2(160,370),false,false,false);
            Input(1,new Vector2(1445,428),false,false,false);
            Input(2,new Vector2(951,345),false,false,false);
            if(!Sprint || !Held(Key.Fire) || Down(Key.Fire) || Look.x<=0 || Look.y>=0)throw new System.Exception("Multitouch");
            Input(1,Vector2.zero,false,true,false);
            if(!Up(Key.Fire))throw new System.Exception("Touch release");
            Reset();
            Frame(Page.Match,1280,720);
            Input(0,new Vector2(102,268),true,false,false);
            Input(0,new Vector2(140,298),false,false,false);
            if(!Held(Key.Fire) || Look.sqrMagnitude!=0)throw new System.Exception("Left trigger drift");
            Input(1,new Vector2(730,315),true,false,false);
            Input(1,new Vector2(774,315),false,false,false);
            if(Look.x<=0 || Look.y!=0)throw new System.Exception("Independent touch aim");
            Frame(Page.Down,1280,720);
            canGiveUp=true;Layout();
            Input(0,new Vector2(640,575),true,false,false);
            if(!Down(Key.Jump))throw new System.Exception("Redeploy");
            canGiveUp=false;
            Frame(Page.Menu,1280,720);Reset();checking=false;
        }
    }
}
