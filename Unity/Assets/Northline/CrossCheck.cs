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
            bool client=Array.IndexOf(args,"-northline-joincheck")>=0;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
            using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var intent=activity.Call<AndroidJavaObject>("getIntent"))
            {
                string check=intent.Call<string>("getStringExtra","northlineTest");
                if(check=="hud")
                {
                    StartMatch(GameMode.Conquest);
                    match.StartCoroutine(match.HandsetCheck());
                    return true;
                }
                client=check=="loopback";
            }
            }
            catch(AndroidJavaException){client=false;}
#endif
            if(!host && !client)return false;
            StartCoroutine(Probe(host));
            return true;
        }
        IEnumerator Probe(bool host)
        {
            Application.runInBackground=true;
            Application.targetFrameRate=60;
            float start=Time.realtimeSinceStartup;
            bool ready=false,started=false,echo=false;
            // Restrict the test listener to loopback. Android uses the emulator's adb reverse.
            using(var link=host?MatchRoom.Host(GameMode.Conquest,0,0,true):MatchRoom.Join("127.0.0.1",2))
            {
                Debug.Log("NLLINK "+(host?"LISTEN":"JOIN"));
                while(Time.realtimeSinceStartup-start<115)
                {
                    link.Pump(.034f);
                    if(!host && !ready && link.Slot>=0){link.ToggleReady();ready=true;}
                    if(host && link.CanStart){link.Begin();link.State.time=2;started=true;}
                    if(link.State!=null)
                    {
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
                {Debug.LogError("NLLINK failed");Application.Quit(2);yield break;}
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            Debug.Log("NLMOBILE HOME");
#else
            Application.Quit(0);
#endif
        }
    }
}
