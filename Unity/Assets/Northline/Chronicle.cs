using System;
using System.Collections.Generic;

namespace Northline
{
    public sealed partial class StoryRun
    {
        // 1–3 are permanent save IDs. Reading order is independent of the IDs.
        public static readonly int[] Order={7,8,1,2,3,4,5,6};
        public static readonly string[] Names={"","破碎的午后","血肉防线","折翼之盾","0055号防线的黄昏","红旗折戟，蜕变与囚徒","哨声计划与血肉孤岛","折翼长空","钢铁洪流与最后的冲锋"};
        public static readonly string[] Dates={"","14:15 — 14:45","14:16 — 14:45","14:15 — 14:45","14:45 — 16:00","14:45 — 16:30","16:00 — 22:00","13:50 — 14:15","14:04 — 14:14"};
        public static readonly string[] Context={
            "",
            "一枚漏网的导弹。窗下的你正把二次函数抄进错题本。",
            "回到巨响后一分钟。你和另外五名队员还在回四号院的路上。",
            "回到同一声巨响。楼下在上数学课，楼上迟主席在讲化学。",
            "警卫队的信号消失了。第二章幸存的五个人刚有空坐下。",
            "回到十四点四十五分。追踪失踪的迟主席，接续第一章的车厢。",
            "回到黄楼倒塌时。江边还在交火，曲以达的求救终于传了出去。",
            "课间操还没结束。林立的屏幕上，一大片空域忽然空了。",
            "时间倒回十一分钟。飞机还在云上，西郊的人抬起了头。"};
        public static readonly string[] Viewpoints={"","普通学生   /   和刘浩翔离开教室","2307 队员   /   和曲以达、才盛杰返回驻地","贴身警卫   /   护送迟洪渤进入安全屋","林立与 2307   /   寻找迟主席的下落","迟主席与第一章的学生   /   追上西去的车队","霍然与 2307   /   把同伴带回来","林立与 230732   /   找回领机的声音","99-07 炮手   /   和车长、驾驶员一起等回音"};
        public static string Label(int n)=>n==7?"前传 2.5":n==8?"前传 2.75":"第 "+n+" 章";
        public static readonly string[] Motifs={"","半块橡皮    ·    一副眼镜","一张平板    ·    八块手表","两百米    ·    一卷绷带","信标    ·    锁住的门","防雨布    ·    一道白线","格尺    ·    一张纸条","拉链    ·    一盏航灯","红薯    ·    一部旧手机"};
        public static int Following(int n)=>Order[(Array.IndexOf(Order,n)+1)%Order.Length];
        public readonly int Episode;
        public bool Extended=>Episode>3;
        public enum PlayKind { Read, Tune, Steer, Search, Passage, Tow, Reply, Pulse, Listen, Manifest, Bell, Finish }
        public sealed class Direction
        {
            public string location,role;
            public PlayKind kind;
            public string[] tags;
            public bool first;
        }
        sealed class Sequence
        {
            public readonly Beat[] beats;
            public readonly Direction[] directions;
            public readonly string[] titles;
            public Sequence(string data)
            {
                var b=new List<Beat>();var d=new List<Direction>();var t=new List<string>();
                string location="",role="";Set room=Set.RadioRoom;bool first=false;
                foreach(var raw in data.Split('\n'))
                {
                    string line=raw.Trim();if(line=="")continue;
                    string[] p=line.Split('/');
                    if(p[0].StartsWith("@"))
                    {
                        room=(Set)Enum.Parse(typeof(Set),p[0].Substring(1));
                        t.Add(p[1]);location=p[2];role=p[3];first=true;continue;
                    }
                    bool task=p[0].StartsWith("+");
                    var kind=task?(PlayKind)Enum.Parse(typeof(PlayKind),p[0].Substring(1)):PlayKind.Read;
                    var tags=task && p.Length>2?p[2].Split('·'):Array.Empty<string>();
                    Sound cue=(!task && p.Length>2)?(Sound)Enum.Parse(typeof(Sound),p[2]):Sound.None;
                    if((kind==PlayKind.Search || kind==PlayKind.Reply) && tags.Length!=4)
                        throw new FormatException("Missing character reaction at "+location+" "+p[1]);
                    if((kind==PlayKind.Listen || kind==PlayKind.Manifest) && tags.Length!=6)
                        throw new FormatException("Missing channel at "+location);
                    float length=kind==PlayKind.Listen?3:kind==PlayKind.Manifest?4:kind==PlayKind.Bell?2.5f:task?kind==PlayKind.Reply?.46f:kind==PlayKind.Search?2:kind==PlayKind.Pulse?4:kind==PlayKind.Tune?1.35f:kind==PlayKind.Steer?5:9:Math.Max(3,1.7f+.202f*p[1].Length);
                    d.Add(new Direction{kind=kind,tags=tags,role=role,location=location,first=first});first=false;
                    b.Add(new Beat(t.Count-1,room,task?Action.Interact:Action.Hear,task?"":p[0],task?"":p[1],task?p[1]:"",0,0,length,-1,cue));
                }
                b.Add(new Beat(t.Count-1,room,Action.End,"","","",0,0,0,-1,Sound.None));
                d.Add(new Direction{kind=PlayKind.Finish,role=role,location=location,tags=Array.Empty<string>()});
                beats=b.ToArray();titles=t.ToArray();directions=d.ToArray();
            }
        }
        static readonly Dictionary<int,Sequence> archive=new Dictionary<int,Sequence>();
        static Sequence Get(int n)
        {
            if(!archive.TryGetValue(n,out var s))archive.Add(n,s=new Sequence(Source(n)));
            return s;
        }
        public static string[] Chapters(int n)=>n<=3?n==1?Titles:n==2?DefenceTitles:ShieldTitles:Get(n).titles;
        public Direction ShotPlan=>Get(Episode).directions[Index];
        public PlayKind Kind=>ShotPlan.kind;
        public int Found {get;private set;}
        public int Answer {get;private set;}
        public float Dial {get;private set;}
        public float Load {get;private set;}
        public float Crossing=>Progress/Now.duration;
        public float Wave=>.5f+.5f*(float)Math.Cos(Time*3.6);
        public float Signal=>Kind==PlayKind.Tune?(Index%2==0?.54f:-.54f):.64f*(float)Math.Sin(Time*1.18+Index);
        public float Tolerance=>Assist?.47f:Kind==PlayKind.Tune?.17f:.3f;
        public float Strain=>Kind==PlayKind.Tow && Episode==6 && Now.part==6?.43f:.34f;
        public bool Aligned=>Math.Abs(Dial-Signal)<Tolerance;
        public bool Gust=>Time%4.8f>3.43f;
        public bool Warn=>Time%4.8f>2.64f;
        public static float ClueX(int i)=>i==0?-2:2;
        public static float ClueZ(int i)=>i==0?3.8f:6.8f;
        public int Inspect=>Math.Abs(X-ClueX(0))<1.12 && Math.Abs(Z-ClueZ(0))<1.15?0:
            Math.Abs(X-ClueX(1))<1.12 && Math.Abs(Z-ClueZ(1))<1.15?1:-1;
        public string Echo {get;private set;}
        public float EchoTime {get;private set;}
        bool held,centred;
        public int Channel {get;private set;}
        float press,tracking;
        void ResetShot(bool reset)
        {
            Brief=false;Channel=0;centred=true;X=0;Z=1;Low=false;Load=Dial=press=tracking=0;Found=0;Answer=-1;
            if(reset){EchoTime=0;held=false;}
        }
        void Respond(string text){Echo=text;EchoTime=3.6f;}
        public void AdvanceFrame(float dt,float right,float forward,bool use,bool advance,bool auto)
        {
            if(Kind==PlayKind.Finish)return;
            dt=Clamp(dt,0,.1f);Time+=dt;EchoTime=Math.Max(0,EchoTime-dt);
            bool down=use&&!held;held=use;
            if(Kind==PlayKind.Read)
            {
                if(Time>.32f && (advance || auto && Time>=Now.duration && EchoTime==0))Next();
                return;
            }
            var tags=ShotPlan.tags;
            switch(Kind)
            {
                case PlayKind.Listen:
                case PlayKind.Manifest:
                    if(Math.Abs(right)<.24f)centred=true;
                    if(Math.Abs(right)>.45f && centred)
                    {
                        Channel=(Channel+3+Math.Sign(right))%3;
                        centred=false;
                    }
                    if(down && (Found&(1<<Channel))==0)
                    {
                        Found|=1<<Channel;
                        Progress++;Respond(tags[Channel+3]);
                    }
                    else if(down && Found==7 && Kind==PlayKind.Manifest)
                    {
                        if(Channel==1){Progress++;Respond("二号。我就在这架飞机上。");}
                        else Respond("我没跟迟老师上同一架。再听一遍点名。");
                    }
                    break;
                case PlayKind.Bell:
                    if(use)Progress=Math.Min(2.46f,Progress+dt);
                    else if(Progress>=2.4f){Progress=2.5f;}
                    break;
                case PlayKind.Reply:
                    if(Math.Abs(right)>.3f && !use)Answer=right>0?1:0;
                    Progress=use && Answer>=0?Progress+dt:0;
                    if(Crossing>=1)Respond(tags[Answer+2]);
                    break;
                case PlayKind.Search:
                    X=Clamp(X+right*dt*3,-2.48f,2.48f);Z=Clamp(Z+forward*dt*3,1,7.6f);
                    int id=Inspect;
                    if(use && id>=0 && (Found & (1<<id))==0)
                    {
                        Found|=1<<id;Progress++;Respond(tags[id+2]);
                    }
                    break;
                case PlayKind.Tune:
                case PlayKind.Steer:
                    Dial=Clamp(Dial+right*dt*(Kind==PlayKind.Tune?.97f:1.54f),-1,1);
                    tracking=Math.Abs(right)>.1f?1.12f:Math.Max(0,tracking-dt);
                    if(Aligned && (Kind==PlayKind.Tune?use:tracking>0))Progress+=dt;
                    else if(!Assist)Progress=Math.Max(0,Progress-dt*.16f);
                    break;
                case PlayKind.Pulse:
                    if((down || Assist && use) && press<=0)
                    {
                        if(Wave>.64f || Assist){Progress++;press=.68f;}
                        else Respond("慢一点。等两条线合在一起。");
                    }
                    break;
                case PlayKind.Passage:
                    Low=use;
                    if(Gust && !use && !Assist)
                    {
                        Load+=dt;
                        if(Load>.85f){Progress=Math.Max(0,Progress-1.4f);Load=0;Respond("没站稳，等震动停下再走。");}
                    }
                    else Load=Math.Max(0,Load-dt);
                    if((!Gust || Assist) && !Low)Progress+=dt*Math.Max(0,forward)*1.5f;
                    Z=1+Progress;
                    break;
                case PlayKind.Tow:
                    Load=Clamp(Load+dt*(use?Strain:-.67f),0,1);
                    if(Load>=1)press=1.1f;
                    if(use && press<=0)
                    {
                        Progress+=dt*Clamp(forward,0,1)*(Episode==6 && Now.part==6?1.11f:1.85f);
                        if(Episode==6 && Now.part==6 && Progress>3 && Progress<6 && Found==0)
                        {Respond("绳子勒得发疼。曲以达的手从我肩头滑了下来。");Found=1;}
                    }
                    Z=1+Progress;Low=use;
                    break;
            }
            press=Math.Max(0,press-dt);
            if(Crossing>=1)Next();
        }
        public bool Exhausted=>press>0;
    }
}
