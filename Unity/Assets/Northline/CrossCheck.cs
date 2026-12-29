using System;
using System.Collections;
using UnityEngine;

namespace Northline
{
    public sealed partial class CampusTour
    {
        bool CheckLinkArgs(string[] args)
        {
            bool host=Array.IndexOf(args,"-northline-hostcheck")>=0;
            bool roundLink=Array.IndexOf(args,"-northline-roundlink")>=0;
            bool client=Array.IndexOf(args,"-northline-joincheck")>=0;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
            using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var intent=activity.Call<AndroidJavaObject>("getIntent"))
            {
                string check=intent.Call<string>("getStringExtra","northlineTest");
                if(check=="chronicle"){StartCoroutine(StoryPlayerCheck("nlbench_"));return true;}
                if(check=="roundhud")
                {
                    StartMatch(GameMode.Defusal);
                    match.StartCoroutine(match.HandsetRoundCheck());
                    return true;
                }
                if(check=="hud")
                {
                    StartMatch(GameMode.Conquest);
                    match.StartCoroutine(match.HandsetCheck());
                    return true;
                }
                roundLink=check=="roundlink";
                client=check=="loopback" || roundLink;
            }
            }
            catch(AndroidJavaException){client=false;}
#endif
            if(!host && !client)return false;
            StartCoroutine(Probe(host,roundLink));
            return true;
        }
        // The two actual players exchange ordinary game commands. Wait for each
        // authoritative snapshot before issuing another edge-triggered action.
        sealed class LoadoutProbe
        {
            internal enum Step { Armor, Shot, Carry, Refund, Upgrade, Rifle, Draw, Stow, Drop, Pickup, Done }
            internal Step stage;
            bool sawDrop;
            public bool Tick(MatchRoom link,bool host)
            {
                var s=link.State;
                var r=s.mission;
                var p=s.players[1];
                bool buy=r.phase==DefusalRound.Phase.Buy, live=r.phase==DefusalRound.Phase.Live;
                int mag=MatchState.Mag[4]-1, reserve=MatchState.Pool[4];
                bool loose=Array.Exists(r.loose,item=>item.id==5 && item.mag==mag && item.reserve==reserve);
                bool recovered=!loose && !p.blade && p.weapon==4 && r.primary[1]==4 &&
                    p.rounds==mag && p.reserve==reserve && r.money[1]==500 && r.armor[1]==50;
                if(host)
                {
                    // Keep the two test players stationary. The remote player must
                    // still be handed to a bot by MatchRoom after disconnection.
                    for(int i=2;i<s.players.Length;i++)link.Simulation.Human[i]=true;
                    r.left=Mathf.Max(2,r.left);
                    if(r.number==1 && (buy && r.armor[1]==50 && r.money[1]==150 ||
                        live && p.shots>0 || r.phase==DefusalRound.Phase.Result) ||
                        r.number==2 && buy && r.primary[1]==4 && r.money[1]==500)r.left=.001f;
                    sawDrop|=loose;
                    link.Simulation.Step();
                    return sawDrop && recovered && p.swap<=0;
                }
                var input=new Controls{yaw=73};
                switch(stage)
                {
                    case Step.Armor:
                        if(!buy || r.number!=1)return false;
                        input.buy=5;break;
                    case Step.Shot:
                        if(!live || r.armor[1]!=50 || r.money[1]!=150)return false;
                        input.pressed=true;break;
                    case Step.Carry:
                        if(!buy || r.number!=2 || s.score[1]!=1 || r.armor[1]!=50 || r.money[1]!=3400 || p.shots!=1)return false;
                        input.buy=2;break;
                    case Step.Refund:
                        if(!buy || r.primary[1]!=0 || r.money[1]!=750)return false;
                        input.buy=1;break;
                    case Step.Upgrade:
                        if(!buy || r.primary[1]!=1 || r.money[1]!=2150)return false;
                        input.buy=3;break;
                    case Step.Rifle:
                        if(!live || p.weapon!=4 || r.money[1]!=500)return false;
                        input.pressed=true;break;
                    case Step.Draw:
                        if(p.shots!=2 || p.rounds!=mag)return false;
                        input.knife=true;break;
                    case Step.Stow:
                        if(!p.blade || p.swap>0)return false;
                        input.swap=true;break;
                    case Step.Drop:
                        if(!recovered || p.swap>0 || p.airborne)return false;
                        input.drop=true;break;
                    case Step.Pickup:
                        if(!loose || r.primary[1]!=-1 || p.weapon!=3 || p.swap>0 || p.airborne)return false;
                        input.drop=true;break;
                    default:return recovered && p.swap<=0;
                }
                link.Submit(input);
                Debug.Log("NLLINK input "+stage+" wallet="+r.money[1]+" weapon="+p.weapon+" ammo="+p.rounds);
                stage++;
                return false;
            }
        }
        IEnumerator Probe(bool host,bool defusal)
        {
            Application.runInBackground=true;
            Application.targetFrameRate=60;
            float start=Time.realtimeSinceStartup;
            bool ready=false,started=false,echo=false;
            var loadout=new LoadoutProbe();
            // Restrict the test listener to loopback. Android uses the emulator's adb reverse.
            using(var link=host?MatchRoom.Host(defusal?GameMode.Defusal:GameMode.Conquest,0,0,true):MatchRoom.Join("127.0.0.1",2))
            {
                Debug.Log("NLLINK "+(host?"LISTEN":"JOIN"));
                while(Time.realtimeSinceStartup-start<115)
                {
                    link.Pump(.034f);
                    if(!host && !ready && link.Slot>=0){link.ToggleReady();ready=true;}
                    if(host && link.CanStart){link.Begin();link.State.time=2;started=true;}
                    if(link.State!=null)
                    {
                        if(defusal)
                        {
                            if(!echo)echo=loadout.Tick(link,host);
                            if(!host && echo)
                            {
                                Debug.Log("NLLINK GUEST OK defusal purchase, payout, carry, refund, upgrade, knife, drop and pickup with ammo");
                                yield return new WaitForSecondsRealtime(.55f);break;
                            }
                            if(host && echo && link.Seats.Count==1 && !link.Simulation.Human[1])
                            {
                                Debug.Log("NLLINK HOST OK defusal bot takeover");break;
                            }
                            yield return null;continue;
                        }
                        var p=link.State.players[link.Slot];
                        if(p.staging)link.Submit(new Controls{role=host?1:3,deploy=1});
                        else link.Submit(new Controls{yaw=host?31:73,crouch=!host});
                        if(host)link.Simulation.Step();
                        var a=link.State.players[0];var b=link.State.players[1];
                        if(!a.staging && !b.staging && b.role==2 && b.Low>.9f &&
                            Mathf.Abs(a.yaw-31)<.1f && Mathf.Abs(b.yaw-73)<.1f)echo=true;
                        if(!host && echo)
                        {
                            Debug.Log("NLLINK GUEST OK "+Application.platform+" deploy/role/stance/yaw");
                            yield return new WaitForSecondsRealtime(.55f);
                            break;
                        }
                        if(host && started && echo && link.Seats.Count==1 && !link.Simulation.Human[1])
                        {
                            Debug.Log("NLLINK HOST OK bot takeover");
                            break;
                        }
                    }
                    yield return null;
                }
                if(!echo || host && link.Seats.Count!=1)
                {Debug.LogError("NLLINK failed at "+loadout.stage);Application.Quit(2);yield break;}
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            Debug.Log("NLMOBILE HOME");
#else
            Application.Quit(0);
#endif
        }
    }
}
