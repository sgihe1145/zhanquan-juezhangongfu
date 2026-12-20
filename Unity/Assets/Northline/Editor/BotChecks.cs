using System.IO;
using System.Reflection;
using UnityEngine;

namespace Northline.Import
{
    // Isolate a duel above the loaded scene. Both controllers are pinned for repeatable distances.
    public static class BotChecks
    {
        static void Require(bool ok, string label)
        {
            if(!ok) throw new InvalidDataException("Bot check: "+label);
        }

        static void Place(CharacterController body, Member actor, Vector3 at)
        {
            body.enabled=false;
            actor.position=body.transform.position=at;
            body.enabled=true;
        }

        static void Handling()
        {
            using(var sim=new MatchSimulation(GameMode.Conquest))
            {
                sim.State.time=1;
                foreach(var member in sim.State.players) sim.Human[member.slot]=true;
                var p=sim.State.players[0];
                var stand=WeaponHandling.Cone(p);
                p.speed=7.5f;
                var running=WeaponHandling.Cone(p);
                p.airborne=true;
                Require(WeaponHandling.Cone(p)>running && running>stand,"movement cone");
                p.speed=0;p.airborne=false;
                sim.Input[0]=new Controls{aim=true,sprint=true};
                for(int i=0;i<15;i++) sim.Step();
                Require(p.focus>.99f && WeaponHandling.Cone(p)<stand,"ADS settled");
                sim.Input[0]=new Controls{aim=true,fire=true};
                sim.Step();
                float first=p.kickUp;
                for(int i=0;i<12;i++) sim.Step();
                Require(first>0 && p.kickUp>first && p.bloom>0 && p.shots>=2,"burst climbs");
                float peak=p.kickUp;
                sim.Input[0]=default;
                for(int i=0;i<120;i++) sim.Step();
                Require(p.kickUp<.01f && p.bloom==0 && p.focus==0,"settles after release");
                sim.Input[0]=new Controls{pressed=true};sim.Step();
                sim.Input[0]=new Controls{swap=true};sim.Step();
                Require(p.weapon==3 && p.kickUp==0 && p.bloom==0,"swap resets handling");
                Debug.Log($"Northline handling OK hip={stand:F2} run={running:F2} first={first:F2} burst={peak:F2}");
            }
        }

        public static void Verify()
        {
            Handling();
            using(var sim=new MatchSimulation(GameMode.Conquest))
            {
                var state=sim.State;
                state.time=0;
                foreach(var actor in state.players)
                {
                    sim.Human[actor.slot]=actor.slot!=0;
                    actor.staging=actor.slot>1;
                    actor.safe=0;
                }
                var bot=state.players[0];
                var other=state.players[1];
                var field=typeof(MatchSimulation).GetField("bodies",BindingFlags.Instance|BindingFlags.NonPublic);
                var bodies=(CharacterController[])field.GetValue(sim);
                var start=Vector3.up*80;
                bot.yaw=0;
                var wall=new GameObject("Bot visibility check");
                try
                {
                    wall.transform.position=start+Vector3.forward*10;
                    wall.AddComponent<BoxCollider>().size=new Vector3(12,10,1);
                    wall.SetActive(false);
                    Physics.SyncTransforms();
                    int atCover=0, uncovered=0;
                    for(int frame=0;frame<1800;frame++)
                    {
                        if(frame==180 || frame==240)
                        {
                            wall.SetActive(frame==180);
                            Physics.SyncTransforms();
                            if(frame==180) atCover=bot.shots;
                            else uncovered=bot.shots;
                        }
                        // A target directly behind the bot should not be acquired on spawn.
                        Place(bodies[0],bot,start);
                        Place(bodies[1],other,start+Vector3.forward*(frame<10?-20:20));
                        other.health=100;
                        bot.rounds=MatchState.Mag[bot.weapon];
                        float yaw=bot.yaw;
                        sim.Step();
                        Require(Mathf.Abs(Mathf.DeltaAngle(yaw,bot.yaw))<2.6f,"snap turn");
                        if(frame<27) Require(bot.shots==0,"initial reaction");
                        if(frame>=180 && frame<240) Require(bot.shots==atCover,"blocked sight");
                        if(frame>=240 && frame<257) Require(bot.shots==uncovered,"reacquisition");
                    }
                    Require(atCover>0 && bot.shots>atCover,"never engaged");
                    Require(bot.hits>0 && bot.hits<bot.shots*.7f,"unexpected accuracy");
                    Debug.Log("Northline bot check OK hits="+bot.hits+"/"+bot.shots);
                }
                finally
                {
                    Object.DestroyImmediate(wall);
                    Physics.SyncTransforms();
                }
            }
        }
    }
}
