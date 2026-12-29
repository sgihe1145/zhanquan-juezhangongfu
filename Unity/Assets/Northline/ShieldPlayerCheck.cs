using System.Collections;
using UnityEngine;
using M=Northline.StoryRun.Moment;

namespace Northline
{
    public sealed partial class CampusTour
    {
        // Replay via the same input/controller path. Never write story saves during verification.
        IEnumerator ShieldPlayerCheck(string prefix)
        {
            OpenStory(true);
            SelectChapter(false,true);
            if(!Application.isBatchMode)
            {
                yield return null;
                ScreenCapture.CaptureScreenshot(prefix+"shield_menu.png");
                yield return null;
            }
            PlayStory(0);
            var r=story.run;
            int previous=-1,actions=0,shots=0,frames=0;
            bool captured=false;
            for(int tick=0;tick<5200 && r.M!=M.End;tick++)
            {
                if(story.memory!=null)yield return VerifyMemory(prefix);
                if(r.Failed || !r.Third || story.stage==null || story.clips.ContainsValue(null))
                    throw new System.InvalidOperationException("Missing assets or failed at "+r.M);
                if(previous!=r.Index)
                {
                    if(++previous!=r.Index)throw new System.InvalidOperationException("Skipped shield scene "+r.M);
                    if(!r.Now.Scene)actions++;
                    if(r.M==M.Offer){PauseStory();History(-1);ResumeStory();}
                    captured=false;
                }
                var m=r.M;
                float delay=m==M.Turn?2:m==M.Slab?2.3f:m==M.Seal?2.5f:m==M.Back?2.85f:m==M.Welcome?1.84f:
                    m==M.Drop?1.25f:m==M.Hand?.87f:m==M.Rear?.15f:m==M.Escape?2.48f:m==M.Barrage?1.28f:
                    m==M.Descent || m==M.Refuse || m==M.Sorry || m==M.Coach || m==M.Thanks || m==M.Pace || m==M.Offer || m==M.Balance || m==M.Steps ||
                    m==M.Silence || m==M.Cold || m==M.Outside || m==M.Tracks || m==M.Gauze || m==M.Warm? .69f:
                    r.Combat?.12f:-1;
                if(!Application.isBatchMode && !captured && delay>=0 && r.Time>delay)
                {
                    ScreenCapture.CaptureScreenshot(prefix+"shield_"+r.Index.ToString("00")+"_"+m+".png");
                    captured=true;frames++;yield return null;
                }
                if(r.Combat)
                    for(int i=0;i<r.Opponents;i++)if(r.Strength[i]>0)
                    {
                        story.horizontal=r.AimYaw(i);story.vertical=r.AimPitch(i);break;
                    }
                float dt=.06667f;
                StepShield(dt,Vector2.up,Vector2.zero,true,m==M.Barrage && !r.Low,!r.Running || r.Exhale,
                    r.Combat && r.Time>.56f,false);
                if(r.Fired)shots++;
                if(m!=r.M && r.Now.room!=r.Script[(int)m].room)yield return null;
            }
            if(previous!=(int)M.End-1 || r.M!=M.End || !story.finished || r.Failures!=0 || shots<14)
                throw new System.InvalidOperationException("Incomplete shield replay at "+r.M+" fired "+shots);
            ChapterMenu();
            if(!story.third || story.stage!=null || story.saved!=0)throw new System.InvalidOperationException("Shield replay affected saves");
            CloseStory();
            Debug.Log($"Northline shield player OK: {previous+2} beats, {actions} actions, {shots} shots, {frames} frames");
            yield return null;
        }
    }
}
