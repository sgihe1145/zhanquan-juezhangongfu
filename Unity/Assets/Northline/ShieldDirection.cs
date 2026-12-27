using UnityEngine;
using M=Northline.StoryRun.Moment;
using Set=Northline.StoryRun.Set;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        float lastShock;
        Vector3 EyePoint(Extra a)=>root.transform.InverseTransformPoint(a.head.TransformPoint(0,16.4f,13.7f));
        Extra Actor(int i,float x,float z,float facing,float low=0,float y=0,float lean=0,float aim=-1)
        {
            var a=Crowd(i,Pos(x,y,z),facing,low,lean);
            shade[i].localPosition=Pos(x,y+.012f,z);
            Show(shade[i],true);
            if(a.weapon)
            {
                Show(a.weapon,aim>=0);
                if(aim>=0){
                    a.weapon.localPosition=Pos(.019f,1.36f-.5f*low,.16f+.07f*low);
                    a.weapon.localRotation=Quaternion.Euler(7.7f+aim,0,0);
                    a.Reach(a.weapon.TransformPoint(.241f,-.247f,.298f),1);
                    GroundedPose.Solve(a.left,a.fore,a.palm,a.weapon.TransformPoint(.085f,-.088f,.86f),
                        -a.root.right-Vector3.up,1);
                }
            }
            // Rest both hands on the knees when crouched. Specific gestures
            // below override this after the feet and torso have been solved.
            if(low>0 && aim<0 && Mathf.Abs(lean)<30)
            {
                a.Reach(a.root.TransformPoint(.22f,.55f,.32f),low);
                GroundedPose.Solve(a.left,a.fore,a.palm,a.root.TransformPoint(-.22f,.56f,.32f),
                    -a.root.right-Vector3.up,low);
            }
            return a;
        }
        void Gate(float open)
        {
            slideL.localPosition=Vector3.left*(.98f+1.83f*open);
            slideR.localPosition=-slideL.localPosition;
        }
        void Point(Camera cam,Vector3 eye,Vector3 target,float lens,float tilt=0)
        {
            cam.fieldOfView=lens;
            cam.transform.SetPositionAndRotation(root.transform.TransformPoint(eye),
                root.transform.rotation*Quaternion.LookRotation(target-eye)*Quaternion.Euler(0,0,tilt));
        }
        void InMeeting(Camera cam,StoryRun r,float clock)
        {
            var m=r.M;float t=r.Time;
            bool hit=m>=M.White;
            Show(damage,hit);
            float dive=m==M.Dive?Ease(t,.47f,.94f):hit?1:0;
            float up=m==M.Up?Ease(t,0,1.4f):m>M.Up?1:0;
            float low=dive*(1-up);
            float tilt=hit?(1-up):0;
            var chi=Actor(0,-.93f-.21f*dive,8.35f-dive*.73f,m==M.Chalk?Mathf.Lerp(32,148,Ease(t,1.8f,2)):145,low);
            var li=Actor(2,1.26f-1.77f*dive,8.22f-dive*.74f,dive>0?242:171,low,0,low*16);
            Show(chalk,!hit);
            if(!hit)
            {
                float write=m==M.Chalk?1-Ease(t,1.58f,2):0;
                chi.Reach(Vector3.Lerp(chi.root.TransformPoint(.39f,1.26f,.32f),World(-.38f,1.86f+.19f*Mathf.Sin(clock*4),9.16f),write),.9f);
                chalk.position=chi.hand.position;
                li.Reach(li.head.position+li.root.right*.1f,m==M.Blind?Ease(t,0,.38f):0);
            }
            if(low>0)li.Reach(chi.head.position-Vector3.up*.31f,low);
            float lift=m==M.Slab?Ease(t,1.03f,1.55f):m>M.Slab?1:0;
            slab.localPosition=Pos(-.92f-lift*1.48f,.56f+.62f*Mathf.Sin(lift*Mathf.PI),7.06f);
            slab.localRotation=Quaternion.Euler(14,-11,7+lift*126);
            if(m>=M.Slab)
            {
                float enter=m==M.Slab?Ease(t,0,1.3f):1;
                var ren=Actor(3,-1.94f,4.67f+2.57f*enter,71,(1-lift)*enter);
                ren.Reach(slab.TransformPoint(.17f,.41f,0),enter*(1-Ease(lift,.64f,.36f)));
            }
            var eye=Pos(2.37f,1.62f-tilt*1.15f,hit?6.84f:4.87f);
            if(m<=M.Dive)
            {
                float follow=m==M.Blind?Ease(t,0,.78f):m==M.Dive?1:0;
                var look=Vector3.Lerp(Pos(-.15f,1.42f,8.49f),EyePoint(li)-Pos(0,.33f,0),follow);
                Point(cam,eye,look,49-follow*11+12*dive,3*dive);
            }
            else
            {
                var look=Pos(-.67f,.87f,7.31f);
                if(m>=M.Hand)
                {
                    float pull=m==M.Hand?r.Progress:1;
                    var yan=Actor(1,2.04f,7.86f+.61f*up,164,1-up);
                    yan.Reach(root.transform.TransformPoint(eye+Pos(-.17f,-.12f,.31f)),1-up);
                    look=Vector3.Lerp(EyePoint(yan)-Pos(0,.19f,0),EyePoint(li)-Pos(0,.2f,0),up);
                    eye.y+=pull*.28f*(1-up);
                }
                Point(cam,eye,look,61-16*up,tilt*(m==M.Ringing?12-6*Ease(t,0,3):6));
            }
        }
        void Front(Camera cam,StoryRun r,float yaw,float pitch,float gait,float flash,float low)
        {
            float wobble=Mathf.Sin(gait*4.1f);
            float baseZ=r.Z;
            float height=1.59f+r.Elevation-low*.75f+wobble*.028f;
            var angle=Quaternion.Euler(pitch-flash*.64f,yaw,wobble*.51f);
            cam.fieldOfView=r.Combat?60:69;
            cam.transform.SetPositionAndRotation(World(r.X,height,baseZ),root.transform.rotation*angle);
        }
        void Opposition(StoryRun r)
        {
            if(!r.Combat)return;
            for(int j=0;j<r.Opponents;j++)
            {
                if(r.Strength[j]==0 && r.Vanish[j]<=0)continue;
                float drop=r.Strength[j]>0?0:1-r.Vanish[j]/.57f;
                float x=r.FoeX(j),z=r.FoeZ(j);
                var a=Actor(j+5,x,z,r.AimYaw(j)+180,drop*.8f,.18f*drop,-63*drop,drop*17);
                if(r.Exposure<.09f && r.Time>1 && drop==0)smoke.Strike(a.weapon.TransformPoint(.22f,.05f,1.62f),a.root.forward);
            }
        }
        void InHall(Camera cam,StoryRun r,float yaw,float pitch,float gait,float flash,float low)
        {
            var m=r.M;float t=r.Time;
            bool breached=m>=M.Barrage;
            Show(damage,breached);Show(vehicle,m>=M.Tracks);Show(turret,m>=M.Tracks);
            float drive=m==M.Tracks?Ease(t,0,2.48f):1;
            vehicle.localPosition=turret.localPosition=Pos(.24f,0,23.7f-drive*5);
            vehicle.localRotation=Quaternion.Euler(0,180,0);
            turret.localRotation=Quaternion.Euler(0,132+48*drive,0);
            Show(barrier,m<M.Four);Show(twin,m<M.Four);
            Opposition(r);
            if(m<=M.Barrage)
            {
                float z=m==M.Descent?1.66f+1.12f*Ease(t,.21f,2.82f):m==M.Steps?r.Z+2.78f:m==M.Contact || m==M.Flash?7:m==M.Screen?Mathf.Min(8,r.Z+2.3f):8;
                float duck=m>=M.Tracks?1:m==M.Contact || m==M.SecondLine || m==M.Flash?.85f:0;
                bool split=m>M.Steps;
                float x=split?2.09f:1.04f;
                Actor(0,-x,z,0,duck,Mathf.Max(0,(4-z)*.34f));
                Actor(1,x,z-.51f,0,duck,Mathf.Max(0,(4.51f-z)*.34f));
                Actor(2,x+.28f,z+.19f,0,duck);
                Actor(3,-x-.12f,z+.26f,12,duck,0,0,11);
                if(m==M.Steps || m==M.Descent){
                    float pass=m==M.Descent?Ease(t,0,2.69f):1+r.Progress;
                    Actor(8,-1.33f-pass*2.26f,5.91f,278);
                    Actor(6,2.21f+pass*1.83f,6.3f,89);
                }
                float smash=m==M.Barrage?Ease(t,.57f,.49f):0;
                for(int k=-1;k<=1;k+=2)
                {
                    float offset=split?3.26f:1.53f;
                    float front=z+1.21f;
                    if(smash<1)Actor(k<0?4:7,k*offset,front,4*k,duck,.07f*smash,-71*smash);
                    var shield=k<0?barrier:twin;
                    shield.localPosition=Pos(k*(offset+.44f*smash),1.07f-.31f*duck-.69f*smash,front+.54f);
                    shield.localRotation=Quaternion.Euler(0,k*12,k*81*smash);
                }
                if(m==M.Descent)Point(cam,Pos(0,2.95f,0),Pos(0,1.46f,4),62);
                else if(m==M.Flash)Point(cam,Pos(r.X,1.56f,4.2f),Pos(-2.6f,1.28f,7.1f),56);
                else if(m==M.Tracks)Point(cam,Pos(r.X,1.59f,8),Pos(0,1.77f,18.7f),53-20*drive);
                else Front(cam,r,yaw,pitch,gait,flash,low);
                return;
            }
            var chi=Actor(0,-1.42f,7.64f,102,.87f);
            Actor(1,1.57f,7.88f,251,1);
            var li=Actor(2,.84f,7.06f,265,1);
            float turn=m==M.Turn?Ease(t,.05f,1.3f):0;
            float rise=m<M.Offer?0:m==M.Offer?Ease(t,0,.97f):1;
            var ren=Actor(3,-.52f-turn*2.61f,7.37f+turn*2.41f,Mathf.Lerp(156,334,turn),1-rise,0,0,m>=M.Yes?25*(1-turn):-1);
            if(m==M.Refuse || m==M.Promise)chi.Reach(ren.elbow.position,m==M.Refuse?Ease(t,0,.41f):1-Ease(t,.12f,1));
            if(m==M.Call || m==M.Answer)li.Reach(li.head.position+li.root.right*.1f,1);
            if(m==M.Offer)
            {
                float scratch=Ease(t,.81f,.61f)*(1-Ease(t,2.8f,.64f));
                ren.Reach(ren.head.TransformPoint(8,15,-5),scratch);
                ren.head.rotation=Quaternion.AngleAxis(9*scratch,ren.root.right)*ren.head.rotation;
            }
            var target=m==M.Refuse?chi:m<=M.Short || m==M.Yes?li:ren;
            var p=EyePoint(target)-Pos(0,m==M.Turn?.54f:.22f,0);
            if(m==M.Refuse)p=Vector3.Lerp(EyePoint(chi),EyePoint(ren),.44f);
            if(m==M.Yes)li.head.rotation=Quaternion.AngleAxis(12*Mathf.Sin(Mathf.PI*Ease(t,.37f,.89f)),li.root.right)*li.head.rotation;
            Point(cam,Pos(-.14f,1.04f,4.87f),p,m==M.Turn || m==M.Refuse?54:m==M.Four?64:42,1);
        }
        void Passage(Camera cam,StoryRun r,float yaw,float pitch,float gait)
        {
            float z=Mathf.Min(30.81f,r.Z+3.31f);
            float k=Ease(z,28,2);
            Actor(0,0,z+.39f,0);
            Actor(1,-.74f-.54f*k,z,28*k);
            Actor(2,.74f+.54f*k,z,-28*k);
            if(r.M==M.Door)Point(cam,Pos(0,1.59f,30),Pos(0,1.38f,31.5f),68-r.Progress*7,r.Progress*3);
            else Front(cam,r,yaw,pitch,gait,0,0);
        }
        void OnTrack(Camera cam,StoryRun r,float yaw,float pitch,float gait,float flash)
        {
            var m=r.M;var t=r.Time;bool memory=r.Memory;
            TrackAxis(memory);
            Show(damage,!memory);Show(watch,memory);
            float opening=m==M.Welcome?Ease(t,.11f,1.3f):0;
            Gate(opening);
            for(int k=1;k<=2;k++)if(jackets[k])TintCoat(jackets[k],memory?Color.white:coats[k]);
            float x=r.X,z=r.Z;
            if(m<=M.Rear)
            {
                Actor(0,-.6f,Mathf.Min(23,z+5+t*.41f),0);
                Actor(2,1.26f,Mathf.Min(22,z+3.38f+t*.45f),0);
                Actor(1,-1.51f,Mathf.Min(22,z+3+t*.48f),0);
                Opposition(r);
                Front(cam,r,yaw,pitch,gait,flash,0);return;
            }
            float fall=m==M.Fall?Ease(t,.08f,.82f):1;
            float back=m<M.Back?0:m==M.Back?Ease(t,0,3):1;
            float lift=m<M.Lift?0:m==M.Lift?r.Progress:1;
            if(m<=M.Back)Actor(0,-2.51f-(m==M.Fall?0:1),m==M.Fall?29:(m==M.Back?36.6f:32)+Mathf.Min(5,t),0);
            float walk=Mathf.Sin(r.Breath*Mathf.PI);
            var eye=Pos(x,1.55f-fall*1.25f+lift*(1.09f+.043f*walk),z);
            if(m<M.Welcome)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    float side=Mathf.Lerp(1.23f,.62f,back);
                    float runZ=Mathf.Lerp(z+9,z+1.17f-.57f*lift,back);
                    var a=Actor(k<0?1:2,x+k*side,runZ,k*(169+18*back-182*lift),back*(1-lift));
                    var point=root.transform.TransformPoint(eye+Pos(.13f*k,-.155f,.123f));
                    if(m==M.Back || m==M.Lift)a.head.rotation=Quaternion.AngleAxis(24*(1-lift)*back,a.root.right)*a.head.rotation;
                    if(m==M.Warm && k<0 || m==M.Pace && k>0)
                        a.head.rotation=Quaternion.AngleAxis(-46*k*Ease(t,0,.57f),Vector3.up)*a.head.rotation;
                    if(k<0)a.Reach(point,back);
                    else GroundedPose.Solve(a.left,a.fore,a.palm,point,-a.root.right-Vector3.up,back);
                }
            }
            if(memory)
            {
                var teacher=Actor(8,1.17f,40.04f,188);
                teacher.Reach(World(1.36f+.19f*Mathf.Sin(6*t),1.8f,39.88f),1);
                watch.position=teacher.hand.position;
                watch.localRotation=Quaternion.Euler(90,0,0);
            }
            if(m==M.Welcome)
            {
                Actor(4,0,43.12f-opening*1.62f,175,aim:37);
                for(int k=-1;k<=1;k+=2)Actor(k==1?5:6,k*(.72f+opening*.71f),43.14f-opening*1.64f,180+21*k,aim:5);
            }
            float look=m==M.Back?-1:m==M.Lift?1:m==M.Warm?-1:m==M.Pace?.41f:0;
            var aim=Pos(x+look*.66f,m==M.Welcome?1.65f:m==M.Warm?1.33f:m<=M.Lift?.83f+lift*.51f:1.17f,
                z+(m==M.Back || m==M.Lift || m==M.Warm?1.52f:5));
            if(m==M.Coach)aim=Pos(1,1.39f,40);
            Point(cam,eye,aim,m==M.Coach?28:m==M.Welcome?60:m>=M.Lift?81:60,fall*(1-lift)*12+walk*lift*1.8f);
        }
        void Vault(Camera cam,StoryRun r)
        {
            var m=r.M;float t=r.Time;
            bool outside=m>=M.Outside;
            Show(clouds,outside);
            Show(roll,m>=M.Gauze && !outside);
            Show(blade,m>=M.Rage && !outside);
            float open=m<M.Trust?0:m==M.Trust?Ease(t,.05f,1.58f):m==M.Seal?1-Ease(t,.74f,1.86f):0;
            Gate(open);
            if(outside)
            {
                Point(cam,Pos(.45f,.13f,14.7f),Pos(.14f,3.79f+Mathf.Min(t,6)*.7f,11.58f),69,21);
                return;
            }
            if(m<=M.Seal)
            {
                float z=m==M.Aid?4.84f:m==M.Thanks?4.84f+Ease(t,0,5)*1.18f:
                    m==M.Trust?6.02f+Ease(t,0,3)*2.71f:9.16f;
                var chi=Actor(0,-.49f,z,m==M.Thanks?139:0);
                if(m==M.Thanks)chi.Reach(World(.07f,1.42f,5.77f),Ease(t,1,2));
            }
            float approach=m<M.Why?0:m==M.Why?Ease(t,0,3):1;
            var leader=Actor(4,.37f,5.35f-2.06f*approach,m<M.Seal?262:174,0,0,0,m==M.Sorry?17:49);
            for(int d=-1;d<=1;d+=2)
                Actor(d==1?5:7,d*2.66f,4.08f,180+32*d,0,0,0,42*(1-approach));
            float drop=m<M.Drop?0:m==M.Drop?Ease(t,.02f,.84f):1;
            float loss=m<M.Steel?0:m==M.Steel?Ease(t,.1f,.96f):1;
            float lunge=m<M.Rage?0:m==M.Rage?Ease(t,0,1.17f):1;
            var yan=Actor(1,-1.04f,1.62f,143,1-drop,.21f*drop,-85*drop);
            var li=Actor(2,1.19f-.42f*lunge,1.61f+.98f*lunge,-14,1-approach,.22f*loss,-86*loss);
            roll.localPosition=Vector3.Lerp(Local(yan.hand),Pos(-.066f,.082f,.91f),drop);
            roll.localRotation=Quaternion.Euler(0,0,90+drop*430);
            blade.localPosition=Vector3.Lerp(Local(li.hand),Pos(.42f,.067f,1.46f),loss);
            blade.localRotation=Quaternion.Euler(0,62,loss*91);
            var eye=Pos(0,.46f,0);
            Vector3 aim=EyePoint(leader);
            float lens=43;
            if(m==M.Aid || m==M.Thanks || m==M.Trust || m==M.Seal){aim=Pos(0,1.3f,6.41f);lens=32;}
            if(m==M.Why){aim=Pos(1.03f,1.27f,1.91f);lens=55;}
            if(m==M.Gauze){aim=EyePoint(yan)-Pos(0,.17f,0);lens=49;}
            if(m==M.Drop){aim=roll.localPosition;lens=38;}
            if(m==M.Rage){aim=EyePoint(li)-Pos(0,.28f,0);lens=58;}
            if(m==M.Steel){aim=Vector3.Lerp(Pos(.64f,1,2.16f),blade.localPosition,loss);lens=50;}
            if(m==M.Lie){eye.y=.17f;aim=EyePoint(leader)-Pos(0,.24f,0);lens=49;}
            Point(cam,eye,aim,lens,m==M.Lie?18:5);
        }
        void Gun(Camera cam,StoryRun r,float recoil,float gait)
        {
            if(!r.Armed){if(firstPerson)firstPerson.SetActive(false);return;}
            if(!firstPerson)
            {
                int slot=r.M==M.Rear?3:1;
                firstPerson=MatchView.LoadViewRig(slot,cam.transform,out shoot,out magazine);
            }
            if(!firstPerson.activeSelf)firstPerson.SetActive(true);
            if(r.Reload>0 && magazine)magazine.SampleAnimation(firstPerson,(1-r.Reload/1.48f)*magazine.length);
            else if(shoot)shoot.SampleAnimation(firstPerson,recoil>0?(1-recoil)*shoot.length:0);
            float dip=r.Low?.12f:r.Combat?0:.065f;
            firstPerson.transform.localPosition=MatchView.Hip(r.M==M.Rear?3:1)+Pos(.009f*Mathf.Cos(gait*3),-dip,-recoil*.047f);
            firstPerson.transform.localRotation=Quaternion.Euler(dip*114-recoil*4,-1.35f,1.7f*recoil);
        }
        void Atmosphere(Camera cam,StoryRun r,float time,float dt,bool cut)
        {
            var m=r.M;float t=r.Time;
            if(smoke==null)smoke=new ImpactCloud(root.transform,cam,room==Set.Track?0:1200);
            bool outside=room==Set.Track;
            bool ruins=room==Set.Meeting && m>=M.White;
            bool papers=m>=M.Outside;
            if(cut){
                if(m==M.White)smoke.Detonate(World(-2,2,6));
                if(m==M.Cold)smoke.Detonate(World(4,.28f,30));
                if(m==M.Barrage)lastShock=0;
                if(outside && r.Memory)smoke.Update(6);
            }
            if(m==M.Barrage && t>=lastShock){
                smoke.Detonate(World(2.99f*Mathf.Cos(t*3),.49f,10.5f));
                lastShock=t+1.49f;
            }
            if((smokeGap-=dt)<0 || cut)
            {
                smokeGap=.19f;
                if(ruins)Burn(-2.76f,.54f,7.98f,.61f,m==M.White && cut);
                if(m>=M.Barrage && m<=M.Turn)Burn(3.45f,.12f,11,1.2f,cut && m==M.Barrage);
                if(m==M.Turn)Burn(-3,.1f,10.26f,1.23f,cut);
                if(m==M.Slab || m==M.Hand)Burn(-3.09f,.14f,8.14f,.58f,false);
                if(outside && !r.Memory)
                {
                    Burn(-7,.2f,33,2.86f,cut);Burn(7.64f,.18f,20.19f,2.24f,cut);
                }
            }
            if(r.Fired && r.Hit<=0)
                smoke.Strike(cam.transform.position+cam.transform.forward*11,-cam.transform.forward);
            smoke.Update(dt);
            for(int i=0;i<flecks.Length;i++)
            {
                var f=flecks[i];bool on=!outside && room!=Set.Vault || papers || outside && !r.Memory;
                Show(f,on);if(!on)continue;
                float y=Mathf.Repeat(17.85f*i-time*(room==Set.Lobby?4.8f:papers?.54f:.14f),3.6f);
                float x=Mathf.Sin(i*17.71f)*2.9f+Mathf.Cos(time+i)*.32f;
                f.localPosition=Pos(x,y,papers?11.92f+Mathf.Repeat(i*.713f,2.51f):outside?r.Z+3+i%7:room==Set.Lobby?4.8f+.19f*i:4+.11f*i);
                if(room==Set.Lobby)f.localScale=Pos(.003f,.138f,.003f);
                else { f.localRotation=Quaternion.Euler(71*time+i,36*i,49*time);if(papers)f.localScale=Pos(.053f,.002f,.038f);}
            }
            if(fill)fill.transform.position=cam.transform.position-cam.transform.right*1.2f+Vector3.up;
            foreach(var pair in palette)
            {
                var material=pair.Value;
                material.SetVector("_Mist",new Vector4(-10,room==Set.Vault?.085f:ruins?.13f:.024f,outside?1:0,time));
            }
        }
        public void DirectShield(Camera cam,StoryRun r,float yaw,float pitch,float time,float step,float dt,float kick,float low)
        {
            bool cut=lastShield!=r.Index;lastShield=r.Index;
            ensembleTime=time;ensembleDt=dt;castMask=0;

            switch(room)
            {
                case Set.Meeting:InMeeting(cam,r,time);break;
                case Set.Lobby:InHall(cam,r,yaw,pitch,step,kick,low);break;
                case Set.Passage:Passage(cam,r,yaw,pitch,step);break;
                case Set.Track:OnTrack(cam,r,yaw,pitch,step,kick);break;
                case Set.Vault:Vault(cam,r);break;
            }
            for(int i=0;i<background.Length;i++)
                if((castMask&(1<<i))==0){Show(background[i].root,false);Show(shade[i],false);}
            float hit=r.M==M.Barrage?Mathf.Repeat(r.Time,1.49f):r.M==M.White || r.M==M.Cold?r.Time:10;
            float tremor=Mathf.Exp(-hit*3.7f);
            cam.transform.Rotate(tremor*Mathf.Sin(time*32)*4,0,tremor*Mathf.Cos(time*39)*2);
            Gun(cam,r,kick,step);
            Atmosphere(cam,r,time,dt,cut);
        }
    }
}
