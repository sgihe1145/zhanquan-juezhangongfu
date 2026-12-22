using UnityEngine;
using static Northline.FieldUI;
using Act=Northline.StoryRun.Action;
using Set=Northline.StoryRun.Set;
using Sound=Northline.StoryRun.Sound;

namespace Northline
{
    public sealed partial class CampusTour
    {
        static readonly Color Night=new Color(.022f,.035f,.051f), Ice=new Color(.58f,.83f,.91f);
        static string Instruction(StoryRun r)
        {
            switch(r.Now.action)
            {
                case Act.Hide:return "按 C 蹲下，保持 10 秒。脚步停下前别站起来。";
                case Act.Cross:return "按 C 切换蹲姿，沿窗下前进。站在光里会被发现。";
                case Act.Escape:return "按 C 可站起，按住 Shift 冲向后窗，别等他们回来。";
                case Act.Cover:return "按住鼠标左键还击，坚持到刘浩翔退回墙后。";
                case Act.Brace:return "按 C 伏低，保持到冲击过去。";
                case Act.Carry:return "沿右侧绕过花坛，架着他走向车灯。";
                case Act.Farewell:return "按住 E 拾起眼镜";
                case Act.Struggle:return "靠近后按住 E 协助刘浩翔。";
                case Act.Distract:return "在档案柜旁按住 E 发出信号。";
                case Act.Aid:return "走到他身边，按住 E 不要松手。";
                case Act.Interact:return "用 WASD 接近标记，再按住 E。";
                default:return "用鼠标转向，WASD 移动，按住 Shift 奔跑。";
            }
        }
        void History(int step)
        {
            var s=story;
            for(int i=s.log+step;i>=0 && i<=s.run.Index;i+=step)
                if(StoryRun.Book[i].line.Length>0){s.log=i;break;}
        }
        // Four stills on one atlas. Sample a little inside each frame to avoid seams.
        void StoryStill(int tile,float w,float h)
        {
            var tex=story.art;if(!tex)return;
            float aspect=(float)tex.width/tex.height;
            float dx=.496f*Mathf.Min(1,w/h/aspect),dy=.495f*Mathf.Min(1,aspect*h/w);
            float u=(tile%2)*.5f+(.5f-dx)/2,v=(tile<2?.5f:0)+(.5f-dy)/2;
            GUI.DrawTextureWithTexCoords(new Rect(0,0,w,h),tex,new Rect(u,v,dx,dy));
        }
        void StoryMenu(float w,float h)
        {
            var s=story;
            StoryStill(s.selected<1?0:s.selected<5?1:s.selected==5?2:3,w,h);
            Gradient(new Rect(0,0,w*.88f,h),Night);
            Gradient(new Rect(0,0,795,h),new Color(.01f,.022f,.04f,.91f));
            float x=70,y=h*.5f-293;
            RectAt(x,y,62,4,Amber);
            TextAt(x,y+15,16,Amber,"战 犬     /     单 人 剧 情                                     01");
            TextAt(x-4,y+54,55,Color.white,"破碎的午后");
            TextAt(x,y+145,18,Color.white,"哈尔滨，秋末。你只是一个还没下课的学生。");
            TextAt(x,y+179,17,Pale,"和刘浩翔一起活下来，去二号院找撤离点。");
            TextAt(x,y+230,15,Ice,"第 "+(s.selected+1)+" 节    /    "+StoryRun.Titles[s.selected]);
            for(int i=0;i<StoryRun.Titles.Length;i++)
            {
                float a=x+i*62;
                bool open=i<=s.latest;
                RectAt(a,y+272,55,38,i==s.selected?Amber:Night);
                TextAt(a,y+276,15,i==s.selected?Navy:open?Color.white:Rule,"0"+(i+1),55,TextAnchor.MiddleCenter);
                if(open && GUI.Button(new Rect(a,y+272,55,38),GUIContent.none,GUIStyle.none))s.selected=i;
            }
            if(MenuAction(x,y+331,427,56,s.selected==0?"从头开始":s.selected==s.saved?"继续剧情":"重玩本节","Enter",true))
            {PlayStory(s.selected);return;}
            if(MenuAction(x,y+398,207,44,s.automatic?"自动翻页":"手动翻页","T"))s.automatic=!s.automatic;
            if(MenuAction(x+217,y+398,210,44,s.accessible?"辅助开":"辅助关","H"))ToggleAssist();
            if(MenuAction(x,y+453,207,44,"人物档案","Tab")){OpenGallery();return;}
            if(MenuAction(x+217,y+453,210,44,"返回首页","Esc")){CloseStory();return;}
            TextAt(x,y+512,14,Pale,s.accessible?"辅助已开启，潜行暴露和限时段落不会失败。":"按节自动存档。按 Esc 暂停，回看对白或重试。");
            TextAt(x,y+547,14,Amber,"虚构反战故事，包含突发声响、闪光及同伴离世情节。");
        }
        void PausedStory(float w,float h)
        {
            var s=story;float x=(w-800)/2,y=(h-466)/2;
            RectAt(0,0,w,h,new Color(.012f,.021f,.027f,.74f));
            RectAt(x,y,800,466,Night);RectAt(x,y,98,4,Amber);
            TextAt(x+36,y+25,26,Color.white,"暂停    /    "+StoryRun.Titles[s.run.Now.part]);
            TextAt(x+36,y+83,15,Amber,"对白回顾    ·    "+StoryRun.Book[s.log].speaker);
            StoryText(x+36,y+120,728,StoryRun.Book[s.log].line,20);
            if(MenuAction(x+36,y+196,185,43,"上一句","<"))History(-1);
            if(MenuAction(x+231,y+196,185,43,"下一句",">"))History(1);
            if(MenuAction(x+36,y+258,350,48,"继续剧情","Esc",true)){ResumeStory();return;}
            if(MenuAction(x+396,y+258,368,48,"从本节开始","R")){PlayStory(s.run.Now.part);return;}
            if(MenuAction(x+36,y+318,350,44,s.automatic?"自动翻页":"手动翻页","T"))s.automatic=!s.automatic;
            if(MenuAction(x+396,y+318,368,44,s.accessible?"辅助开":"辅助关","H"))ToggleAssist();
            if(MenuAction(x+36,y+375,728,48,"返回首页    ·    已保存到本节开头",""))CloseStory();
        }
        void StoryText(float x,float y,float width,string text,int size)
        {
            // Explicit two-line layout also works with an old dynamic Chinese font and narrow displays.
            int fit=Mathf.Max(1,(int)(width/(size*1.05f)));
            if(text.Length<=fit)TextAt(x,y,size,Color.white,text,width);
            else
            {
                int cut=fit;
                for(int j=fit-1;j>=fit/2;j--)
                    if("。，！？……".Contains(text[j].ToString())){cut=j+1;break;}
                TextAt(x,y,size,Color.white,text.Substring(0,cut),width);
                TextAt(x,y+size+8,size,Color.white,text.Substring(cut),width);
            }
        }
        void Objective(float w,float h,StoryRun r)
        {
            float x=w/2,y=h/2;
            bool fixedTask=r.Now.action==Act.Hide || r.Now.action==Act.Cover || r.Now.action==Act.Brace;
            if(!fixedTask && !r.Near && story.stage!=null)
            {
                var dest=Destination(r);
                Vector3 point=story.stage.World(dest.x,.92f,dest.y);
                Vector3 v=view.WorldToViewportPoint(point);
                float a=Mathf.Clamp(v.x*w,56,w-56),b=Mathf.Clamp((1-v.y)*h,170,h-204);
                if(v.z<=.05f)
                {
                    bool right=Vector3.Dot(view.transform.right,point-view.transform.position)>=0;
                    a=right?w-64:64;b=y;
                    Chevron(a,b,right?10:-10,Amber);
                }
                else
                {
                    Stroke(new Vector2(a-10,b),new Vector2(a,b-10),3,Amber);
                    Stroke(new Vector2(a,b-10),new Vector2(a+10,b),3,Amber);
                    Stroke(new Vector2(a+10,b),new Vector2(a,b+10),3,Amber);
                    Stroke(new Vector2(a,b+10),new Vector2(a-10,b),3,Amber);
                }
                RectAt(a-32,b+16,64,27,Navy);
                TextAt(a-32,b+14,15,Color.white,Mathf.CeilToInt(Vector2.Distance(dest,new Vector2(r.X,r.Z)))+" m",64,TextAnchor.MiddleCenter);
            }
            string action=Instruction(r);
            if(r.Near && r.Now.duration>0 && !fixedTask)
                action="按住 E    /    "+r.Now.goal;
            if(r.Now.action==Act.Hide && r.Low) action="保持低姿    /    "+Mathf.CeilToInt(10-r.Progress)+" 秒";
            RectAt(x-310,h-108,620,60,Navy);
            TextAt(x-305,h-94,18,Color.white,action,610,TextAnchor.MiddleCenter);
            if(r.Now.duration>0)RectAt(x-310,h-52,620*Mathf.Clamp01(r.Progress/r.Now.duration),4,Amber);
            if(r.Now.action!=Act.Farewell)
            {
                RectAt(x-2,y-2,4,4,Color.white);
                RectAt(32,h-98,115,38,Navy);TextAt(42,h-94,15,Ice,r.Low?"蹲姿   C":"站立   C",100);
                if(r.Alert>.02f)
                {
                    RectAt(x-160,h-168,320,46,Night);
                    TextAt(x-160,h-161,16,Amber,"危险    /    "+(r.Now.action==Act.Cross||r.Now.action==Act.Hide?"按 C 蹲下":"尽快完成目标"),320,TextAnchor.MiddleCenter);
                    RectAt(x-160,h-126,320*r.Alert,4,new Color(1,.28f,.13f));
                }
            }
        }
        void StoryGui(float w,float h)
        {
            var s=story;
            if(inspectingPose)return;
            if(s.gallery!=null){GalleryGui(w,h);return;}
            if(s.cover){StoryMenu(w,h);return;}
            var r=s.run;var b=r.Now;
            if(FullPage(b))StoryStill(b.art,w,h);
            if(b.action==Act.End)
            {
                RectAt(0,0,w,h,Night);
                float cx=w/2,cy=h/2;
                TextAt(cx-300,cy-116,16,Amber,"第 一 章    /    完",600,TextAnchor.MiddleCenter);
                TextAt(cx-300,cy-68,40,Color.white,"破碎的午后",600,TextAnchor.MiddleCenter);
                if(MenuAction(cx-209,cy+50,199,51,"重玩本章","R"))PlayStory(0);
                else if(MenuAction(cx,cy+50,209,51,"返回首页","Enter",true))CloseStory();
                return;
            }
            if(s.paused){PausedStory(w,h);return;}
            if(b.sound==Sound.Blast && r.Time<1.7f)
            {
                RectAt(0,0,w,h,new Color(.98f,.92f,.78f,Mathf.Clamp01(1-r.Time*.94f)));
                RectAt(0,0,w,h,new Color(.023f,.031f,.04f,.72f*Mathf.Sin(Mathf.PI*r.Time/1.7f)));
            }
            if(s.flash>0)RectAt(0,0,w,h,new Color(1,.63f,.25f,s.flash*.52f));
            if(b.action==Act.Carry)RectAt(0,0,w,h,new Color(.86f,.88f,.86f,.2f+.08f*Mathf.Sin(s.clock)));
            if(s.fade>0 && b.sound!=Sound.Blast)RectAt(0,0,w,h,new Color(.03f,.04f,.05f,s.fade*1.6f));
            if(r.Failed)
            {
                RectAt(0,0,w,h,new Color(.015f,.028f,.053f,.92f));
                TextAt(w/2-320,h/2-50,30,Color.white,r.Now.action==Act.Brace?"没能及时伏低":"被发现了",640,TextAnchor.MiddleCenter);
                TextAt(w/2-320,h/2+10,17,Amber,"正在回到本场景开头     /     H 开启无失败辅助",640,TextAnchor.MiddleCenter);
                return;
            }
            bool reading=r.Brief||b.Scene;
            if(reading){RectAt(0,0,w,50,Night);RectAt(0,h-52,w,52,Night);}
            float y=reading?69:34;
            Gradient(new Rect(0,y-12,625,reading?57:100),Navy);
            RectAt(37,y,3,reading?29:65,Amber);
            TextAt(55,y,16,Amber,"01   /   0"+(b.part+1)+"      "+StoryRun.Titles[b.part]+"    ·    "+StoryRun.Places[(int)b.room]);
            if(!reading)TextAt(55,y+31,21,Color.white,b.goal);
            if(!reading)
            {
                RectAt(w-216,30,186,32,Navy);
                TextAt(w-204,31,14,Pale,s.accessible?"辅助开    /    Esc 暂停":"Esc   暂停 / 回看对白",172);
                Objective(w,h,r);
                return;
            }
            RectAt(0,h-197,w,145,new Color(.016f,.034f,.047f,.91f));
            float left=Mathf.Max(60,w*.09f);
            int portrait=StoryRoster.Speaker(b.speaker);
            if(s.cast && portrait>=0)
            {
                float x=left-22;
                RectAt(x-3,h-182,117,117,Night);
                GUI.DrawTextureWithTexCoords(new Rect(x,h-179,111,111),s.cast,
                    StoryRoster.Portrait(portrait));
                RectAt(x,h-68,111,3,Amber);
                left+=115;
            }
            TextAt(left,h-186,17,Amber,b.speaker);
            StoryText(left,h-146,w-left-Mathf.Max(60,w*.09f),b.line,24);
            left=Mathf.Max(60,w*.09f);
            if(r.Brief)
            {
                RectAt(left,h-265,760,56,Navy);
                RectAt(left,h-265,4,56,Amber);
                TextAt(left+15,h-252,17,Ice,b.goal+"    /    "+Instruction(r),734);
            }
            TextAt(left,h-42,14,Pale,"Esc  暂停和回顾     /     T  "+(s.automatic?"自动翻页":"手动翻页")+"     /     H  辅助"+(s.accessible?"开":"关"),640);
            TextAt(w-left-344,h-42,16,Color.white,r.Brief?"空格或单击    开始行动":"空格或单击    继续",344,TextAnchor.MiddleRight);
            if(s.automatic)RectAt(0,h-3,w*Mathf.Clamp01(r.Time/(r.Brief?6.5f:b.duration)),3,Amber);
        }
    }
}
