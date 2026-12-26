using UnityEngine;
using Phase=Northline.DefusalRound.Phase;

namespace Northline
{
    public sealed partial class MatchSimulation
    {
        public readonly DefusalHall hall;
        readonly Controls[] roundInput=new Controls[6];
        int autoRound;
        bool FreezeRound(float dt)
        {
            var r=State.mission;
            if(r.phase!=Phase.Buy && r.phase!=Phase.Result)return false;
            foreach(var p in State.players)
            {
                int k=p.slot;
                if(r.phase==Phase.Buy)
                {
                    if(!Human[k] && autoRound!=r.number)r.AutoBuy(p);
                    if(Human[k] && Input[k].buy>0)r.Buy(p,Input[k].buy-1);
                }
                Input[k]=new Controls{yaw=p.yaw};
            }
            autoRound=r.number;
            if(r.Advance(State,roundInput,dt))
            {
                grenades.Clear();
                foreach(var p in State.players)
                {
                    int k=p.slot;
                    var b=bodies[k];
                    b.enabled=false;b.transform.position=p.position;b.height=1.83f;b.center=Vector3.up*.915f;b.enabled=true;
                    velocity[k]=Vector3.zero;
                    roundInput[k]=Input[k]=new Controls{yaw=p.yaw};
                    think[k]=0;steering[k]=default;victim[k]=-1;
                }
                Physics.SyncTransforms();
            }
            return true;
        }
        int plannedRound,planSite,assigned=-1,streak;
        bool recovering;
        float reconsider;
        // Decide once per round on the host. Follow a human's actual transition
        // between floors, never infer it just from a left/right coordinate.
        int SquadSite(DefusalRound r)
        {
            if(plannedRound!=r.number)
            {
                bool lost=plannedRound>0 && r.attack!=r.lastWinner && r.number!=7;
                int next=streak>=2 || lost && random.Next(4)!=0?1-planSite:random.Next(2);
                streak=next==planSite?streak+1:1;
                planSite=next;
                plannedRound=r.number;assigned=-1;reconsider=0;
            }
            if(r.carrier>=0 && Human[r.carrier])
            {
                var owner=State.players[r.carrier];
                if(owner.position.y<-.65f)planSite=1;
                else if(owner.position.y>=-.1f && !owner.airborne)planSite=0;
            }
            return planSite;
        }

        // One claimant per loose objective. The seventh distance field is shared
        // across the squad and does not evict their individual movement fields.
        int Claim(DefusalRound r,bool armed)
        {
            if(r.worker>=0)return r.worker;
            if(assigned>=0 && recovering==!armed && State.time<reconsider &&
                State.players[assigned].Up && !Human[assigned])return assigned;
            int best=int.MaxValue;
            assigned=-1;recovering=!armed;reconsider=State.time+.65f;
            foreach(var q in State.players)
            {
                if(!q.Up || Human[q.slot] || (q.Side==r.attack)==armed)continue;
                int d=hall.Distance(6,q.position,r.device);
                if(d<=0)continue;
                if(armed && r.tools[q.slot])d-=4;
                if(d<best){assigned=q.slot;best=d;}
            }
            return assigned;
        }
        void PlanDefusal(Member p)
        {
            int k=p.slot;
            var r=State.mission;
            bool attack=p.Side==r.attack,armed=r.phase==Phase.Armed;
            int shared=SquadSite(r);
            int zone=armed?r.site:attack?shared:(k/2+r.number)%2;
            Vector3 goal=DefusalRound.Point(zone);
            bool handle=attack?!armed && (r.carrier>=0?r.carrier==k:Claim(r,false)==k):
                armed && Claim(r,true)==k;
            if(handle && (armed || r.carrier<0))goal=r.device;
            else if(!handle)
            {
                // Screen opposite sides rather than stack on the carrier.
                goal+=new Vector3((k/2-1)*2.6f,0,(attack?-1:1)*(2+k/2));
                if(!attack && !armed && zone==0)
                    goal=DefusalRound.Point(0)+new Vector3(k/2==0?-2.5f:2.2f,0,k/2==0?5.25f:6.75f);
                if(attack && armed && zone==1)
                    goal=DefusalRound.Point(1)+new Vector3(k/2==1?1:-2,0,k/2==0?-4:k/2==1?0:4);
            }
            ref var nav=ref steering[k];
            victim[k]=-1;
            float best=float.NegativeInfinity;
            var facing=Quaternion.Euler(0,p.yaw,0)*Vector3.forward;
            foreach(var q in State.players)
            {
                if(!q.Up || p.Side==q.Side)continue;
                float range=Vector3.Distance(p.position,q.position);
                if(range>Mathf.Min(41,MatchState.Limit[p.weapon]))continue;
                float interest=BotFocus.Interest(p,q,facing,range,nav.focus.Tracks(q));
                if(interest>best && Clear(p,q)){best=interest;victim[k]=q.slot;}
            }
            bool use=handle && r.CanUse(p)>=0 && (victim[k]<0 || r.worker==k || armed && r.left<8);
            if(use)victim[k]=-1;
            var move=Vector3.zero;
            if(!use && (goal-p.position).sqrMagnitude>.42f)
            {
                bool blocked=victim[k]<0 && (nav.last-p.position).sqrMagnitude<.025f;
                nav.stopped=blocked?nav.stopped+1:0;
                if(nav.stopped>=4)
                {
                    nav.recoverUntil=State.time+.24f;
                    nav.stopped=0;
                    if(assigned==k)reconsider=0;
                }
                var next=hall.Toward(k,p.position,goal);
                if(State.time<nav.recoverUntil)
                {
                    var center=hall.Recenter(p.position);
                    if(Flat(center-p.position).sqrMagnitude>.04f)next=center;
                }
                var delta=Flat(next-p.position);
                if(delta.sqrMagnitude>.01f)move=delta.normalized;
            }
            else nav.stopped=0;
            nav.last=p.position;
            if(victim[k]>=0)move*=.34f;
            nav.idleYaw=move.sqrMagnitude>.01f?Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg:p.yaw;
            // At a waypoint face the play area again. Arrival yaw is frequently
            // the direction of the last 90 degree turn around a prop.
            if(!attack && !armed && move.sqrMagnitude<.01f)
                nav.idleYaw=180+(float)System.Math.Sin(State.time*1.4f+k)*45;
            if(attack && armed && zone==1 && move.sqrMagnitude<.01f)
                nav.idleYaw=k/2==0?-147:k/2==2?-33:-90;
            if(p.lastAttacker>=0 && p.sinceHit<1.3f)nav.idleYaw=p.damageBearing;
            Input[k]=new Controls{x=move.x,z=move.z,aid=use,sprint=victim[k]<0 && !use,
                yaw=nav.idleYaw,swap=p.reserve==0 && p.rounds==0 && p.stowed!=p.weapon && p.mag[p.stowed]+p.pool[p.stowed]>0};
        }
    }
}
