using UnityEngine;
using System.Collections.Generic;
using Set=Northline.StoryRun.Set;
using Act=Northline.StoryRun.Action;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        readonly StoryWardrobe wardrobe=new StoryWardrobe();
        sealed class Performer
        {
            public GameObject model;
            public Transform body,head,chest,upper,elbow,hand,left,fore,palm;
            public GroundedPose legs;
            public float phase;
            public void ReachLeft(Vector3 position,float weight)
            {
                var outward=Vector3.Dot(left.position-body.position,body.right)<0?-body.right:body.right;
                GroundedPose.Solve(left,fore,palm,position,outward-Vector3.up*1.4f,weight);
            }
            public void Reach(Vector3 position,float weight)
            {
                var outward=Vector3.Dot(upper.position-body.position,body.right)<0?-body.right:body.right;
                GroundedPose.Solve(upper,elbow,hand,position,outward-Vector3.up*1.4f,weight);
            }
        }
        Performer yue,huang,ming;
        Performer Cast(int index)
        {
            var role=StoryRoster.Roles[index];
            var model=Model(role.resource,0,0,0);
            if(!model)return null;
            model.transform.localScale=Vector3.one*role.scale;
            var bones=new Dictionary<string,Transform>();
            foreach(var node in model.GetComponentsInChildren<Transform>(true))bones[node.name]=node;
            var a=new Performer{model=model,body=model.transform,head=bones["Head"],chest=bones["Chest"],
                left=bones["ArmL"],fore=bones["ForearmL"],palm=bones["HandL"],
                upper=bones["ArmR"],elbow=bones["ForearmR"],hand=bones["HandR"],legs=new GroundedPose(model,rest)};
            wardrobe.Fit(model);
            model.SetActive(false);return a;
        }
        void BuildPerformers(Set s)
        {
            if(s==Set.Classroom)yue=Cast(0);
            if(s==Set.Yard){ming=Cast(2);huang=Cast(1);}
        }
        void Perform(Performer a,Vector3 where,float yaw,float low,float time,float dt)
        {
            bool visible=a.model.activeSelf;
            if(!visible)a.model.SetActive(true);
            float distance=visible?Vector3.Distance(where,a.body.localPosition):0;
            a.body.localPosition=where;
            a.body.localRotation=Quaternion.Euler(0,yaw,0);
            bool fast=room==Set.Perimeter && dt>0 && distance>4.18f*dt && run;
            a.phase=Mathf.Repeat(a.phase+distance/(fast?3.18f:1.82f),1);
            var stride=fast?run:walk;
            if(distance>.001f && distance<.5f && low<.15f && stride)stride.SampleAnimation(a.model,a.phase*stride.length);
            else if(rest)rest.SampleAnimation(a.model,Mathf.Repeat(time,rest.length));
            a.legs.Apply(a.body,a.body.rotation,low,dt,!visible);
            a.chest.rotation=Quaternion.AngleAxis(Mathf.Sin(time*3)*.72f,a.body.right)*a.chest.rotation;
            a.head.rotation=Quaternion.AngleAxis(Mathf.Sin(time*1.65f)*9,Vector3.up)*a.head.rotation;
        }
        void MovePerformers(StoryRun r,float time,float dt)
        {
            var b=r.Now;
            if(yue!=null)
            {
                if(!b.speaker.StartsWith("王越")){yue.model.SetActive(false);return;}
                bool radio=b.speaker=="王越";
                float progress=radio?1:Mathf.SmoothStep(0,1,r.Time*.63f);
                Perform(yue,new Vector3(-.16f,0,4.74f-1.19f*progress),173-8*progress,0,time,dt);
                float w=radio?1:Mathf.SmoothStep(0,1,(r.Time-1.06f)*1.9f);
                yue.Reach(yue.head.TransformPoint(new Vector3(-.108f,-.036f,.11f)),w);
            }
            if(huang==null || ming==null)return;
            if(b.art==2)
            {
                float low=b.speaker=="黄梓轩"?1:Mathf.SmoothStep(0,1,r.Time*1.5f);
                Perform(ming,new Vector3(.04f,0,24.97f),157,0,time,dt);
                Perform(huang,new Vector3(2.12f,0,24.87f),226,low,time+.42f,dt);
                huang.Reach(World(1.66f,.44f,24.42f),low);
                ming.Reach(ming.chest.position+ming.body.forward*.46f+Vector3.up*.083f,.8f+.17f*Mathf.Sin(time*5));
            }
            else if(b.action==Act.Carry && companion)
            {
                // Keep the helpers together while rounding the planter, in the same frame as the player.
                float z=Mathf.Min(r.Z+.46f,43.8f);
                float x=Mathf.Min(r.X+.53f,2.10f);
                Perform(huang,new Vector3(x+.52f,0,z),0,0,time,dt);
                Perform(ming,new Vector3(z<27.6f?1.42f:-.36f,0,Mathf.Min(z+3.3f,44)),0,0,time+.42f,dt);
                var body=companion.transform;
                body.localPosition=new Vector3(x,0,z);
                body.localRotation=Quaternion.Euler(0,0,-8);
                if(walk && !r.Brief)walk.SampleAnimation(companion,huang.phase*walk.length);
                if(canPose)
                {
                    Bend("Spine",body.right,17);Bend("Neck",body.right,12);
                    Arms(body,"L",.333f,.13f,.024f,1);
                    Arms(body,"R",-.34f,.097f,-.12f,1);
                    huang.Reach(body.position+body.right*.13f+Vector3.up*1.04f-body.forward*.14f,1);
                }
            }
            else {huang.model.SetActive(false);ming.model.SetActive(false);}
        }
    }
}
