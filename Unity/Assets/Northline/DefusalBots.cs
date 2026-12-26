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
        void PlanDefusal(Member p)
        {
            int k=p.slot;
            var r=State.mission;
            bool attack=p.Side==r.attack,armed=r.phase==Phase.Armed;
            int zone=armed?r.site:attack?(r.number-1)%2:(k/2)%2;
            if(!armed && attack && r.carrier>=0 && Human[r.carrier])
            {
                var carrier=State.players[r.carrier].position;
                zone=DefusalHall.Below(carrier) || carrier.x<DefusalHall.Origin-6?1:0;
            }
            Vector3 goal=DefusalRound.Point(zone);
            bool handle=attack?!armed && (r.carrier<0 || r.carrier==k):armed && (r.worker<0 || r.worker==k);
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
                move=Flat(hall.Toward(k,p.position,goal)-p.position).normalized;
            if(victim[k]>=0)move*=.34f;
            nav.idleYaw=move.sqrMagnitude>.01f?Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg:p.yaw+12;
            if(attack && armed && zone==1 && move.sqrMagnitude<.01f)
                nav.idleYaw=k/2==0?-147:k/2==2?-33:-90;
            if(p.lastAttacker>=0 && p.sinceHit<1.3f)nav.idleYaw=p.damageBearing;
            Input[k]=new Controls{x=move.x,z=move.z,aid=use,sprint=victim[k]<0 && !use,
                yaw=nav.idleYaw,swap=p.reserve==0 && p.rounds==0 && p.stowed!=p.weapon && p.mag[p.stowed]+p.pool[p.stowed]>0};
        }
    }
}
