using System;
using System.Collections.Generic;
using UnityEngine;

namespace Northline
{
    [Serializable]
    public struct Controls
    {
        public float x,z,yaw,pitch;
        public bool drop,knife,crouch,sprint,aim,fire,pressed,aid,jump,reload,kit,mark,request,swap,grenade,holdGrenade;
        public int buy,role,order,deploy; // One-based selections. Zero leaves the current selection alone.

        public void Append(Controls next)
        {
            next.jump|=jump;next.reload|=reload;next.kit|=kit;next.mark|=mark;next.request|=request;
            next.drop|=drop;next.knife|=knife;next.swap|=swap;next.grenade|=grenade;next.pressed|=pressed;
            if(next.buy==0) next.buy=buy;
            if(next.role==0) next.role=role;
            if(next.order==0) next.order=order;
            if(next.deploy==0) next.deploy=deploy;
            this=next;
        }
        public void Consume()
        {
            drop=knife=pressed=jump=reload=kit=mark=request=swap=grenade=false;
            buy=role=order=deploy=0;
        }
    }

    public sealed partial class MatchSimulation : IDisposable
    {
        public readonly MatchState State;
        public readonly bool[] Human;
        public readonly Controls[] Input;
        readonly CharacterController[] bodies;
        readonly Vector3[] velocity;
        readonly float[] think;
        struct Steering
        {
            public Vector3 last;
            public int stopped, assistSlot, objective;
            public float idleYaw;
            public BotFocus focus;
            public float recoverUntil;
        }
        readonly Steering[] steering;
        readonly int[] victim;
        readonly CampusRoutes paths;
        readonly GameObject root;
        readonly System.Random random=new System.Random(909);
        readonly System.Random shotRandom=new System.Random(7417);
        public const float Tick=1/60f;
        struct Grenade { public Vector3 position, velocity; public float life; public int owner; }
        readonly List<Grenade> grenades=new List<Grenade>();
        public MatchSimulation(GameMode mode,int? defusalSeed=null)
        {
            // Repeatable offline checks, independent host-owned variation in play.
            if(mode==GameMode.Defusal && defusalSeed.HasValue)
            {
                random=new System.Random(unchecked(909+defusalSeed.Value));
                shotRandom=new System.Random(unchecked(7417+defusalSeed.Value));
            }
            State=new MatchState(mode);
            Physics.SyncTransforms();
            if(State.Defuse){hall=new DefusalHall();hall.BuildPaths();}
            else paths=new CampusRoutes(GameObject.Find("Campus collision").GetComponentsInChildren<BoxCollider>());
            int n=State.players.Length;
            Human=new bool[n];Input=new Controls[n];velocity=new Vector3[n];
            think=new float[n];bodies=new CharacterController[n];victim=new int[n];
            steering=new Steering[n];
            root=new GameObject("Match physics");
            foreach(var p in State.players)
            {
                var go=new GameObject("Body "+p.slot){layer=8};
                go.transform.SetParent(root.transform);
                go.transform.position=p.position;
                var body=bodies[p.slot]=go.AddComponent<CharacterController>();
                body.excludeLayers=1<<8;
                body.height=1.83f; body.center=Vector3.up*.915f;body.radius=.34f;
                body.skinWidth=.025f;body.stepOffset=.26f;body.minMoveDistance=0;
                victim[p.slot]=-1;
                think[p.slot]=p.slot*.016f;
                steering[p.slot].idleYaw=p.yaw;
            }
        }
        public void Dispose()
        {
            hall?.Dispose();
            root.SetActive(false);
            if(Application.isPlaying) UnityEngine.Object.Destroy(root); else UnityEngine.Object.DestroyImmediate(root);
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x,0,v.z);
        static bool Clear(Member a,Member b) =>
            !Physics.Linecast(a.position+Vector3.up*(a.EyeHeight-.18f),b.position+Vector3.up*(1.15f-.38f*b.Low),1,QueryTriggerInteraction.Ignore);

        // The host resolves a named point on the current map; clients never supply coordinates.
        public static bool Resolve(MatchState s,Member p,int id,out Vector3 pos)
        {
            pos=s.Spawn(p.slot);
            if(id==1) return true;
            if(s.Sport) return false;
            Vector3 origin=pos;
            if(id==5 || id==6)
            {
                float sign=(id==5?-1:1)*(p.Side==0?1:-1);
                pos+=Vector3.right*sign*11;
            }
            else if(id>=2 && id<=4)
            {
                int j=id-2;
                pos=origin=MatchState.Nodes[j];
                if(s.Assault && s.stage==0 && s.time<0) return false;
                if(s.owner[j]!=p.Side || Mathf.Abs(s.progress[j])<.99f ||
                   s.Assault && j!=(p.Side==0?s.stage-1:s.stage)) return false;
            }
            else if(id>=7 && id<7+s.players.Length)
            {
                var q=s.players[id-7];
                pos=origin=q.position;
                if(q==p || q.Squad!=p.Squad || !q.Up || q.airborne || q.safe>0 || q.sinceHit<4) return false;
            }
            else return false;
            Vector3 center=pos;
            for(int k=0;k<13;k++)
            {
                if(k==0 && id>=7) continue;
                Vector3 point=center;
                if(k>0) point+=Quaternion.Euler(0,p.slot*137+k*60,0)*Vector3.forward*(k<=6?1.7f:3.4f);
                if(!Physics.Raycast(point+Vector3.up*.8f,Vector3.down,out var floor,1.6f,1,QueryTriggerInteraction.Ignore) || floor.normal.y<.8f) continue;
                point=floor.point+Vector3.up*.02f;
                if(Physics.CheckCapsule(point+Vector3.up*.4f,point+Vector3.up*1.48f,.34f,1,QueryTriggerInteraction.Ignore)
                   || !CampusRoutes.Walkable(origin,point)) continue;
                bool free=true;
                foreach(var q in s.players)
                    if(q!=p && q.Up && (q.position-point).sqrMagnitude<(q.Side==p.Side?1.44f:121f)){free=false;break;}
                if(free){pos=point;return true;}
            }
            return false;
        }

        readonly bool[] manual=new bool[12];
        public void BeginDeployment(int slot)
        {
            Human[slot]=true;
            if(State.Defuse){Input[slot]=new Controls{yaw=State.players[slot].yaw};return;}
            if(State.Sport) return;
            manual[slot]=true;
            State.LeaveField(State.players[slot]);
            bodies[slot].enabled=false;
            Input[slot]=default;
        }
        void Respawn(Member p,int id=0)
        {
            Vector3 point=State.Spawn(p.slot);
            if(id!=0 && !Resolve(State,p,id,out point)){p.rejected++;return;}
            State.Deploy(p);
            p.deployment=id;
            p.position=point;
            Vector3 goal=State.Sport?MatchState.Bases[1-p.Side]:MatchState.Nodes[State.Assault?Mathf.Min(State.stage,2):1];
            var facing=Flat(goal-point);
            if(facing.sqrMagnitude>1) p.yaw=Quaternion.LookRotation(facing).eulerAngles.y;
            var b=bodies[p.slot];
            b.enabled=false;b.transform.position=p.position;b.height=1.83f;b.center=Vector3.up*.915f;b.enabled=true;
            velocity[p.slot]=Vector3.zero;
            Input[p.slot]=new Controls{yaw=p.yaw};
            think[p.slot]=0;
            steering[p.slot]=default;
            victim[p.slot]=-1;
        }

        bool Claimed(Member target,int self)
        {
            foreach(var ally in State.players)
                if(ally.slot!=self && ally.Up && ally.Side==target.Side && !Human[ally.slot] &&
                   steering[ally.slot].assistSlot==target.slot+1) return true;
            return false;
        }

        // Re-evaluate public objective states; no enemy positions are used for assignments.
        int Objective(Member p)
        {
            if(State.Assault) return State.stage;
            int order=State.orders[p.Squad];
            if(order>=0) return order;
            int best=1;
            float highest=float.NegativeInfinity;
            for(int i=0;i<3;i++)
            {
                int assigned=0;
                foreach(var mate in State.players)
                {
                    if(mate==p || mate.Side!=p.Side || !mate.Up) continue;
                    if(Human[mate.slot]?MatchState.Inside(mate,i):steering[mate.slot].objective==i+1)
                        assigned++;
                }
                bool owned=State.owner[i]==p.Side;
                bool contested=owned && Mathf.Abs(State.progress[i])<.99f;
                float value=contested ? 4.5f : owned ? .6f : State.owner[i]<0 ? 2.8f : 3.2f;
                int capacity=owned && !contested?1:3;
                value-=.62f*assigned+(assigned>=capacity?2.6f:0);
                value-=Mathf.Min(2.6f,Vector3.Distance(p.position,MatchState.Nodes[i])*.029f);
                if(steering[p.slot].objective==i+1) value+=.83f;
                if(value>highest){highest=value;best=i;}
            }
            return best;
        }

        void Plan(Member p)
        {
            int k=p.slot;
            if(State.Defuse){PlanDefusal(p);return;}
            int goal;
            var ctrl=new Controls{ sprint=true };
            if(State.Sport)
            {
                int side=p.Side;
                if(State.holder[1-side]==k) goal=3+side;
                else
                {
                    // Keep one runner advancing when our flag is out, unless both flags are out.
                    int flag=!State.Home(side) && (k/2!=2 || !State.Home(1-side)) ? side : 1-side;
                    goal=State.Home(flag)?3+flag:5+flag;
                    if(goal>=5) paths.SetTarget(goal,State.flags[flag]);
                }
            }
            else goal=Objective(p);
            ref var nav=ref steering[k];
            nav.objective=goal+1;
            nav.assistSlot=0;
            var prior=Input[k];
            if(prior.x*prior.x+prior.z*prior.z>.25f && Flat(p.position-nav.last).sqrMagnitude<.045f)
                nav.stopped++;
            else nav.stopped=0;
            nav.last=p.position;
            if(nav.stopped>=3){nav.recoverUntil=State.time+.72f;nav.stopped=0;}
            bool recover=State.time<nav.recoverUntil;
            Vector3 dest=paths.Next(p.position,goal,recover);
            Member enemy=null,friend=null;
            float range=State.Sport?4.2f:Mathf.Min(41,MatchState.Limit[p.weapon]);
            float closest=range, aidRange=p.role==1?16:5;
            float bestInterest=float.NegativeInfinity;
            var facing=Quaternion.Euler(0,p.yaw,0)*Vector3.forward;
            foreach(var q in State.players)
            {
                if(q==p || q.staging) continue;
                float d=Vector3.Distance(p.position,q.position);
                if(q.Side!=p.Side)
                {
                    if(!q.Up || q.safe>0 || d>=range) continue;
                    float interest=State.Sport?-d:BotFocus.Interest(p,q,facing,d,nav.focus.Tracks(q));
                    if(interest>bestInterest && Clear(p,q))
                    {enemy=q;closest=d;bestInterest=interest;}
                }
                else if(!State.Sport && d<aidRange && (!q.Up ||
                    q.request>0 && p.kit<=0 && (p.role==1 && q.health<100 || p.role==2 && q.health>=100))
                    && !Claimed(q,k) && Clear(p,q))
                {friend=q;aidRange=d;}
            }
            if(State.Sport)
            {
                if(State.holder[1-p.Side]!=k && !recover)
                {
                    if(goal>=5 && CampusRoutes.Walkable(p.position,State.flags[goal-5])) dest=State.flags[goal-5];
                    if(enemy!=null && CampusRoutes.Walkable(p.position,enemy.position)) dest=enemy.position;
                }
            }
            else
            {
                var node=MatchState.Nodes[goal];
                if(!recover && Vector3.Distance(node,p.position)<8)
                {
                    Vector3 station=node+Quaternion.Euler(0,k*137,0)*Vector3.forward*(2+k%4);
                    if(CampusRoutes.Walkable(p.position,station)) dest=station;
                    else if(MatchState.Inside(p,goal)) dest=p.position;
                }
                if(!recover && friend!=null && (enemy==null || closest>15) &&
                    (aidRange<2.6f || CampusRoutes.Walkable(p.position,friend.position)))
                {
                    nav.assistSlot=friend.slot+1;
                    dest=friend.position;
                    if(aidRange<2.75f)
                    {
                        dest=p.position;
                        if(friend.Up) ctrl.kit=true;else ctrl.aid=true;
                    }
                }
                ctrl.kit|=p.health<68 || p.role==2 && p.reserve<80 || p.role==3 && enemy!=null;
                ctrl.reload=p.rounds<=MatchState.Mag[p.weapon]/4 && enemy==null && !ctrl.aid;
                ctrl.swap=p.rounds==0 && p.reserve==0 && p.mag[p.stowed]+p.pool[p.stowed]>0 && !ctrl.aid;
                ctrl.request=p.reserve==0 && p.request<=0;
                if(enemy!=null && !recover && nav.assistSlot==0 && MatchState.Inside(p,goal))
                {
                    // Vary the holding spot within the capture radius, without chasing out of it.
                    float phase=Mathf.Floor(State.time/1.9f)+k*137;
                    Vector3 step=node+Quaternion.Euler(0,phase*47,0)*Vector3.forward*(2.5f+k%3);
                    if(CampusRoutes.Walkable(p.position,step)) dest=step;
                }
            }
            var walk=Flat(dest-p.position);
            float remaining=walk.magnitude;
            ctrl.sprint=!recover && remaining>3.1f;
            if(nav.assistSlot!=0 && remaining<5.5f) ctrl.sprint=false;
            // Allow for the next decision and actual braking distance. Only sidestep into clear space.
            walk=remaining<.40f ? Vector3.zero : walk.normalized*Mathf.Clamp01((remaining-.23f)/1.48f);
            if(!recover && remaining>1.15f)
            {
                Vector3 avoid=Vector3.zero;
                foreach(var q in State.players)
                {
                    if(q==p || q.Side!=p.Side || !q.Up) continue;
                    Vector3 gap=Flat(p.position-q.position);
                    float d=gap.magnitude;
                    if(d>1.85f || Vector3.Dot(gap,walk)>.55f) continue;
                    Vector3 lateral=Vector3.Cross(Vector3.up,walk.normalized);
                    float side=Vector3.Dot(gap,lateral);
                    float sign=Mathf.Abs(side)>.08f?Mathf.Sign(side):k<q.slot?1:-1;
                    avoid+=(lateral*sign*.7f+gap.normalized*.3f)*(1-d/1.85f);
                }
                if(avoid.sqrMagnitude>.0025f)
                {
                    var adjusted=Vector3.ClampMagnitude(walk+Vector3.ClampMagnitude(avoid,.72f),1);
                    if(CampusRoutes.Walkable(p.position,p.position+adjusted*1.9f)) walk=adjusted;
                }
            }
            // Separate stationary helpers and yield to a teammate ahead at a narrow turn.
            if(!ctrl.aid && !recover)
            {
                foreach(var q in State.players)
                {
                    if(q==p || !q.Up || q.Side!=p.Side) continue;
                    var gap=Flat(p.position-q.position);
                    if(gap.sqrMagnitude>=1.12f) continue;
                    if(gap.sqrMagnitude<.001f) gap=Quaternion.Euler(0,k*137,0)*Vector3.forward;
                    var away=gap.normalized;
                    if(Vector3.Dot(walk,away)<-.6f && (q.speed>1 || q.slot<k)) walk*=.44f;
                    if(walk.sqrMagnitude<.02f && k>q.slot && CampusRoutes.Walkable(p.position,p.position+away*1.15f))
                        walk=away*.58f;
                }
            }
            ctrl.x=walk.x;ctrl.z=walk.z;
            var look=State.Sport && enemy!=null?enemy.position-p.position:walk;
            nav.idleYaw=look.sqrMagnitude>.001f ? Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg:p.yaw;
            if(!State.Sport)
            {
                if(p.lastAttacker>=0 && p.sinceHit<1.1f) nav.idleYaw=p.damageBearing;
                else if(look.sqrMagnitude<.001f && nav.assistSlot==0) nav.idleYaw=p.yaw+11;
            }
            ctrl.yaw=nav.idleYaw;
            ctrl.fire=State.Sport && enemy!=null;
            victim[k]=enemy==null?-1:enemy.slot;
            Input[k]=ctrl;
        }

        void Aim(Member p,float dt,ref Controls c)
        {
            int k=p.slot;
            Member target=victim[k]<0?null:State.players[victim[k]];
            if(target!=null && (!target.Up || target.safe>0 ||
                Vector3.Distance(p.position,target.position)>Mathf.Min(41,MatchState.Limit[p.weapon]) ||
                !Clear(p,target)))
            {
                victim[k]=-1;
                target=null;
            }
            ref var nav=ref steering[k];
            nav.focus.Update(p,target,nav.idleYaw,dt,random,ref c);
        }

        public void Slash(Member p,Vector3 forward)
        {
            if(!p.blade || !p.Up || p.swap>0 || p.toss>0 || p.cooldown>0 || p.slash>0)return;
            p.cooldown=.55f;p.slash=.36f;
            var eye=p.position+Vector3.up*p.EyeHeight;
            Member target=null;
            float nearest=1.85f;
            foreach(var q in State.players)
            {
                if(!q.Up || q.Side==p.Side || q.safe>0)continue;
                var centre=q.position+Vector3.up*(q.Height*.64f);
                var d=centre-eye;
                if(d.magnitude>=nearest || Vector3.Dot(d.normalized,forward)<.72f ||
                    Physics.Linecast(eye,centre,1,QueryTriggerInteraction.Ignore))continue;
                nearest=d.magnitude;target=q;
            }
            if(target!=null)State.Hit(p,target,55);
        }
        void Shoot(Member p,Vector3 forward)
        {
            if(p.cooldown>.00001f || p.reload>0 || p.swap>0 || p.toss>0 || !State.Sport && p.rounds<=0) return;
            bool bot=!Human[p.slot];
            int w=Mathf.Clamp(p.weapon,0,4);
            p.cooldown=State.Sport?.62f:MatchState.Beat[w];
            p.flash=.09f;p.safe=0;p.shots++;
            if(!State.Sport)
            {
                p.rounds--;
                forward=WeaponHandling.Fire(p,shotRandom);
            }
            float range=State.Sport?2.05f:MatchState.Limit[w];
            if(bot && State.Sport)
            {
                int slot=victim[p.slot];
                if(slot<0) return;
                var q=State.players[slot];
                float d=Vector3.Distance(p.position,q.position);
                if(d<=range && Clear(p,q) &&
                    random.NextDouble()<.57f)
                    State.Hit(p,q,100);
                return;
            }
            // Human and AI projectiles share the same direction, body test and geometry.
            var origin=p.position+Vector3.up*p.EyeHeight;
            p.shotEnd=origin+forward*range;
            p.surfaceNormal=Vector3.zero;
            if(!State.Sport && Physics.Raycast(origin,forward,out var surface,range,1,QueryTriggerInteraction.Ignore))
            {
                p.shotEnd=surface.point;
                p.surfaceNormal=surface.normal;
            }
            Member hit=null;
            foreach(var q in State.players)
            {
                if(q.Side==p.Side || !q.Up) continue;
                var delta=q.position-p.position;
                float d=delta.magnitude;
                if(d>=range) continue;
                if(!State.Sport)
                {
                    float t=Vector3.Dot(delta+Vector3.up*(-.65f+.56f*p.Low-.30f*q.Low),forward);
                    if(t<=0) continue;
                    var eye=origin+t*forward;
                    var closest=q.position+Vector3.up*Mathf.Clamp(eye.y-q.position.y,.33f,q.Height-.32f);
                    if(Vector3.Cross(closest-origin,forward).sqrMagnitude>.38f*.38f ||
                        Physics.Linecast(origin,closest,1)) continue;
                }
                else if(!Clear(p,q)) continue;
                hit=q;range=d;
            }
            if(hit!=null)
            {
                p.shotEnd=origin+forward*range;p.surfaceNormal=Vector3.zero;
                State.Hit(p,hit,State.Sport?100:MatchState.Power[w]);
            }
        }
        void Throw(Member p,Vector3 forward)
        {
            if(State.Sport) return;
            if(p.grenades<=0 || p.toss>0 || p.burst>0) return;
            p.grenades--;p.toss=.61f;p.reload=0;p.burst=1.15f;
            grenades.Add(new Grenade{position=p.position+Vector3.up*(p.EyeHeight-.11f),velocity=forward*15.2f+Vector3.up*4.8f,life=1.72f,owner=p.slot});
        }
        void Blast(Grenade g)
        {
            if(State.finished) return;
            Vector3 p=g.position,centre;
            State.blastHistory[State.blasts%State.blastHistory.Length]=p;
            State.blasts++;State.blastPos=p;
            var source=State.players[g.owner];
            foreach(var q in State.players)
            {
                if(q.Side==source.Side || !q.Up) continue;
                centre=q.position+Vector3.up;
                float factor=Mathf.Clamp01(1f-Vector3.Distance(p,centre)/6f);
                if(factor<=0f) continue;
                if(Physics.Linecast(p+Vector3.up*.25f,centre+Vector3.up*.15f,1)) continue;
                State.Hit(source,q,126f*factor,p);
            }
        }
        void Grenades(float dt)
        {
            for(int i=grenades.Count-1;i>=0;i--)
            {
                var g=grenades[i];
                g.life-=dt;
                if(g.life<=0){grenades.RemoveAt(i);Blast(g);continue;}
                g.velocity.y-=16f*dt;
                Vector3 next=g.position+g.velocity*dt;
                if(Physics.Linecast(g.position,next,out RaycastHit hit,1))
                {
                    next=hit.point+hit.normal*.054f;
                    g.velocity=Vector3.Reflect(g.velocity,hit.normal)*.41f;
                    if(g.velocity.magnitude<.65f) g.velocity=Vector3.zero;
                }
                if(g.position.y<(State.Defuse?-10f:-2f)){grenades.RemoveAt(i);continue;}
                g.position=next;grenades[i]=g;
            }
            if(State.nades.Length!=grenades.Count) State.nades=new Vector3[grenades.Count];
            for(int i=0;i<grenades.Count;i++) State.nades[i]=grenades[i].position;
        }
        void Order(Member p,int target)
        {
            if(target<0 || target>2 || State.Assault && target!=State.stage) return;
            State.orders[p.Squad]=target;
            State.expires[p.Squad]=State.time+26;
        }
        void Mark(Member p,Vector3 forward,bool scope)
        {
            bool found=false;
            foreach(var q in State.players)
            {
                Vector3 v=q.position-p.position;
                if(q.Side!=p.Side && q.Up && Vector3.Dot(v.normalized,forward)>(scope?.62f:.96f) && Clear(p,q))
                {q.marked=scope?9:4;found=true;}
            }
            if(found || scope) return;
            int goal=-1;float best=0;
            for(int i=0;i<3;i++)
            {
                float dot=Vector3.Dot((MatchState.Nodes[i]-p.position).normalized,forward);
                if(dot>best){goal=i;best=dot;}
            }
            Order(p,State.Assault?State.stage:goal);
        }
        void Equipment(Member p,Vector3 forward)
        {
            if(p.kit>0) return;
            if(p.role==0)
            {
                if(p.health>=100) return;
                p.health=Mathf.Min(100,p.health+38);p.kit=25;
            }
            else if(p.role==3){Mark(p,forward,true);p.kit=16;}
            else
            {
                p.box=p.position;p.boxType=p.role;p.boxLife=19;p.kit=27;p.supplyTick=0;
            }
        }
        void Supply(Member p,float dt)
        {
            if(p.boxLife<=0) return;
            p.boxLife-=dt;p.supplyTick-=dt;
            if(p.supplyTick>0) return;
            p.supplyTick=1;
            foreach(var q in State.players)
            {
                if(!q.Up || q.Side!=p.Side || (p.box-q.position).sqrMagnitude>25) continue;
                if(p.boxType==1 && q.health<100) q.health=Mathf.Min(100,q.health+14);
                else if(p.boxType==2 && q.reserve<MatchState.Pool[q.weapon]) q.reserve=Math.Min(MatchState.Pool[q.weapon],q.reserve+15);
                else continue;
                q.request=0;
                if(p!=q){p.points+=10;p.supplies++;}
            }
        }
        void Aid(Member p,float dt)
        {
            foreach(var q in State.players)
            {
                if(!Human[p.slot] && steering[p.slot].assistSlot!=q.slot+1) continue;
                if(q.staging || q.Side!=p.Side || q.Up || q.rescuer>=0 || (p.position-q.position).sqrMagnitude>9.92f ||
                   !Clear(p,q)) continue;
                q.rescuer=p.slot;
                q.revive+=dt/(p.role==1?1.65f:3.2f);
                if(q.revive>=1)
                {
                    q.health=p.role==1?86:55;q.down=q.revive=0;q.safe=1;q.lastAttacker=-1;
                    p.points+=100;p.revives++;
                }
                break;
            }
        }

        public void Step(float dt=Tick)
        {
            if(State.finished || State.Defuse && FreezeRound(dt)) return;
            foreach(var p in State.players) p.rescuer=-1;
            foreach(var p in State.players)
            {
                int i=p.slot;
                if(!State.Defuse)Supply(p,dt);
                if(!Human[i] && p.Up && State.time>=0)
                {
                    if((think[i]-=dt)<=0){Plan(p);think[i]=.18f;}
                    if(!State.Sport) Aim(p,dt,ref Input[i]);
                }
                else if(!Human[i] && !p.Up)
                {
                    steering[i]=default;
                    victim[i]=-1;
                    think[i]=0;
                    Input[i]=default;
                }
                var c=Input[i];Input[i].Consume();
                if(State.Defuse)
                {
                    if(!p.Up)continue;
                    c.role=c.order=0;c.request=c.mark=c.kit=false;
                    if(c.aid && State.mission.CanUse(p)>=0)
                        c.fire=c.pressed=c.grenade=c.holdGrenade=c.reload=c.swap=c.knife=false;
                    if(c.drop && !c.aid && State.mission.Exchange(p))c.fire=c.pressed=c.swap=c.knife=c.reload=false;
                    roundInput[i]=c;
                }
                if(c.role>=1 && c.role<=4 && !State.Sport)
                {
                    p.nextRole=c.role-1;
                    if(State.time<0 && p.Up && p.role!=p.nextRole){p.role=p.nextRole;p.Equip();}
                }
                if(p.staging)
                {
                    if(!Human[i]) Respawn(p);
                    else if(c.deploy!=0) Respawn(p,c.deploy);
                    continue;
                }
                if(State.time<0) continue;
                if(!p.Up)
                {
                    p.down-=dt;
                    if(p.down<=0 || !State.Sport && c.jump && p.down<7)
                    {
                        if(Human[i] && manual[i]) BeginDeployment(i);
                        else Respawn(p);
                    }
                    continue;
                }
                p.cooldown-=dt;p.safe-=dt;p.flash-=dt;p.kit-=dt;p.marked-=dt;p.request-=dt;p.sinceHit+=dt;
                p.slash=Mathf.Max(0,p.slash-dt);
                p.swap-=dt;p.toss-=dt;p.burst-=dt;
                if(!State.Defuse && p.sinceHit>5) p.health=Mathf.Min(100,p.health+dt*10);
                // Preserve the selected gun and both magazines while the blade is out.
                bool canDraw=!State.Defuse || State.mission.HasGun(i);
                if(p.blade && !Human[i] && canDraw){p.blade=false;p.swap=.28f;p.slash=0;}
                if(!State.Sport && canDraw && (c.knife || p.blade && c.swap) && p.swap<=0 && p.toss<=0 &&
                    p.slash<=0 && !p.holding && !c.grenade && !c.holdGrenade)
                {
                    p.blade=!p.blade;
                    p.swap=.28f;p.reload=p.burst=0;
                    c.swap=c.reload=c.pressed=c.fire=false;
                    WeaponHandling.Reset(p);
                }
                if(p.reload>0 && (p.reload-=dt)<=0)
                {
                    int amount=Math.Min(MatchState.Mag[p.weapon]-p.rounds,p.reserve);
                    p.reserve-=amount;p.rounds+=amount;
                }
                p.yaw=c.yaw;p.pitch=Mathf.Clamp(c.pitch,-80,80);
                var forward=Quaternion.Euler(p.pitch,p.yaw,0)*Vector3.forward;
                var body=bodies[i];
                // Standing needs a clear ceiling. Keep the capsule base fixed through the blend.
                bool low=c.crouch && !p.airborne;
                if(!low && p.stance>0)
                    low=Physics.CheckCapsule(p.position+Vector3.up*(p.Height-.34f),
                        p.position+Vector3.up*1.49f,.335f,1,QueryTriggerInteraction.Ignore);
                float previous=p.stance;
                p.stance=Mathf.MoveTowards(previous,low?1:0,dt*(low?4.45f:3.8f));
                bool grounded=body.isGrounded;
                if(previous!=p.stance){body.height=p.Height;body.center=Vector3.up*(p.Height*.5f);}
                if(p.stance>0){c.sprint=false;c.jump=false;}
                var dir=Vector3.ClampMagnitude(new Vector3(c.x,0,c.z),1);
                float speed=State.Sport ? (c.sprint ? 8.9f : 5.6f) : WeaponHandling.Advance(p,c,dt);
                speed*=1-.553f*p.Low;
                var motion=Vector3.MoveTowards(Flat(velocity[i]),dir*speed,dt*(grounded?43:15));
                motion.y=grounded?(c.jump?6.35f:-2):Mathf.Max(-28,velocity[i].y-20.5f*dt);
                velocity[i]=motion;
                var before=body.transform.position;
                body.Move(motion*dt);
                p.position=body.transform.position;
                p.travel=Flat(p.position-before)/Mathf.Max(.0001f,dt);
                p.speed=p.travel.magnitude;
                p.airborne=!body.isGrounded && Mathf.Abs(motion.y)>2.2f;
                if(!State.Defuse && (p.position.y< -3 || p.position.x< -65 || p.position.x>52 || p.position.z< -67 || p.position.z>155))
                {Respawn(p);continue;}
                if(!State.Sport)
                {
                    p.holding=c.holdGrenade && p.grenades>0 && p.toss<=0 && p.swap<=0 && p.burst<=0;
                    if(c.grenade)
                    {
                        p.holding=false;
                        if(p.swap<=0) Throw(p,forward);
                        continue;
                    }
                    if(p.holding){p.reload=0;continue;}
                    if(c.order!=0) Order(p,c.order-1);
                    if(c.mark) Mark(p,forward,false);
                    if(c.kit) Equipment(p,forward);
                    if(c.request && (p.health<100 || p.reserve<MatchState.Pool[p.weapon])) p.request=8;
                    if(p.blade)
                    {
                        if((c.pressed || !Human[i] && c.fire) && !c.aid)Slash(p,forward);
                        if(!State.Defuse && c.aid)Aid(p,dt);
                        continue;
                    }
                    if(c.reload || p.rounds<=0 && !(State.Defuse && c.aid && State.mission.CanUse(p)>=0)) p.Reload();
                    if(c.swap && p.stowed!=p.weapon && p.swap<=0 && p.toss<=0 && p.reload<=0)
                    {
                        int hold=p.weapon;p.weapon=p.stowed;p.stowed=hold;p.swap=.34f;
                        WeaponHandling.Reset(p);
                    }
                    if(!State.Defuse && c.aid && !c.fire && !c.pressed && p.reload<=0) Aid(p,dt);
                }
                if(c.pressed || c.fire) Shoot(p,forward);
            }
            foreach(var p in State.players) if(p.rescuer<0) p.revive=0;
            Grenades(dt);
            if(State.Defuse)State.mission.Advance(State,roundInput,dt);
            else State.Step(dt);
        }
    }
}
