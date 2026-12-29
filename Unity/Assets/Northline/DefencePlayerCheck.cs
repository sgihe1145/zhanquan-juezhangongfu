using System;
using System.Collections;
using UnityEngine;
using Shot=Northline.StoryRun.Shot;
using Act=Northline.StoryRun.Action;

namespace Northline
{
    public sealed partial class CampusTour
    {
        // Drive the same guide, camera and animation code as the game. No PlayerPrefs
        // writes. One capture per beat makes the body of the story reviewable in order.
        IEnumerator DefencePlayerCheck(string prefix,bool recording)
        {
            OpenStory(true);
            SelectChapter(true);
            var shader=Resources.Load<Shader>("DefenceSurface");
            if(!story.defenceArt || !shader || !shader.isSupported || !Resources.Load<Texture2D>("DefenceLight") ||
                !Resources.Load<Texture2D>("DefenceSign") || !Resources.Load<Texture2D>("dirty_concrete_diff"))
                throw new InvalidOperationException("Missing fourth courtyard surfaces");
            if(!Application.isBatchMode)
            {
                yield return null;
                ScreenCapture.CaptureScreenshot(prefix+"defence_cover.png");
                yield return null;
            }
            PlayStory(0);
            if(story.clips.ContainsValue(null) || !story.stage.ReadyDefence)
                throw new InvalidOperationException("Incomplete patrol assets");
            var r=story.run;
            int frames=0,last=-1,reel=0,actions=0,seen=0;
            bool duck=false;
            for(int i=0;i<14000 && r.Now.action!=Act.End;i++)
            {
                if(story.memory!=null)yield return VerifyMemory(prefix);
                var b=r.Now;
                if(r.Failed)throw new InvalidOperationException("Defence failed at "+b.shot);
                if(b.shot==Shot.Qu && r.Time==0)
                {
                    PauseStory();
                    History(-1);
                    if(story.log!=r.Index-1 || !story.paused)throw new InvalidOperationException("Patrol history");
                    ResumeStory();
                }
                float when=b.Scene?b.duration*.53f:.46f;
                if(!r.Brief && r.Time>=when && last!=r.Index)
                {
                    last=r.Index;seen++;
                    if(!b.Scene)actions++;
                    if(!Application.isBatchMode)
                    {
                        yield return null;
                        ScreenCapture.CaptureScreenshot(prefix+"defence_"+r.Index.ToString("00")+"_"+b.shot+".png");
                        frames++;
                        yield return null;
                    }
                }
                if(!duck && r.WantsLow && r.Progress>3.11f)
                {
                    duck=true;
                    if(!Application.isBatchMode)
                    {
                        ScreenCapture.CaptureScreenshot(prefix+"defence_low.png");
                        yield return null;
                    }
                }
                if(recording && !Application.isBatchMode && !r.Brief && r.Time>0 &&
                    (b.shot==Shot.Above || b.shot==Shot.Breach || b.shot==Shot.Jump || b.shot==Shot.Entrance))
                {
                    ScreenCapture.CaptureScreenshot(prefix+"reel2_"+(reel++).ToString("0000")+".png");
                    yield return null;
                }
                bool low=b.action==Act.Brace || r.WantsLow;
                float x=r.GuideX-r.X,z=r.GuideZ-r.Z;
                if(!b.Scene && !r.Brief && !r.Near && x*x+z*z>.001f)
                    story.horizontal=Mathf.Atan2(x,z)*Mathf.Rad2Deg;
                bool next=r.Brief?r.Time>.36f:r.Time>=Mathf.Max(1,b.duration*.86f);
                StepStory(1f/24,r.Near?Vector2.zero:Vector2.up,Vector2.zero,true,low!=r.Low,
                    !r.Brief && r.Near,r.ReturningFire,next);
                if(r.Now!=b && r.Now.part!=b.part)yield return null;
            }
            bool ok=r.Now.shot==Shot.End && seen==r.Script.Length-1 && duck && r.Z< -10 &&
                (Application.isBatchMode || frames==seen);
            if(!ok)throw new InvalidOperationException("Patrol ended at "+r.Now.shot+" with "+seen+" beats, "+frames+" frames");
            ChapterMenu();
            if(!story.cover || story.stage!=null || story.run!=null || story.saved!=0 || story.latest!=0)
                throw new InvalidOperationException("Patrol cover or silent save state");
            SelectChapter(false);
            if(story.Sections!=StoryRun.Titles || story.second)
                throw new InvalidOperationException("First chapter unavailable after patrol");
            CloseStory();
            Debug.Log($"Northline defence player OK: {r.Script.Length} beats, {actions} actions, {frames} frames, {reel} reel");
            yield return null;
        }
    }
}
