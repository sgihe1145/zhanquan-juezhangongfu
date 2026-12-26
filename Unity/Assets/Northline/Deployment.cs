using UnityEngine;
using static Northline.FieldUI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Northline
{
    public sealed partial class MatchSession
    {
        bool onMap,grenadeKey,deploymentTest;
        float dive,noticeUntil;
        string deployNotice;
        int selectedPoint=1,selectedRole,seenReject,proof;
        Vector3 mapEye;
        Quaternion mapRotation;
        static readonly int[] Locations={1,5,6,2,3,4};
        static readonly string[] Supply={"突击步枪","冲锋枪","支援步枪","狙击步枪"};

        void SetCursor()
        {
            bool free=MobilePad.Active || bench || paused || onMap || shop || roundOver;
            Cursor.lockState=free?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=free;
        }
        void SyncDeployment(MatchState s)
        {
            var p=s.players[local];
            if(s.Defuse){SyncRound(s);return;}
            if(onMap==p.staging && frames>0) return;
            bool old=onMap;
            onMap=p.staging;
            if(onMap)
            {
                selectedRole=p.nextRole;selectedPoint=1;seenReject=p.rejected;
                grenadeKey=aim=examine=false;dive=noticeUntil=0;
            }
            else if(old)
            {
                yaw=p.yaw;pitch=0;dive=.58f;
                mapEye=view.transform.position;mapRotation=view.transform.rotation;
            }
            SetCursor();
        }
        void MapCamera(MatchState s,float dt)
        {
            if(onMap)
            {
                var rot=Quaternion.Euler(74,-90,0);
                float distance=MobilePad.Active?Mathf.Max(166,228/((view.aspect-.70f)*1.02f)):
                    Mathf.Max(133,238/(view.aspect*1.02f));
                view.fieldOfView=54;
                view.transform.SetPositionAndRotation(new Vector3(1,0,61)-rot*Vector3.forward*distance,rot);
            }
            else if(dive>0)
            {
                dive=Mathf.Max(0,dive-dt);
                float t=Mathf.SmoothStep(0,1,1-dive/.58f);
                var end=view.transform.position;
                var pos=Vector3.Lerp(mapEye,end,1-Mathf.Pow(1-t,2));
                pos.y=Mathf.Lerp(mapEye.y,end.y,t);
                view.transform.SetPositionAndRotation(pos,Quaternion.Slerp(mapRotation,view.transform.rotation,t*t));
            }
        }
        static string PointName(int id) => id==1?"主基地":id==5?"左翼入口":id==6?"右翼入口":
            id>=7?"小队  "+Actor(id-7):Letters[id-2]+"  "+MatchState.Labels[id-2];
        void ChoosePoint(MatchState s,int id)
        {
            if(MatchSimulation.Resolve(s,s.players[local],id,out _)){selectedPoint=id;noticeUntil=0;}
            else {deployNotice="该位置暂不可用";noticeUntil=elapsed+1.4f;}
        }
        void RequestDeploy(MatchState s)
        {
            if(!s.players[local].staging || s.finished || paused) return;
            if(!MatchSimulation.Resolve(s,s.players[local],selectedPoint,out _))
            {deployNotice="部署点已失效，请重新选择";noticeUntil=elapsed+2;return;}
            var input=new Controls{role=selectedRole+1,deploy=selectedPoint};
            if(online) room.Submit(input);
            else sim.Input[local].Append(input);
        }
#if ENABLE_INPUT_SYSTEM
        void MapKeys(MatchState s,Keyboard kb)
        {
            for(int j=0;j<4;j++) if(kb[(Key)((int)Key.Digit1+j)].wasPressedThisFrame) selectedRole=j;
            if(kb.cKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)
            {
                int n=7+s.players.Length,dir=kb.cKey.wasPressedThisFrame?1:-1;
                for(int i=1;i<=n;i++)
                {
                    int id=(selectedPoint+dir*i+n)%n;
                    if(MatchSimulation.Resolve(s,s.players[local],id,out _)){ChoosePoint(s,id);break;}
                }
            }
            if(kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) RequestDeploy(s);
        }
#endif
        Vector2 MapPoint(Vector3 pos,float w,float h)
        {
            var v=view.WorldToViewportPoint(pos);
            return new Vector2(v.x*w,h*(1-v.y));
        }
        void ClassIcon(float x,float y,int id,Color c)
        {
            if(id==0)
            {
                for(int k=0;k<2;k++)
                {
                    FieldUI.Stroke(new Vector2(x-11,y+2),new Vector2(x,y-5),4,c);
                    FieldUI.Stroke(new Vector2(x,y-5),new Vector2(x+11,y+2),4,c);
                    y+=8;
                }
            }
            if(id==1){RectAt(x-11,y-3,22,6,c);RectAt(x-3,y-11,6,22,c);}
            if(id==2) for(int k=-1;k<=1;k++)
            {
                RectAt(x+k*8-2,y-6,5,13,c);RectAt(x+k*8-2,y+9,5,2,c);
                RectAt(x+k*8-1,y-9,3,3,c);
            }
            if(id==3)
            {
                Diamond(x,y,15,c);Diamond(x,y,11,Navy);Diamond(x,y,4,c);
                RectAt(x-1,y-14,2,7,c);RectAt(x-1,y+7,2,7,c);
                RectAt(x-14,y-1,7,2,c);RectAt(x+7,y-1,7,2,c);
            }
        }

        void DeploymentPanel(MatchState s,Member me,float w,float h)
        {
            if(seenReject!=me.rejected){seenReject=me.rejected;noticeUntil=elapsed+2;deployNotice="位置已被占用，请重新选择";}
            Color team=me.Side==0?Ice:Ember;
            RectAt(0,0,w,h,new Color(.015f,.048f,.070f,.18f));
            RectAt(0,0,w,72,Navy);
            Badge(31,16,41,Amber);
            Text(86,9,24,Color.white,"战术部署");
            Text(87,43,13,team,MatchState.Modes[(int)s.mode]+"   /   "+(me.Side==0?"蓝队":"橙队"));
            string timer=s.time<0?(online?"准备 "+Mathf.CeilToInt(-s.time):"准备中"):$"{(int)(s.Duration-s.time)/60:00}:{(int)(s.Duration-s.time)%60:00}";
            Text(w/2-160,19,21,Ice,"蓝队   "+s.score[0],100,End);
            Text(w/2-58,19,21,Color.white,timer,116,Middle);
            Text(w/2+60,19,21,Ember,(s.Assault?(3-s.stage)+"/3":s.score[1].ToString())+"   橙队");
            if(MobilePad.Active)
            {
                if(Button(w-177,12,146,"对战菜单")){TogglePause();return;}
            }
            else Text(w-390,24,15,Pale,"Z / C   切换部署点          Esc   菜单",356,End);

            foreach(var p in s.players)
            {
                if(p.Side!=me.Side || !p.Up) continue;
                var v=MapPoint(p.position,w,h);
                Diamond(v.x,v.y,10,Navy);Diamond(v.x,v.y,6,p.Squad==me.Squad?Medic:team);
            }
            if(MobilePad.Active)
            {
                RectAt(22,96,207,39,Shadow);
                Text(37,101,18,Ice,"选择部署点");
            }
            int index=0;
            foreach(int id in Locations)
            {
                bool open=MatchSimulation.Resolve(s,me,id,out var point);
                bool node=id>=2 && id<=4;
                if(node) point=MatchState.Nodes[id-2];
                Vector2 v=MapPoint(point,w,h);
                float x=v.x,y=v.y;
                bool active=id==selectedPoint && open;
                Color tint=node?MatchView.Team(s.owner[id-2]):team;
                if(MobilePad.Active)
                {
                    // Bind each tap to one row; no invisible label boxes over adjacent points.
                    float rowY=140+index++*65;
                    bool locked=node && s.Assault && id-2!=(me.Side==0?s.stage-1:s.stage);
                    string mark=node?Letters[id-2]:id==1?"H":id==5?"L":"R";
                    var card=new Rect(22,rowY,207,60);
                    var color=active?Amber:open?team:locked?Pale:tint;
                    RectAt(card.x,rowY,207,60,active?Amber:Navy);
                    RectAt(card.x,rowY,4,60,color);
                    Text(32,rowY+14,21,active?Navy:color,mark,38,Middle);
                    Text(75,rowY+4,19,active?Navy:open?Color.white:Pale,PointName(id),140);
                    Text(75,rowY+31,15,active?Navy:Pale,active?"已选中":open?"可部署":locked?"未开放":"不可部署",135);
                    if(node)RectAt(22,rowY+57,207*Mathf.Abs(s.progress[id-2]),3,s.progress[id-2]>0?Ice:Ember);
                    if(active)Diamond(x,y,36,Amber);
                    Diamond(x,y,29,Navy);Diamond(x,y,23,color);
                    Text(x-18,y-12,17,Navy,mark,36,Middle);
                    if(MobilePad.ButtonAt(card,GUIContent.none,GUIStyle.none) ||
                       MobilePad.ButtonAt(new Rect(x-17,y-17,34,34),GUIContent.none,GUIStyle.none))ChoosePoint(s,id);
                    continue;
                }
                var hit=new Rect(x-20,y-20,node?148:130,40);
                bool hover=hit.Contains(Event.current.mousePosition);
                Color accent=active?Amber:open?team:tint;
                if(active || hover) Diamond(x,y,34,active?Amber:Color.white);
                Diamond(x,y,29,Navy);Diamond(x,y,23,accent);
                Text(x-18,y-11,16,Navy,node?Letters[id-2]:id==1?"H":id==5?"L":"R",36,Middle);
                float width=node?105:84;
                RectAt(x+22,y-15,width,30,active?Amber:Navy);
                Text(x+22,y-11,15,active?Navy:open?Color.white:Pale,node?MatchState.Labels[id-2]:PointName(id),width,Middle);
                if(node)
                {
                    RectAt(x+22,y+15,width,3,Navy);
                    RectAt(x+22,y+15,width*Mathf.Abs(s.progress[id-2]),3,s.progress[id-2]>0?Ice:Ember);
                }
                if(MobilePad.ButtonAt(hit,GUIContent.none,GUIStyle.none)) ChoosePoint(s,id);
            }
            float bx=w-232,by=98;
            RectAt(bx,by,202,34,Navy);
            Text(bx+14,by+6,15,Medic,"小队部署");
            int row=0;
            foreach(var p in s.players)
            {
                if(p==me || p.Squad!=me.Squad) continue;
                int id=p.slot+7;
                bool ready=MatchSimulation.Resolve(s,me,id,out _);
                float y=by+36+row++*42;
                var hit=new Rect(bx,y,202,40);
                bool chosen=selectedPoint==id && ready;
                RectAt(bx,y,202,40,chosen?Amber:hit.Contains(Event.current.mousePosition)&&ready?Shadow:Navy);
                Text(bx+13,y+9,15,chosen?Navy:Color.white,Actor(p.slot));
                Text(bx+80,y+10,14,chosen?Navy:ready?Medic:Pale,p.staging?"待部署":!p.Up?"已倒地":ready?"可跟随":"暂不可用",107,End);
                if(chosen){var v=MapPoint(p.position,w,h);Diamond(v.x,v.y,17,Amber);Diamond(v.x,v.y,9,Navy);}
                if(MobilePad.ButtonAt(hit,GUIContent.none,GUIStyle.none)) ChoosePoint(s,id);
            }
            float bottom=h-153;
            RectAt(0,bottom,w,153,Navy);
            RectAt(0,bottom,w,1,Rule);
            float left=(w-1216)*.5f;
            Text(left,bottom+11,15,Pale,MobilePad.Active?"选择兵种":"选择兵种     /     1 – 4");
            Text(left+366,bottom+11,15,Pale,"副武器   Glock-18       手雷   × 2");
            for(int j=0;j<4;j++)
            {
                int weapon=MatchState.RoleWeapon[j];
                float x=left+225*j,y=bottom+44;
                var r=new Rect(x,y,215,88);
                bool active=j==selectedRole;
                Color tone=active?Amber:Color.white;
                RectAt(x,y,215,88,active?new Color(.26f,.21f,.15f):r.Contains(Event.current.mousePosition)?new Color(.21f,.3f,.35f):new Color(.105f,.163f,.2f));
                RectAt(x,y,215,3,active?Amber:Rule);
                ClassIcon(x+24,y+25,j,tone);
                Text(x+47,y+10,20,tone,MatchState.Roles[j]);
                Text(x+98,y+16,14,Pale,Kits[j]);
                Text(x+175,y+12,16,tone,(j+1).ToString(),24,End);
                Text(x+14,y+48,18,Color.white,MatchState.Weapons[weapon]);
                Text(x+94,y+52,13,Pale,Supply[j]+"  "+MatchState.Mag[weapon],107,End);
                if(MobilePad.ButtonAt(r,GUIContent.none,GUIStyle.none)) selectedRole=j;
            }
            bool valid=MatchSimulation.Resolve(s,me,selectedPoint,out _);
            float dx=left+922;
            Text(dx,bottom+10,16,valid?Color.white:Warning,noticeUntil>elapsed?deployNotice:valid?"部署至    "+PointName(selectedPoint):"位置已失效，请重选");
            var deploy=new Rect(dx,bottom+44,294,88);
            RectAt(dx,deploy.y,294,88,!valid?Rule:deploy.Contains(Event.current.mousePosition)?new Color(1,.82f,.47f):Amber);
            Text(dx+22,deploy.y+22,28,Navy,"部署");
            if(!MobilePad.Active)Text(dx+99,deploy.y+32,15,Navy,"Enter / 空格",125,End);
            Chevron(dx+253,deploy.y+44,9,Navy);Chevron(dx+264,deploy.y+44,9,Navy);
            if(MobilePad.ButtonAt(deploy,GUIContent.none,GUIStyle.none)) RequestDeploy(s);
        }

        void TestMap()
        {
            var s=sim.State;
            var p=s.players[local];
            if(proof==0 && elapsed>2.5f)
            {
                selectedRole=2;ChoosePoint(s,5);
                ScreenCapture.CaptureScreenshot(shotPrefix+"_map.png");proof++;
            }
            if(proof==1 && elapsed>3)
            {
                RequestDeploy(s);
                s.time=1;
                foreach(var m in s.players) sim.Human[m.slot]=true;
                proof++;
            }
            if(proof==2 && elapsed>4.4f)
            {
                ScreenCapture.CaptureScreenshot(shotPrefix+"_support.png");proof++;aim=true;
            }
            if(proof==3 && elapsed>5.3f)
            {
                ScreenCapture.CaptureScreenshot(shotPrefix+"_supportADS.png");proof++;
            }
            if(proof==4 && elapsed>5.6f)
            {
                aim=false;
                sim.Input[local]=new Controls{yaw=p.yaw,holdGrenade=true};
                proof++;
            }
            if(proof==5 && elapsed>7.7f)
            {
                ScreenCapture.CaptureScreenshot(shotPrefix+"_hold.png");
                UnityEngine.Debug.Log($"NLDEPLOY point={p.deployment} role={p.role} gun={p.weapon} held={p.holding} count={p.grenades}");
                proof++;
            }
            if(proof==6 && elapsed>8)
            {
                sim.Input[local]=new Controls{yaw=p.yaw,grenade=true};proof++;
            }
            if(proof==7 && elapsed>10.2f)
            {
                UnityEngine.Debug.Log($"NLDEPLOY thrown={s.blasts} count={p.grenades}");
                ScreenCapture.CaptureScreenshot(shotPrefix+"_release.png");proof++;
            }
        }
    }
}
