using UnityEngine;

namespace Northline
{
    // Host-only. Decisions run at Plan cadence, but the sight line moves on every simulation tick.
    // No target positions or additional inputs need to be sent over the network.
    internal struct BotFocus
    {
        int tracking; // slot + 1, zero is idle
        float age, reaction, untilSample, drift, lift, desiredDrift, desiredLift;
        float lastYaw, lastPitch, burst, rest;
        Vector3 perceived;

        public bool Tracks(Member q) => tracking == q.slot+1;

        public static float Interest(Member p, Member q, Vector3 facing, float distance, bool current)
        {
            float alignment=Vector3.Dot(facing,(q.position-p.position).normalized);
            if(alignment<(current ? .26f : .5f)) return float.NegativeInfinity;
            return alignment*6-distance+(current?8:0)+(p.lastAttacker==q.slot && p.sinceHit<2?7:0);
        }

        static float Signed(System.Random dice) => (float)dice.NextDouble()*2-1;

        public void Update(Member p, Member target, float idleYaw, float dt, System.Random dice, ref Controls c)
        {
            c.fire=false;
            c.aim=false;
            if(target==null)
            {
                if(tracking!=0) rest=.75f;
                tracking=0;
                rest-=dt;
                // Look briefly at the last observation, never at a hidden actor's live transform.
                c.yaw=Mathf.MoveTowardsAngle(p.yaw,rest>0?lastYaw:idleYaw,144*dt);
                c.pitch=Mathf.MoveTowards(p.pitch,rest>0?lastPitch:0,95*dt);
                return;
            }

            Vector3 chest=target.position+Vector3.up*(1.06f-.38f*target.Low);
            Vector3 origin=p.position+Vector3.up*p.EyeHeight;
            float distance=(chest-origin).magnitude;
            if(!Tracks(target))
            {
                tracking=target.slot+1;
                perceived=chest;
                reaction=.41f+.098f*Signed(dice)+.003f*distance;
                age=rest=burst=untilSample=0;
                drift=Signed(dice);
                lift=Signed(dice);
                lastYaw=p.yaw;lastPitch=p.pitch;
            }
            age+=dt;
            c.yaw=p.yaw;c.pitch=p.pitch;
            if(age<reaction*.48f) return;
            c.sprint=false;
            c.aim=distance>9 && !c.aid;
            perceived=Vector3.Lerp(perceived,chest,1-Mathf.Exp(-dt/.21f));
            var delta=perceived-origin;
            lastYaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            lastPitch=-Mathf.Atan2(delta.y,Mathf.Sqrt(delta.x*delta.x+delta.z*delta.z))*Mathf.Rad2Deg;

            // Hold a bias for several shots. No per-frame white noise, perfect leading or aim snapping.
            untilSample-=dt;
            if(untilSample<=0)
            {
                untilSample=.31f+.10f*Signed(dice);
                desiredDrift=Signed(dice);
                desiredLift=Signed(dice);
            }
            float blend=1-Mathf.Exp(-dt/.096f);
            drift=Mathf.Lerp(drift,desiredDrift,blend);
            lift=Mathf.Lerp(lift,desiredLift,blend);
            float spread=3.8f+Mathf.Max(0,7.2f-distance*.44f)+1.2f*Mathf.Clamp01(p.speed/5)
                        +1.4f*Mathf.Clamp01(1-age)+1.9f*Mathf.Clamp01((chest-perceived).magnitude);
            c.yaw=Mathf.MoveTowardsAngle(p.yaw,lastYaw+spread*drift,148*dt);
            c.pitch=Mathf.MoveTowards(p.pitch,lastPitch+spread*.74f*lift,100*dt);

            rest-=dt;
            if(age<reaction || c.aid || p.reload>0 || p.swap>0 || p.rounds==0 || rest>0 ||
               Mathf.Abs(Mathf.DeltaAngle(c.yaw,lastYaw))>13 || Mathf.Abs(c.pitch-lastPitch)>10) return;
            if(burst<=0)
            {
                if(p.cooldown>dt) return;
                burst=MatchState.Semi[p.weapon]?dt:.135f+.031f*Signed(dice);
            }
            c.fire=true;
            burst-=dt;
            if(burst<=0) rest=1.04f+.26f*Signed(dice)+distance*.006f;
        }
    }
}
