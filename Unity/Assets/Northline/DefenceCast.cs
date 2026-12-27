using UnityEngine;
using Object=UnityEngine.Object;
using Shot=Northline.StoryRun.Shot;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        Performer qu,cai,li,fan;
        sealed class Extra
        {
            public Transform root,upper,elbow,hand,head,chest,left,fore,palm,weapon;
            public GameObject model;
            public float phase;
            public GroundedPose legs;
            public void Reach(Vector3 point,float weight)
            {
                if(upper && elbow && hand)
                    GroundedPose.Solve(upper,elbow,hand,point,root.right-Vector3.up,weight);
            }
        }
        readonly Extra[] background=new Extra[9];
        readonly Transform[] props=new Transform[3];
        AnimationClip soldierIdle,soldierWalk,soldierRun;
        static Vector4 Feet(Performer a,Performer b)
        {
            var p=a.model.activeSelf?a.body.localPosition:Vector3.left*100;
            var q=b.model.activeSelf?b.body.localPosition:Vector3.left*100;
            return new Vector4(p.x,p.z,q.x,q.z);
        }
        void BuildPatrol()
        {
            foreach(var clip in Resources.LoadAll<AnimationClip>("StoryQu"))
            {
                if(clip.name=="Rest")rest=clip;
                if(clip.name=="Walk")walk=clip;
                if(clip.name=="Run")run=clip;
            }
            qu=Cast(7);cai=Cast(4);li=Cast(5);fan=Cast(6);
            BuildExtras(false);
            var reference=setParts["Fallen"];
            for(int i=0;i<props.Length;i++)
                props[i]=Object.Instantiate(reference,root.transform,false);
        }
        void BuildExtras(bool shield)
        {
            foreach(var clip in Resources.LoadAll<AnimationClip>("Soldier"))
            {
                if(clip.name=="Idle")soldierIdle=clip;
                if(clip.name=="Walk")soldierWalk=clip;
                if(clip.name=="Run")soldierRun=clip;
            }
            for(int i=0;i<background.Length;i++)
            {
                var a=background[i]=new Extra();
                a.root=new GameObject("Ensemble "+i).transform;
                a.root.SetParent(root.transform,false);
                bool civilian=shield;
                a.model=Model(civilian?"Student":"Soldier",0,0,180);
                if(civilian && !a.model.TryGetComponent<Animator>(out _))a.model.AddComponent<Animator>().enabled=false;
                a.model.transform.SetParent(a.root,false);
                a.root.localScale=Vector3.one*(i==3?.98f:i==4?1.03f:.93f+i%3*.031f);
                a.legs=new GroundedPose(a.model,soldierIdle);
                foreach(var bone in a.model.GetComponentsInChildren<Transform>())
                {
                    if(bone.name=="mixamorig:RightArm")a.upper=bone;
                    if(bone.name=="mixamorig:RightForeArm")a.elbow=bone;
                    if(bone.name=="mixamorig:RightHand")a.hand=bone;
                    if(bone.name=="mixamorig:Head")a.head=bone;
                    if(bone.name=="mixamorig:Spine2")a.chest=bone;
                    if(bone.name=="mixamorig:LeftArm")a.left=bone;
                    if(bone.name=="mixamorig:LeftForeArm")a.fore=bone;
                    if(bone.name=="mixamorig:LeftHand")a.palm=bone;
                }
                if(shield){DressGuard(a,i);Show(a.root,false);continue;}
                var block=new MaterialPropertyBlock();
                var tint=i>=5?new Color(.49f,.52f,.57f):new Color(.71f,.72f,.47f);
                block.SetColor("baseColorFactor",tint);block.SetColor("_BaseColor",tint);
                foreach(var skin in a.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.SetPropertyBlock(block);
                    skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                Show(a.root,false);
            }
        }

        int castMask;
        float ensembleTime,ensembleDt;
        Extra Crowd(int index,Vector3 position,float yaw,float low=0,float lean=0)
        {
            castMask|=1<<index;
            var a=background[index];
            var body=a.root;
            bool newPose=!body.gameObject.activeSelf;
            float distance=newPose?0:Vector3.Distance(body.localPosition,position);
            Show(body,true);
            body.localPosition=position;
            body.localRotation=Quaternion.Euler(lean,yaw,0);
            bool moving=distance>.0001f && distance<.77f && Mathf.Abs(lean)<32;
            bool running=moving && ensembleDt>0 && distance/ensembleDt>3.82f;
            if(moving)a.phase=Mathf.Repeat(a.phase+distance/(running?3.16f:1.73f),1);
            var clip=moving?(running?soldierRun:soldierWalk):soldierIdle;
            if(clip)clip.SampleAnimation(a.model,moving?a.phase*clip.length:Mathf.Repeat(ensembleTime+.231f*index,clip.length));
            if(low>0)a.legs.Apply(body,body.rotation,low,ensembleDt,newPose);
            return a;
        }
        static void LinkArm(Performer a,Vector3 point,float weight=1)
        {
            if((a.upper.position-point).sqrMagnitude < (a.left.position-point).sqrMagnitude)a.Reach(point,weight);
            else a.ReachLeft(point,weight);
        }
        static void BendOver(Performer a,float amount)
        {
            a.chest.rotation=Quaternion.AngleAxis(amount,a.body.right)*a.chest.rotation;
            a.head.rotation=Quaternion.AngleAxis(-.36f*amount,a.body.right)*a.head.rotation;
        }
        void Tablet()
        {
            var tablet=setParts["Atlas"];
            Show(tablet,true);
            var body=fan.body;
            tablet.rotation=body.rotation*Quaternion.Euler(-32,0,0);
            tablet.position=fan.chest.position+body.forward*.308f+Vector3.up*.026f;
            var side=Vector3.Dot(fan.upper.position-body.position,body.right)>0?1:-1;
            fan.Reach(tablet.position+body.right*(.171f*side),1);
            fan.ReachLeft(tablet.position-body.right*(.153f*side),1);
        }

        void Hold(Performer a,int index,float pitch,float yaw)
        {
            var prop=props[index];
            Show(prop,true);
            prop.rotation=a.body.rotation*Quaternion.Euler(pitch,yaw,0);
            prop.position=a.chest.position+a.body.forward*.294f+Vector3.up*.024f;
            var side=Vector3.Dot(a.upper.position-a.body.position,a.body.right)>0?1:-1;
            prop.position+=a.body.right*(side*.095f);
            a.Reach(prop.position-prop.forward*.1f-prop.up*.116f,1);
            a.ReachLeft(prop.position+prop.forward*.201f-prop.up*.074f,1);
        }

        void PatrolPlay(StoryRun r,float clock,float dt)
        {
            var id=r.Now.shot;
            float t=r.Brief?0:r.Time;
            ensembleTime=clock;ensembleDt=dt;castMask=0;
            float x=r.X,z=r.Z;
            var leader=Pos(6.11f,0,6.65f);
            var watch=Pos(3.33f,0,27.68f);
            var companion=Pos(4.36f,0,26.55f);
            var qp=Pos(10.34f,0,-2.84f);var cp=Pos(12.23f,0,-1.73f);
            float qa=162,ca=204,ql=0,cl=0;
            bool armed=false;
            if(id<=Shot.Approach)
            {
                float a=id==Shot.Approach?Mathf.Clamp01((z+5.5f)/11.55f):0;
                if(id==Shot.Patrol)
                {
                    float k=Ease(t,0,6.7f);
                    qp.z-=3.5f*(1-k);cp.z-=3.5f*(1-k);
                    qa=ca=-9;
                }
                else if(id==Shot.Tower){qa=ca=-41;}
                else if(id==Shot.Approach)
                {
                    qp=Pos(10.29f-a*3.89f,0,Mathf.Min(5.67f,z+2.31f));
                    cp=Pos(12.33f-a*3.74f,0,Mathf.Min(6.39f,z+3.76f));
                    qa=ca=-19+172*Ease(a,.77f,.2f);
                }
                for(int i=0;i<3;i++)
                    Crowd(i,Pos(9.48f+i%2*1.69f-4*a,0,Mathf.Min(6.86f,cp.z+1.6f+i*1.17f)),a>.83f?177:-11);
            }
            else if(id<=Shot.Orders)
            {
                qp=Pos(7.54f,0,5.02f);cp=Pos(4.85f,0,5.46f);qa=-34;ca=52;
                for(int i=0;i<3;i++)Crowd(i,Pos(2.34f+i*.73f,0,7.75f+.28f*i),-2);
            }
            else if(id==Shot.Gate)
            {
                float a=Mathf.Clamp01((z-6.35f)/2.25f);
                float f=Mathf.Clamp01((z-10.55f)/9);
                qp=Pos(Mathf.Lerp(5.2f,2.07f,a)-.52f*f,0,Mathf.Min(28.86f,z+1.68f));
                cp=Pos(Mathf.Lerp(6.24f,4.061f,a)+.419f*f,0,Mathf.Min(28,z+2.53f));
                if(z<7.69f){qp.z=6.48f;cp.z=6.76f;qp.x=Mathf.Max(2,x-.97f);cp.x=x+.8f;}
                qa=ca=z<7.69f?-47:0;
                for(int i=0;i<3;i++)
                    Crowd(i,Pos(2.22f+.993f*i,0,Mathf.Min(30.17f-i*.49f,z+4.81f-i*.73f)),0);
            }
            else if(id<=Shot.Support)
            {
                bool alert=id>=Shot.Ambush;
                // The gate opens inward. Qu steps back alongside its inner tip,
                // keeping the retreat lane clear for the first-person camera.
                float dodge=id==Shot.Ambush?Ease(t,0,.46f):alert?1:0;
                qp=Vector3.Lerp(Pos(2.04f,0,29.09f),Pos(.49f,0,27.73f),dodge);
                cp=id>=Shot.Wounded?Pos(5.12f,0,26.92f):Pos(4.75f,0,28.73f);
                qa=id==Shot.Covering?157:alert?36:12;ca=id>=Shot.Wounded?-129:-28;
                ql=cl=alert?1:0;
                if(id==Shot.Ambush)ql=cl=Ease(t,0,.58f);
                armed=alert;
                if(id==Shot.Street || (id==Shot.Ambush && t<1.5f))
                {
                    for(int i=0;i<2;i++)
                    {
                        float a=id==Shot.Street?0:Ease(t,.17f*i,.71f);
                        Crowd(i,Pos(2.33f+i*1.178f,.31f*a,31.17f+i-a*.59f),-4,0,-81*a);
                    }
                }
                float lift=id==Shot.Support?Mathf.Clamp01(r.Progress/1.45f):0;
                if(id==Shot.Support || id==Shot.Wounded)cl=1-lift;
                var injured=Crowd(2,alert?companion:watch,193,alert?1-lift:0);
                if(alert)
                    injured.Reach(injured.root.TransformPoint(Pos(-.174f,1.014f+lift*.32f,.21f)),1);
                if(alert)for(int i=0;i<3;i++)Crowd(i+5,Pos(.6f+i*2.64f,0,35.24f+.72f*i),183);
            }
            else if(id==Shot.Withdraw)
            {
                qp=Pos(1.99f,0,Mathf.Max(6.44f,z-2.47f));qa=180;
                cp=Pos(4.06f,0,Mathf.Max(6.68f,z-1.45f));ca=180;
                Crowd(2,cp+Pos(-.51f,0,-.099f),180,0,13);
            }
            else if(id<=Shot.Cornered)
            {
                bool post=id>=Shot.Veteran;
                qp=post?Pos(2.3f,0,5.33f):Pos(1.18f,0,7.51f);
                cp=post?Pos(-2.92f,0,5.74f):Pos(-3.36f,0,7.37f);
                qa=id==Shot.Shout?196:id==Shot.Quiet?-88:-4;ca=13;
                armed=id<Shot.Rotors || id>=Shot.Tracks;
                ql=cl=post?1:0;
                if(id==Shot.Salvo)ql=cl=Ease(r.Progress,2.35f,.35f)*(1-Ease(r.Progress,3.8f,.35f));
                if(id==Shot.Shelter)ql=cl=Ease(t,.12f,.47f);
                if(id==Shot.Rotors || id==Shot.Above){qa=-23;ca=-12;}
                if(id==Shot.Veteran)
                {
                    float a=Ease(t,.22f,1.16f);
                    var elder=Crowd(4,Pos(-1.85f+.93f*a,.02f,6.98f-.61f*a),52,0,52*a);
                    elder.Reach(World(.53f,1.22f-.61f*a,7.81f),Ease(t,.11f,.67f));
                }
                if(id>=Shot.Blast && id<=Shot.Tracks)
                    Crowd(4,Pos(-1.72f,.274f,5.38f),68,0,84);
                if(id>=Shot.Alarm && id<=Shot.Shout)for(int i=5;i<9;i++)
                {
                    float depth=id==Shot.Salvo?26.65f-r.Progress*1.97f:id==Shot.Shout?15+2*t:27;
                    Crowd(i,Pos((i-5)*2.71f-3.41f,0,depth+i%2*1.67f),id==Shot.Shout?0:181);
                }
                if(id>=Shot.Tracks && id<=Shot.Counter)
                {
                    Crowd(2,Pos(1.66f,0,6.65f),-119,1);
                    float forward=id==Shot.Counter?Ease(t,0,3.79f):0;
                    var officer=Crowd(3,Pos(3.71f,0,6.98f+forward*7.33f),id==Shot.Counter?0:-104,id==Shot.Tracks?1:0);
                    if(id==Shot.Chief)officer.Reach(World(3.49f,1.69f,7.43f),.96f);
                    for(int i=0;i<2;i++)Crowd(i,Pos(5.56f-i*.93f,0,6.11f+forward*(7+i)),7,1-forward);
                }
                if(id>=Shot.Last)
                {
                    qp=Pos(1.68f,0,3.81f);cp=Pos(-2.16f,0,6.62f);
                    qa=id==Shot.Basketball?-123:id==Shot.Cornered?76:-11;
                    ca=id==Shot.Saved?141:-9;
                    ql=id==Shot.Basketball?.46f:0;cl=1;
                    for(int i=6;i<9;i++)Crowd(i,Pos(-3+(i-6)*3.8f,0,9.661f+(i%2)*1.45f),184);
                    if(id==Shot.Grapple)
                    {
                        var opponent=Crowd(5,Pos(.35f,0,3.91f),180,0,7+r.Progress*2.4f);
                        opponent.Reach(World(.39f,1.32f,3.24f),1);
                    }
                }
            }
            else
            {
                qp=Pos(.477f,0,3.54f);cp=Pos(-1.67f,0,2.68f);
                qa=-80;ca=-58;ql=cl=.53f;
                if(id==Shot.Retreat)
                {
                    float u=Mathf.Clamp01((3.3f-z)/8.5f);
                    qp=Pos(-2+2.38f*u,0,Mathf.Max(-6.91f,z-1.84f));
                    cp=Pos(.56f+2.39f*u,0,Mathf.Max(-6.48f,z-2.85f));
                    qa=ca=163;ql=cl=0;
                }
                if(id>=Shot.Hit)
                {
                    cp=Pos(3.75f,0,-6.61f);ca=-37;cl=1;
                    qp=Pos(-.62f,0,-6.82f);qa=-33;ql=0;
                    if(id>=Shot.TurnBack)
                    {
                        float travel=id==Shot.TurnBack?Mathf.Clamp01((z+7.13f)/5.44f):1;
                        qp=Vector3.Lerp(qp,Pos(-5.87f,0,.59f),travel);
                        qa=-37+travel*138;ql=Ease(travel,.73f,.27f);
                    }
                    if(id==Shot.Pair||id==Shot.Lift)
                    {
                        var k=id==Shot.Pair?Ease(t,.27f,2.17f):1;
                        ql=1-k;qa=101+37*k;
                        qp.z+=.06f*k;
                    }
                }
                if(id==Shot.Entrance)
                {
                    float travel=Mathf.Clamp01((-z-.7f)/6.68f);
                    qp=Pos(Mathf.Lerp(-5.87f,.52f,travel),0,Mathf.Max(-12.53f,z-1.84f));
                    if(travel<.38f)qp.z=Mathf.Lerp(.59f,z-1.84f,travel/.38f);
                    qa=travel<.84f?138:180;ql=0;
                    float last=Ease(travel,.52f,.47f);
                    cp=Pos(3.75f-last*1.52f,0,-6.61f-Mathf.Max(0,-z-4.6f)*last);
                    ca=Mathf.Lerp(-37,-183,last);cl=1-last;
                }
                if(id>=Shot.Hall)
                {
                    qp=Pos(-.033f,.016f,-13.81f);cp=Pos(2.924f,.016f,-11.73f);
                    qa=65;ca=-58;ql=cl=0;
                }
            }
            Perform(qu,qp,qa,ql,clock,dt);Perform(cai,cp,ca,cl,clock+.376f,dt);
            if(id==Shot.Cai || id==Shot.Approach && r.Brief)
                cai.Reach(cai.chest.position+cai.body.forward*.49f+Vector3.up*.068f,1);
            if(id==Shot.Support || id==Shot.Withdraw)
                LinkArm(cai,background[2].root.position+Vector3.up*(1.22f-cl*.41f));
            if(id==Shot.Above || id==Shot.Rotors || id==Shot.Hit)
            {
                qu.head.rotation=Quaternion.AngleAxis(-31,qu.body.right)*qu.head.rotation;
                cai.head.rotation=Quaternion.AngleAxis(-34,cai.body.right)*cai.head.rotation;
            }
            if(id==Shot.Basketball)BendOver(qu,10+Mathf.Sin(clock*4)*2);
            if(id>=Shot.Hall)
            {
                qu.legs.Sit(qu.body,.157f);cai.legs.Sit(cai.body,-.12f);
                BendOver(qu,13);BendOver(cai,26);
                qu.Reach(qu.body.TransformPoint(Pos(.19f,.45f,.36f)),1);
                qu.ReachLeft(qu.body.TransformPoint(Pos(-.22f,.16f,.08f)),1);
                cai.Reach(cai.body.TransformPoint(Pos(.18f,.35f,.35f)),1);
                cai.ReachLeft(cai.body.TransformPoint(Pos(-.14f,.54f,.42f)),1);
            }
            if(id>=Shot.Yard && id<=Shot.Shout)
            {
                var officer=Crowd(3,leader,id<=Shot.Orders?137:16);
                if(id==Shot.Orders || id==Shot.Yard)officer.Reach(World(5.92f,1.68f,6.62f),.93f);
                Crowd(4,Pos(-2.14f,0,6.7f),19,.68f);
            }
            if(id<=Shot.Yard)
                for(int i=0;i<3;i++)Crowd(6+i,Pos(-5.68f-i*1.33f,0,6.49f),36,1);
            if(id==Shot.Entrance || id==Shot.Lift || id==Shot.Hit || id==Shot.Jump || id==Shot.Wreck)armed=true;
            Show(props[0],armed && id<=Shot.Cornered);
            Show(props[1],armed && id!=Shot.Support && id!=Shot.Withdraw);
            if(props[0].gameObject.activeSelf)Hold(qu,0,id==Shot.Basketball?38:4,4);
            if(props[1].gameObject.activeSelf)Hold(cai,1,id==Shot.Cornered?16:2,-7);
            if(id>=Shot.Li) TankCrew(r,clock,dt);
            else {Show(li.body,false);Show(fan.body,false);Show(setParts["Atlas"],false);}
            for(int i=0;i<background.Length;i++)
                if((castMask&(1<<i))==0)Show(background[i].root,false);
        }

        void TankCrew(StoryRun r,float clock,float dt)
        {
            var shot=r.Now.shot;
            float t=r.Time;
            Vector3 left=relief+ring*Pos(.707f,1.88f,-.178f);
            Vector3 right=relief+ring*Pos(-.707f,1.934f,-.178f);
            var groundLi=Pos(-3.54f,0,.17f);var groundFan=Pos(-5.26f,0,.46f);
            Vector3 lp=left,fp=right;
            float ly=44,fy=49,ll=0,fl=0,fall=0;
            if(shot==Shot.Li)
            {
                float start=Ease(t,0,.83f);
                lp.y-=.51f*(1-start);
                fp.y-=.52f*(1-start);
            }
            if(shot==Shot.Jump)
            {
                // Stagger the exits and follow a constant-gravity arc. The knees
                // compress at takeoff and again as the feet meet the ground.
                float a=Mathf.Clamp01((t-.47f)/.94f),b=Mathf.Clamp01((t-.91f)/.97f);
                lp=Vector3.Lerp(left,Pos(-4.738f,.02f,2.22f),a)+Vector3.up*(4.905f*.94f*.94f*a*(1-a));
                fp=Vector3.Lerp(right,Pos(-6.26f,.02f,2.06f),b)+Vector3.up*(4.905f*.97f*.97f*b*(1-b));
                ly=145;fy=161;
                ll=.41f*Ease(t,.12f,.3f)*(1-Ease(a,0,.23f))+.26f*Mathf.Sin(a*Mathf.PI)+Ease(t,1.37f,.18f);
                fl=.4f*Ease(t,.54f,.3f)*(1-Ease(b,0,.23f))+.25f*Mathf.Sin(b*Mathf.PI)+Ease(t,1.85f,.18f);
                fall=.78f*Ease(t,1.34f,.38f);
            }
            if(shot==Shot.Wreck)
            {
                float a=Mathf.Clamp01((t-.04f)/.71f),b=Mathf.Clamp01((t-.12f)/.79f);
                lp=Vector3.Lerp(Pos(-4.738f,.02f,2.22f),groundLi,a)+Vector3.up*(2.47f*a*(1-a));
                fp=Vector3.Lerp(Pos(-6.26f,.02f,2.06f),groundFan,b)+Vector3.up*(3.06f*b*(1-b));
                ly=149;fy=-97;ll=fl=1;fall=.94f;
            }
            if(shot>=Shot.TurnBack)
            {
                lp=groundLi;fp=groundFan;ly=151;fy=-91;
                ll=shot==Shot.TurnBack?1:shot==Shot.Help?1-Ease(r.Progress,0,2.15f):0;
                fl=shot<Shot.Pair?1:shot==Shot.Pair?1-Ease(t,.27f,2.17f):0;
                fall=.9f;
                if(shot==Shot.Pair || shot==Shot.Lift)
                {
                    float u=shot==Shot.Pair?Ease(t,.27f,2.17f):1;
                    fy=Mathf.Lerp(238,156,u);fp.z+=.192f*u;
                }
            }
            if(shot==Shot.Entrance)
            {
                float k=Ease(-r.Z,3,4);
                var forward=new Vector3(1.45f-r.X,0,-11.8f-r.Z).normalized;
                var side=Vector3.Cross(Vector3.up,forward);
                lp=Pos(r.X,0,r.Z)+forward*.48f+side*.49f;
                lp.x=Mathf.Clamp(lp.x,-4.21f,2.73f);
                if(r.Z< -7.1f)lp.x=Mathf.Clamp(lp.x,.17f,2.73f);
                fp=qu.body.localPosition+Pos(.59f,0,.063f);
                ly=Angle(forward);fy=138+42*k;fall=.7f;
            }
            if(shot>=Shot.Hall)
            {
                lp=Pos(2.935f,.016f,-13.68f);ly=-58;
                fp=Pos(-.048f,.016f,-11.84f);fy=76;ll=fl=0;fall=.44f;
            }
            Perform(li,lp,ly,ll,clock+.146f,dt);
            Perform(fan,fp,fy,fl,clock+.751f,dt);
            if(shot>=Shot.Hall)
            {
                fan.legs.Sit(fan.body,.127f);li.legs.Sit(li.body,-.154f);
                fan.head.rotation=Quaternion.AngleAxis(13,fan.body.right)*fan.head.rotation;
                li.head.rotation=Quaternion.AngleAxis(16,li.body.right)*li.head.rotation;
            }
            if(shot==Shot.Pair || shot==Shot.Entrance || shot==Shot.Lift)
                fan.chest.rotation=Quaternion.AngleAxis(-13,fan.body.forward)*fan.chest.rotation;
            BendOver(fan,8+14*fall);
            BendOver(li,3+17*fall+Mathf.Sin(clock*4.7f)*2);
            Tablet();
            if(shot==Shot.Li)
            {
                var point=li.head.position+li.body.right*(.39f+.095f*Mathf.Sin(clock*8))+
                    Vector3.up*(.22f+.068f*Mathf.Sin(clock*6))+li.body.forward*.21f;
                LinkArm(li,point,Ease(t,.2f,.57f));
            }
            if(shot==Shot.Jump)
            {
                float brace=Ease(t,.4f,.3f)*(1-Ease(t,1.44f,.36f));
                li.Reach(li.chest.position+li.body.right*.6f+Vector3.up*.12f,brace);
                li.ReachLeft(li.chest.position-li.body.right*.58f+li.body.forward*.21f,brace);
            }
            if(shot==Shot.Help)
                LinkArm(li,World(r.X,1.16f,r.Z),1-ll);
            if(shot>=Shot.Pair && shot<=Shot.Entrance)
            {
                LinkArm(qu,fan.chest.position,1);
                if(shot==Shot.Entrance)LinkArm(li,World(r.X,1.203f,r.Z+.088f));
            }
            if(shot>=Shot.Hall)
            {
                var wrist=li.chest.position+li.body.forward*.274f-Vector3.up*.17f;
                li.Reach(wrist+li.body.right*.013f,1);
                li.ReachLeft(wrist+li.body.right*.096f-Vector3.up*.117f,1);
            }
        }
    }
}
