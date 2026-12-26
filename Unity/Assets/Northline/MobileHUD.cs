using UnityEngine;
using static Northline.FieldUI;

namespace Northline
{
    public sealed partial class MatchSession
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // Dedicated offline test launch. Does not touch network rooms, saved games or normal matches.
        internal System.Collections.IEnumerator HandsetRoundCheck()
        {
            var r=sim.State.mission;
            foreach(var member in sim.State.players)sim.Human[member.slot]=true;
            r.left=90;
            yield return new WaitForEndOfFrame();
            Debug.Log("NLHUD shop");
            while(r.armor[local]==0)yield return null;
            if(r.money[local]!=150 || !drawing.UsesStudent)throw new System.Exception("Defusal buy or model");
            r.left=.001f;
            while(r.phase==DefusalRound.Phase.Buy)yield return null;
            var me=sim.State.players[local];
            var body=GameObject.Find("Body "+local).GetComponent<CharacterController>();
            body.enabled=false;
            body.transform.position=me.position=DefusalRound.Point(0)+new Vector3(0,.05f,-2);
            body.enabled=true;
            Physics.SyncTransforms();
            while(r.CanUse(me)<0)yield return null;
            yield return new WaitForEndOfFrame();
            Debug.Log("NLHUD test knife");
            while(!me.blade || me.swap>0)yield return null;
            Debug.Log("NLHUD blade ready");
            while(me.blade || me.swap>0)yield return null;
            Debug.Log("NLHUD draw pistol");
            while(r.hasPistol[local] || me.swap>0)yield return null;
            if(!me.blade || r.Nearby(me)<0)throw new System.Exception("Drop pistol");
            Debug.Log("NLHUD dropped");
            while(!r.hasPistol[local] || me.swap>0)yield return null;
            if(me.blade || me.rounds!=MatchState.Mag[3])throw new System.Exception("Recover pistol");
            Debug.Log("NLHUD device");
            while(r.worker!=local)yield return null;
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,"round.png"),shot.EncodeToPNG());
            Destroy(shot);
            Debug.Log("NLHUD round OK");
        }
        internal System.Collections.IEnumerator HandsetCheck()
        {
            if(online || sim==null)yield break;
            var s=sim.State;
            var me=s.players[local];
            foreach(var player in s.players)sim.Human[player.slot]=true;
            yield return new WaitForEndOfFrame();
            Debug.Log("NLHUD deploy");
            while(me.staging || onMap || dive>0)yield return null;
            s.time=2;
            yaw=0;pitch=0;
            var enemy=s.players[1];
            var body=GameObject.Find("Body 1").GetComponent<CharacterController>();
            body.enabled=false;
            body.transform.position=enemy.position=me.position+new Vector3(2,0,13);
            body.enabled=true;
            sim.Input[1].yaw=180;
            me.safe=enemy.safe=0;
            for(int i=0;i<8;i++)yield return null;
            yield return new WaitForEndOfFrame();
            Debug.Log("NLHUD ready");
            while(!aim)yield return null;
            Debug.Log("NLHUD aim");
            while(aim)yield return null;
            for(int i=0;i<6;i++)yield return null;
            s.Hit(enemy,me,26);
            s.Hit(me,enemy,36);
            yield return null;
            yield return new WaitForEndOfFrame();
            if(drawing.HitTime<=0 || drawing.DamageTime<=0 || me.health!=74 || enemy.health!=64)
                throw new System.Exception("Handset feedback");
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,"combat.png"),shot.EncodeToPNG());
            Destroy(shot);
            Debug.Log("NLHUD feedback OK");
        }
#endif
        static readonly Color Hostile=new Color(1,.19f,.12f);
        static readonly Color Friendly=new Color(.25f,.8f,1);
        static Texture2D radar;
        readonly Rect[] pins=new Rect[3];
        readonly int[] pinMetres={-1,-1,-1};
        readonly string[] pinText=new string[3];
        const float ArcDiameter=226f;
        // Include padding for diagonal bearings. Keep labels fixed as damage cues fade.
        const float DangerRadius=ArcDiameter*.56f;

        // The radar shares its orientation with the deployment camera: +Z right, +X down.
        static Vector2 RadarPoint(Vector3 v)=>new Vector2(18+(68+v.z)*1.1f,18+(71+v.x)*1.1f);
        static Color OwnerTint(int side)=>side<0?Color.white:side==0?Ice:Ember;
        void Radar(MatchState s,Member me)
        {
            if(!radar)radar=Resources.Load<Texture2D>("CourtRadar");
            GUI.DrawTexture(new Rect(18,18,253,141),radar);
            foreach(var p in s.players)
            {
                if(p==me || p.staging || p.Side!=me.Side)continue;
                var v=RadarPoint(p.position);
                RectAt(v.x-3,v.y-3,6,6,p.Up?Friendly:Medic);
            }
            for(int i=0;i<(s.Sport?2:3);i++)
            {
                var v=RadarPoint(s.Sport?s.flags[i]:MatchState.Nodes[i]);
                bool locked=s.Assault && i!=s.stage;
                Color tone=locked?Pale:OwnerTint(s.Sport?i:s.owner[i]);
                Diamond(v.x,v.y,locked?15:21,Navy);
                if(!locked)Diamond(v.x,v.y,18,tone);
                Text(v.x-15,v.y-11,16,locked?Pale:Navy,s.Sport?"旗":Letters[i],30,Middle);
            }
            var a=RadarPoint(me.position);
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw-90,a);
            MobilePad.Icon(11,a.x,a.y,26,Ink); // draw a bordered directional pointer
            MobilePad.Icon(11,a.x,a.y,22,Medic);
            GUI.matrix=saved;
        }

        void HandsetOverlay(MatchState s,Member me,float w,float h,bool scoped)
        {
            float cx=w*.5f;
            Header(s,w);
            Radar(s,me);
            if(me.Up)
            {
                Objectives(s,me,w,h,scoped);
                Identify(s,me,w,h,scoped);
                Vitals(s,me,w,h);
            }
            if(qualityToast>0 || s.time<s.messageUntil || s.time<0)
            {
                string info=qualityToast>0?qualityText:s.time<0?
                    (s.Sport?"把对方的旗带回基地":s.Assault?(me.Side==0?"依次夺取 A、B、C":"守住当前区域"):"占领更多据点，消耗对方兵力"):s.message;
                if(!string.IsNullOrEmpty(info))
                {
                    RectAt(cx-175,110,350,32,Shadow);
                    Text(cx-175,112,19,Gold,info,350,Middle);
                }
            }
            TouchCombat(s,me,w,h);
        }

        void TouchCombat(MatchState s,Member me,float w,float h)
        {
            float cx=w*.5f,cy=h*.5f;
            CombatHUD(s,me,w,h);
            // Draw after the scope and damage overlay so that simultaneous hits remain legible.
            if(drawing.DamageTime>0 && me.lastAttacker>=0 && !s.Sport)
            {
                float opacity=Mathf.Clamp01(drawing.DamageTime*1.65f);
                var red=new Color(.92f,.035f,.018f,opacity*.46f);
                Gradient(new Rect(0,0,w*.17f,h),red);
                Gradient(new Rect(w*.83f,0,w*.17f,h),red,true);
                var old=GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.DeltaAngle(yaw,me.damageBearing),new Vector2(cx,cy));
                MobilePad.Icon(15,cx,cy,ArcDiameter,new Color(1,.08f,.04f,opacity));
                GUI.matrix=old;
                if(me.Up)
                {
                    RectAt(cx-48,cy+53,96,32,new Color(.26f,.012f,.012f,.76f*opacity));
                    Text(cx-48,cy+52,22,new Color(1,.78f,.72f,opacity),$"-{me.lastDamage:F0} HP",96,Middle);
                }
            }
            if(drawing.HitTime>0 || drawing.DownTime>0)
            {
                bool down=drawing.DownTime>0;
                float t=down?drawing.DownTime:drawing.HitTime;
                float size=(down?76:63)+Mathf.Clamp01((t-(down?.41f:.25f))*8)*13;
                var color=down?Gold:Color.white;color.a=Mathf.Clamp01(t*7);
                MobilePad.Icon(down?14:13,cx,cy+2,size+3,new Color(0,0,0,color.a*.9f));
                MobilePad.Icon(down?14:13,cx,cy,size,color);
            }
        }

        void Vitals(MatchState s,Member me,float w,float h)
        {
            float y=h-86;
            var hp=me.health<=35?Warning:Medic;
            RectAt(24,y,252,64,Shadow);
            RectAt(38,y+20,19,5,hp);RectAt(45,y+13,5,19,hp);
            Text(67,y+1,30,Color.white,Mathf.CeilToInt(me.health).ToString());
            Text(125,y+7,19,OwnerTint(me.Side),s.Defuse?"护甲  "+s.mission.armor[local]:s.Sport?Actor(local):Actor(local)+"  "+MatchState.Roles[me.role],136,End);
            Bar(38,y+46,222,7,me.health*.01f,hp);
            if(s.Sport)return;
            float x=w/2-162; y=h-93;
            bool empty=me.rounds<=MatchState.Mag[me.weapon]*.22f;
            RectAt(x,y,324,74,Shadow);
            RectAt(x,y,4,74,empty?Warning:Gold);
            if(me.blade)
            {
                bool emptySlot=s.Defuse && !s.mission.HasGun(local);
                Text(x+17,y+20,20,Gold,emptySlot?"短刀      /      尚无枪械":"短刀      /      点此切回枪械");
                return;
            }
            Text(x+17,y+3,19,Color.white,MatchState.Weapons[me.weapon],112);
            Text(x+17,y+35,15,Pale,me.holding?"松手投掷":me.reload>0?"换弹中":me.swap>0?"切换中":
                me.weapon==me.stowed?"仅一把枪":"点此切枪",110);
            Text(x+119,y+7,38,empty?Warning:Color.white,me.rounds.ToString(),64,End);
            Text(x+188,y+24,20,Pale,"/ "+me.reserve,75);
            MobilePad.Icon(10,x+285,y+36,43,Gold);
            if(me.reload>0)Bar(x+5,y+70,319,4,1-me.reload/MatchState.Load[me.weapon],Gold);
        }

        void Objectives(MatchState s,Member me,float w,float h,bool scoped)
        {
            int used=0,inside=-1;
            if(!s.Sport)
                for(int j=0;j<3;j++)
                    if((!s.Assault || j==s.stage) && MatchState.Inside(me,j)){inside=j;break;}
            for(int i=0;i<(s.Sport?1:3);i++)
            {
                if(s.Assault && i!=s.stage)continue;
                int other=1-me.Side;
                bool carrying=s.Sport && s.holder[other]==local;
                Vector3 pos=s.Sport?(carrying?MatchState.Bases[me.Side]:s.flags[other]):MatchState.Nodes[i];
                string symbol=s.Sport?(carrying?"家":"旗"):Letters[i];
                Color tone=s.Sport?Gold:OwnerTint(s.owner[i]);
                if(i==inside)
                {
                    int allies=0,enemies=0;
                    foreach(var p in s.players)if(MatchState.Inside(p,i))
                    {if(p.Side==me.Side)allies++;else enemies++;}
                    float value=s.progress[i]*(me.Side==0?1:-1);
                    string action=s.time<0?"准备":s.Assault && s.time<s.unlock?$"等待开放 {Mathf.CeilToInt(s.unlock-s.time)}s":
                        enemies>0?"争夺中":value>=.999f?"已控制":value<0?"清除中":"占领中";
                    float left=w/2-133;
                    RectAt(left,150,266,45,Shadow);
                    Text(left+8,154,20,tone,symbol+"  "+MatchState.Labels[i],119);
                    Text(left+126,154,19,Color.white,action+(enemies>0?$" {allies} : {enemies}":""),130,End);
                    Bar(left+7,186,252,5,Mathf.Abs(value),s.progress[i]>0?Ice:Ember);
                    continue;
                }
                if(scoped)continue;
                var v=view.WorldToViewportPoint(pos+Vector3.up*3.5f);
                if(v.z<=0 || v.x<0 || v.x>1 || v.y<0 || v.y>1)continue;
                float x=Mathf.Clamp(v.x*w,39,w-39),y=(1-v.y)*h;
                if(y>h*.66f)continue;
                // Lift the label, never move the actual projected anchor or cover the reticle.
                float dx=Mathf.Abs(x-w*.5f);
                bool central=dx<DangerRadius+34;
                float limit=h*.5f-(central?DangerRadius:44);
                float top=Mathf.Clamp(y-83,151,limit-59);
                if(x<311)top=Mathf.Max(top,174);
                for(int j=0;j<used;j++)
                    if(Mathf.Abs(x-pins[j].x)<68 && Mathf.Abs(top-pins[j].y)<59)
                    {top=pins[j].y-59;j=-1;}
                if(top<111 || x<311 && top<165 || top<147 && dx<210 ||
                   inside>=0 && dx<168 && top<201 ||
                   MobilePad.Expanded && x>w-425 && top<226)continue;
                pins[used++]=new Rect(x,top,0,0);
                float finish=Mathf.Min(y,limit);
                if(finish>top+51)RectAt(x-1,top+51,2,finish-top-51,new Color(1,1,1,.52f));
                Diamond(x,top+15,26,Shadow);
                Diamond(x,top+15,22,tone);
                Text(x-18,top+2,19,Navy,symbol,36,Middle);
                RectAt(x-30,top+33,60,22,Shadow);
                int distance=Mathf.RoundToInt(Vector3.Distance(pos,me.position));
                if(pinMetres[i]!=distance){pinMetres[i]=distance;pinText[i]=distance+"m";}
                Text(x-30,top+32,16,Color.white,pinText[i],60,Middle);
            }
        }

        void Identify(MatchState s,Member me,float w,float h,bool scoped)
        {
            var origin=view.transform.position;
            foreach(var p in s.players)
            {
                bool foe=p.Side!=me.Side;
                if(p.slot==local || p.staging || (!p.Up && (foe || s.Sport || s.Defuse)))continue;
                var basePos=drawing.RenderedPosition(p);
                var head=basePos+Vector3.up*(p.Up?p.EyeHeight:.5f);
                var v=view.WorldToViewportPoint(head);
                if(v.z<.45f || v.z>(scoped?112:p.marked>0?95:65) || v.x<0 || v.x>1 || v.y<0 || v.y>1)continue;
                float x=v.x*w,y=h*(1-v.y)-Mathf.Clamp(110/v.z,20,57);
                if(y<40 || x<21 || x>w-21 || (x<273 && y<162) || (Mathf.Abs(x-w*.5f)<220 && y<105))continue;
                if(scoped && (new Vector2(x-w/2,y-h/2)).sqrMagnitude>h*h*.18f)continue;
                if(Physics.Linecast(origin,head,1,QueryTriggerInteraction.Ignore) &&
                   Physics.Linecast(origin,Vector3.Lerp(basePos,head,.67f),1,QueryTriggerInteraction.Ignore))continue;
                if(!p.Up){MobilePad.Icon(7,x,y,28,Medic);continue;}
                if(!foe){Diamond(x,y,13,Shadow);Diamond(x,y,9,Friendly);continue;}
                if(Mathf.Abs(x-w*.5f)<35 && Mathf.Abs(y-h*.5f)<33)y=h*.5f-39;
                MobilePad.Icon(11,x,y+2,31,Ink);
                MobilePad.Icon(11,x,y,28,Hostile);
                if(!s.Sport && (p.marked>0 || v.z<30 || scoped))
                {
                    RectAt(x-21,y-16,42,6,Ink);
                    RectAt(x-20,y-15,40*Mathf.Clamp01(p.health*.01f),4,Hostile);
                }
            }
        }
    }
}
