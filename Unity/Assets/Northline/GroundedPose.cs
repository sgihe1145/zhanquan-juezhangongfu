using UnityEngine;
using System.Collections.Generic;

namespace Northline
{
    // The pole (Hint) controls knee direction, independently of the source clip's bone axes.
    // Model rotations differ by 180 degrees between the Varsity and Mixamo rigs.
    public sealed class GroundedPose
    {
        readonly Transform hips, spine, neck;
        readonly Leg left, right;
        readonly float hipHeight;
        float cycle, movement;
        public float ArmSwing => Mathf.Cos(2*Mathf.PI*cycle)*movement;
        Vector3 previous, travel;
        bool started;
        public bool Ready => hips && spine && left.Valid && right.Valid;
        sealed class Leg
        {
            public Transform thigh,knee,ankle;
            public Quaternion flat;
            public float sole, side;
            public Vector3 planted;
            public bool locked;
            public bool Valid => thigh && knee && ankle;
        }
        // Sample just the idle clip here so the sole and the sole orientation have a stable reference.
        public GroundedPose(GameObject rig,AnimationClip idle)
        {
            if(idle)idle.SampleAnimation(rig,0);
            foreach(var bone in rig.GetComponentsInChildren<Transform>(true))
                joints[bone.name.Substring(bone.name.LastIndexOf(':')+1)]=bone;
            hips=Find("Hips");spine=Find("Spine");neck=Find("Neck");
            hipHeight=hips?hips.position.y-rig.transform.position.y:.95f;
            left=Build(rig,"L","Left");right=Build(rig,"R","Right");
        }
        readonly Dictionary<string,Transform> joints=new Dictionary<string,Transform>();
        Transform Find(string name,string alias="")
        {
            if(joints.TryGetValue(name,out var result))return result;
            joints.TryGetValue(alias,out result);
            return result;
        }
        Leg Build(GameObject rig,string letter,string full)
        {
            var l=new Leg{thigh=Find("Thigh"+letter,full+"UpLeg"),knee=Find("Shin"+letter,full+"Leg"),
                ankle=Find("Foot"+letter,full+"Foot")};
            if(!l.Valid)return l;
            l.sole=Mathf.Clamp(l.ankle.position.y-rig.transform.position.y,.065f,.14f);
            l.flat=Quaternion.Inverse(rig.transform.rotation)*l.ankle.rotation;
            return l;
        }
        // While being carried neither foot is planted. Use the same cached rig as for walking.
        public void Carried(Vector3 center,Vector3 right,Vector3 forward)
        {
            if(!Ready)return;
            BendRiderLeg(left,center,right,forward);
            BendRiderLeg(this.right,center,right,forward);
        }
        void BendRiderLeg(Leg leg,Vector3 center,Vector3 axis,Vector3 forward)
        {
            float sign=Vector3.Dot(leg.thigh.position-center,axis)<0?-1:1;
            Solve(leg.thigh,leg.knee,leg.ankle,center+axis*(sign*.265f),forward+axis*(sign*.56f));
        }
        public static void Solve(Transform a,Transform b,Transform c,Vector3 target,Vector3 pole,float weight=1)
        {
            Vector3 start=a.position, to=target-start;
            float upper=(b.position-start).magnitude,lower=(c.position-b.position).magnitude;
            if(upper<.001f||lower<.001f||to.sqrMagnitude<.000001f)return;
            float reach=Mathf.Clamp(to.magnitude,Mathf.Abs(upper-lower)+.0005f,upper+lower-.0005f);
            Vector3 dir=to.normalized, plane=Vector3.ProjectOnPlane(pole,dir).normalized;
            if(plane.sqrMagnitude<.1f)plane=Vector3.ProjectOnPlane(b.position-start,dir).normalized;
            if(plane.sqrMagnitude<.1f)return;
            float across=(upper*upper-lower*lower+reach*reach)/(2*reach);
            Vector3 hinge=start+dir*across+plane*Mathf.Sqrt(Mathf.Max(0,upper*upper-across*across));
            var arm=a.rotation;var forearm=b.localRotation;
            a.rotation=Quaternion.FromToRotation(b.position-start,hinge-start)*a.rotation;
            b.rotation=Quaternion.FromToRotation(c.position-b.position,start+dir*reach-b.position)*b.rotation;
            if(weight<1)
            {
                a.rotation=Quaternion.Slerp(arm,a.rotation,weight);
                b.localRotation=Quaternion.Slerp(forearm,b.localRotation,weight);
            }
        }
        // Always called after the clip sample. level is a continuous, already eased animation weight.
        public void Apply(Transform actor,Quaternion facing,float level,float dt,bool reset=false)
        {
            if(!Ready)return;
            Vector3 ground=actor.position;
            Vector3 delta=Vector3.ProjectOnPlane(ground-previous,Vector3.up);
            if(!started || reset || delta.sqrMagnitude>.64f || level<.001f)
            {
                left.locked=right.locked=false;
                movement=0;cycle=.25f;delta=Vector3.zero;
                started=true;
            }
            previous=ground;
            if(level<.001f)return;
            Vector3 forward=facing*Vector3.forward, lateral=facing*Vector3.right;
            left.side=Vector3.Dot(left.thigh.position-right.thigh.position,lateral)<0?-1:1;
            right.side=-left.side;
            float distance=delta.magnitude;
            if(distance>.0001f)travel=Vector3.Lerp(travel,delta.normalized,1-Mathf.Exp(-22*dt)).normalized;
            float effort=Mathf.Clamp01(distance/Mathf.Max(.00001f,dt*1.24f));
            movement=Mathf.MoveTowards(movement,effort,dt*7);
            cycle=Mathf.Repeat(cycle+distance/1.12f,1);
            float sway=Mathf.Sin(2*Mathf.PI*cycle)*movement;
            float lift=(.5f-.5f*Mathf.Cos(4*Mathf.PI*cycle))*movement*.034f;
            var originalLeft=left.ankle.position;var originalRight=right.ankle.position;
            var centre=ground+Vector3.up*(hipHeight*.578f+lift)-forward*.137f+lateral*(.032f*sway);
            hips.position=Vector3.Lerp(hips.position,centre,level);
            spine.rotation=Quaternion.AngleAxis((29+movement*5)*level,lateral)*spine.rotation;
            if(neck)neck.rotation=Quaternion.AngleAxis(-23*level,lateral)*neck.rotation;
            Foot(left,actor,ground,forward,lateral,cycle,level,originalLeft);
            Foot(right,actor,ground,forward,lateral,Mathf.Repeat(cycle+.5f,1),level,originalRight);
        }
        // A rest on the floor has a different support point from a crouch.
        // Both heels and the pelvis stay put while the upper body breathes.
        public void Sit(Transform actor,float stagger)
        {
            if(!Ready)return;
            var front=actor.forward;var side=actor.right;
            hips.position=actor.position+Vector3.up*(hipHeight*.175f);
            int sign=Vector3.Dot(left.thigh.position-right.thigh.position,side)<0?-1:1;
            SeatedHeel(left,actor,side*sign,.67f+stagger);
            SeatedHeel(right,actor,-side*sign,.67f-stagger);
        }
        static void SeatedHeel(Leg leg,Transform actor,Vector3 outwards,float reach)
        {
            var goal=actor.position+actor.forward*reach+outwards*.175f+Vector3.up*(leg.sole+.015f);
            Solve(leg.thigh,leg.knee,leg.ankle,goal,Vector3.up+outwards*.28f);
            leg.ankle.rotation=Quaternion.AngleAxis(-Mathf.Lerp(9,49,Mathf.InverseLerp(.46f,.85f,reach)),actor.right)
                *actor.rotation*leg.flat;
        }
        void Foot(Leg leg,Transform actor,Vector3 ground,Vector3 forward,Vector3 lateral,float phase,float w,Vector3 original)
        {
            var ankle=leg.ankle;
            var sampled=ankle.rotation;
            Vector3 outwards=lateral*leg.side;
            // Feet stay world-locked in stance. Relax the lock on a pivot, stop or change of elevation.
            float swing=Mathf.Clamp01((phase-.5f)*2);
            float lift=Mathf.Sin(swing*Mathf.PI)*movement;
            float advance=phase<.5f?.25f-phase:Mathf.SmoothStep(-.25f,.25f,swing);
            var goal=ground+outwards*.165f+forward*(.027f+leg.side*.077f*(1-movement))+
                Vector3.up*(leg.sole+.078f*lift)+travel*(advance*1.12f*movement);
            if(phase>=.5f || movement<.1f || w<.82f || (goal-leg.planted).sqrMagnitude>.0225f)
                leg.locked=false;
            else if(!leg.locked){leg.planted=goal;leg.locked=true;}
            if(leg.locked){goal.x=leg.planted.x;goal.z=leg.planted.z;}
            Solve(leg.thigh,leg.knee,ankle,Vector3.Lerp(original,goal,w),forward+outwards*.365f);
            var flat=Quaternion.AngleAxis(leg.side*11,Vector3.up)*actor.rotation*leg.flat;
            ankle.rotation=Quaternion.Slerp(sampled,Quaternion.AngleAxis(13*lift,lateral)*flat,w);
        }
    }
}
