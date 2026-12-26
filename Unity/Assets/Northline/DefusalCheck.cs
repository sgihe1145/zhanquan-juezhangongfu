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
            for(int site=0;site<2;site++)
            {
                var body=GameObject.Find("Body 0").GetComponent<CharacterController>();
                var pos=DefusalRound.Point(site)+new Vector3(-1,.08f,-6);
                body.enabled=false;body.transform.position=pos;body.enabled=true;
                s.players[0].position=pos;
                yaw=12;pitch=9;
                Physics.SyncTransforms();
                for(int i=0;i<5;i++)yield return null;
                ScreenCapture.CaptureScreenshot(prefix+(site==0?"A":"B")+".png");
                yield return null;yield return null;
            }
            for(int i=0;i<12;i++)yield return null;
            UnityEngine.Debug.Log("NLDEF PLAYER OK");
            Application.Quit();
        }
    }
}
