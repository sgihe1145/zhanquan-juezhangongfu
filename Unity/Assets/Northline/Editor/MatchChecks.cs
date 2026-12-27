using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;

namespace Northline.Import
{
    public static class MatchChecks
    {
        static void Require(bool value,string label)
        {
            if(!value) throw new InvalidDataException("Northline match: "+label);
        }
        static void Defusal()
        {
            var c=new Controls[6];
            using var sim=new MatchSimulation(GameMode.Defusal);
            var s=sim.State;
            var r=s.mission;
            var a=s.players[0];var d=s.players[1];
            foreach(var p in s.players)
            {
                sim.BeginDeployment(p.slot);
                for(int j=0;j<2;j++)Require(sim.hall.Distance(p.slot,p.position,DefusalRound.Point(j))>0,"hall route "+j);
            }
            foreach(int cx in DefusalHall.Shafts)
                foreach(int sign in new[]{-1,1})
                {
                    int distance=sim.hall.Distance(0,DefusalHall.At(cx,0,24*sign),DefusalHall.At(cx,-6,6*sign));
                    Require(distance>0 && distance<25,"continuous ramp "+cx+" / "+sign);
                }
            // Move a player-sized capsule through the opening. Check both solid
            // jambs separately so a misplaced or missing wall also fails the test.
            var gap=DefusalHall.At(-3,0,-1.3f);
            Require(!Physics.CapsuleCast(gap+Vector3.up*.47f,gap+Vector3.up*1.43f,.41f,
                Vector3.forward,2.6f,1,QueryTriggerInteraction.Ignore),"open courtyard passage");
            foreach(float x in new[]{-5.4f,-.6f})
                Require(Physics.Raycast(DefusalHall.At(x,1,-1.3f),Vector3.forward,2.6f,1,QueryTriggerInteraction.Ignore),
                    "broken wall collider");
            var buyer=s.players[4];
            int k=buyer.slot;
            r.money[k]=3000;
            Require(r.Buy(buyer,0) && r.money[k]==1750 && !r.Buy(buyer,0),"one primary");
            Require(r.Buy(buyer,1) && r.money[k]==350 && buyer.weapon==0,"upgrade difference");
            Require(!r.Buy(buyer,3) && r.money[k]==350 && buyer.weapon==0,"no partial charge");
            Require(r.Buy(buyer,0) && r.money[k]==1750 && buyer.weapon==1,"downgrade difference");
            Require(r.Buy(buyer,1),"upgrade before cap test");
            r.money[k]=DefusalRound.Cap-50;
            Require(r.Cost(buyer,0)==-50 && r.Buy(buyer,0) && r.money[k]==DefusalRound.Cap,"capped refund matches quote");
            var trader=s.players[3];
            r.money[3]=4000;
            Require(r.Buy(trader,2),"prepare occupied primary slot");
            Require(r.left==8,"eight-second shop");
            Require(!r.Buy(a,1) && !r.Buy(a,5) && r.Buy(a,4) && !r.Buy(a,4) && r.money[0]==150,"purchase policy");
            Require(r.Buy(d,5),"defuse kit");
            r.Advance(s,c,DefusalRound.BuySeconds);
            buyer.rounds=7;buyer.reserve=29;
            Require(!r.Buy(buyer,1) && r.Exchange(buyer) && buyer.weapon==3 && r.primary[k]==-1,"drop primary");
            var receiver=s.players[5];
            Require(r.Nearby(receiver)<0,"no distant pickup");
            var home=receiver.position;
            receiver.position=buyer.position;
            Require(r.Exchange(receiver) && receiver.weapon==1 && receiver.rounds==7 && receiver.reserve==29,"pickup magazines");
            Require(r.Nearby(receiver)<0 && !r.Exchange(receiver),"atomic pickup and switch lockout");
            receiver.position=home;
            // Exchange from the sidearm and keep the original sidearm's exact ammo.
            receiver.swap=0;
            Require(r.Exchange(receiver),"offer primary");
            var saved=trader.position;
            trader.rounds=9;trader.reserve=14;trader.stowed=trader.weapon;trader.weapon=3;trader.rounds=4;
            trader.position=receiver.position;
            int offer=r.Nearby(trader);
            Require(offer>=0 && r.ReplacesGun(3,offer) && r.Exchange(trader) && trader.weapon==1 &&
                trader.rounds==7 && trader.reserve==29 && trader.stowed==3 && trader.mag[3]==4 &&
                r.loose[offer].id==5 && r.loose[offer].mag==9 && r.loose[offer].reserve==14,"same-slot exchange");
            trader.position=saved;
            receiver.swap=0;
            Require(r.Exchange(receiver) && receiver.weapon==4 && receiver.rounds==9 &&
                r.loose.All(item=>item.id==0),"second primary moves exactly once");
            buyer.swap=0;
            Require(r.Exchange(buyer) && buyer.blade && !r.HasGun(k),"drop last firearm");
            buyer.swap=0;
            Require(r.Exchange(buyer) && buyer.weapon==3 && !buyer.blade && r.HasGun(k),"recover sidearm");
            buyer.swap=0;
            Require(r.Exchange(buyer),"leave a loose item");
            a.blade=true;
            Require(WeaponHandling.Advance(a,new Controls{sprint=true},.016f)>8.6f,"knife mobility");
            var old=a.position;var enemyHome=d.position;
            a.position=DefusalHall.At(-3,0,-.63f);d.position=DefusalHall.At(-3,0,.63f);
            int rounds=a.rounds;
            sim.Slash(a,Vector3.forward);sim.Slash(a,Vector3.forward);
            Require(d.health==45 && d.hitBy==MatchState.Knife && a.rounds==rounds,"melee hit and cooldown");
            a.cooldown=a.slash=0;
            a.position=DefusalHall.At(-5.4f,0,-.84f);d.position=DefusalHall.At(-5.4f,0,.84f);
            sim.Slash(a,Vector3.forward);
            Require(d.health==45,"opaque wall blocks melee");
            a.position=old;d.position=enemyHome;d.health=100;
            a.blade=false;a.cooldown=a.slash=0;
            s.Hit(d,a,50);Require(a.health==66 && r.armor[0]==34,"armor");
            a.position=DefusalRound.Point(1);
            c[0].aid=true;r.Advance(s,c,2);
            Require(r.worker==0 && r.progress>.6f,"plant");
            c[0].aid=false;r.Advance(s,c,.1f);
            Require(r.progress==0,"release resets");
            s.Hit(d,a,200);r.Advance(s,c,.1f);
            Require(r.carrier<0 && a.deaths==1,"drop");
            var b=s.players[2];b.position=a.position;
            r.Advance(s,c,.1f);Require(r.carrier==2,"pickup");
            c[2].aid=true;r.Advance(s,c,3);
            Require(r.site==1 && r.phase==DefusalRound.Phase.Armed,"armed");
            d.position=b.position; c[1].aid=true;
            s.Hit(d,b,200);s.Hit(d,s.players[4],200);
            r.Advance(s,c,3);Require(r.worker==1 && r.progress>.7f,"armed after elimination");
            r.Advance(s,c,1);Require(s.score[1]==1 && r.lastWinner==1,"defused");
            r.Advance(s,c,4);Require(r.number==2 && r.tools[1] && a.Up && a.deaths==1 && r.armor[0]==0,"new round");
            Require(r.loose.All(item=>item.id==0) && r.hasPistol.All(value=>value),"clear loose and issue sidearms");
            c=new Controls[6];
            r.Advance(s,c,DefusalRound.BuySeconds);
            b.position=DefusalRound.Point(0);c[2].aid=true;
            r.Advance(s,c,3);r.Advance(s,c,40);
            Require(s.score[0]==1 && s.blasts==1,"timer");
            for(int i=3;i<=12;i++)
            {
                r.Advance(s,c,4);
                if(i==7)Require(r.attack==1 && r.money[1]==800 && !r.tools[1],"half time");
                r.Advance(s,c,DefusalRound.BuySeconds);
                if(i==7)foreach(var p in s.players)if(p.Side==0)s.Hit(d,p,200);
                r.Advance(s,c,100);
            }
            Require(s.finished && s.winner<0 && s.score[0]==6,"draw after 12");
            Debug.Log("NLDEF rules OK");
        }
        static void Rules()
        {
            var s=new MatchState(GameMode.Conquest){time=0};
            s.players[0].position=s.players[1].position=MatchState.Nodes[0];
            s.Step(1);Require(s.progress[0]==0,"balance");
            s.players[1].position=s.Spawn(1);
            s.Step(8);Require(s.owner[0]==0 && s.score[1]==152,"tickets");
            s.players[0].position=s.Spawn(0);s.players[1].position=MatchState.Nodes[0];
            s.Step(8);Require(s.owner[0]==-1,"neutral");
            s=new MatchState(GameMode.Breakthrough){time=0};
            for(int j=0;j<2;j++)
            {
                s.players[0].position=MatchState.Nodes[j];s.Step(25);
                Require(s.stage==j+1 && s.score[0]==50+12*(j+1),"reinforcement");
                s.Step(9);Require(s.progress[j+1]==-1,"locked");
            }
            s.players[0].position=MatchState.Nodes[2];s.time=s.Duration;s.Step(1);
            Require(s.overtime && !s.finished,"overtime");
            s.players[0].position=Vector3.zero;s.Step(.02f);Require(s.finished && s.winner==1,"defence");
            s=new MatchState(GameMode.Flags){time=0};
            var runner=s.players[0];runner.position=MatchState.Bases[1];s.Step(.1f);
            runner.position=Vector3.zero;s.Hit(s.players[1],runner,100);
            Require(s.dropped[1]>0 && !s.Home(1),"drop");
            s.Step(12);Require(s.Home(1),"return");
            for(int i=0;i<3;i++)
            {
                s.Deploy(runner);
                runner.position=MatchState.Bases[1];s.Step(.1f);
                runner.position=MatchState.Bases[0];s.Step(.1f);
            }
            Require(s.finished && s.winner==0,"flag score");
            using(var sim=new MatchSimulation(GameMode.Conquest))
            {
                var m=sim.State;m.time=1;
                foreach(var p in m.players) sim.Human[p.slot]=true;
                m.players[0].safe=0;
                m.Hit(m.players[1],m.players[0],100);
                sim.Input[2].aid=true;
                for(int i=0;i<105;i++) sim.Step();
                Require(m.players[0].Up && m.players[0].health==86 && m.score[0]==155,"rescue");
                Require(m.eventCount==1 && m.events[0].outcome==MatchState.Outcome.Down &&
                    m.players[0].lastAttacker==-1,"rescue cancels elimination");
                m.players[0].safe=0;
                m.Hit(m.players[1],m.players[0],100);sim.Input[2].aid=false;
                for(int i=0;i<545;i++) sim.Step();
                Require(m.players[0].Up && m.score[0]==154,"redeploy");
                Require(m.eventCount==3 && m.events[2].outcome==MatchState.Outcome.Eliminated &&
                    m.events[2].attacker==1 && m.events[2].victim==0,"confirmed on redeploy");
            }
            Debug.Log("Northline match rules OK");
        }
        static void Weapons()
        {
            using var sim=new MatchSimulation(GameMode.Conquest);
            var m=sim.State;m.time=1f;
            foreach(var p in m.players){sim.Human[p.slot]=true;p.safe=0;}
            var rifle=m.players[0];var smg=m.players[2];var scout=m.players[6];
            Require(rifle.weapon==0 && rifle.stowed==3 && rifle.rounds==30 && rifle.reserve==90 && rifle.grenades==2,"rifle loadout");
            Require(smg.weapon==1 && smg.rounds==30 && smg.reserve==120,"smg loadout");
            Require(scout.weapon==2 && scout.rounds==10 && scout.reserve==30,"scout loadout");
            sim.Input[0]=new Controls{pressed=true};
            sim.Input[0].Append(default);
            sim.Step();
            Require(smg.shots==0 && rifle.shots==1 && rifle.rounds==29 && !sim.Input[0].pressed,"queued click fires once");
            for(int i=0;i<18;i++) sim.Step();
            Require(rifle.shots==1 && rifle.rounds==29,"release stops firing");
            sim.Input[0]=new Controls{swap=true};sim.Step();
            Require(rifle.weapon==3 && rifle.stowed==0 && rifle.rounds==20 && rifle.reserve==120,"swap sidearm");
            for(int i=0;i<22;i++) sim.Step();
            sim.Input[0]=new Controls{swap=true};sim.Step();
            Require(rifle.weapon==0 && rifle.stowed==3 && rifle.rounds==29,"swap rifle");
            for(int i=0;i<23;i++) sim.Step();
            sim.Input[0]=new Controls{holdGrenade=true,fire=true,swap=true};
            for(int i=0;i<360;i++) sim.Step();
            Require(rifle.holding && rifle.shots==1 && rifle.grenades==2 && m.blasts==0 && m.nades.Length==0,"hold for six seconds");
            sim.Input[0]=new Controls{yaw=0,pitch=85,grenade=true};sim.Step();
            Require(rifle.grenades==1 && m.nades.Length==1,"throw grenade");
            for(int i=0;i<80;i++) sim.Step();
            Require(m.nades.Length==1 && m.blasts==0,"grenade landed");
            Vector3 rest=m.nades[0];
            var field=typeof(MatchSimulation).GetField("bodies",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            var bodies=(CharacterController[])field.GetValue(sim);
            var enemy=m.players[1];
            var body=bodies[enemy.slot];body.enabled=false;body.transform.position=rest+Vector3.up*.05f;body.enabled=true;
            enemy.safe=0;
            sim.Step();
            int guard=0;
            Vector3 lastPosition=rest;
            while(m.blasts==0 && guard++<130)
            {
                lastPosition=m.nades[0];
                sim.Step();
            }
            Require(m.blasts==1 && !enemy.Up,"grenade blast "+enemy.health+" at "+m.blastPos+" enemy "+enemy.position);
            Require(m.blastHistory[0]==m.blastPos && m.blastPos==lastPosition,"blast event position");
            Require(enemy.hitBy==MatchState.Explosion && m.events[0].cause==MatchState.Explosion,"blast attribution");
            Debug.Log("Northline match weapons OK rifle="+rifle.weapon+" grenades="+rifle.grenades+" victim="+enemy.health);
        }
        static void Deployment()
        {
            using var sim=new MatchSimulation(GameMode.Conquest);
            var s=sim.State;
            var p=s.players[0];
            foreach(var q in s.players) sim.Human[q.slot]=true;
            sim.BeginDeployment(0);
            Require(!p.Up && p.staging,"initial deployment");
            sim.Input[0]=new Controls{role=4,deploy=3};sim.Step();
            Require(p.rejected==1 && p.staging,"neutral point blocked");
            Require(MatchSimulation.Resolve(s,p,5,out var flank) || MatchSimulation.Resolve(s,p,6,out flank),"flank spawn");
            int id=MatchSimulation.Resolve(s,p,5,out flank)?5:6;
            MatchSimulation.Resolve(s,p,id,out flank);
            sim.Input[0]=new Controls{deploy=id,role=3};sim.Step();
            Require(p.Up && p.weapon==4 && p.rounds==40 && p.position==flank,"support flank");
            for(int r=1;r<=4;r++)
            {
                sim.Input[0]=new Controls{role=r};sim.Step();
                Require(p.weapon==MatchState.RoleWeapon[r-1] && p.rounds==MatchState.Mag[p.weapon],"warmup role "+r);
            }
            s.time=1;p.safe=0;
            s.Hit(s.players[1],p,100);
            for(int i=0;i<560;i++) sim.Step();
            Require(p.staging && p.deaths==1 && s.score[0]==154 && s.eventCount==2,"one ticket during staging");
            s.owner[1]=0;s.progress[1]=1;
            sim.Input[0]=new Controls{role=4,deploy=3};sim.Step();
            Require(p.Up && p.weapon==2 && p.deaths==1 && s.score[0]==154 && (p.position-MatchState.Nodes[1]).magnitude<4,"spawn on B");
            sim.BeginDeployment(0);
            Require(MatchSimulation.Resolve(s,p,9,out var mate) && (mate-s.players[2].position).magnitude<4,"squad spawn");
            s.players[2].sinceHit=0;
            Require(!MatchSimulation.Resolve(s,p,9,out _),"squad under fire");
            Debug.Log("Northline match deployment OK");
        }
        static void CheckInvites()
        {
            using var host=MatchRoom.Remote(GameMode.Conquest,0,1,null,true);
            using var guest=MatchRoom.Remote(GameMode.Conquest,0,2,host.Code,true);
            host.Punch(guest.Code);
            bool confirmed=false;
            var time=System.Diagnostics.Stopwatch.StartNew();
            while(time.ElapsedMilliseconds<8000)
            {
                host.Pump(.025f);guest.Pump(.025f);
                if(guest.Slot>=0 && !confirmed){guest.ToggleReady();confirmed=true;}
                if(host.CanStart){host.Begin();host.State.time=1;}
                if(host.State!=null)
                {
                    if(guest.State!=null)
                        guest.Submit(guest.State.players[guest.Slot].staging?
                            new Controls{role=3,deploy=1}:new Controls{crouch=true,yaw=67});
                    host.Simulation.Step();
                    if(guest.State!=null)
                    {
                        var p=guest.State.players[guest.Slot];
                        if(!p.staging && p.Low>.95f && p.role==2 && Mathf.Abs(p.yaw-67)<.1f)
                        {Debug.Log("NLLINK KCP invite OK");return;}
                    }
                }
                System.Threading.Thread.Sleep(3);
            }
            throw new InvalidDataException("Invite failed, slot="+guest.Slot);
        }
        static void Network(int side,GameMode mode)
        {
            using var host=MatchRoom.Host(mode,side,1,true);
            var guests=new MatchRoom[4];
            void Pump(int n)
            {
                for(int tick=0;tick<n;tick++)
                {
                    host.Pump(.02f);
                    foreach(var client in guests) client?.Pump(.02f);
                    host.Simulation?.Step();
                    System.Threading.Thread.Sleep(1);
                }
            }
            try
            {
                for(int i=0;i<4;i++) guests[i]=MatchRoom.Join("127.0.0.1",i);
                Pump(45);
                Require(!host.CanStart && host.Seats.Count==5,"lobby");
                foreach(var g in guests) g.ToggleReady();
                Pump(30);
                Require(host.CanStart && guests.Select(g=>g.Slot).Distinct().Count()==4,"ready");
                host.Begin();Pump(20);
                Require(guests.All(g=>g.State!=null && g.State.mode==mode && g.State.players.Length==host.State.players.Length),"sync");
                var slot=guests[0].Slot;
                if(mode==GameMode.Defusal)
                {
                    guests[0].Submit(new Controls{buy=5});
                    Pump(24);
                    Require(guests[1].State.mission.armor[slot]==50 && host.State.mission.money[slot]==150,"network purchase");
                    host.State.mission.left=.01f;
                    Pump(20);
                    Require(guests[2].State.mission.phase==DefusalRound.Phase.Live,"network round start");
                    guests[0].Submit(new Controls{pressed=true,yaw=70});
                    Pump(22);
                    Require(guests[1].State.players[slot].shots==1,"network shot");
                    guests[0].Submit(new Controls{knife=true});Pump(26);
                    Require(guests[1].State.players[slot].blade,"network draw blade");
                    guests[0].Submit(new Controls{knife=true});Pump(26);
                    Require(!guests[1].State.players[slot].blade,"network return gun");
                    guests[0].Submit(new Controls{drop=true});Pump(26);
                    Require(guests[2].State.mission.loose.Any(item=>item.id==4) && host.State.players[slot].blade,"network dropped pistol");
                    guests[0].Submit(new Controls{drop=true});Pump(26);
                    Require(guests[2].State.mission.hasPistol[slot] && !host.State.players[slot].blade,"network recovered pistol");
                    host.State.mission.left=.01f;Pump(18);
                    Require(guests[2].State.score[1]==1 && guests[0].State.mission.lastWinner==1,"network result");
                    host.State.mission.left=.01f;Pump(18);
                    Require(guests[2].State.mission.number==2 && guests[0].State.mission.armor[slot]==50,"network carry");
                    Debug.Log("NLDEF loopback OK");return;
                }
                if(mode!=GameMode.Flags)
                {
                    Require(guests.All(g=>g.State.players[g.Slot].staging),"remote deployment");
                    host.Submit(new Controls{role=2,deploy=1});
                    foreach(var g in guests) g.Submit(new Controls{role=3,deploy=1});
                    Pump(18);
                    Require(guests.All(g=>g.State.players[g.Slot].weapon==4 && g.State.players[g.Slot].Up),"remote HK416");
                }
                host.State.time=1;
                guests[0].Submit(new Controls{x=1,yaw=50,pressed=true,aim=true,crouch=true});
                Pump(32);
                Require(host.State.players[slot].yaw==50 && guests[1].State.players[slot].yaw==50,"remote input");
                Require(host.State.players[slot].shots==1 && guests[1].State.players[slot].shots==1,"remote single click");
                Require(host.State.players[slot].Low>.95f && guests[1].State.players[slot].Low>.95f,"remote crouch");
                if(mode!=GameMode.Flags)
                {
                    var replica=guests[1].State.players[slot];
                    Require(replica.kickUp>0 && replica.focus>.99f,"remote handling snapshot");
                    guests[0].Submit(new Controls{holdGrenade=true});Pump(15);
                    Require(guests[1].State.players[slot].holding,"remote hold");
                    guests[0].Submit(new Controls{grenade=true});Pump(15);
                    Require(!guests[1].State.players[slot].holding && guests[1].State.nades.Length==1,"remote throw");
                }
                guests[0].Submit(new Controls{yaw=50});
                Pump(24);
                Require(guests[1].State.players[slot].Low<.01f,"remote standing");
                int other=slot^1;
                var victim=host.State.players[other];
                victim.safe=0;
                int count=host.State.eventCount;
                host.State.Hit(host.State.players[slot],victim,100);
                Pump(8);
                Require(guests[1].State.eventCount>count &&
                    guests[1].State.events[count%host.State.events.Length].attacker==slot &&
                    !guests[0].State.players[other].Up,"remote feedback");
                guests[0].Dispose();guests[0]=null;Pump(15);
                Require(!host.Simulation.Human[slot] && host.Seats.Count==4,"bot fill");
                host.State.Finish(1);Pump(15);
                Require(guests[2].State.finished && guests[2].State.winner==1,"results");
                host.Lobby();Pump(30);
                Require(guests[1].State==null && !host.CanStart && !guests[1].Ready,"return");
                Debug.Log("Northline match TCP loopback OK host="+side+" mode="+mode);
            }
            finally {foreach(var client in guests) client?.Dispose();}
        }
        // Student uses Soldier clips by path. A successful glTF import alone won't catch a frozen pose.
        static void StudentRig()
        {
            var prefab=Resources.Load<GameObject>("Student");
            Require(prefab!=null,"Student prefab");
            var instance=UnityEngine.Object.Instantiate(prefab);
            try
            {
                if(!instance.GetComponent<Animator>())instance.AddComponent<Animator>().enabled=false;
                // Keep glTFast SceneObjectCreation.Always on this animation-free skin.
                // Otherwise the importer collapses Character and breaks the shared clip paths.
                Require(instance.transform.Find("Character/mixamorig:Hips")!=null,"Student animation root");
                var skins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Require(skins.Length>=2 && skins.All(r=>r.sharedMesh && r.bones.Length>0 &&
                    r.bones.All(t=>t!=null)),"Student head and uniform skins");
                var joints=instance.GetComponentsInChildren<Transform>(true);
                Transform Bone(string name) => joints.Single(t=>t.name=="mixamorig:"+name);
                foreach(var side in new[]{"Left","Right"})
                    foreach(var joint in new[]{"Arm","ForeArm","Hand","Foot"})
                        Require(Bone(side+joint)!=null,side+joint);
                var foot=Bone("LeftFoot");
                var source=Resources.LoadAll<AnimationClip>("Soldier");
                foreach(var name in new[]{"Idle","Walk","Run"})
                {
                    var clip=source.Single(c=>c.name==name);
                    clip.SampleAnimation(instance,0);
                    var start=foot.position;
                    Require(Vector3.Distance(Bone("Head").position,start)>.85f &&
                            Vector3.Distance(Bone("Head").position,start)<2.1f,"Student rig scale");
                    clip.SampleAnimation(instance,clip.length*.37f);
                    if(name!="Idle") Require(Vector3.Distance(foot.position,start)>.02f,"Student "+name);
                }
                Debug.Log("Northline Student rig OK: skin, scale, arms, Idle, Walk, Run");
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        // Sample the real imported clips. Reject bent poses that only scale the character,
        // keep the head high, or send either foot through the floor during a stride.
        static void TestCrouch(string avatar,string source,string idle,string prefix,string left,string right)
        {
            var obj=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(avatar));
            try
            {
                var tr=obj.transform;
                if(avatar=="Student")tr.rotation=Quaternion.Euler(0,180,0);
                var clip=Resources.LoadAll<AnimationClip>(source).Single(c=>c.name==idle);
                var pose=new GroundedPose(obj,clip);
                Require(pose.Ready,avatar+" leg chains");
                var joints=obj.GetComponentsInChildren<Transform>(true);
                Transform Bone(string name)=>joints.Single(t=>t.name==prefix+name);
                var head=Bone("Head");var feet=new[]{Bone(left),Bone(right)};
                float standing=head.position.y;
                for(int step=0;step<64;step++)
                {
                    tr.position=Vector3.forward*(step*.025f);
                    clip.SampleAnimation(obj,0);
                    pose.Apply(tr,Quaternion.identity,1,1f/60);
                    Require(standing-head.position.y>.27f,avatar+" low head");
                    foreach(var foot in feet)
                        Require(foot.position.y>.015f && foot.position.y<.265f,avatar+" foot height "+foot.position.y);
                }
                clip.SampleAnimation(obj,0);
                pose.Apply(tr,Quaternion.identity,0,1f/60);
                Require(Mathf.Abs(head.position.y-standing)<.01f,avatar+" stand up");
                Debug.Log("Northline crouch OK "+avatar+" idle and 64 stride samples");
            }
            finally {UnityEngine.Object.DestroyImmediate(obj);}
        }
        public static void Verify()
        {
            if(!File.Exists(CampusBuilder.ScenePath)) CampusBuilder.Generate();
            EditorSceneManager.OpenScene(CampusBuilder.ScenePath);
            UnityEngine.Object.FindFirstObjectByType<CampusTour>().GetComponent<CharacterController>().enabled=false;
            Physics.SyncTransforms();
            CampusBudget.Verify();
            StudentRig();
            TestCrouch("Student","Soldier","Idle","mixamorig:","LeftFoot","RightFoot");
            TestCrouch("StoryLiu","StoryLiu","Rest","","FootL","FootR");
            StoryChecks.Verify();
            ShieldChecks.Verify();
            Debug.Log("Northline story OK: 2 chapters, 11 sections, manual and automatic reading, retries and assist");
            foreach (GameMode mode in new[]{GameMode.Flags,GameMode.Conquest,GameMode.Breakthrough})
            {
                var match=new MatchState(mode);
                foreach(var member in match.players)
                {
                    var a=member.position;
                    Require(member.Side==0 ? Mathf.Abs(a.x)<30 && Mathf.Abs(a.z)<23 :
                        Mathf.Abs(a.x+22.3f)<20 && Mathf.Abs(a.z-109)<32,mode+" spawn outside home court");
                    Require(!Physics.CheckCapsule(a+Vector3.up*.4f,a+Vector3.up*1.48f,.34f,1,QueryTriggerInteraction.Ignore),"blocked spawn");
                    foreach(var other in match.players)
                        if(member.Side!=other.Side)Require(Vector3.Distance(a,other.position)>95,"home separation");
                    for(int stage=0;stage<3;stage++)
                    {
                        match.stage=stage;
                        Require(match.Spawn(member.slot)==a,"home moved with sector");
                    }
                }
            }
            Debug.Log("NLHOME all three modes separate fields and clear capsules");
            Rules();
            Weapons();
            BotChecks.Verify();
            Deployment();
            Defusal();
            foreach(int seed in new[]{0,1,2,3})
            using(var trial=new MatchSimulation(GameMode.Defusal,seed))
            {
                var match=trial.State;
                var round=match.mission;
                for(int tick=0;tick<120000 && !match.finished;tick++)
                {
                    if(round.phase==DefusalRound.Phase.Buy || round.phase==DefusalRound.Phase.Result)
                        round.left=.01f;
                    var before=round.phase;
                    trial.Step();
                    if(before!=round.phase && round.phase==DefusalRound.Phase.Result)
                        Debug.Log($"NLDEF bot seed={seed} round={round.number} site={round.site} result={round.reason} score={match.score[0]}:{match.score[1]}");
                }
                Require(match.finished && match.players.Sum(p=>p.shots)>0,"defusal full match");
                Debug.Log($"NLDEF bots OK seed={seed} score={match.score[0]}:{match.score[1]} captures={match.players.Sum(p=>p.captures)}");
            }
            Network(0,GameMode.Defusal);
            Network(0,GameMode.Conquest);
            Network(1,GameMode.Breakthrough);
            Network(0,GameMode.Flags);
            CheckInvites();
            var routes=new CampusRoutes(GameObject.Find("Campus collision").GetComponentsInChildren<BoxCollider>());
            foreach(GameMode mode in new[]{GameMode.Flags,GameMode.Conquest,GameMode.Breakthrough})
            using(var sim=new MatchSimulation(mode))
            {
                var s=sim.State;
                foreach(var p in s.players) for(int j=0;j<5;j++)
                    Require(routes.Reachable(p.position,j),mode+" route "+p.slot+" to "+j);
                for(int t=0;t<60*550 && !s.finished;t++)
                {
                    sim.Step();
                    if(t==60*58 || t==60*180 || t==60*300)
                        Debug.Log($"Northline track {mode} {t/60} {s.stage} {s.holder[0]}/{s.holder[1]} "+string.Join(" ",s.players.Select(p=>p.position.ToString("F0"))));
                }
                Debug.Log($"Northline result {mode} t={s.time:F1} {s.score[0]}:{s.score[1]} winner={s.winner} tags={s.players.Sum(p=>p.tags)} caps={s.players.Sum(p=>p.captures)} revives={s.players.Sum(p=>p.revives)}");
                Require(s.finished && s.players.Sum(p=>p.tags)>0,mode+" finish");
            }
        }
    }
}
