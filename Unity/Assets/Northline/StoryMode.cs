using UnityEngine;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Set=Northline.StoryRun.Set;
using Act=Northline.StoryRun.Action;
using Sound=Northline.StoryRun.Sound;
using Shot=Northline.StoryRun.Shot;

namespace Northline
{
    public sealed partial class CampusTour
    {
        const string StoryKey="Northline.BrokenAfternoon.v1";
        const string DefenceKey="Northline.Defence.v1";
        const string LastChapter="Northline.Story.Last";
        sealed class Playback
        {
            public StoryRun run;
            public Recollection memory;
            public StoryStage stage;
            public StoryGallery gallery;
            public bool cover=true, paused, automatic, accessible, silent, finished;
            public int episode=1;
            public int selected, latest, log, saved;
            public bool second, third, shieldAuto=true;
            public bool Auto=>third?shieldAuto:automatic;
            public void Flip(){if(third)shieldAuto=!shieldAuto;else automatic=!automatic;}
            public string Key=>episode>3?"Northline.Chronicle."+episode:third?"Northline.Shield.v1":second?DefenceKey:StoryKey;
            public string[] Sections=>StoryRun.Chapters(episode);
            public string Title=>StoryRun.Names[episode];
            public string Number=>StoryRun.Label(episode);
            public AudioSource theme;
            public float horizontal,vertical,clock,step,exertion,flash,soundGap,fade,failClock;
            public float far;
            public Texture2D art,cast,defenceArt;
            public CameraClearFlags clear;
            public int mask;
            public readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
            public GameObject audio, hands;
            public AnimationClip handsClip;
            public AudioSource score,pulse,fx,motor;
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
            s.audio=new GameObject("Story | mix");
            s.audio.transform.SetParent(view.transform,false);
            s.score=s.audio.AddComponent<AudioSource>();s.pulse=s.audio.AddComponent<AudioSource>();s.fx=s.audio.AddComponent<AudioSource>();
            s.motor=s.audio.AddComponent<AudioSource>();
            s.theme=s.audio.AddComponent<AudioSource>();s.theme.clip=Resources.Load<AudioClip>("Whistle");s.theme.volume=.45f;
            s.score.loop=s.pulse.loop=s.motor.loop=true;
            foreach(Sound cue in System.Enum.GetValues(typeof(Sound)))
                if(cue!=Sound.None && cue<=Sound.Chime) s.clips[cue.ToString()]=Resources.Load<AudioClip>("Story"+cue);
            s.clips["step"]=Resources.Load<AudioClip>("step");
            s.clips["Engine"]=Resources.Load<AudioClip>("StoryEngine");
            s.score.clip=s.clips["Chime"];s.score.volume=.32f;
            s.pulse.clip=Resources.Load<AudioClip>("StoryPulse");s.pulse.volume=0;
            if(!s.silent){s.score.Play();s.pulse.Play();}
            int last=testing?1:PlayerPrefs.GetInt(LastChapter,7);SelectEpisode(Mathf.Clamp(last,1,8));
            Lock(false);
        }
        void SelectEpisode(int id)=>SelectChapter(id==2,id==3,id);
        void SelectChapter(bool second,bool third=false,int episode=0)
        {
            var s=story;
            s.episode=episode>3?episode:third?3:second?2:1;
            s.second=second && !third;s.third=third;
            int last=s.Sections.Length-1;
            s.saved=s.silent?0:Mathf.Clamp(PlayerPrefs.GetInt(s.Key,0),0,last);
            s.latest=s.silent?0:Mathf.Clamp(PlayerPrefs.GetInt(s.Key+".unlocked",0),s.saved,last);
            s.selected=s.saved;
            s.finished=!s.silent && PlayerPrefs.GetInt(s.Key+".finished",0)>0;
            if(second && !s.defenceArt)s.defenceArt=Resources.Load<Texture2D>("DefenceCover");
        }
        void SavePart()
        {
            var s=story;
            if(s.silent)return;
            s.saved=s.run.Now.part;s.latest=Mathf.Max(s.latest,s.saved);
            PlayerPrefs.SetInt(LastChapter,s.episode);
            PlayerPrefs.SetInt(s.Key,s.saved);
            PlayerPrefs.SetInt(s.Key+".unlocked",s.latest);
            PlayerPrefs.Save();
        }
        void NextChapter()
        {
            SelectEpisode(StoryRun.Following(story.episode));
            PlayStory(story.selected);
        }
        void ChapterMenu()
        {
            var s=story;
            s.stage?.Dispose();s.stage=null;s.run=null;
            s.paused=false;s.cover=true;
            if(s.hands)s.hands.SetActive(false);
            s.motor.Stop();s.fx.Stop();s.pulse.Stop();
            s.score.clip=s.clips["Chime"];s.score.volume=.32f;
            s.pulse.volume=0;s.pulse.pitch=1;
            if(!s.silent){s.score.Play();s.pulse.Play();}
            StoryBackdrop(true);s.theme.Stop();SelectEpisode(s.episode);Lock(false);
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
            if(s.episode>1 && !s.clips.ContainsKey("Wind"))
                foreach(Sound cue in System.Enum.GetValues(typeof(Sound)))
                    if(cue>Sound.Chime)s.clips[cue.ToString()]=Resources.Load<AudioClip>("Story"+cue);
            s.run=new StoryRun(part,s.second,s.third,s.episode){Assist=s.accessible};
            s.cover=s.paused=false;s.log=0;
            s.memory=null;s.theme.Stop();s.fx.Stop();s.motor.Stop();SetPausedAudio(false);Lock(true);
            if(!s.silent){if(!s.score.isPlaying)s.score.Play();if(!s.pulse.isPlaying)s.pulse.Play();}
            if(s.run.Extended)BeginChronicle(true);
            else if(s.third)BeginShield(true);
            else {StartBeat(true);StoryCamera(0);}
            if(MobilePad.Active) Debug.Log("NLMOBILE chapter "+(s.episode));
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
                view.farClipPlane=s.second?145:b.room==Set.Yard?s.far:65;
                s.fade=.55f;
                var clip=s.clips[s.second?"Wind":b.room==Set.Van?"Engine":"Chime"];
                if(s.score.clip!=clip)
                {
                    s.score.clip=clip;if(!s.silent)s.score.Play();
                }
            }
            if(reset || (s.second && (r.Index==0 || r.Script[r.Index-1].part!=b.part)))SavePart();
            if(s.second)DefenceCue(s,b);
            if(!b.Scene && b.action!=Act.End && b.action!=Act.Farewell)
            {
                Vector2 target=Destination(r);
                if(Vector2.Distance(target,new Vector2(r.X,r.Z))>.25f)
                    s.horizontal=Mathf.Atan2(target.x-r.X,target.y-r.Z)*Mathf.Rad2Deg;
                if(b.action==Act.Hide)s.horizontal=-53;
                if(s.second && r.Fixed)s.horizontal=b.shot==Shot.Down?17:0;
                s.vertical=b.action==Act.Aid?36:b.action==Act.Hide?11:3;
                if(b.shot==Shot.PickUp)s.vertical=36;
                if(b.shot==Shot.Help || b.shot==Shot.Support)s.vertical=16;
                if(b.shot==Shot.Shelter)s.vertical=-27;
                if(b.shot==Shot.Rise)s.vertical=24;
            }
            if(b.action==Act.End)
            {
                Lock(false);s.finished=true;s.score.Stop();s.pulse.Stop();s.motor.Stop();
                if(!s.silent){PlayerPrefs.SetInt(s.Key+".finished",1);PlayerPrefs.Save();}
            }
            if(s.hands)s.hands.SetActive(b.action==Act.Cover);
            if(b.action==Act.Cover)MountCarbine(s);
            PrepareMemory();
            if(!r.Brief)Cue(b.sound);
            if(!s.silent && (b.action==Act.Farewell || b.shot==Shot.Quiet))s.theme.Play();
            if(b.action==Act.End)s.theme.Stop();
        }
        void MountCarbine(Playback s)
        {
            if(!s.hands)
            {
                // Existing animated first person rig, shared by story chapters.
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
        }
        static Vector2 Destination(StoryRun r) => new Vector2(r.GuideX,r.GuideZ);
        void SetPausedAudio(bool pausedAudio)
        {
            var s=story;if(s.silent)return;
            if(pausedAudio){s.pulse.Pause();s.score.Pause();s.fx.Pause();s.motor.Pause();s.theme.Pause();}
            else {s.pulse.UnPause();s.score.UnPause();s.fx.UnPause();s.motor.UnPause();s.theme.UnPause();}
        }
        void PauseStory()
        {
            var s=story;
            if(!s.Locked)return;
            s.log=s.run.Index;while(s.log>0 && s.run.Script[s.log].line.Length==0)s.log--;s.paused=true;SetPausedAudio(true);Lock(false);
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
        void UpdateStory(Vector2 move,Vector2 look,bool sprint,bool enter,bool space,bool escape,bool helpKey,bool retry,int chapterKey)
        {
            var s=story;
            if(s.silent)return;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            bool low=MobilePad.Active?MobilePad.Down(MobilePad.Key.Crouch):k!=null && (k.cKey.wasPressedThisFrame||k.leftCtrlKey.wasPressedThisFrame);
            bool use=MobilePad.Active?MobilePad.Held(MobilePad.Key.Aid)||MobilePad.Down(MobilePad.Key.Aid):k!=null && k.eKey.isPressed;
            bool fire=MobilePad.Active?MobilePad.Held(MobilePad.Key.Fire)||s.gallery!=null:Mouse.current!=null && Mouse.current.leftButton.isPressed;
            bool click=!MobilePad.Active && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
            bool roster=k!=null && k.tabKey.wasPressedThisFrame, motion=k!=null && k.rKey.wasPressedThisFrame;
            bool autoKey=k!=null && k.tKey.wasPressedThisFrame;
            bool prev=k!=null && k.leftArrowKey.wasPressedThisFrame,next=k!=null && k.rightArrowKey.wasPressedThisFrame;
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
            if(autoKey)s.Flip();
            if(s.cover)
            {
                if(escape)CloseStory();
                else if(chapterKey>=1 && chapterKey<=8)SelectEpisode(chapterKey);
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
                if(escape)CloseStory();
                else if(enter){if(s.episode!=6)NextChapter();else ChapterMenu();}
                else if(retry)PlayStory(0);
                return;
            }
            if(escape){PauseStory();return;}
            if(s.memory!=null)
            {
                Attend(Mathf.Min(.083f,Time.unscaledDeltaTime),move.x,use||fire,enter||space||click||MobilePad.Down(MobilePad.Key.Aid));
                return;
            }
            if(s.run.Extended)
            {
                TickChronicle(Mathf.Min(.083f,Time.unscaledDeltaTime),move,look,use||fire,enter||space||click);
                return;
            }
            if(s.third)
            {
                StepShield(Mathf.Min(.083f,Time.unscaledDeltaTime),move,look,sprint,low,use,fire,enter||space||click);
                return;
            }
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
                if(b.action==Act.Cover || b.action==Act.Defend) {s.horizontal=Mathf.Clamp(Mathf.DeltaAngle(0,s.horizontal),-22,18);s.vertical=Mathf.Clamp(s.vertical,-17,18);}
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
            if(!r.Brief && r.ReturningFire && fire && s.soundGap<=0)
            {
                s.flash=.14f;s.soundGap=.345f;Cue(Sound.Shots,.67f);
            }
            if(b.action==Act.Hide && !r.Brief && s.soundGap<=0)
            {
                Cue(Sound.Boots,.48f);s.soundGap=3.12f;
            }
            if(s.second)DefenceMix(s,dt);
            else s.score.volume=b.room==Set.Van?.48f:b.room==Set.Lesson?.37f:.23f;
            if(!s.second)s.pulse.volume=b.room==Set.Lesson||b.room==Set.Van ? 0 : .19f+r.Alert*.48f+(b.room==Set.Yard?.2f:0);
            s.pulse.pitch=1+r.Alert*.52f;
            s.exertion=Mathf.MoveTowards(s.exertion,r.Low || b.action==Act.Aid?1:0,dt*4.45f);
            StoryCamera(dt);
        }
        void StoryCamera(float dt)
        {
            var s=story;var r=s.run;var b=r.Now;
            if(s.stage==null)return;
            if(r.Second)
            {
                s.stage.DirectDefence(view,r,s.horizontal,s.vertical,s.clock,s.step,s.exertion,s.flash,r.Brief?0:dt);
                return;
            }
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
