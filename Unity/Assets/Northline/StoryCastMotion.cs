using UnityEngine;
using System.Collections.Generic;
using Set=Northline.StoryRun.Set;
using Act=Northline.StoryRun.Action;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        const int CastSkin=0xfedac9;
        sealed class Performer
        {
            public GameObject model;
            public Transform body,head,chest,upper,elbow,hand;
            public GroundedPose legs;
            public float phase;
            public void Reach(Vector3 position,float weight)
            {
                var outward=Vector3.Dot(upper.position-body.position,body.right)<0?-body.right:body.right;
                GroundedPose.Solve(upper,elbow,hand,position,outward-Vector3.up*1.4f,weight);
            }
        }
        Performer yue,huang,ming;
        void Garment(Transform bone,float x,float y,float z,float w,float d,float h,int color,float tilt=0)
        {
            var t=Box(x,y,z,w,d,h,color);
            t.SetParent(bone,false);t.localRotation=Quaternion.Euler(-7,tilt,0);
        }
        Performer Cast(string name,float size)
        {
            var model=Model(name,0,0,0);
            if(!model)return null;
            model.transform.localScale=Vector3.one*size;
            var bones=new Dictionary<string,Transform>();
            foreach(var node in model.GetComponentsInChildren<Transform>(true))bones[node.name]=node;
            var a=new Performer{model=model,body=model.transform,head=bones["Head"],chest=bones["Chest"],
                upper=bones["ArmR"],elbow=bones["ForearmR"],hand=bones["HandR"],legs=new GroundedPose(model,rest)};
            foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats=skin.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                    if(mats[i] && mats[i].name=="CrewSkin")mats[i]=Paint(CastSkin,false);
                skin.sharedMaterials=mats;
            }
            // Local +Z runs up the spine. Webbing and buckles follow the chest through bends.
            bool leader=name=="StoryYue";
            for(int i=-1;i<=1;i+=2)
            {
                Garment(a.chest,.136f*i,-.112f,.067f,.051f,.039f,.342f,leader?Ink:0x453f32,i*7);
                Garment(a.chest,.132f*i,-.141f,.066f,.058f,.016f,.052f,Metal,i*7);
                Garment(a.chest,.132f*i,-.152f,.066f,.04f,.009f,.03f,Ink,i*7);
            }
            if(leader)
            {
                Garment(a.head,-.093f,-.018f,.118f,.017f,.04f,.038f,Ink);
                Garment(a.head,-.085f,-.064f,.1f,.006f,.094f,.006f,Ink);
            }
            else
            {
                Garment(a.chest,0,.154f,.025f,.338f,.137f,.364f,0x383d35);
                Garment(a.chest,0,.238f,.01f,.284f,.055f,.22f,0x4e5340);
                if(name=="StoryHuang")
                {
                    Garment(a.chest,.09f,-.169f,-.018f,.146f,.049f,.123f,0x742f25);
                    Garment(a.chest,.09f,-.197f,-.018f,.022f,.006f,.082f,Chalk);
                    Garment(a.chest,.09f,-.196f,-.018f,.082f,.006f,.022f,Chalk);
                }
            }
            model.SetActive(false);return a;
        }
        void BuildPerformers(Set s)
        {
            if(s==Set.Classroom)yue=Cast("StoryYue",.916f);
            if(s==Set.Yard){ming=Cast("StoryMing",.986f);huang=Cast("StoryHuang",.963f);}
        }
        void Perform(Performer a,Vector3 where,float yaw,float low,float time,float dt)
        {
            bool visible=a.model.activeSelf;
            if(!visible)a.model.SetActive(true);
            float distance=visible?Vector3.Distance(where,a.body.localPosition):0;
            a.body.localPosition=where;
            a.body.localRotation=Quaternion.Euler(0,yaw,0);
            a.phase=Mathf.Repeat(a.phase+distance/1.82f,1);
            if(distance>.001f && distance<.5f && low<.15f && walk)walk.SampleAnimation(a.model,a.phase*walk.length);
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
