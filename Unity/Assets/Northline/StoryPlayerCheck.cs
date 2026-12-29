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
            ScreenCapture.CaptureScreenshot(path+".png");
            yield return null;
            inspectingPose=false;
            tr.SetPositionAndRotation(pos,rot);view.fieldOfView=lens;
        }
        IEnumerator CheckGallery(string prefix)
        {
            var pos=view.transform.position;var rot=view.transform.rotation;
            int mask=view.cullingMask;float far=view.farClipPlane,lens=view.fieldOfView;
            var clear=view.clearFlags;
            foreach(string map in new[]{"StoryCast","StoryUniform","StoryFaces","StoryStrands"})
                if(!Resources.Load<Texture2D>(map))throw new System.InvalidOperationException("Missing "+map);
            var shader=Resources.Load<Shader>("StoryCharacter");
            if(!shader || !shader.isSupported)throw new System.InvalidOperationException("Story shader unavailable");
            OpenGallery();
            var gallery=story.gallery;
            for(int i=0;i<StoryRoster.Roles.Length;i++)
            {
                var role=StoryRoster.Roles[i];
                gallery.Select(i);
                gallery.Tick(.19f,i%2==0?0:21);
                bool uniform=false,face=false,hair=false,frames=false;
                foreach(var t in gallery.Model.GetComponentsInChildren<Transform>(true))
                    if(t.name=="Spectacles" && t.parent && t.parent.name=="Head")frames=true;
                foreach(var skin in gallery.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    foreach(var m in skin.sharedMaterials)
                    {
                        if(!m || !m.shader || m.shader.name=="Hidden/InternalErrorShader")
                            throw new System.InvalidOperationException("Invalid material on "+role.resource);
                        if(m.shader!=shader || !m.mainTexture)continue;
                        uniform|=m.name=="CampusUniform";
                        face|=m.name=="StoryFace" || m.name=="CrewSkin" || m.name=="LiuSkin";
                        hair|=m.name=="NightHair" || m.name=="SilverHair";
                    }
                if(!hair || !face || uniform!=(role.resource!="StoryYue") ||
                    frames!=(role.resource=="StoryLiu") || StoryRoster.Speaker(role.name)!=i)
                    throw new System.InvalidOperationException("Costume mismatch on "+role.resource+
                        " jacket="+uniform+" face="+face+" hair="+hair+" loose frames="+frames);
                if(!Application.isBatchMode)
                {
                    yield return null;
                    ScreenCapture.CaptureScreenshot(prefix+"cast_"+role.resource+".png");
                    yield return null;
                }
                for(int pose=0;pose<3;pose++)
                {
                    gallery.NextMotion();
                    gallery.Tick(.23f,pose==0?52:25);
                    if(!Application.isBatchMode && ((i==5 && pose==0)||(i==7 && pose==1)))
                    {
                        yield return null;
                        ScreenCapture.CaptureScreenshot(prefix+"stride_"+role.resource+".png");
                        yield return null;
                    }
                }
                gallery.Zoom();
            }
            CloseGallery();
            if(view.cullingMask!=mask || view.clearFlags!=clear || !Mathf.Approximately(view.farClipPlane,far)
                || !Mathf.Approximately(view.fieldOfView,lens) || view.transform.position!=pos ||
                Quaternion.Angle(view.transform.rotation,rot)>.1f || !story.cover || story.run!=null)
                throw new System.InvalidOperationException("Story cover state was not restored");
            Debug.Log("Northline gallery OK: "+StoryRoster.Roles.Length+" characters, 3 motions, camera restored");
        }

        // Only called by -northline-verify. Pump real runtime input paths without touching player saves.
        IEnumerator StoryPlayerCheck(string prefix)
        {
            OpenStory(true);
            if(!story.art || !story.cast || !Resources.Load<Texture2D>("StorySigns") || !Resources.Load<GameObject>("Palm") || !Resources.Load<Shader>("StorySurface") || !Resources.Load<GameObject>("Desk")
                || !story.pulse.clip || story.clips.ContainsValue(null))
                throw new System.InvalidOperationException("Missing story assets");
            yield return CheckGallery(prefix);
            PlayStory(0);
            bool recording=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-northline-story-reel")>=0;
            int images=0,stride=0,follow=0,hand=0,hide=0,lab=0,carry=0;
            var r=story.run;
            for(int i=0;i<8000 && r.Now.action!=Act.End;i++)
            {
                if(story.memory!=null)yield return VerifyMemory(prefix);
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
                }
                // One rendered frame for each fixed simulation step. These sequences are
                // deliberately silent and do not depend on software renderer wall-clock speed.
                if(recording && !Application.isBatchMode && !r.Brief && r.Time>0)
                {
                    string frame=null;
                    if(b.room==Set.Classroom && b.action==Act.Interact && hand<30)
                    {
                        float approach=Mathf.SmoothStep(0,1,hand/24f);
                        yield return InspectPose(prefix+"hand_"+(hand++).ToString("00"),
                            story.stage.World(.41f,1.43f,3.77f),
                            new Vector3(-.71f+approach*.32f,.07f,-1.57f+approach*.37f),37);
                    }
                    if(b.action==Act.Hide && hide<42)frame="hide_"+(hide++).ToString("00");
                    if(b.action==Act.Cross && stride<60)
                    {
                        float ease=Mathf.SmoothStep(0,1,r.Time*3.5f);
                        float angle=Mathf.SmoothStep(0,1,stride/59f);
                        var offset=new Vector3(-1.55f+.40f*angle,.12f,.98f+.62f*angle);
                        yield return InspectPose(prefix+"stride_"+(stride++).ToString("00"),
                            story.stage.World(.45f,.87f-.214f*ease,r.Z+3),offset,57-10*ease);
                    }
                    else if(b.action==Act.Cross && follow<48)frame="follow_"+(follow++).ToString("00");
                    if(b.room==Set.Lab && b.action==Act.Interact && b.z>14 && lab<52)
                        frame="lab_"+(lab++).ToString("00");
                    if(b.action==Act.Carry && r.Z>28.75f && carry<38)frame="carry_"+(carry++).ToString("00");
                    if(frame!=null)
                    {
                        ScreenCapture.CaptureScreenshot(prefix+frame+".png");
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
            bool ok=r.Now.action==Act.End && (Application.isBatchMode || images==10);
            CloseStory();
            if(!ok)throw new System.InvalidOperationException("Incomplete story replay at "+r.Index+" captures "+images);
            Debug.Log($"Northline story reel 24 fps: {hand} hand, {hide} hide, {stride} stride, {follow} follow, {lab} lab, {carry} carry");
            Debug.Log("Northline story player OK: "+StoryRun.Book.Length+" beats, frames "+images);
            yield return DefencePlayerCheck(prefix,recording);
            yield return ShieldPlayerCheck(prefix);
            yield return ChroniclePlayerCheck(prefix);
            Debug.Log("Northline full timeline complete");
            yield return null;
        }
    }
}
