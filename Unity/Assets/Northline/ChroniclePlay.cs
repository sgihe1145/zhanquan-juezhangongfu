using System.Collections;
using UnityEngine;
using static Northline.FieldUI;
using K=Northline.StoryRun.PlayKind;
using Sound=Northline.StoryRun.Sound;
using Set=Northline.StoryRun.Set;

namespace Northline
{
    public sealed partial class CampusTour
    {
        void BeginChronicle(bool reset)
        {
            var s=story;var r=s.run;var b=r.Now;
            s.horizontal=0;
            if(r.Kind==K.Finish)
            {
                s.stage?.Dispose();s.stage=null;
                StartBeat(false);return;
            }
            bool mount=reset || r.Script[r.Index-1].room!=b.room;
            if(mount)
            {
                s.stage?.Dispose();
                s.stage=new StoryStage(b.room,r.Episode);
                if(s.silent && !s.stage.SetsAttached())throw new System.Exception("Lost scenery "+b.room);
                s.clock=s.step=0;s.fade=.48f;
                view.farClipPlane=147;
                StoryBackdrop(false);
            }
            if(reset || r.ShotPlan.first)
            {
                SavePart();s.theme.Stop();
                if(!s.silent && (r.Episode==7 && b.part==5 || r.Episode==8 && b.part==5 ||
                    r.Episode==4 && b.part==1 || r.Episode==5 && (b.part==1 || b.part==7) ||
                    r.Episode==6 && (b.part==7 || b.part==9)))s.theme.Play();
            }
            string bed=b.room==Set.Cloud && r.Episode==5?"Rotor":b.room==Set.Cabin?"Engine":
                b.room==Set.Field || b.room==Set.Yellow?"Fire":"Wind";
            if(!s.silent && (s.score.clip!=s.clips[bed] || !s.score.isPlaying))
            {s.score.clip=s.clips[bed];s.score.Play();}
            s.motor.Stop();s.fx.Stop();
            if(!s.silent && (r.Kind==K.Tune || r.Kind==K.Listen || r.Kind==K.Bell)){s.motor.clip=s.clips["Radio"];s.motor.volume=.17f;s.motor.Play();}
            Cue(b.sound,.57f);
            s.stage.DirectChronicle(view,r,s.clock,0,0);
        }
        void TickChronicle(float dt,Vector2 move,Vector2 look,bool use,bool advance)
        {
            var s=story;var r=s.run;
            int index=r.Index,found=r.Found;
            float progress=r.Progress,x=r.X,z=r.Z;
            r.AdvanceFrame(dt,move.x,move.y,use,advance,s.Auto);
            if(r.Index!=index){BeginChronicle(false);return;}
            s.clock+=dt;s.fade=Mathf.Max(0,s.fade-dt);
            s.horizontal=Mathf.Clamp(s.horizontal+look.x*.028f,-.57f,.57f);
            if(found!=r.Found || r.Kind==K.Pulse && progress<r.Progress)Cue(Sound.Knock,.28f);
            if((s.step+=Mathf.Abs(r.X-x)+Mathf.Abs(r.Z-z))>.76f)
            {
                s.step=0;if(!s.silent)s.fx.PlayOneShot(s.clips["step"],.31f);
            }
            bool quiet=r.Now.speaker=="一分钟后" || r.Now.speaker=="水塔下" || r.Now.speaker=="陈旭   ·   高空" ||
                r.Episode==5 && r.Now.line=="Copy." || r.Now.line=="替你什么？";
            s.score.volume=quiet?0:r.Kind==K.Tow?.19f:.11f;
            s.pulse.volume=quiet?0:r.Kind==K.Pulse?.31f:r.Kind==K.Passage && r.Warn?.29f:.0f;
            if(r.Kind==K.Bell)s.motor.volume=.22f*(1-r.Crossing);
            if(r.Kind==K.Listen)s.motor.volume=r.EchoTime>2.5f?.2f:.04f;
            if(r.Kind==K.Tune)s.motor.volume=r.Aligned?.046f:.2f;
            s.stage.DirectChronicle(view,r,s.clock,dt,s.horizontal);
        }
        void ChronicleHud(float w,float h)
        {
            var s=story;var r=s.run;var b=r.Now;var d=r.ShotPlan;var k=r.Kind;
            float c=w*.5f;
            var glass=new Color(.018f,.035f,.046f,.88f);
            if(r.Episode==6 && (b.room==Set.Spire || b.room==Set.Clinic || b.part>=7))
                RectAt(0,0,w,h,new Color(.021f,.046f,.13f,b.room==Set.Spire?.44f:.23f));
            if(b.sound==Sound.Ring)RectAt(0,0,w,h,new Color(.82f,.78f,.69f,.53f*Mathf.Exp(-r.Time)));
            RectAt(0,0,w,72,glass);
            RectAt(38,18,3,37,Amber);
            TextAt(56,6,16,Amber,s.Number+"    /    "+r.Sections[b.part]+"     ·     "+(b.part+1)+" / "+s.Sections.Length);
            TextAt(56,34,18,Color.white,d.location);
            TextAt(c,20,20,Ice,d.role,c-117,TextAnchor.MiddleRight);
            if(b.Scene)
            {
                if(r.Index==0 && r.Time<3.5f)
                {
                    RectAt(0,72,w,44,glass);
                    TextAt(56,77,16,Pale,StoryRun.Context[s.episode],w-100);
                }
                if(r.Now.speaker=="一分钟后" || r.Now.speaker=="西郊")RectAt(0,72,w,h-72,new Color(.011f,.016f,.023f,.96f));
                float y=h-154;
                int id=StoryRoster.Speaker(b.speaker);
                if(id>=0 && s.cast)
                {
                    RectAt(c-562,y-1,88,91,Night);
                    GUI.DrawTextureWithTexCoords(new Rect(c-560,y,84,84),s.cast,StoryRoster.Portrait(id));
                    RectAt(c-560,y+84,84,3,Amber);
                }
                RectAt(0,y,w,154,glass);
                RectAt(c-470,y,70,3,Amber);
                TextAt(c-470,y+12,18,Amber,b.speaker);
                StoryText(c-470,y+49,940,b.line,24);
                TextAt(c+150,y+103,15,Pale,(s.Auto?"自动    ·    ":"")+(MobilePad.Active?"轻触继续":"空格  继续       Esc  回顾"),320,TextAnchor.MiddleRight);
            }
            else
            {
                float y=h-166;
                string use=MobilePad.Active?"互动":"E",side=MobilePad.Active?"摇杆左右":"A / D",up=MobilePad.Active?"向前推杆":"W";
                string hint="";
                RectAt(c-302,y,604,144,glass);
                TextAt(c-296,y+6,21,Color.white,b.goal,592,TextAnchor.MiddleCenter);
                if(k==K.Steer || k==K.Tune)
                {
                    bool tune=k==K.Tune;
                    hint=side+(tune?"  调到蓝区，停住并按住 "+use:"  跟随蓝区，保持在范围内");
                    RectAt(c-256,y+65,512,2,Rule);
                    for(int j=-10;j<=10;j++)RectAt(c+25*j,y+59,1,j%5==0?16:8,Pale);
                    RectAt(c+250*(r.Signal-r.Tolerance),y+56,500*r.Tolerance,20,new Color(.27f,.78f,.99f,.62f));
                    RectAt(c+250*r.Dial-3,y+49,6,34,r.Aligned?Color.white:Amber);
                }
                if(k==K.Listen || k==K.Manifest)
                {
                    bool seats=k==K.Manifest;
                    hint=side+"  切换，点按 "+use+(r.Found==7?"  确认自己坐哪架":seats?"  听点名":"  呼叫");
                    RectAt(c-295,134,590,200,glass);
                    for(int j=0;j<3;j++)
                    {
                        bool active=j==r.Channel,seen=(r.Found&(1<<j))!=0;
                        float a=151+j*59;
                        if(active)RectAt(c-282,a,564,49,Navy);
                        TextAt(c-268,a+8,18,active?Amber:Pale,d.tags[j],165);
                        if(seats && seen)TextAt(c-129,a+9,16,Ice,d.tags[3+j],375);
                        else for(int m=0;m<55;m++)
                        {
                            float amp=seen?1.5f:2+Mathf.Abs(Mathf.Sin(m*7.61f+j*2+r.Time*2.3f)*Mathf.Sin(m*1.77f+r.Time))*29;
                            RectAt(c-120+m*6.6f,a+25-amp*.5f,3,amp,seen?Rule:active?Amber:Ice);
                        }
                        if(active)RectAt(c-284,a,3,49,Amber);
                    }
                    TextAt(c-286,y+49,17,Ice,r.Found==7?"刚才听见自己了吗？":d.tags[r.Channel],572,TextAnchor.MiddleCenter);
                }
                if(k==K.Bell)
                {
                    hint=r.Progress<2.4f?"按住 "+use+" ，直到人声消失":"松开 "+use+" 让格尺落下";
                    float y0=y+48+r.Crossing*23;
                    RectAt(c-218,y0,436,12,Pale);
                    for(int j=0;j<100;j++)RectAt(c-215+j*4.3f,y0,1,j%5==0?7:3,Navy);
                }
                if(k==K.Reply)
                {
                    hint=side+"  选一句，松开方向后按住 "+use;
                    for(int j=0;j<2;j++)
                    {
                        float a=c-276+j*282;
                        RectAt(a,y+44,270,43,r.Answer==j?Amber:Navy);
                        TextAt(a,y+49,17,r.Answer==j?Night:Pale,d.tags[j],270,TextAnchor.MiddleCenter);
                    }
                }
                if(k==K.Search)
                {
                    // Position feedback remains visible when a target is behind the camera.
                    var v=view.WorldToViewportPoint(s.stage.World(r.X,.1f,r.Z));
                    float headY=Mathf.Clamp((1-v.y)*h,175,y-25);
                    RectAt(v.x*w-9,headY-9,18,18,Ice);
                    RectAt(v.x*w-5,headY-5,10,10,Night);
                    hint=(MobilePad.Active?"左摇杆":"WASD")+"  靠近，按 "+use+" 查看     "+(int)r.Progress+" / 2";
                    for(int j=0;j<2;j++)
                    {
                        float a=c-275+285*j;
                        bool done=(r.Found&(1<<j))!=0;
                        float dx=StoryRun.ClueX(j)-r.X,dz=StoryRun.ClueZ(j)-r.Z;
                        string way=done?"已查看":r.Inspect==j?use:
                            (Mathf.Abs(dx)>.98f?dx<0?"左":"右":"")+(Mathf.Abs(dz)>.98f?dz>0?"前":"后":"");
                        TextAt(a,y+49,17,done?Pale:r.Inspect==j?Amber:Ice,d.tags[j]+"   "+way,265,TextAnchor.MiddleCenter);
                        if(done)continue;
                        var point=view.WorldToViewportPoint(s.stage.World(StoryRun.ClueX(j),.91f,StoryRun.ClueZ(j)));
                        float mx=Mathf.Clamp(w*point.x,86,w-86),my=Mathf.Clamp(h*(1-point.y),134,y-48);
                        RectAt(mx-83,my-18,166,36,glass);
                        TextAt(mx-83,my-17,16,r.Inspect==j?Amber:Ice,d.tags[j],166,TextAnchor.MiddleCenter);
                        RectAt(mx-2,my+18,4,17,Amber);
                    }
                }
                if(k==K.Tow || k==K.Passage)
                {
                    bool tow=k==K.Tow;
                    hint=tow?"按住 "+use+" + "+up+" 前进，体力见底前松手喘气":up+" 前进，震动前按住 "+use+" 稳住";
                    if(tow)
                    {
                        RectAt(c-206,y+63,412,6,Rule);
                        RectAt(c-206,y+63,412*(1-r.Load),6,r.Load>.71f?Amber:Ice);
                        if(r.Exhausted)hint="松开 "+use+" 恢复体力";
                    }
                    else TextAt(c-250,y+49,20,r.Warn?Amber:Ice,r.Gust?"伏低，等它过去":r.Warn?"快稳住！":"可以走",500,TextAnchor.MiddleCenter);
                }
                if(k==K.Pulse)
                {
                    hint="两条线合拢变亮时点按 "+use+(s.accessible?"，可长按":"");
                    RectAt(c-3,y+49,6,29,Rule);
                    for(int j=-1;j<=1;j+=2)RectAt(c-3+j*(1-r.Wave)*226,y+52,6,24,r.Wave>.64f?Amber:Ice);
                }
                TextAt(c-298,y+93,17,Pale,hint,596,TextAnchor.MiddleCenter);
                RectAt(c-302,y+141,604*r.Crossing,3,Amber);
            }
            if(r.EchoTime>0)
            {
                RectAt(c-352,h-223,704,44,Night);
                TextAt(c-347,h-218,18,Ice,r.Echo,694,TextAnchor.MiddleCenter);
            }
            if(s.fade>0)RectAt(0,0,w,h,new Color(.02f,.03f,.05f,s.fade*1.8f));
        }

        IEnumerator ChroniclePlayerCheck(string prefix)
        {
            foreach(int id in StoryRun.Order)
            {
                if(id<=3)continue;
                OpenStory(true);SelectEpisode(id);PlayStory(0);
                var r=story.run;
                int seen=-1,frames=0,was=-1;
                if(!story.theme.clip || story.clips.ContainsValue(null))throw new System.Exception("Chronicle audio");
                while(r.Kind!=K.Finish)
                {
                    if(r.Time>40 || story.stage==null)throw new System.Exception("Chronicle stalled "+id+"-"+r.Index);
                    if(seen!=r.Index && ++seen!=r.Index)throw new System.Exception("Skipped line");
                    if(was!=r.Now.part && r.Time>.52f && (!r.Now.Scene || r.Index==r.Script.Length-2 ||
                        r.Script[r.Index+1].part!=r.Now.part))
                    {
                        was=r.Now.part;
                        if(!Application.isBatchMode)
                        {
                            yield return null;
                            ScreenCapture.CaptureScreenshot(prefix+"timeline_"+id+"_"+was+"_"+r.Kind+".png");
                            yield return null;frames++;
                        }
                    }
                    if(!Application.isBatchMode && r.Kind==K.Search && r.Time==0)
                    {
                        // Wait for the fade without moving. A moving replay can walk
                        // the camera through a wall before the first capture.
                        for(int j=0;j<8;j++)TickChronicle(.08f,Vector2.zero,Vector2.zero,false,false);
                        yield return null;
                        ScreenCapture.CaptureScreenshot(prefix+"entry_"+id+"_"+r.Now.part+".png");
                        yield return null;
                    }
                    var prior=r.Now.room;
                    float x,z;bool use;ChronicleProbe.Input(r,false,out x,out z,out use);
                    if(!Application.isBatchMode && r.Kind==K.Search && use && r.Inspect>=0 &&
                        (r.Found&(1<<r.Inspect))==0 && (id==7 || id==5 && r.Now.part==0 || id==6 && r.Now.part==9))
                    {
                        yield return null;
                        ScreenCapture.CaptureScreenshot(prefix+"inspect_"+id+"_"+r.Now.part+"_"+r.Inspect+".png");
                        yield return null;
                    }
                    TickChronicle(.08f,new Vector2(x,z),Vector2.zero,use,r.Time>.66f);
                    if(prior!=r.Now.room)yield return null;
                }
                if(!story.finished || seen!=r.Script.Length-2)throw new System.Exception("Missing finale "+id);
                CloseStory();
                Debug.Log("Northline timeline player OK "+id+" beats="+r.Script.Length+" captures="+frames);
                yield return null;
            }
        }
    }
}
