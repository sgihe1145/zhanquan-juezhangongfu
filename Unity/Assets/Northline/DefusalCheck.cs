using System.Collections;
using System.IO;
using UnityEngine;

namespace Northline
{
    public sealed partial class MatchSession
    {
        bool checkingBindings;
        // Only entered with -northline-defusal, in an isolated local match.
        internal IEnumerator DefusalCheck()
        {
            var s=sim.State;
            var r=s.mission;
            MobilePad.VerifyLayouts();
            string prefix=Path.GetFullPath(Path.Combine(Application.dataPath,"..","defuse-"));
            for(int i=0;i<5;i++)yield return null;
            var district=GameObject.Find("旧城校区").GetComponent<DefusalSurface>();
            if(!district.Active || !district.transform.Find("Six lane oval") ||
                !district.transform.Find("Cupola wing") || !drawing.UsesStudent)
                throw new System.Exception("missing original sports court, district or uniform");
            for(int i=0;i<district.floors.Length;i++)
                if(district.floors[i].sharedMesh!=district.cut[i])throw new System.Exception("uncut surface");
            var music=GameObject.Find("Second courtyard | shelter").GetComponent<AudioSource>();
            if(!music || !music.loop || !music.clip || music.clip.length<45 || music.volume<=0)
                throw new System.Exception("Defusal score setup");
            UnityEngine.Debug.Log("NLDEF district, Student and score active");
            ScreenCapture.CaptureScreenshot(prefix+"shop.png");
            yield return null;yield return null;
            Purchase(4);
            for(int i=0;i<20 && r.armor[0]==0;i++)yield return null;
            if(r.armor[0]!=50)throw new System.Exception("defusal player purchase");
            // Demonstrate both directions of a trade with an isolated test budget.
            r.money[0]=5000;
            Purchase(1);
            for(int i=0;i<20 && r.primary[0]!=0;i++)yield return null;
            if(r.primary[0]!=0 || r.money[0]!=2350 || r.Cost(s.players[0],0)!=-1400)
                throw new System.Exception("Shop quote");
            ScreenCapture.CaptureScreenshot(prefix+"exchange.png");
            yield return null;yield return null;
            r.money[0]=150;r.primary[0]=-1;s.players[0].weapon=3;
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
            var friend=GameObject.Find("Body 2").GetComponent<CharacterController>();
            friend.enabled=false;
            friend.transform.position=s.players[2].position=r.Home(2);
            friend.enabled=true;
            s.players[2].yaw=0;
            var views=new[]{
                ("A",10f,0f,-6f,12f,9f), ("B",-7f,-6f,-6f,12f,9f),
                ("yard",13f,0f,-21f,-31f,-5f), ("ruin",-21.7f,0f,-7.4f,-43f,-13f),
                ("oval",-18.9f,0f,-23.7f,17f,-7f),("east",23f,0f,24f,180f,20f),
                ("switch",19.1f,-6f,-5.9f,30f,-4f), ("team",1.5f,0f,-23.4f,-150f,11f),
                ("sleeve",-2.1f,0f,-25.1f,111f,12f),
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
            var me=s.players[0];
            me.blade=true;me.swap=0;
            s.players[2].blade=true;
            yaw=-150;pitch=11;
            body.enabled=false;body.transform.position=me.position=DefusalHall.At(1.5f,.08f,-23.4f);body.enabled=true;
            for(int i=0;i<7;i++)yield return null;
            ScreenCapture.CaptureScreenshot(prefix+"knife.png");
            yield return null;yield return null;
            me.blade=false;me.airborne=false;me.swap=0;
            if(!r.Exchange(me))throw new System.Exception("Drop for display test");
            pitch=47;
            body.enabled=false;body.transform.position=me.position=me.position+new Vector3(.77f,.05f,1.32f);body.enabled=true;
            for(int i=0;i<7;i++)yield return null;
            ScreenCapture.CaptureScreenshot(prefix+"pickup.png");
            for(int i=0;i<12;i++)yield return null;
            Bindings.Reset();
            Bindings.selected=System.Array.IndexOf(Bindings.Keys,"T");
            Bindings.Assign("Mouse2");
            if(Bindings.Name("T")!="Mouse2" || Bindings.Name("Mouse2")!="T")
                throw new System.Exception("Duplicate binding swap");
            Bindings.selected=System.Array.IndexOf(Bindings.Keys,"J");
            Bindings.Assign("RightShift");
            if(Bindings.BothShift || KeyHint("J")!="右Shift")throw new System.Exception("Secondary sprint conflict");
            Bindings.selected=0;
            Bindings.Assign("Digit3");
            if(Bindings.Name("W")!="W")throw new System.Exception("Reserved buy key");
            string original=PlayerPrefs.HasKey(Bindings.Pref)?PlayerPrefs.GetString(Bindings.Pref):null;
            try
            {
                Bindings.Close(true);
                Bindings.Reset();
                Bindings.Close(false);
                if(Bindings.Name("J")!="RightShift" || Bindings.Name("T")!="Mouse2" || KeyHint("Mouse2")!="T")
                    throw new System.Exception("Saved keyboard and mouse controls did not reload");
            }
            finally
            {
                if(original==null)PlayerPrefs.DeleteKey(Bindings.Pref);else PlayerPrefs.SetString(Bindings.Pref,original);
                PlayerPrefs.Save();
                Bindings.Close(false);
            }
            checkingBindings=true;
            yield return null;yield return null;
            ScreenCapture.CaptureScreenshot(prefix+"keyboard.png");
            for(int i=0;i<8;i++)yield return null;
            checkingBindings=false;
            enabled=false;
            Exit();
            if(district.Active || district.transform.position!=Vector3.zero)
                throw new System.Exception("district not restored on exit");
            for(int i=0;i<district.floors.Length;i++)
                if(district.floors[i].sharedMesh!=district.original[i])throw new System.Exception("floor not restored");
            UnityEngine.Debug.Log("NLDEF PLAYER OK");
            Application.Quit();
        }
    }
}
