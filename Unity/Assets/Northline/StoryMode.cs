using UnityEngine;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Set=Northline.StoryRun.Set;
using Act=Northline.StoryRun.Action;
using Sound=Northline.StoryRun.Sound;

namespace Northline
{
    public sealed partial class CampusTour
    {
        const string StoryKey="Northline.BrokenAfternoon.v1";
        sealed class Playback
        {
            public StoryRun run;
            public StoryStage stage;
            public StoryGallery gallery;
            public bool cover=true, paused, automatic, accessible, silent, finished;
            public int selected, latest, log, saved;
            public float horizontal,vertical,clock,step,exertion,flash,soundGap,fade,failClock;
            public float far;
            public Texture2D art,cast;
            public CameraClearFlags clear;
            public int mask;
            public readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
            public GameObject audio, hands;
            public AnimationClip handsClip;
            public AudioSource score,pulse,fx;
            public bool Locked => !cover && !paused && run!=null && run.Now.action!=Act.End;
        }
        Playback story;
        void OpenStory(bool testing=false)
        {
            if(story!=null || match!=null || !home || room!=null)return;
            var s=story=new Playback { silent=testing, far=view.farClipPlane,art=Resources.Load<Texture2D>("StoryFrames") };
            s.cast=Resources.Load<Texture2D>("StoryPortraits");
            s.clear=view.clearFlags;s.mask=view.cullingMask;
            StoryBackdrop(true);
            s.saved=testing?0:Mathf.Clamp(PlayerPrefs.GetInt(StoryKey,0),0,StoryRun.Titles.Length-1);
            s.latest=testing?0:Mathf.Clamp(PlayerPrefs.GetInt(StoryKey+".unlocked",0),s.saved,StoryRun.Titles.Length-1);
            s.selected=s.saved;
            s.finished=!testing && PlayerPrefs.GetInt(StoryKey+".finished",0)>0;
            s.audio=new GameObject("Chapter one | mix");
            s.audio.transform.SetParent(view.transform,false);
            s.score=s.audio.AddComponent<AudioSource>();s.pulse=s.audio.AddComponent<AudioSource>();s.fx=s.audio.AddComponent<AudioSource>();
            s.score.loop=s.pulse.loop=true;
            foreach(Sound cue in System.Enum.GetValues(typeof(Sound)))
                if(cue!=Sound.None) s.clips[cue.ToString()]=Resources.Load<AudioClip>("Story"+cue);
            s.clips["step"]=Resources.Load<AudioClip>("step");
            s.clips["Engine"]=Resources.Load<AudioClip>("StoryEngine");
            s.score.clip=s.clips["Chime"];s.score.volume=.32f;
            s.pulse.clip=Resources.Load<AudioClip>("StoryPulse");s.pulse.volume=0;
            if(!s.silent){s.score.Play();s.pulse.Play();}
            Lock(false);
        }
        void Cue(Sound sound,float volume=.74f)
        {
            if(sound!=Sound.None && !story.silent)
                story.fx.PlayOneShot(story.clips[sound.ToString()],volume);
        }
        void PlayStory(int part)
        {
            var s=story;
            CloseGallery();
            s.run=new StoryRun(part){Assist=s.accessible};
            s.cover=s.paused=false;s.log=0;
            s.fx.Stop();SetPausedAudio(false);Lock(true);
            if(!s.silent){if(!s.score.isPlaying)s.score.Play();if(!s.pulse.isPlaying)s.pulse.Play();}
            StartBeat(true);StoryCamera(0);
        }
        // Opaque illustrated pages cover every pixel. Do not submit a hidden campus or
        // render its cascaded shadows underneath. Restore the original camera on exit.
        void StoryBackdrop(bool covered)
        {
            bool flat=covered && story.art;
            view.cullingMask=flat?0:story.mask;
            view.clearFlags=flat?CameraClearFlags.SolidColor:story.clear;
            if(!story.silent)IdleScreen(flat);
        }
        static bool FullPage(StoryRun.Beat b)=>b.art>=0 && (b.art!=2 || b.speaker=="我");

        void StartBeat(bool reset)
        {
            var s=story;var r=s.run;var b=r.Now;
            StoryBackdrop(FullPage(b) || b.action==Act.End);
            s.soundGap=s.flash=s.failClock=0;
            if(reset)s.exertion=0;
            if(reset)
            {
                s.stage?.Dispose();s.stage=null;
                s.clock=s.step=s.horizontal=s.vertical=0;
                if(b.room!=Set.Lesson && b.room!=Set.Van)s.stage=new StoryStage(b.room);
                view.farClipPlane=b.room==Set.Yard?s.far:65;
                s.fade=.55f;
                var clip=s.clips[b.room==Set.Van?"Engine":"Chime"];
                if(s.score.clip!=clip)
                {
                    s.score.clip=clip;if(!s.silent)s.score.Play();
                }
                if(!s.silent)
                {
                    s.saved=b.part;s.latest=Mathf.Max(s.latest,b.part);
                    PlayerPrefs.SetInt(StoryKey,b.part);PlayerPrefs.SetInt(StoryKey+".unlocked",s.latest);
                    PlayerPrefs.Save();
                }
            }
            if(!b.Scene && b.action!=Act.End && b.action!=Act.Farewell)
            {
                Vector2 target=Destination(r);
                if(Vector2.Distance(target,new Vector2(r.X,r.Z))>.25f)
                    s.horizontal=Mathf.Atan2(target.x-r.X,target.y-r.Z)*Mathf.Rad2Deg;
                if(b.action==Act.Hide)s.horizontal=-53;
                s.vertical=b.action==Act.Aid?36:b.action==Act.Hide?11:3;
            }
            if(b.action==Act.End)
            {
                Lock(false);s.finished=true;s.score.Stop();s.pulse.Stop();
                if(!s.silent){PlayerPrefs.SetInt(StoryKey+".finished",1);PlayerPrefs.Save();}
            }
            if(s.hands)s.hands.SetActive(b.action==Act.Cover);
            if(b.action==Act.Cover && !s.hands)
            {
                // A scripted covering burst, no player targets, score, hit queries or combat simulation.
                var carbine=Resources.Load<GameObject>("HK416");
                var clips=Resources.LoadAll<AnimationClip>("HK416");
                if(carbine && clips.Length>0)
                {
                    s.handsClip=clips[0];
                    s.hands=Instantiate(carbine,s.audio.transform,false);
                    s.hands.transform.localScale=Vector3.one*.41f;
                    foreach(var animator in s.hands.GetComponentsInChildren<Animator>())animator.enabled=false;
                    foreach(var anim in s.hands.GetComponentsInChildren<Animation>())anim.enabled=false;
                    foreach(var skin in s.hands.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
                }
            }
            if(!r.Brief) Cue(b.sound);
        }
        static Vector2 Destination(StoryRun r) => new Vector2(r.GuideX,r.GuideZ);
        void SetPausedAudio(bool pausedAudio)
        {
            var s=story;if(s.silent)return;
            if(pausedAudio){s.pulse.Pause();s.score.Pause();s.fx.Pause();}
            else {s.pulse.UnPause();s.score.UnPause();s.fx.UnPause();}
        }
        void PauseStory()
        {
            var s=story;
            if(!s.Locked)return;
            s.log=s.run.Index;s.paused=true;SetPausedAudio(true);Lock(false);
        }
        void ResumeStory()
        {
            story.paused=false;SetPausedAudio(false);Lock(true);
        }
        void CloseStory(bool showMenu=true)
        {
            var s=story;if(s==null)return;
            CloseGallery();
            s.stage?.Dispose();
            s.audio.SetActive(false);Destroy(s.audio);
            StoryBackdrop(false);
            view.farClipPlane=s.far;story=null;
            if(showMenu)ShowHome();
        }
        void ToggleAssist()
        {
            story.accessible=!story.accessible;
            if(story.run!=null)story.run.Assist=story.accessible;
        }
        void UpdateStory(Vector2 move,Vector2 look,bool sprint,bool enter,bool space,bool escape,bool helpKey,bool retry)
        {
            var s=story;
            if(s.silent)return;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            bool low=k.cKey.wasPressedThisFrame||k.leftCtrlKey.wasPressedThisFrame;
            bool use=k.eKey.isPressed;
            bool fire=Mouse.current!=null && Mouse.current.leftButton.isPressed;
            bool click=Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
            bool roster=k.tabKey.wasPressedThisFrame, motion=k.rKey.wasPressedThisFrame;
            bool autoKey=k.tKey.wasPressedThisFrame;
            bool prev=k.leftArrowKey.wasPressedThisFrame,next=k.rightArrowKey.wasPressedThisFrame;
#else
            bool low=Input.GetKeyDown(KeyCode.C)||Input.GetKeyDown(KeyCode.LeftControl);
            bool use=Input.GetKey(KeyCode.E),fire=Input.GetMouseButton(0),click=Input.GetMouseButtonDown(0);
            bool roster=Input.GetKeyDown(KeyCode.Tab), motion=Input.GetKeyDown(KeyCode.R);
            bool autoKey=Input.GetKeyDown(KeyCode.T);
            bool prev=Input.GetKeyDown(KeyCode.LeftArrow),next=Input.GetKeyDown(KeyCode.RightArrow);
#endif
            if(s.gallery!=null)
            {
                if(escape||roster){CloseGallery();return;}
                if(prev||next)s.gallery.Select(s.gallery.Index+(prev?-1:1));
                if(space)s.gallery.Zoom();
                if(motion)s.gallery.NextMotion();
                float delta=Time.unscaledDeltaTime;
                s.gallery.Tick(delta,move.x*107*delta-(fire?look.x*2:0));
                return;
            }
            if(s.cover && roster){OpenGallery();return;}
            if(helpKey)ToggleAssist();
            if(autoKey)s.automatic=!s.automatic;
            if(s.cover)
            {
                if(escape)CloseStory();
                else if(enter || space)PlayStory(s.selected);
                else if(prev||next)s.selected=Mathf.Clamp(s.selected+(prev?-1:1),0,s.latest);
                return;
            }
            if(s.paused)
            {
                if(escape||enter)ResumeStory();
                else if(retry)PlayStory(s.run.Now.part);
                else if(prev||next)History(next?1:-1);
                return;
            }
            if(s.run.Now.action==Act.End)
            {
                if(escape||enter)CloseStory();
                else if(retry)PlayStory(0);
                return;
            }
            if(escape){PauseStory();return;}
            StepStory(Mathf.Min(.083f,Time.unscaledDeltaTime),move,look,sprint,low,use,fire,enter||space||click);
        }
        void StepStory(float dt,Vector2 move,Vector2 look,bool sprint,bool low,bool use,bool fire,bool advance)
        {
            var s=story;var r=s.run;var b=r.Now;
            if(r.Failed)
            {
                s.failClock+=dt;
                if(s.failClock>2.6f || (s.failClock>.45f && advance))
                {
                    r.Retry();StartBeat(true);StoryCamera(0);
                }
                return;
            }
            if(!r.Brief)s.clock+=dt;s.fade=Mathf.Max(0,s.fade-dt);s.flash=Mathf.Max(0,s.flash-dt);
            bool brief=r.Brief;
            if(!brief && !b.Scene)
            {
                s.horizontal+=look.x;
                s.vertical=Mathf.Clamp(s.vertical-look.y,-62,72);
                if(b.action==Act.Cover) {s.horizontal=Mathf.Clamp(Mathf.DeltaAngle(0,s.horizontal),-22,18);s.vertical=Mathf.Clamp(s.vertical,-17,18);}
            }
            var dir=Quaternion.Euler(0,s.horizontal,0)*Vector3.ClampMagnitude(new Vector3(move.x,0,move.y),1);
            float x=r.X,z=r.Z;
            r.Step(dt,dir.x,dir.z,sprint,low,use,fire,advance,s.automatic);
            if(r.Now!=b)
            {
                StartBeat(b.room!=r.Now.room);
                StoryCamera(dt);return;
            }
            if(brief && !r.Brief)Cue(b.sound);
            if(b.action==Act.Distract && r.Progress>=.35f && r.Progress-dt<.35f)Cue(Sound.Clang);
            if(r.Failed){Cue(Sound.Door);return;}
            float distance=Vector2.Distance(new Vector2(x,z),new Vector2(r.X,r.Z));
            s.step+=distance;
            s.soundGap-=dt;
            if(distance>.001f && s.soundGap<=0)
            {
                s.soundGap=r.Low?.55f:sprint?.27f:.39f;
                if(!s.silent && s.clips["step"])s.fx.PlayOneShot(s.clips["step"],r.Low?.11f:.34f);
            }
            if(!r.Brief && b.action==Act.Cover && fire && s.soundGap<=0)
            {
                s.flash=.14f;s.soundGap=.345f;Cue(Sound.Shots,.67f);
            }
            if(b.action==Act.Hide && !r.Brief && s.soundGap<=0)
            {
                Cue(Sound.Boots,.48f);s.soundGap=3.12f;
            }
            s.score.volume=b.room==Set.Van?.48f:b.room==Set.Lesson?.37f:.23f;
            s.pulse.volume=b.room==Set.Lesson||b.room==Set.Van ? 0 : .19f+r.Alert*.48f+(b.room==Set.Yard?.2f:0);
            s.pulse.pitch=1+r.Alert*.52f;
            s.exertion=Mathf.MoveTowards(s.exertion,r.Low || b.action==Act.Aid?1:0,dt*4.45f);
            StoryCamera(dt);
        }
        void StoryCamera(float dt)
        {
            var s=story;var r=s.run;var b=r.Now;
            if(s.stage==null)return;
            float t=r.Time;
            bool outside=b.room==Set.Yard, hit=b.sound==Sound.Blast;
            float bob=Mathf.Sin(s.step*4.73f);
            float shock=hit?Mathf.Exp(-t*1.8f):0;
            float shake=shock*6+s.flash*9+(b.action==Act.Struggle && r.Progress>0?.83f:0);
            float y=1.61f-Mathf.SmoothStep(0,1,s.exertion)*(b.action==Act.Aid?.76f:.57f)+bob*.026f+Mathf.Sin(s.clock*2.42f)*.009f;
            if(hit && !outside)y=Mathf.Lerp(.36f,1.13f,Mathf.SmoothStep(0,1,t*.27f));
            float yaw=s.horizontal+(outside?StoryStage.OutsideYaw:0);
            if(b.action==Act.Hide)yaw=-95+Mathf.Clamp(Mathf.DeltaAngle(-95,yaw),-50,50);
            float pitch=s.vertical+shake*Mathf.Sin(t*44);
            float tilt=shock*13+shake*Mathf.Sin(t*28)+(b.action==Act.Carry?3*bob:0);
            view.transform.SetPositionAndRotation(s.stage.World(r.X,y,r.Z),Quaternion.Euler(pitch,yaw,tilt));
            if(b.art==2 && b.speaker!="我")
            {
                var cameraPoint=s.stage.World(.54f,1.16f,21.97f);
                var target=s.stage.World(1.04f,1.01f,24.66f);
                view.transform.SetPositionAndRotation(cameraPoint,Quaternion.LookRotation(target-cameraPoint));
            }
            if(b.room==Set.Classroom && b.speaker.StartsWith("王越"))
            {
                var cameraPoint=s.stage.World(r.X,1.06f,r.Z);
                view.transform.SetPositionAndRotation(cameraPoint,Quaternion.LookRotation(s.stage.World(-.12f,1.04f,3.56f)-cameraPoint));
            }
            view.fieldOfView=b.Scene?53:69+shock*12;
            if(b.action==Act.Cover && s.hands)
            {
                float kick=s.flash/.14f;
                s.handsClip.SampleAnimation(s.hands,s.flash>0?Mathf.Lerp(22.48f,22.05f,kick):2.04f);
                s.hands.transform.localPosition=new Vector3(-.01f,-.112f,.036f-.034f*kick);
                s.hands.transform.localRotation=Quaternion.Euler(-4*kick,-1,kick*1.3f);
            }
            s.stage.Tick(r,s.clock,r.Brief?0:dt,s.flash*7+shock);
        }
    }
}
