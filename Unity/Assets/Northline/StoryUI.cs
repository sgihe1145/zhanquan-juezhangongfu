using UnityEngine;
using static Northline.FieldUI;
using Act=Northline.StoryRun.Action;
using Shot=Northline.StoryRun.Shot;
using Set=Northline.StoryRun.Set;
using Sound=Northline.StoryRun.Sound;

namespace Northline
{
    public sealed partial class CampusTour
    {
        static readonly Color Night=new Color(.022f,.035f,.051f), Ice=new Color(.58f,.83f,.91f);
        static string Instruction(StoryRun r)
        {
            if(r.Second)
            {
                switch(r.Now.shot)
                {
                    case Shot.Salvo:
                        if(r.Brief)return "按住左键掩护，看到提示时用 C 切换蹲姿。";
                        if(r.WantsLow)return r.Low?"保持低姿，等这一阵过去":"按 C 蹲下，避开冲击！";
                        return r.Low?"按 C 站起，再按住左键":"按住鼠标左键    /    掩护同伴";
                    case Shot.Grapple:return "按住 E 撑住，不要松手。";
                    case Shot.Rise:return "按住 E 撑起身体。";
                    case Shot.Entrance:return "用 WASD 扶着他进门，走到楼道里。";
                    case Shot.Withdraw:return "沿标记退回沙袋后方，从缺口穿过。";
                    case Shot.TurnBack:return "按住 Shift，跟着曲以达回去救人！";
                }
            }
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
                if(s.run.Script[i].line.Length>0){s.log=i;break;}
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
            if(s.third)ShieldPoster(w,h);
            else if(s.second && s.defenceArt)GUI.DrawTexture(new Rect(0,0,w,h),s.defenceArt,ScaleMode.ScaleAndCrop);
            else StoryStill(s.episode==5?3:s.episode==6?2:s.episode==4?1:s.episode>6?0:s.selected<1?0:s.selected<5?1:s.selected==5?2:3,w,h);
            Gradient(new Rect(0,0,w*.92f,h),Night);
            Gradient(new Rect(0,0,790,h),new Color(.01f,.022f,.04f,.96f));
            float x=Mathf.Max(56,w*.055f),y=h*.5f-314;
            RectAt(x,y,53,4,Amber);
            TextAt(x+282,y+11,15,Pale,StoryRun.Motifs[s.episode]);
            TextAt(x,y+11,15,Amber,"战 犬     /     单 人 剧 情");
            float col=w-486;
            RectAt(col-16,y+24,444,571,new Color(.018f,.031f,.043f,.9f));
            TextAt(col+8,y+38,15,Amber,"按故事时间排列     /     各篇可独立进入");
            for(int j=0;j<8;j++)
            {
                int id=StoryRun.Order[j];
                bool current=id==s.episode;
                var rect=new Rect(col,y+80+j*62,412,56);
                if(current||rect.Contains(Event.current.mousePosition))Panel(rect,current?new Color(.15f,.23f,.26f):Navy);
                if(current)RectAt(col,rect.y+4,3,48,Amber);
                TextAt(col+13,rect.y+10,17,current?Amber:Pale,id.ToString());
                TextAt(col+49,rect.y+1,18,current?Color.white:Pale,StoryRun.Names[id]);
                TextAt(col+49,rect.y+26,14,current?Ice:Pale,StoryRun.Label(id)+"     /     "+StoryRun.Dates[id]);
                if(MobilePad.ButtonAt(rect,GUIContent.none,GUIStyle.none) && !current){SelectEpisode(id);return;}
            }
            TextAt(x,y+68,18,Ice,StoryRun.Label(s.episode)+"     /     "+StoryRun.Dates[s.episode]);
            TextAt(x-2,y+110,42,Color.white,s.Title,675);
            TextAt(x,y+181,18,Color.white,StoryRun.Viewpoints[s.episode],700);
            TextAt(x,y+217,16,Pale,StoryRun.Context[s.episode],700);
            TextAt(x,y+266,16,Ice,"第 "+(s.selected+1)+" 节    /    "+s.Sections[s.selected]);
            TextAt(x+280,y+266,14,s.finished?Amber:Pale,s.finished?"本章已完成":"<   选节   >",148,TextAnchor.MiddleRight);
            float cell=(466+6f)/s.Sections.Length;
            for(int i=0;i<s.Sections.Length;i++)
            {
                float a=x+i*cell;
                bool open=i<=s.latest;
                RectAt(a,y+307,cell-6,38,i==s.selected?Amber:Night);
                TextAt(a,y+311,15,i==s.selected?Navy:open?Color.white:Rule,(i+1).ToString("00"),cell-6,TextAnchor.MiddleCenter);
                if(open && MobilePad.ButtonAt(new Rect(a,y+307,cell-6,38),GUIContent.none,GUIStyle.none))s.selected=i;
            }
            if(MenuAction(x,y+365,428,54,s.selected==0?"从头开始":s.selected==s.saved && !s.finished?"继续剧情":"重玩本节","Enter",true))
            {PlayStory(s.selected);return;}
            if(MenuAction(x,y+431,207,44,s.Auto?"自动推进":"手动推进","T"))s.Flip();
            if(MenuAction(x+218,y+431,210,44,s.accessible?"辅助开":"辅助关","H"))ToggleAssist();
            if(MenuAction(x,y+486,207,44,"人物档案","Tab")){OpenGallery();return;}
            if(MenuAction(x+218,y+486,210,44,"返回首页","Esc")){CloseStory();return;}
            TextAt(x,y+550,14,Pale,s.accessible?"辅助已开启，暴露和限时段落不会失败。":"每章独立存档。按 Esc 暂停，可回看对白、选章或重试。");
            TextAt(x,y+584,14,Amber,"虚构反战故事，包含突发声响、闪光及同伴离世情节。");
        }
        void PausedStory(float w,float h)
        {
            var s=story;float x=(w-800)/2,y=(h-466)/2;
            RectAt(0,0,w,h,new Color(.012f,.021f,.027f,.74f));
            RectAt(x,y,800,466,Night);RectAt(x,y,98,4,Amber);
            TextAt(x+36,y+25,26,Color.white,"暂停    /    "+s.run.Sections[s.run.Now.part]);
            TextAt(x+36,y+83,15,Amber,"对白回顾    ·    "+s.run.Script[s.log].speaker);
            StoryText(x+36,y+120,728,s.run.Script[s.log].line,20);
            if(MenuAction(x+36,y+196,185,43,"上一句","<"))History(-1);
            if(MenuAction(x+231,y+196,185,43,"下一句",">"))History(1);
            if(MenuAction(x+36,y+258,350,48,"继续剧情","Esc",true)){ResumeStory();return;}
            if(MenuAction(x+396,y+258,368,48,"从本节开始","R")){PlayStory(s.run.Now.part);return;}
            if(MenuAction(x+36,y+318,350,44,s.Auto?"自动推进":"手动推进","T"))s.Flip();
            if(MenuAction(x+396,y+318,368,44,s.accessible?"辅助开":"辅助关","H"))ToggleAssist();
            if(MenuAction(x+36,y+375,350,48,"选择章节","")){ChapterMenu();return;}
            if(MenuAction(x+396,y+375,368,48,"返回首页    ·    已保存到本节开头",""))CloseStory();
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
            bool fixedTask=r.Fixed;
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
            if(r.Now.action==Act.Defend)
            {
                for(int i=0;i<3;i++)
                {
                    float step=i==0?0:i==1?2.4f:3.9f;
                    float end=i==0?2.4f:i==1?3.9f:6;
                    float start=x-190+i*128;
                    bool active=r.Progress>=step && r.Progress<end;
                    RectAt(start,h-207,124,34,active?Amber:Navy);
                    TextAt(start,h-205,15,active?Night:r.Progress>=end?Ice:Pale,
                        i==0?"掩护":i==1?"蹲下":"继续掩护",124,TextAnchor.MiddleCenter);
                }
            }
            if(r.Now.action!=Act.Farewell)
            {
                RectAt(x-2,y-2,4,4,Color.white);
                if(!MobilePad.Active && r.Now.action!=Act.Escort && r.Now.action!=Act.Resist && r.Now.action!=Act.Free)
                {
                    RectAt(32,h-98,115,38,Navy);TextAt(42,h-94,15,Ice,r.Low?"蹲姿   C":"站立   C",100);
                }
                if(r.Alert>.02f)
                {
                    RectAt(x-160,h-168,320,46,Night);
                    TextAt(x-160,h-161,16,Amber,"危险    /    "+(r.Now.action==Act.Cross||r.Now.action==Act.Hide||r.Now.action==Act.Brace||r.WantsLow?"按 C 蹲下":r.Now.action==Act.Resist?"按住 E":"尽快完成目标"),320,TextAnchor.MiddleCenter);
                    RectAt(x-160,h-126,320*r.Alert,4,new Color(1,.28f,.13f));
                }
            }
        }
        void DefenceOverlay(StoryRun r,float w,float h)
        {
            var shot=r.Now.shot;
            if(shot==Shot.Ring || shot==Shot.Rise)
            {
                float opacity=shot==Shot.Ring?.78f-.55f*Mathf.Clamp01(r.Time/3):.22f*(1-r.Progress/r.Now.duration);
                RectAt(0,0,w,h,new Color(.54f,.52f,.44f,opacity));
            }
            float shade=shot==Shot.Grapple?.59f:shot==Shot.Entrance?.32f:.16f;
            var tone=new Color(.015f,.022f,.027f,shade);
            Gradient(new Rect(0,0,.19f*w,h),tone);
            Gradient(new Rect(.81f*w,0,.19f*w,h),tone,true);
            if(shot==Shot.Watch && r.Time>4.5f)
                RectAt(0,0,w,h,new Color(Night.r,Night.g,Night.b,Mathf.SmoothStep(0,1,(r.Time-4.5f)*.42f)));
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
                TextAt(cx-300,cy-150,16,Amber,StoryRun.Label(s.episode)+"    /    完",600,TextAnchor.MiddleCenter);
                TextAt(cx-300,cy-110,40,Color.white,s.Title,600,TextAnchor.MiddleCenter);
                TextAt(cx-360,cy-39,17,Pale,s.episode==6?"哨声仍在继续。原著至此，未完待续。":StoryRun.Context[StoryRun.Following(s.episode)],720,TextAnchor.MiddleCenter);
                if(MenuAction(cx-216,cy+26,432,53,s.episode==6?"回到时间线":"下一篇    /    "+StoryRun.Names[StoryRun.Following(s.episode)],"Enter",true))
                {if(s.episode==6)ChapterMenu();else NextChapter();return;}
                if(MenuAction(cx-216,cy+91,210,46,"重玩本章","R"))PlayStory(0);
                else if(MenuAction(cx+6,cy+91,210,46,"返回首页","Esc"))CloseStory();
                return;
            }
            if(s.paused){PausedStory(w,h);return;}
            if(s.memory!=null){RecollectionHud(w,h);return;}
            if(r.Extended){ChronicleHud(w,h);return;}
            if(r.Third){ShieldHud(w,h);return;}
            if(r.Second)DefenceOverlay(r,w,h);
            if(b.sound==Sound.Blast && r.Time<1.7f)
            {
                RectAt(0,0,w,h,new Color(.98f,.92f,.78f,Mathf.Clamp01((s.second?.72f:1)-r.Time*.94f)));
                RectAt(0,0,w,h,new Color(.023f,.031f,.04f,.72f*Mathf.Sin(Mathf.PI*r.Time/1.7f)));
            }
            if(s.flash>0)RectAt(0,0,w,h,new Color(1,.63f,.25f,s.flash*.52f));
            if(b.action==Act.Carry)RectAt(0,0,w,h,new Color(.86f,.88f,.86f,.2f+.08f*Mathf.Sin(s.clock)));
            if(s.fade>0 && b.sound!=Sound.Blast)RectAt(0,0,w,h,new Color(.03f,.04f,.05f,s.fade*1.6f));
            if(r.Failed)
            {
                RectAt(0,0,w,h,new Color(.015f,.028f,.053f,.92f));
                TextAt(w/2-320,h/2-50,30,Color.white,r.Now.action==Act.Brace?"没能及时伏低":r.Now.action==Act.Defend?"防线没能守住":r.Now.action==Act.Resist?"没能撑住":"被发现了",640,TextAnchor.MiddleCenter);
                TextAt(w/2-320,h/2+10,17,Amber,r.Second?"正在回到这段行动前    /    H 开启无失败辅助":"正在回到本场景开头     /     H 开启无失败辅助",640,TextAnchor.MiddleCenter);
                return;
            }
            bool reading=r.Brief||b.Scene;
            if(reading){
                RectAt(0,0,w,50,Night);RectAt(0,h-52,w,52,Night);
                TextAt(54,8,16,Pale,StoryRun.Dates[s.episode]+"    /    "+StoryRun.Viewpoints[s.episode],w-180);
            }
            float y=reading?69:34;
            Gradient(new Rect(0,y-12,625,reading?57:100),Navy);
            RectAt(37,y,3,reading?29:65,Amber);
            TextAt(55,y,16,Amber,s.Number+"   /   0"+(b.part+1)+"      "+r.Sections[b.part]+"    ·    "+r.Place);
            if(!reading)TextAt(55,y+31,21,Color.white,b.goal);
            if(!reading)
            {
                if(!MobilePad.Active)RectAt(w-216,30,186,32,Navy);
                if(!MobilePad.Active)TextAt(w-204,31,14,Pale,s.accessible?"辅助开    /    Esc 暂停":"Esc   暂停 / 回看对白",172);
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
            TextAt(left,h-42,14,Pale,MobilePad.Active?"轻触右上角暂停、回顾对白或开启辅助":"Esc  暂停和回顾     /     T  "+(s.Auto?"自动推进":"手动推进")+"     /     H  辅助"+(s.accessible?"开":"关"),640);
            TextAt(w-left-344,h-42,16,Color.white,MobilePad.Active?(r.Brief?"轻触开始行动":"轻触继续"):r.Brief?"空格或单击    开始行动":"空格或单击    继续",344,TextAnchor.MiddleRight);
            if(s.automatic)RectAt(0,h-3,w*Mathf.Clamp01(r.Time/(r.Brief?6.5f:b.duration)),3,Amber);
        }
    }
}
