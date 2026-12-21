using System.Collections.Generic;
using UnityEngine;

namespace Northline
{
    // A shared footfall phase survives jog/sprint switches. Only the lower body follows travel.
    internal sealed class RunnerMotion
    {
        readonly GameObject model;
        readonly GroundedPose stance;
        readonly Transform hips, spine;
        readonly Transform[] joints;
        readonly Quaternion[] startRotation;
        readonly AnimationClip rest, walk, run, air;
        AnimationClip active;
        Vector3 startHips;
        float phase, idleTime, blend, twist, bank, lean, landing, lastYaw;
        bool moving, running, backwards, wasAir;

        public RunnerMotion(GameObject model, int slot, AnimationClip rest, AnimationClip walk,
            AnimationClip run, AnimationClip air)
        {
            this.model=model;
            stance=new GroundedPose(model,rest);
            this.rest=rest; this.walk=walk; this.run=run; this.air=air;
            var legs=new List<Transform>();
            foreach(var t in model.GetComponentsInChildren<Transform>())
            {
                var n=t.name.Substring(t.name.LastIndexOf(':')+1);
                if(n=="Hips") hips=t;
                if(n=="Spine") spine=t;
                if(n=="Hips" || n.StartsWith("Spine") || n.Contains("Leg") || n.Contains("Foot") ||
                    n.StartsWith("Thigh") || n.StartsWith("Shin") || n.Contains("Arm") || n.Contains("arm"))
                    legs.Add(t);
            }
            joints=legs.ToArray();
            startRotation=new Quaternion[joints.Length];
            phase=Mathf.Repeat(slot*.381966f,1);idleTime=slot*.423f;
        }

        public void Pose(Member p, float yaw, float dt, bool reset)
        {
            float speed=p.Up?p.speed:0;
            bool flying=p.Up && p.airborne;
            moving=speed>(moving?.18f:.52f);
            running=speed>(running?3.65f:4.4f);
            float turn=reset?0:Mathf.DeltaAngle(lastYaw,yaw);
            lastYaw=yaw;
            if(!flying && wasAir) landing=1;
            wasAir=flying;
            landing=Mathf.Max(0,landing-dt*5.4f);
            float angle=0;
            if(moving)
            {
                angle=Mathf.DeltaAngle(yaw,Mathf.Atan2(p.travel.x,p.travel.z)*Mathf.Rad2Deg);
                backwards=Mathf.Abs(angle)>(backwards?78:102);
                if(backwards) angle=Mathf.DeltaAngle(180,angle);
            }
            float targetTwist=Mathf.Clamp(angle,-72,72);
            twist=reset?targetTwist:Mathf.MoveTowards(twist,targetTwist,dt*440);
            float effort=Mathf.Clamp01(speed/8.9f);
            float smooth=1-Mathf.Exp(-dt*12);
            bank=Mathf.Lerp(bank,-Mathf.Clamp(turn/Mathf.Max(dt,.001f)*.018f,-6,6)*effort,smooth);
            lean=Mathf.Lerp(lean,(backwards?-2:5)*effort,smooth);
            if(reset || !p.Up){landing=lean=bank=0;}
            var next=flying && air?air:(!moving || p.stance>.48f)?rest:running?run:walk;
            if(!next) return;
            if(active!=next || reset)
            {
                blend=active && !reset?0:1;
                if(hips) startHips=hips.localPosition;
                for(int j=0;j<joints.Length;j++) startRotation[j]=joints[j].localRotation;
                active=next;
            }
            idleTime+=dt;
            if(!flying && moving)
            {
                float stride=running?Mathf.Lerp(3.05f,3.65f,effort):1.96f;
                phase=Mathf.Repeat(phase+(backwards?-1:1)*dt*speed/stride,1);
            }
            float frame=active==rest?Mathf.Repeat(idleTime,active.length):active==air?.34f*active.length:phase*active.length;
            active.SampleAnimation(model,frame);
            if(blend<1)
            {
                blend=Mathf.Min(1,blend+dt*7.5f);
                float u=Mathf.SmoothStep(0,1,blend);
                for(int j=0;j<joints.Length;j++)
                    joints[j].localRotation=Quaternion.Slerp(startRotation[j],joints[j].localRotation,u);
                if(hips) hips.localPosition=Vector3.Lerp(startHips,hips.localPosition,u);
            }
            if(!hips || !spine || !p.Up) return;
            var upper=spine.rotation;
            hips.rotation=Quaternion.AngleAxis(twist,Vector3.up)*hips.rotation;
            hips.position-=Vector3.up*(.066f*Mathf.Sin(landing*Mathf.PI));
            var basis=Quaternion.Euler(0,yaw,0);
            spine.rotation=basis*Quaternion.Euler(lean,twist*.12f,bank)*Quaternion.Inverse(basis)*upper;
            stance.Apply(model.transform,basis,p.Low,dt,reset);
        }
    }
}
