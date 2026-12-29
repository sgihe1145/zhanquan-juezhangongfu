using UnityEngine;
using static Northline.FieldUI;
using M=Northline.StoryRun.Moment;
using Sound=Northline.StoryRun.Sound;

namespace Northline
{
    public sealed partial class CampusTour
    {
        void BeginShield(bool reset)
        {
            var s=story;var r=s.run;var m=r.M;
            if(m==M.End){StartBeat(false);return;}
            PrepareMemory();
            if(m==M.Cold || m==M.Welcome)s.theme.Stop();
            if(reset)
            {
                s.stage?.Dispose();
                s.stage=new StoryStage(r.Now.room);
                s.step=s.clock=s.exertion=0;s.fade=.34f;
                view.farClipPlane=r.Now.room==StoryRun.Set.Track?s.far:65;
                StoryBackdrop(false);
            }
            if(reset || r.Script[r.Index-1].part!=r.Now.part)SavePart();
            if(!s.clips.ContainsKey("Impact1"))
                foreach(string id in new[]{"Impact1","Impact3","latch","absorb"})s.clips[id]=Resources.Load<AudioClip>(id);
            s.horizontal=m==M.Rear?180:0;
            s.vertical=m==M.Steps?12:r.Combat?3:0;
            s.failClock=s.flash=s.soundGap=0;
            if(m==M.Ringing || m==M.Seal || m==M.Silence || m==M.Warm || m==M.Black)s.fx.Stop();
            var bed=s.clips[m>=M.Ringing && m<M.Silence || r.Now.room==StoryRun.Set.Track && !r.Memory && m>M.Silence?"Fire":"Wind"];
            if(s.score.clip!=bed){s.score.clip=bed;if(!s.silent)s.score.Play();}
            string loop=m==M.Escape || m==M.Door?"Shots":m==M.Tracks || m==M.Barrage?"Tracks":null;
            if(loop==null)s.motor.Stop();
            else if(!s.silent && (!s.motor.isPlaying || s.motor.clip!=s.clips[loop]))
            {
                s.motor.clip=s.clips[loop];s.motor.volume=.49f;s.motor.Play();
            }
            Cue(r.Now.sound,m==M.Silence?.29f:.69f);
            ShieldMix(s,r,0);
            s.stage.DirectShield(view,r,s.horizontal,s.vertical,s.clock,s.step,0,0,s.exertion);
        }
        void ShieldMix(Playback s,StoryRun r,float dt)
        {
            var m=r.M;
            bool mute=m==M.Ringing || m==M.Silence || m>=M.Seal && m<M.Outside || m==M.Black;
            s.score.volume=mute?0:r.Memory?.12f:m>=M.Outside?.45f: .26f;
            s.pulse.volume=mute || m<M.Blind || r.Memory?0:m>=M.Outside?.2f*Mathf.Clamp01(1-r.Time*.18f):
                r.Combat?.31f+r.Alert*.47f:m==M.Cold?.52f:.18f;
            s.pulse.pitch=r.Running?.8f+.27f*r.Rhythm:1.02f+r.Alert*.41f;
            if(m==M.Escape)s.motor.volume=.55f-r.Progress*.39f;
            if(m==M.Door)s.motor.volume=.16f;
            if(m==M.Barrage && r.Time>1 && Mathf.Repeat(r.Time,1.49f)<dt)Cue(Sound.Blast,.56f);
            if(m==M.Steel && r.Time>=.86f && r.Time-dt<.86f)Cue(Sound.Clang);
            if(m==M.Turn && r.Time>=1.4f && r.Time-dt<1.4f)Cue(Sound.Shots);
            if(m==M.Welcome && r.Time>=1.3f && r.Time-dt<1.3f)Cue(Sound.Shots);
        }
        void StepShield(float dt,Vector2 move,Vector2 look,bool sprint,bool low,bool use,bool fire,bool advance)
        {
            var s=story;var r=s.run;var before=r.Index;
            if(r.Failed)
            {
                if((s.failClock+=dt)>2.26f || (s.failClock>.45f && advance))
                {r.Retry();BeginShield(true);}
                return;
            }
            s.clock+=dt;s.fade=Mathf.Max(0,s.fade-dt);s.flash=Mathf.Max(0,s.flash-dt);
            if(r.Now.Scene)
            {
                s.horizontal=Mathf.Clamp(s.horizontal+look.x,-12,12);
                s.vertical=Mathf.Clamp(s.vertical-look.y,-8,8);
            }
            if(!r.Now.Scene && !r.Running)
            {
                float basis=r.M==M.Rear?180:0;
                s.horizontal=basis+Mathf.Clamp(Mathf.DeltaAngle(basis,s.horizontal+look.x),-53,53);
                s.vertical=Mathf.Clamp(s.vertical-look.y,-29,36);
            }
            float z=r.Z,x=r.X;
            r.ShieldTick(dt,move.x*(r.M==M.Rear?-1:1),move.y,s.horizontal,s.vertical,sprint,low,use,fire,
                advance,s.shieldAuto,MobilePad.Active);
            if(before!=r.Index){BeginShield(r.Script[before].room!=r.Now.room);return;}
            if(r.Failed){Cue(Sound.Ring);return;}
            float dist=Mathf.Abs(r.Z-z)+Mathf.Abs(r.X-x);
            s.step+=dist;s.soundGap-=dt;
            if(dist>.001f && s.soundGap<=0)
            {
                s.soundGap=r.Running?.37f:sprint?.257f:.355f;
                if(!s.silent && s.clips["step"])s.fx.PlayOneShot(s.clips["step"],r.Memory?.43f:.32f);
            }
            if(r.Fired)
            {
                s.flash=.13f;
                if(!s.silent)
                {
                    s.fx.PlayOneShot(s.clips[r.M==M.Rear?"Impact3":"Impact1"],.43f);
                    if(r.Hit>=.16f)s.fx.PlayOneShot(s.clips["absorb"],.53f);
                    if(r.Reload>0)s.fx.PlayOneShot(s.clips["latch"],.6f);
                }
            }
            if(r.Combat && r.Exposure==0)Cue(Sound.Shots,r.Low?.2f:.43f);
            ShieldMix(s,r,dt);
            s.exertion=Mathf.MoveTowards(s.exertion,r.Low?1:0,dt*5.7f);
            s.stage.DirectShield(view,r,s.horizontal,s.vertical,s.clock,s.step,dt,s.flash/.13f,s.exertion);
            if(r.Now.Scene)view.transform.Rotate(s.vertical,s.horizontal,0);
        }
        void ShieldPoster(float w,float h)
        {
            StoryStill(2,w,h);
            RectAt(0,0,w,h,new Color(.021f,.064f,.091f,.47f));
            float x=w*.78f,y=h*.51f;
            var saved=GUI.matrix;
            for(int i=0;i<60;i++)
            {
                GUIUtility.RotateAroundPivot(6,new Vector2(x,y));
                float a=i%5==0?24:9;
                RectAt(x-1,y-192,2,a,new Color(.93f,.85f,.68f,.7f));
            }
            RectAt(x-3,y-199,6,17,Amber);
            GUI.matrix=saved;
            TextAt(x-165,y-58,61,Color.white,"14:15",330,TextAnchor.MiddleCenter);
            TextAt(x-165,y+39,17,Amber,"二 号 院     /     最 后 两 百 米",330,TextAnchor.MiddleCenter);
        }
        void ShieldHud(float w,float h)
        {
            var s=story;var r=s.run;var b=r.Now;var m=r.M;
            float x=w*.5f,y=h*.5f,t=r.Time;
            bool touch=MobilePad.Active;
            if(m==M.Black){RectAt(0,0,w,h,Color.black);return;}
            if(r.Memory)RectAt(0,0,w,h,new Color(1,.71f,.33f,.136f));
            if(m>=M.Aid)RectAt(0,0,w,h,new Color(.018f,.1f,.18f,.147f));
            if(m==M.White)RectAt(0,0,w,h,Color.Lerp(new Color(.95f,.91f,.83f),Color.black,t/1.46f));
            if(m==M.Screen || m==M.Ringing || m==M.Warm || m==M.Cold)
                RectAt(0,0,w,h,new Color(1,.91f,.76f,Mathf.Clamp01(.81f-t)));
            if(s.fade>0)RectAt(0,0,w,h,new Color(0,0,0,s.fade*2.9f));
            if(m==M.Ash)RectAt(0,0,w,h,new Color(0,0,0,Mathf.Clamp01((t-1.56f)*.28f)));
            if(m==M.White)return;
            float shade=Mathf.Max(r.Alert*.66f,r.Hurt*1.8f);
            if(shade>0)for(int i=0;i<2;i++)
                Gradient(new Rect(i==0?0:w*.67f,0,w*.33f,h),new Color(.56f,.086f,.043f,shade),i==1);
            if(r.Failed)
            {
                RectAt(0,0,w,h,new Color(.01f,.016f,.033f,.88f));
                TextAt(x-360,y-52,29,Color.white,r.M==M.Barrage?"没能及时躲开炮火":r.Combat?"没能掩护队友通过":"没能及时离开走廊",720,TextAnchor.MiddleCenter);
                TextAt(x-360,y+7,18,Amber,"正在回到行动开始前    /    可在暂停菜单开启辅助",720,TextAnchor.MiddleCenter);
                return;
            }
            if(b.Scene)
            {
                RectAt(0,0,w,35,Color.black);RectAt(0,h-35,w,35,Color.black);
                if(m<M.Outside)
                {
                    TextAt(47,2,16,Ice,"03    /    0"+(b.part+1)+"      "+r.Place);
                    TextAt(w-457,2,15,Pale,m==M.Chalk || m==M.Balance?"与第一章同时    /    迟帮核心警卫队":r.Memory?"初三   /   体育模拟考":"折 翼 之 盾",386,TextAnchor.MiddleRight);
                }
                if(b.line.Length>0)
                    TextAt(x-344,h-33,15,Pale,touch?"轻触继续":s.Auto?"空格跳过本句     /     T 改为手动":"空格继续     /     T 自动推进",688,TextAnchor.MiddleCenter);
            }
            else
            {
                Gradient(new Rect(0,18,615,89),new Color(.018f,.031f,.045f,.93f));
                RectAt(35,34,3,53,Amber);
                TextAt(53,26,16,Ice,r.Place+"     /     "+r.Sections[b.part]);
                TextAt(53,54,22,Color.white,b.goal);
                string key=touch?"互动":"E";
                string prompt=touch?"左摇杆前进":"W 前进    Shift 奔跑";
                if(r.Combat)
                {
                    bool cover=m==M.SecondLine;
                    prompt=cover && r.Low?(touch?"再点蹲起探身":"按 C 探身"):(touch?"滑动瞄准    按住掩护":"移动鼠标瞄准    左键开火")+(cover?(touch?"    蹲起躲避":"    C 躲避"):"");
                    int n=0;for(int i=0;i<r.Opponents;i++)
                    {
                        if(r.Strength[i]==0)continue;
                        n++;
                        var v=view.WorldToViewportPoint(s.stage.World(r.FoeX(i),2.01f,r.FoeZ(i)));
                        if(v.z<.1f)continue;
                        RectAt(w*v.x-9,h*(1-v.y),18,3,new Color(1,.47f,.19f,.93f));
                    }
                    if(n==0)prompt="队友已通过";
                    Color c=r.Hit>0?Amber:Color.white;
                    float a=r.Hit>0?10:5;
                    for(int d=-1;d<=1;d+=2){RectAt(x-1,y+d*a-3,2,7,c);RectAt(x+d*a-3,y-1,7,2,c);}
                    RectAt(x-1,y-1,3,3,c);
                    float ammoX=w-(touch?316:242),ammoY=42;
                    RectAt(ammoX,ammoY,186,31,Night);
                    TextAt(ammoX,ammoY,16,Color.white,r.Reload>0?"换弹中":(m==M.Rear?"手枪":"冲锋枪")+"    "+r.Rounds.ToString("00")+"  /  "+r.Capacity,186,TextAnchor.MiddleCenter);
                    RectAt(ammoX,ammoY+32,186,4,Rule);RectAt(ammoX,ammoY+32,186*(1-r.Alert),4,Ice);
                }
                else if(m==M.Barrage)prompt=r.Low?"保持低姿":"立刻"+(touch?"点蹲起":"按 C")+"蹲下";
                else if(m==M.Lift || m==M.Door || m==M.Hand)prompt="按住 "+key;
                else if(r.Running)
                {
                    prompt=(touch?"前推摇杆":"按住 W")+"    "+(r.Exhale?"呼气，按住 ":"吸气，松开 ")+key;
                    float remain=200*(39-r.Z)/19;
                    TextAt(x-170,91,22,Color.white,"最后  "+Mathf.CeilToInt(remain)+"  米",340,TextAnchor.MiddleCenter);
                    RectAt(x-106,130,212,4,Night);RectAt(x-106,130,212*r.Rhythm,4,Amber);
                }
                if(m==M.Escape || m==M.Door)
                    TextAt(x-130,29,28,Amber,r.Assist?"辅助已开启":r.EscapeLeft.ToString("00.0")+" 秒",260,TextAnchor.MiddleCenter);
                if(m==M.RunOut || m==M.Steps || m==M.Screen || m==M.Escape || m==M.Door || m==M.Lift || m==M.Hand || m==M.Barrage)
                {
                    RectAt(x-190,y+101,380,4,Night);
                    RectAt(x-190,y+101,380*r.Progress,4,Amber);
                }
                if(r.Combat)
                {
                    if(t<4 || r.Low || r.Hurt>0)
                    {
                        Gradient(new Rect(0,106,520,42),new Color(.012f,.021f,.03f,.81f));
                        TextAt(53,111,17,Amber,prompt);
                    }
                }
                else
                {
                    float span=Mathf.Max(135,prompt.Length*18+53);
                    RectAt(x-span/2,y+112,span,37,new Color(.012f,.023f,.033f,.72f));
                    TextAt(x-span/2,y+115,18,Color.white,prompt,span,TextAnchor.MiddleCenter);
                }
            }
            if(b.line.Length>0 && (b.Scene || t<5))
            {
                if(!b.Scene)
                {
                    string caption=b.speaker+"    "+b.line;
                    float band=Mathf.Min(660,caption.Length*20+44);
                    RectAt(x-band/2,h-83,band,45,new Color(.009f,.017f,.024f,.73f));
                    TextAt(x-band/2,h-76,19,Color.white,caption,band,TextAnchor.MiddleCenter);
                    return;
                }
                float width=Mathf.Max(447,Mathf.Min(844,b.line.Length*23+54));
                float left=x-width/2,top=h-150;
                float size=b.line.Length>34?104:76;
                top=h-46-size;
                RectAt(left,top,width,size,new Color(.012f,.023f,.033f,.78f));
                RectAt(left,top,4,size,b.speaker.Length==0?Ice:Amber);
                TextAt(left+21,top+3,17,Amber,b.speaker.Length==0?r.Place:b.speaker);
                StoryText(left+21,top+34,width-43,b.line,22);
            }
        }
    }
}
