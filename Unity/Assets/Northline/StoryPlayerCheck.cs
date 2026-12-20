using UnityEngine;
using System.Collections;
using Act=Northline.StoryRun.Action;
using Set=Northline.StoryRun.Set;

namespace Northline
{
    public sealed partial class CampusTour
    {
        // Only called by -northline-verify. Pump real runtime input paths without touching player saves.
        IEnumerator StoryPlayerCheck(string prefix)
        {
            OpenStory(true);
            if(!story.art || !Resources.Load<Shader>("StorySurface") || !Resources.Load<GameObject>("Desk")
                || !story.pulse.clip || story.clips.ContainsValue(null))
                throw new System.InvalidOperationException("Missing story assets");
            PlayStory(0);
            int images=0;
            var r=story.run;
            for(int i=0;i<8000 && r.Now.action!=Act.End;i++)
            {
                var b=r.Now;
                if(r.Failed)throw new System.InvalidOperationException("Story route failed at "+r.Index);
                if(!r.Brief && r.Time>.65f && !Application.isBatchMode)
                {
                    string shot=null;
                    if(images==0 && r.Index==0)shot="opening";
                    if(images==1 && b.room==Set.Classroom && b.action==Act.Interact)shot="class";
                    if(images==2 && b.action==Act.Hide && r.Time>3)shot="hide";
                    if(images==3 && b.action==Act.Cross)shot="bridge";
                    if(images==4 && b.action==Act.Cover)shot="yard";
                    if(images==5 && b.room==Set.Van)shot="ending";
                    if(shot!=null)
                    {
                        yield return null;
                        ScreenCapture.CaptureScreenshot(prefix+"story_"+shot+".png");
                        images++;
                        yield return null;
                    }
                }
                float dx=r.GuideX-r.X,dz=r.GuideZ-r.Z;
                bool low=b.action==Act.Hide||b.action==Act.Brace||b.action==Act.Cross;
                if(!r.Near && !b.Scene && !r.Brief && dx*dx+dz*dz>.03f)
                    story.horizontal=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg;
                StepStory(1f/24,r.Near?Vector2.zero:Vector2.up,Vector2.zero,true,r.Low!=low,true,true,r.Time>.8f);
                if(b.room!=r.Now.room)yield return null;
            }
            bool ok=r.Now.action==Act.End && (Application.isBatchMode || images==6);
            CloseStory();
            if(!ok)throw new System.InvalidOperationException("Incomplete story replay at "+r.Index+" captures "+images);
            Debug.Log("Northline story player OK: "+StoryRun.Book.Length+" beats, frames "+images);
            yield return null;
        }
    }
}
