using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using Object=UnityEngine.Object;
using Set=Northline.StoryRun.Set;
using Act=Northline.StoryRun.Action;

namespace Northline
{
    // Interiors are self-contained dramatized sets. Only the last walk takes place on the original campus.
    internal sealed partial class StoryStage : System.IDisposable
    {
        readonly GameObject root;
        readonly Mesh cube;
        readonly Shader shader;
        readonly Dictionary<int,Material> palette=new Dictionary<int,Material>();
        readonly Set room;
        readonly System.Random random=new System.Random(192);
        readonly List<Transform> dust=new List<Transform>();
        GameObject companion, patrol;
        AnimationClip rest,walk,run,guard;
        Transform cabinet, mug, glasses, planter;
        float lead, gait;
        public const float OutsideYaw=-90;
        const int Wall=0xb9ae98, Ink=0x17232e, Tile=0x696c6a, Metal=0x3a4851, Wood=0x78543d,
                  Paper=0xc5baa1, Blue=0x305673, Green=0x225349, Amber=0xf19a48, Light=0xa8c8da;
        public Vector3 World(float x,float y,float z) => root.transform.TransformPoint(new Vector3(x,y,z));
        float Random(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        Material Paint(int rgb,bool glow)
        {
            int id=rgb+(glow?0x1000000:0);
            if(palette.TryGetValue(id,out var mat)) return mat;
            mat=new Material(shader);
            mat.SetColor("_Tint",new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,glow?1.5f:0));
            palette.Add(id,mat);return mat;
        }
        Transform Box(float x,float y,float z,float w,float h,float l,int color,bool glow=false)
        {
            var t=new GameObject("Set piece").transform;
            t.SetParent(root.transform,false);t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,l);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=cube;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=Paint(color,glow);r.shadowCastingMode=ShadowCastingMode.Off;
            return t;
        }
        GameObject Model(string name,float x,float z,float angle)
        {
            var prefab=Resources.Load<GameObject>(name);
            if(!prefab)return null;
            var obj=Object.Instantiate(prefab,root.transform,false);
            var t=obj.transform;t.localPosition=new Vector3(x,0,z);
            t.localRotation=Quaternion.Euler(0,angle,0)*t.localRotation;
            foreach(var a in obj.GetComponentsInChildren<Animation>())a.enabled=false;
            foreach(var a in obj.GetComponentsInChildren<Animator>())a.enabled=false;
            foreach(var r in obj.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen=true;
            return obj;
        }
        void Shell(float w,float len)
        {
            Trim(w,len);
            Box(0,-.1f,len*.5f,w*2,.2f,len+2,Tile);
            Box(0,3.66f,len*.5f,w*2,.18f,len+2,Wall);
            for(int i=0;i<=len;i++)
            {
                Box(0,.002f,i,2*w,.004f,.009f,Metal);
                Box(0,3.55f,i,2*w,.025f,.034f,Metal);
                if(i%3==1)
                {
                    Box(0,3.51f,i,.47f,.11f,1.36f,Metal);
                    Box(0,3.443f,i,.4f,.03f,1.28f,Light,i%2==1);
                }
            }
            for(int j=-(int)w;j<=w;j++)Box(j,.004f,len/2,.012f,.003f,len+1,Metal);
            for(int side=-1;side<=1;side+=2)
            {
                float a=w*side;
                if(room==Set.Stairs && side==1)
                {
                    Box(a,1.8f,4.56f,.18f,3.6f,11.08f,Wall);
                    Box(a,1.8f,13.62f,.18f,3.6f,1.1f,Wall);
                    continue;
                }
                Box(a,1.8f,len*.5f,.16f,3.6f,len+2,Wall);
                Box(a-side*.1f,.56f,len*.5f,.08f,1.12f,len+1,0x8a8877);
                Box(a-side*.15f,1.13f,len*.5f,.06f,.05f,len+1,Ink);
                Box(a-side*.15f,.11f,len*.5f,.06f,.22f,len+1,Ink);
                for(float z=1.5f;z<len-1;z+=3)
                {
                    if(side==-1 || room==Set.Bridge)
                    {
                        Box(a-side*.11f,2.14f,z,.1f,1.94f,2.36f,Ink);
                        for(int j=-1;j<=1;j++)
                            Box(a-side*.18f,2.14f,z+j*.756f,.04f,1.8f,.69f,Glass,true);
                        Box(a-side*.21f,2.7f,z,.04f,.05f,2.3f,Metal);
                        Box(a-side*.17f,1.16f,z,.35f,.06f,2.45f,Wall);
                    }
                    else
                    {
                        Box(a-.18f,1.17f,z,.1f,2.34f,1.26f,0x2c2525);
                        Box(a-.24f,1.65f,z,.032f,.72f,.43f,Metal);
                        Box(a-.25f,1,z-.4f,.05f,.05f,.25f,Paper);
                        Box(a-.23f,2.59f,z,.07f,.22f,.8f,Blue);
                    }
                }
            }
            Box(0,1.8f,-.68f,2*w,3.6f,.15f,Wall);
            Box(0,1.8f,len,2*w,3.6f,.19f,Wall);
            Box(0,1.23f,len-.11f,2,2.5f,.16f,Ink);
            Box(0,2.87f,len-.14f,.82f,.27f,.12f,0x38d996,true);
            for(int i=0;i<(room==Set.Bridge?11:28);i++)
                Box(Random(-w+.4f,w-.4f),.012f+.0007f*i,Random(0,len),.215f,.003f,.3f,i%3==0?Tile:Paper).localRotation=Quaternion.Euler(0,Random(0,179),0);
            for(int i=0;i<45;i++) dust.Add(Box(Random(-w,w),Random(.25f,3.4f),Random(0,len),.012f,.006f,.012f,Paper,true));
        }
        void Cabinet(float x,float z,float h)
        {
            Box(x,h/2,z,1.36f,h,.6f,Metal);
            for(int i=0;i<4;i++)
            {
                Box(x,h*(i+.5f)/4,z-.302f,1.28f,h/4-.03f,.04f,0x677077);
                Box(x,h*(i+.59f)/4,z-.34f,.32f,.049f,.04f,Ink);
            }
        }
        void Classroom()
        {
            Shell(4.8f,12);
            for(int side=-1;side<=1;side+=2)
            {
                Box(2.55f*side,1.8f,11.79f,2.69f,1.44f,.09f,Green);
                for(int j=0;j<9;j++) Box(2.55f*side,1.33f+j*.11f,11.736f,Random(.5f,1.92f),.008f,.01f,Paper);
                for(int j=0;j<5;j++)for(int col=0;col<2;col++)
                {
                    float x=(1.97f+col*1.35f)*side,z=1.5f+j*1.99f;
                    var desk=Model("Desk",x,z,Random(-33,33));
                    if(desk && (j+col)%3==0)
                    {
                        desk.transform.Rotate(0,0,73,Space.Self);
                        desk.transform.localPosition+=Vector3.up*.41f;
                    }
                    if(!desk) Box(x,.56f,z,.95f,.68f,.77f,Wood);
                    for(int k=0;k<3;k++)
                        Box(x+Random(-.5f,.5f),.12f,z+.63f,.47f,.24f,.29f,Tile).localRotation=Quaternion.Euler(15,Random(0,179),12);
                }
            }
            for(int i=0;i<7;i++)Box(Random(-3,3),3.15f,Random(1,10),.024f,Random(.43f,1.55f),.025f,Ink);
        }
        void Stairs()
        {
            Shell(2.91f,14);
            Box(4.1f,-.07f,11.54f,3,.14f,6,Tile);
            Box(5.5f,1.8f,11.54f,.15f,3.6f,6,Wall);
            Box(4.15f,3.6f,11.54f,3,.12f,6,Wall);
            for(int i=-1;i<=1;i+=2)
            {
                Box(4.18f,1.8f,11.55f+i*2.13f,2.8f,3.6f,.15f,Wall);
                Box(4.18f,1.18f,11.55f+i*1.82f,2.45f,.05f,.55f,Metal);
                for(int j=0;j<5;j++) Box(4.2f,.125f+j*.2f,11.55f+i*1.78f,2.12f,.19f,.64f,j%2==0?Blue:Green);
                Box(i*1.2f,.5f,13.41f,.05f,1.2f,.04f,Metal).Rotate(0,0,i*29);
            }
            for(int j=0;j<8;j++)
                Box(Random(-1.8f,1.8f),Random(.06f,.51f),13.47f,.84f,.42f,.77f,Tile).Rotate(23,Random(0,60),36);
            Box(-2.65f,1.25f,6.7f,.14f,2.5f,1.86f,Ink);
            Box(-2.55f,2.82f,6.7f,.07f,.22f,.73f,0x38d996,true);
        }
        void Lab()
        {
            Shell(4.1f,15.6f);
            for(int i=0;i<5;i++)for(int k=-1;k<=1;k+=2)
            {
                float x=k*2.63f,z=2.3f+i*2.5f;
                Box(x,.48f,z,2.18f,.9f,1.22f,Green);
                Box(x,.97f,z,2.3f,.09f,1.29f,Ink);
                Box(x+k*.64f,1.24f,z,.04f,.44f,.05f,Metal);
                Box(x+k*.54f,1.45f,z,.24f,.04f,.04f,Metal);
                for(int j=0;j<5;j++)
                {
                    float xx=x+Random(-.87f,.87f),zz=z+Random(-.45f,.45f);
                    Box(xx,1.12f,zz,.12f,.21f,.12f,j%2==0?Wood:Light);
                    Box(xx,1.25f,zz,.07f,.069f,.07f,Ink);
                }
            }
            cabinet=Box(0,.65f,15.15f,2.88f,1.5f,.65f,Metal);
            cabinet.Rotate(6,0,-8);
        }
        void Office()
        {
            Shell(4.35f,15.6f);
            for(int k=0;k<5;k++)
            {
                Cabinet(2.57f,2.5f+2.7f*k,1.55f);
                if(k!=1)Cabinet(-2.62f,1.9f+2.73f*k,2.26f);
            }
            Box(-2.42f,.49f,4.5f,1.77f,.76f,1.17f,Wood);
            mug=Box(-1.69f,1.02f,4.27f,.085f,.28f,.085f,Light);
            Box(-.57f,1.95f,15.3f,2.58f,2.04f,.11f,Light,true);
            Box(-.57f,.92f,15.2f,2.79f,.08f,.37f,Metal);
            Box(1.63f,.21f,2.15f,.45f,.18f,.38f,Ink);
            for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2)
            {
                Box(1.63f+k*.24f,.28f,2.15f+j*.23f,.36f,.032f,.08f,Metal);
                Box(1.63f+k*.24f,.32f,2.15f+j*.23f,.043f,.04f,.055f,k<0?0xd82e27:0x1acf8a,true);
            }
        }
        void Yard()
        {
            planter=Box(-.91f,.47f,26.4f,3.42f,.94f,.89f,Tile);
            Box(-.91f,.93f,26.4f,3.45f,.12f,.94f,Wall);
            for(int i=0;i<17;i++)Box(Random(-2.46f,.72f),1,26.4f,.22f,Random(.12f,.48f),.28f,Green).Rotate(23,43,12);
            // Only the rear silhouette is visible through the smoke.
            Box(0,1.38f,45.7f,2.45f,1.95f,1.52f,0x242d2c);
            for(int k=-1;k<=1;k+=2)
            {
                Box(.52f*k,1.69f,44.9f,.78f,.46f,.1f,Ink);
                Box(k,1.03f,44.87f,.22f,.15f,.15f,Amber,true);
                Box(k,.44f,45.5f,.37f,.85f,.84f,Ink);
            }
            Box(0,1.8f,44.87f,.03f,1.32f,.11f,Ink);
            Box(0,.52f,44.69f,2.45f,.18f,.51f,Ink);
            glasses=Spectacles(root.transform);
            glasses.localPosition=new Vector3(1.48f,.04f,24);
            glasses.localRotation=Quaternion.Euler(-3,24,5);
        }
        Transform head,frames;
        readonly Dictionary<string,Transform> rig=new Dictionary<string,Transform>();
        GroundedPose lowPose;
        float posture, heading, lateral=.72f, walking;
        bool first=true;
        void Bend(string bone,Vector3 axis,float degrees)
        {
            var t=rig[bone];
            t.rotation=Quaternion.AngleAxis(degrees,axis)*t.rotation;
        }
        void Arms(Transform tr,string side,float x,float y,float z,float weight)
        {
            Transform shoulder=rig["Arm"+side];
            GroundedPose.Solve(shoulder,rig["Forearm"+side],rig["Hand"+side],
                shoulder.position+tr.right*x+Vector3.up*y+tr.forward*z,
                tr.right*(Vector3.Dot(shoulder.position-tr.position,tr.right)<0?-1:1)-tr.up*1.5f-tr.forward*.2f,weight);
        }
        bool canPose;
        Mesh frameMesh;
        Vector3 headSize;
        // One black acetate frame shared by the animated face and the dropped prop.
        // Shape it in local metres with Y up, temples extending along -Z.
        Transform Spectacles(Transform parent)
        {
            if(!frameMesh)
            {
                var segments=new List<CombineInstance>();
                System.Action<Vector3,Vector3,float> bar=(a,b,w)=>
                {
                    var direction=b-a;
                    segments.Add(new CombineInstance {
                        mesh=cube,transform=Matrix4x4.TRS((a+b)*.5f,Quaternion.FromToRotation(Vector3.forward,direction),
                            new Vector3(w,w,direction.magnitude+w*.5f))
                    });
                };
                for(int side=-1;side<=1;side+=2)
                {
                    var prev=Vector3.zero;
                    for(int j=0;j<=40;j++)
                    {
                        float t=j*Mathf.PI/20, u=Mathf.Cos(t), v=Mathf.Sin(t);
                        float x=.038f+.030f*Mathf.Sign(u)*Mathf.Sqrt(Mathf.Abs(u));
                        float y=.021f*Mathf.Sign(v)*Mathf.Sqrt(Mathf.Abs(v));
                        var point=new Vector3(side*(x+y*.07f),y,.004f-x*x*2.55f);
                        if(j!=0)bar(prev,point,y>.01f?.0041f:.0028f);
                        prev=point;
                    }
                    bar(new Vector3(side*.068f,.01f,-.008f),new Vector3(side*.081f,.013f,-.05f),.0045f);
                    bar(new Vector3(side*.081f,.013f,-.05f),new Vector3(side*.087f,.01f,-.132f),.004f);
                    bar(new Vector3(side*.087f,.01f,-.132f),new Vector3(side*.083f,-.012f,-.154f),.004f);
                }
                bar(new Vector3(-.009f,.007f,.004f),new Vector3(.009f,.007f,.004f),.004f);
                frameMesh=new Mesh {name="Black frames"};
                frameMesh.CombineMeshes(segments.ToArray());
            }
            var tform=new GameObject("Spectacles").transform;
            tform.SetParent(parent,false);
            tform.gameObject.AddComponent<MeshFilter>().sharedMesh=frameMesh;
            tform.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(0x090a0e,false);
            return tform;
        }
        Quaternion[] sampled;
        void BlendWalk(AnimationClip clip,float amount)
        {
            int k=0;
            var hips=rig["Hips"];
            Vector3 basePos=hips.localPosition;
            foreach(var bone in rig.Values)sampled[k++]=bone.localRotation;
            clip.SampleAnimation(companion,gait*clip.length);
            k=0;
            foreach(var bone in rig.Values)
                bone.localRotation=Quaternion.Slerp(sampled[k++],bone.localRotation,amount);
            hips.localPosition=Vector3.Lerp(basePos,hips.localPosition,amount);
        }
        void FitCompanion()
        {
            // Keep the shared rig, clips and multiplayer prefab unmodified.
            companion.transform.localScale=Vector3.one*.954f;
            lowPose=new GroundedPose(companion,rest);
            foreach(var bone in companion.GetComponentsInChildren<Transform>())
                rig[bone.name]=bone;
            sampled=new Quaternion[rig.Count];
            rig.TryGetValue("Head",out head);
            canPose=true;
            foreach(string bone in new[]{"HandL","ForearmL","FootL","FootR","ThighL","ThighR","ShinL","ShinR","Spine","Neck","ArmL","ArmR","ForearmR","HandR"})
                canPose&=rig.ContainsKey(bone);
            if(head)
            {
                headSize=Vector3.Scale(head.localScale,new Vector3(1.025f,1,1.015f));
                frames=Spectacles(head);
                // In the Varsity bind pose head-local +Z points up, -Y points forward.
                frames.localPosition=new Vector3(0,-.137f,.143f);
                frames.localScale=new Vector3(1.11f,1.045f,1.04f);
                frames.localRotation=Quaternion.Euler(90,0,0)*Quaternion.AngleAxis(-4,Vector3.forward);
            }
            foreach(var r in companion.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var original=materials[i];
                    if(!original || (original.name!="Hair" && original.name!="Warmup"))continue;
                    bool isHair=original.name=="Hair";
                    var material=Paint(isHair?0xd2d4d5:0xe3ebfb,false);
                    var source=original.HasProperty("baseColorTexture") ? original.GetTexture("baseColorTexture") : original.mainTexture;
                    if(source)
                    {
                        material.SetTexture("_ClothMap",source);
                        material.EnableKeyword(isHair?"STORY_HAIR":"STORY_JACKET");
                    }
                    materials[i]=material;
                }
                r.sharedMaterials=materials;
            }
        }
        public StoryStage(Set s)
        {
            room=s;
            root=new GameObject("Story | "+s);
            var p=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube=p.GetComponent<MeshFilter>().sharedMesh;
            p.SetActive(false);Object.Destroy(p);
            shader=Resources.Load<Shader>("StorySurface");
            root.transform.position=new Vector3(0,1200,0);
            drum=Shape(PrimitiveType.Cylinder);ball=Shape(PrimitiveType.Sphere);
            switch(s)
            {
                case Set.Classroom:Classroom();break;
                case Set.Stairs:Stairs();break;
                case Set.Bridge:
                    Shell(2.12f,23);
                    Box(-1.42f,.24f,12.7f,.62f,.45f,.35f,Blue).Rotate(5,16,11);
                    Box(-1.42f,.47f,12.7f,.28f,.04f,.12f,Ink);
                    break;
                case Set.Lab:Lab();break;
                case Set.Office:Office();break;
                case Set.Yard:
                    root.transform.SetPositionAndRotation(new Vector3(-16,.04f,70.2f),Quaternion.Euler(0,OutsideYaw,0));
                    Yard();break;
            }
            companion=Model("StoryLiu",.6f,4,0);
            if(companion)
            {
                foreach(var c in Resources.LoadAll<AnimationClip>("StoryLiu"))
                {
                    if(c.name=="Rest")rest=c;
                    if(c.name=="Walk")walk=c;
                    if(c.name=="Run")run=c;
                }
                FitCompanion();
            }
            if(s==Set.Stairs||s==Set.Office||s==Set.Lab)
            {
                patrol=Model("Soldier",0,10,0);
                foreach(var clip in Resources.LoadAll<AnimationClip>("Soldier"))if(clip.name=="Walk")guard=clip;
            }
            Decorate(s);
            lead=4;
            Physics.SyncTransforms();
        }

        public void Tick(StoryRun r,float clock,float dt,float flash)
        {
            var a=r.Now.action;
            float t=r.Brief?0:r.Time;
            float scan=a==Act.Cross?r.Scan:a==Act.Hide?11.5f+Mathf.Cos(t*.66f)*4:room==Set.Office?9+4*Mathf.Sin(clock*1.25f):-10;
            var effect=new Vector4(scan,flash,room==Set.Yard?1:0,clock);
            foreach(var m in palette.Values)m.SetVector("_Mist",effect);
            for(int i=0;i<dust.Count;i++)
            {
                var p=dust[i].localPosition;
                p.y=Mathf.Repeat(p.y-dt*(.08f+i*.002f),3.44f);dust[i].localPosition=p;
            }
            if(companion)
            {
                bool hurt=room==Set.Yard && (a==Act.Aid || a==Act.Carry || r.Now.art==2 || r.Now.sound==StoryRun.Sound.Crack);
                bool wait=room==Set.Classroom && a==Act.Interact;
                bool hiding=room==Set.Stairs && (a==Act.Hide || r.X>3);
                bool crossing=room==Set.Bridge;
                bool bend=hiding || crossing || a==Act.Cover || a==Act.Brace;
                bool pushing=room==Set.Lab && r.Now.z>14;
                float wanted=wait?3.77f:Mathf.Min(StoryRun.Length(room)-1.15f,r.Z+3.0f);
                if(room==Set.Yard)wanted=Mathf.Min(a==Act.Cover || a==Act.Brace?23.5f:24.6f,wanted);
                if(hiding)wanted=12.47f;
                if(pushing)wanted=Mathf.Min(14.14f,r.Z+1.4f);
                float step=dt*(room==Set.Yard?5.4f:crossing?1.77f:3.6f);
                var dest=new Vector2(hiding?3.41f:room==Set.Yard?1.65f:wait?.41f:crossing?.45f:.78f,wanted);
                var old=new Vector2(lateral,lead);
                var point=first?dest:Vector2.MoveTowards(old,dest,step);
                var delta=point-old;
                lateral=point.x;lead=point.y;
                var tr=companion.transform;
                float speed=dt>.00001f && !first?delta.magnitude/dt:0;
                bool moving=speed>.08f && !hurt;
                float desired=hiding?-104:wait?196:crossing || pushing?0:moving?Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg:
                    (a==Act.Cover || a==Act.Brace?15:Mathf.Atan2(r.X-lateral,r.Z-lead)*Mathf.Rad2Deg);
                if(first){heading=desired;posture=bend && !crossing?1:0;}
                heading=Mathf.MoveTowardsAngle(heading,desired,dt*350);
                first=false;
                posture=Mathf.MoveTowards(posture,bend?1:0,dt*3.85f);
                float low=Mathf.SmoothStep(0,1,posture);
                tr.localPosition=new Vector3(lateral,hurt?.32f:0,hurt?24.7f:lead);
                tr.localRotation=Quaternion.Euler(hurt?-83:0,hurt?177:heading,0);
                bool sprint=speed>4.5f;
                var clip=sprint?run:walk;
                walking=Mathf.MoveTowards(walking,moving&&!bend?1:0,dt*6);
                gait=Mathf.Repeat(gait+delta.magnitude/(sprint?3.18f:1.83f),1);
                if(rest)rest.SampleAnimation(companion,hurt?0:Mathf.Repeat(clock,rest.length));
                if(clip && walking>0 && !hurt)BlendWalk(clip,walking);
                if(canPose && !hurt)
                {
                    lowPose.Apply(tr,tr.rotation,low,dt);
                    float breath=Mathf.Sin(clock*3.1f);
                    Bend("Spine",tr.right,.78f*breath);
                    if(low>0)
                    {
                        // Counter-rotate the shoulders and alternate the reaching hand with the support leg.
                        float swing=lowPose.ArmSwing;
                        Bend("Chest",Vector3.up,low*(swing*7+breath*1.2f));
                        Bend("Spine",tr.forward,low*swing*2.2f);
                        Arms(tr,"L",-.059f,-.234f-.073f*swing,.251f-.151f*swing,low);
                        Arms(tr,"R",.057f,-.195f+.068f*swing,.297f+.133f*swing,low);
                        Bend("HandL",tr.right,low*(-11+8*swing));
                        Bend("HandR",tr.right,low*(-9-9*swing));
                        Bend("Neck",Vector3.up,low*(hiding?Mathf.Sin(clock*1.71f)*22:Mathf.Sin(clock*1.32f)*9));
                    }
                    if(wait)
                    {
                        float offer=Mathf.SmoothStep(.18f,1,Mathf.Clamp01(t*1.92f));
                        Bend("Spine",tr.right,offer*14);
                        Bend("Neck",tr.right,-8*offer);
                        Arms(tr,"R",.045f,-.076f+.018f*breath,.549f,offer);
                        Bend("HandR",tr.right,-28*offer);
                        Bend("Neck",tr.up,offer*3*breath);
                        Arms(tr,"L",.056f,-.35f,.174f,offer);
                    }
                    if(pushing && lead>13.5f)
                    {
                        float push=Mathf.SmoothStep(0,1,Mathf.Clamp01(r.Progress*3));
                        Bend("Spine",tr.right,17*push);
                        Arms(tr,"R",.04f,-.1f,.53f,push);
                        Arms(tr,"L",-.06f,-.022f,.52f,push);
                    }
                }
                if(hurt && a!=Act.Carry && canPose)
                {
                    Bend("Neck",tr.right,12);
                    Arms(tr,"R",.18f,-.313f,.208f,1);
                    Arms(tr,"L",-.118f,-.327f,.237f,1);
                }
                if(head)head.localScale=headSize;
                if(frames)frames.gameObject.SetActive(!hurt);
                companion.SetActive(!(room==Set.Classroom && a==Act.Hear));
            }
            UpdateSet(r,clock,dt);
            if(patrol)
            {
                bool hide=a==Act.Hide, office=room==Set.Office, lab=room==Set.Lab;
                patrol.SetActive(hide || office || (lab && (a==Act.Walk || a==Act.Struggle)));
                patrol.transform.localPosition=new Vector3(office?(a==Act.Escape?2.2f:.76f):-.44f,0,hide?15-t*1.5f:lab?11.7f:12);
                patrol.transform.localRotation=Quaternion.Euler(0,a==Act.Escape?-95:0,0);
                if(guard) guard.SampleAnimation(patrol,Mathf.Repeat(clock,guard.length));
            }
            if(cabinet && r.Now.z>14) cabinet.localPosition=new Vector3(r.Progress*.8f,.65f,15.15f);
            if(mug && a==Act.Distract && r.Progress>0)
            {
                float f=Mathf.Clamp01(r.Progress*2.1f);
                mug.localPosition=Vector3.Lerp(new Vector3(-1,1.35f,7),new Vector3(3,.14f,10),f)+Vector3.up*(3.6f*f*(1-f));
                mug.localRotation=Quaternion.Euler(0,0,455*f);
            }
            if(glasses)glasses.gameObject.SetActive(a==Act.Aid || r.Now.sound==StoryRun.Sound.Crack);
            if(planter && a==Act.Aid)planter.localRotation=Quaternion.Euler(0,0,7);
        }
        public void Dispose()
        {
            root.SetActive(false);Object.Destroy(root);
            if(frameMesh)Object.Destroy(frameMesh);
            foreach(var batch in staticMeshes)Object.Destroy(batch);
            foreach(var m in palette.Values) Object.Destroy(m);
        }
    }
}
