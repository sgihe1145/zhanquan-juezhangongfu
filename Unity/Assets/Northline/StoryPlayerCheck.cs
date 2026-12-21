using UnityEngine;
using System.Collections;
using Act=Northline.StoryRun.Action;
using Set=Northline.StoryRun.Set;

namespace Northline
{
    public sealed partial class CampusTour
    {
        bool inspectingPose;
        // Extra diagnostic angles only in the packaged verification run. Preserve the actual
        // first-person capture and restore its camera before the next simulation step.
        IEnumerator InspectPose(string path,Vector3 target,Vector3 offset,float fov)
        {
            var tr=view.transform;var pos=tr.position;var rot=tr.rotation;float lens=view.fieldOfView;
            inspectingPose=true;
            tr.SetPositionAndRotation(target+offset,Quaternion.LookRotation(-offset));
            view.fieldOfView=fov;
            yield return null;
            ScreenCapture.CaptureScreenshot(path+".png");
            yield return null;
            inspectingPose=false;
            tr.SetPositionAndRotation(pos,rot);view.fieldOfView=lens;
        }
        // Only called by -northline-verify. Pump real runtime input paths without touching player saves.
        IEnumerator StoryPlayerCheck(string prefix)
        {
            OpenStory(true);
            if(!story.art || !story.cast || !Resources.Load<Texture2D>("StorySigns") || !Resources.Load<GameObject>("Palm") || !Resources.Load<Shader>("StorySurface") || !Resources.Load<GameObject>("Desk")
                || !story.pulse.clip || story.clips.ContainsValue(null))
                throw new System.InvalidOperationException("Missing story assets");
            foreach(string role in new[]{"StoryLiu","StoryYue","StoryHuang","StoryMing"})
                if(!Resources.Load<GameObject>(role))throw new System.InvalidOperationException("Missing "+role);
            PlayStory(0);
            int images=0,stride=0;
            var r=story.run;
            for(int i=0;i<8000 && r.Now.action!=Act.End;i++)
            {
                var b=r.Now;
                if(r.Failed)throw new System.InvalidOperationException("Story route failed at "+r.Index);
                if(!r.Brief && r.Time>.65f && !Application.isBatchMode)
                {
                    string shot=null;
                    if(images==0 && r.Index==0)shot="opening";
                    if(images==1 && b.speaker=="王越")shot="leader";
                    if(images==2 && b.room==Set.Classroom && b.action==Act.Interact)shot="class";
                    if(images==3 && b.action==Act.Hide && r.Time>3)shot="hide";
                    if(images==4 && b.action==Act.Cross)shot="bridge";
                    if(images==5 && b.room==Set.Lab && b.action==Act.Walk)shot="lab";
                    if(images==6 && b.room==Set.Office && b.action==Act.Walk)shot="office";
                    if(images==7 && b.action==Act.Cover)shot="yard";
                    if(images==8 && b.art==2 && b.speaker=="王鸣谦")shot="crew";
                    if(images==9 && b.room==Set.Van)shot="ending";
                    if(shot!=null)
                    {
                        yield return null;
                        ScreenCapture.CaptureScreenshot(prefix+"story_"+shot+".png");
                        images++;
                        yield return null;
                        if(shot=="class")
                            yield return InspectPose(prefix+"detail_liu",story.stage.World(.41f,1.45f,3.77f),
                                new Vector3(-.41f,.055f,-1.14f),32);
                    }
                    if(b.action==Act.Cross && stride<18 && r.Time>.88f)
                    {
                        yield return InspectPose(prefix+"stride_"+stride.ToString("00"),
                            story.stage.World(.45f,.655f,r.Z+3),new Vector3(-1.59f,.12f,.92f),46);
                        stride++;
                    }
                }
                float dx=r.GuideX-r.X,dz=r.GuideZ-r.Z;
                bool low=b.action==Act.Hide||b.action==Act.Brace||b.action==Act.Cross;
                if(!r.Near && !b.Scene && !r.Brief && dx*dx+dz*dz>.03f)
                    story.horizontal=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg;
                StepStory(1f/24,r.Near?Vector2.zero:Vector2.up,Vector2.zero,true,r.Low!=low,true,true,r.Time>.8f);
                if(b.room!=r.Now.room)yield return null;
            }
            bool ok=r.Now.action==Act.End && (Application.isBatchMode || images==10);
            CloseStory();
            if(!ok)throw new System.InvalidOperationException("Incomplete story replay at "+r.Index+" captures "+images);
            Debug.Log("Northline story player OK: "+StoryRun.Book.Length+" beats, frames "+images);
            yield return null;
        }
    }
}
