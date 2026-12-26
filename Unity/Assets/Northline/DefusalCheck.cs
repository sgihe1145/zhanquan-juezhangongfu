using System.Collections;
using System.IO;
using UnityEngine;

namespace Northline
{
    public sealed partial class MatchSession
    {
        // Only entered with -northline-defusal, in an isolated local match.
        internal IEnumerator DefusalCheck()
        {
            var s=sim.State;
            var r=s.mission;
            string prefix=Path.GetFullPath(Path.Combine(Application.dataPath,"..","defuse-"));
            for(int i=0;i<5;i++)yield return null;
            if(GameObject.Find("旧城校区"))throw new System.Exception("district overlaps courtyard ramps");
            ScreenCapture.CaptureScreenshot(prefix+"shop.png");
            yield return null;yield return null;
            Purchase(4);
            for(int i=0;i<20 && r.armor[0]==0;i++)yield return null;
            if(r.armor[0]!=50)throw new System.Exception("defusal player purchase");
            r.left=.01f;
            for(int i=0;i<20 && r.phase==DefusalRound.Phase.Buy;i++)yield return null;
            if(r.phase!=DefusalRound.Phase.Live)throw new System.Exception("defusal startup");
            ScreenCapture.CaptureScreenshot(prefix+"spawn.png");
            yield return null;yield return null;
            // Record repeatable first-person views with the regular HUD. Keep bots
            // outside the views and cancel their inputs during camera verification.
            for(int i=1;i<s.players.Length;i++)
            {
                sim.Human[i]=true;
                sim.Input[i]=default;
            }
            var views=new[]{
                ("A",10f,0f,-6f,12f,9f), ("B",-7f,-6f,-6f,12f,9f),
                ("yard",10f,0f,-21f,-23f,1f), ("ruin",8.7f,0f,-19f,156f,-12f),
                ("ramp",-12f,0f,-24f,0f,17f), ("breach",-3f,0f,-5f,0f,-3f)
            };
            var body=GameObject.Find("Body 0").GetComponent<CharacterController>();
            foreach(var shot in views)
            {
                var pos=DefusalHall.At(shot.Item2,shot.Item3+.08f,shot.Item4);
                body.enabled=false;body.transform.position=pos;body.enabled=true;
                s.players[0].position=pos;
                yaw=shot.Item5;pitch=shot.Item6;
                Physics.SyncTransforms();
                for(int i=0;i<5;i++)yield return null;
                ScreenCapture.CaptureScreenshot(prefix+shot.Item1+".png");
                yield return null;yield return null;
            }
            for(int i=0;i<12;i++)yield return null;
            enabled=false;
            Exit();
            if(!GameObject.Find("旧城校区"))throw new System.Exception("district not restored on exit");
            UnityEngine.Debug.Log("NLDEF PLAYER OK");
            Application.Quit();
        }
    }
}
