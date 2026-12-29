using UnityEngine;
using static Northline.FieldUI;
using M=Northline.StoryRun.Moment;
using Shot=Northline.StoryRun.Shot;
using System.Collections;

namespace Northline
{
    public sealed partial class CampusTour
    {
        // Freeze only the performance clock. The player's place, inventory and
        // other chapter-specific state remain untouched when attention returns.
        sealed class Recollection
        {
            public int chapter,seen,cursor,first=-1;
            public float dwell,age;
            public bool stop;
            public int Count=>chapter==2?4:2;
            public bool Done=>seen==(1<<Count)-1;
            public bool Tick(float dt,float direction,bool use,bool next)
            {
                age+=dt;
                if(Done && age>.36f && next)return true;
                int old=cursor;
                if(Mathf.Abs(direction)<.3f)stop=false;
                if(!stop && Mathf.Abs(direction)>.44f)
                {
                    cursor=(cursor+Count+(direction<0?-1:1))%Count;stop=true;
                }
                if(old!=cursor || !use)dwell=0;
                if(use && (seen&(1<<cursor))==0 && (dwell+=dt)>.57f)
                {
                    if(first<0)first=cursor;
                    seen|=1<<cursor;dwell=0;age=0;
                }
                return false;
            }
        }
        static readonly string[][] Details={
            null,
            new[]{"书页里的折痕磨白了。有人把这一行来来回回背过很多遍。","我认得这个词。刚才王越就是用它来解释，为什么不能留下目击者。"},
            new[]{"曲以达还在喘。刚刚他抱着樊宗希，一路没顾上自己的伤。","才盛杰。刚才我往回跑的时候，他还留在台阶上等我。","手表响的是李佳铮。看我急，他反倒把胳膊往袖子里缩。","樊宗希。他怀里那块平板已经裂了，手还死死护在屏幕上。"},
            new[]{"左边。闫铭一的肩膀顶着我胳膊。以前他也是这么扶我的。","右边。李鹏宇每走两步，就轻轻把我的手臂往上托一下。"}
        };
        static readonly string[][] Labels={null,new[]{"散开的复习指南","professionalism"},new[]{"曲以达","才盛杰","李佳铮","樊宗希"},new[]{"左臂    闫铭一","右臂    李鹏宇"}};
        void PrepareMemory()
        {
            var s=story;var r=s.run;
            bool enter=r.Episode==1 && r.Now.speaker=="连廊尽头" || r.Second && r.Now.shot==Shot.Five || r.Third && r.M==M.Warm;
            s.memory=enter?new Recollection{chapter=r.Episode}:null;
        }
        void Attend(float dt,float direction,bool use,bool next)
        {
            var s=story;var m=s.memory;
            int before=m.seen;
            if(m.Tick(dt,direction,use,next))
            {
                s.memory=null;
                if(!s.silent && m.chapter==3)s.theme.Play();
                return;
            }
            if(before!=m.seen)Cue(m.chapter==2 && m.cursor==2?StoryRun.Sound.Chime:StoryRun.Sound.Knock,.28f);
        }
        void RecollectionHud(float w,float h)
        {
            var s=story;var m=s.memory;float x=w*.5f,y=h*.5f;
            int id=m.chapter;
            RectAt(0,0,w,h,new Color(.018f,.024f,.029f,id==3?.28f:.67f));
            RectAt(0,0,w,90,Night);
            TextAt(49,12,16,Amber,StoryRun.Label(id)+"    /    "+s.run.Place+"    ·    "+(id==1?"脚边的书":id==2?"门关上了":"肩上的重量"));
            TextAt(49,43,21,Color.white,id==1?"她的书包掉了。看清散落的两页。":id==2?"我不敢出声。挨个确认，跟我进来的是谁。":"有人从两边架起了我。闭上眼，试着跟上他们。");
            if(id==1)
            {
                for(int i=0;i<2;i++)
                {
                    float a=x-318+319*i;
                    RectAt(a-3,y-185,320,237,MetalShade);
                    RectAt(a,y-184,316,232,new Color(.79f,.744f,.63f,i==m.cursor?1:.78f));
                    for(int j=0;j<13;j++)RectAt(a+16,y-160+15*j,279,1,new Color(.16f,.24f,.33f,.24f));
                    RectAt(a+24,y-176,1,211,new Color(.52f,.12f,.1f,.51f));
                    TextAt(a+43,y-139,20,Night,i==0?"中考英语    /    复习指南":"professionalism");
                    TextAt(a+43,y-89,17,Night,i==0?"第  1  遍     第  2  遍":"n.    专业精神");
                    if(i==1)RectAt(a+41,y-110,159,2,new Color(.51f,.08f,.05f));
                }
            }
            if(id==2)for(int j=0;j<4;j++)
            {
                int role=j==0?7:j+3;
                GUI.color=(m.seen&(1<<j))!=0?Color.white:j==m.cursor?new Color(.91f,.89f,.82f):new Color(.43f,.48f,.49f);
                GUI.DrawTextureWithTexCoords(new Rect(x-355+180*j,y-134,170,170),s.cast,StoryRoster.Portrait(role));
                GUI.color=Color.white;
            }
            if(id==3)
            {
                float a=y-101;
                RectAt(0,a-35,w,95,new Color(.28f,.152f,.068f,.44f));
                for(int i=0;i<12;i++)
                {
                    float f=Mathf.Repeat(i/12f-Time.unscaledTime*.4f,1);
                    RectAt(x+(i%2==0?-1:1)*178*f,a+f*32,6+f*41,4,Color.Lerp(Rule,Amber,1-f));
                }
                TextAt(x-260,a-23,18,Color.white,"上一次，他们也一左一右。",520,TextAnchor.MiddleCenter);
                TextAt(x-260,a+20,17,Ice,"初三体育模拟考    /    最后两百米",520,TextAnchor.MiddleCenter);
            }
            float span=720f/m.Count;
            for(int i=0;i<m.Count;i++)
            {
                float a=x-360+i*span;bool pick=m.cursor==i;
                RectAt(a+4,y+62,span-8,46,pick?Amber:Navy);
                TextAt(a+4,y+69,17,pick?Night:Color.white,Labels[id][i],span-8,TextAnchor.MiddleCenter);
                float amount=(m.seen&(1<<i))!=0?1:pick?m.dwell/.57f:0;
                if(amount>0)RectAt(a+4,y+109,(span-8)*amount,4,Ice);
            }
            RectAt(x-358,y+132,716,123,Night);
            bool read=(m.seen&(1<<m.cursor))!=0;
            StoryText(x-337,y+143,674,read?Details[id][m.cursor]:"",19);
            string hint=MobilePad.Active?"左右拨动摇杆选择    /    按住互动查看":"A、D  切换    /    按住 E 查看";
            TextAt(x-346,y+209,16,Amber,m.Done?(MobilePad.Active?"再点一次互动，回到现场":"空格  回到现场"):hint,692,TextAnchor.MiddleCenter);
        }
        static readonly Color MetalShade=new Color(.105f,.12f,.13f);
        IEnumerator VerifyMemory(string prefix)
        {
            var m=story.memory;
            for(int i=0;i<m.Count;i++)
            {
                Attend(.08f,i==0?0:1,false,false);
                for(int j=0;j<9;j++)Attend(.08f,0,true,false);
            }
            if(!m.Done)throw new System.Exception("Unresolved memory "+m.chapter);
            if(!Application.isBatchMode)
            {
                yield return null;
                ScreenCapture.CaptureScreenshot(prefix+"memory_"+m.chapter+".png");yield return null;
            }
            for(int j=0;j<7;j++)Attend(.08f,0,false,false);
            Attend(.08f,0,false,true);
            if(story.memory!=null)throw new System.Exception("Memory did not release");
        }
    }
}
