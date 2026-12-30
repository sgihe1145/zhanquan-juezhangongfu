using UnityEngine;
using Set=Northline.StoryRun.Set;
using K=Northline.StoryRun.PlayKind;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        Transform wing,beacon,skyRotor,skyTail,skyBody,convoy;
        Transform[] flurry;
        bool openAir;
        int fixedBatches;
        internal bool SetsAttached()
        {
            if(room==Set.Cloud)return true;
            if(fixedBatches<3)return false;
            for(int j=0;j<fixedBatches;j++)
                if(!root.transform.Find("Set dressing "+fixedBatchNames[j]))return false;
            return true;
        }
        readonly System.Collections.Generic.List<string> fixedBatchNames=new System.Collections.Generic.List<string>();
        Transform sled,strap;
        static bool DoubleCarry(StoryRun r)=>r.Episode==6 && r.Now.part==6 && r.Kind==K.Tow;
        void Wrist(int count)
        {
            // Close to the wrist, one strap per watch. Do not infer the identity in the photo.
            for(int i=0;i<count;i++)
            {
                var watch=Anchor("Band "+i);
                int start=root.transform.childCount;
                Part(0,0,0,.032f,.07f,.072f,i%2==0?Ink:Metal);
                Part(0,.036f,0,.034f,.009f,.049f,Steel);
                Part(0,.042f,0,.03f,.003f,.044f,i==1?Light:Ink);
                Bundle(start,watch);
                watch.position=Vector3.Lerp(li.palm.position,li.fore.position,(i+.65f)/8.5f);
                watch.rotation=Quaternion.FromToRotation(Vector3.right,li.fore.position-li.palm.position);
                watch.SetParent(li.fore,true);
            }
        }

        void Landscape(int episode)
        {
            var model=Model("DefenceSet",0,0,0);
            finish=new Material(Resources.Load<Shader>("DefenceSurface"));
            finish.SetTexture("_LightField",Resources.Load<Texture2D>("DefenceLight"));
            finish.SetTexture("_Grain",Resources.Load<Texture2D>("dirty_concrete_diff"));
            finish.SetTexture("_Plate",Resources.Load<Texture2D>("DefenceSign"));
            foreach(var m in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                m.sharedMaterial=finish;m.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                string n=m.name;
                bool show=n=="Ground" || n=="District" && room!=Set.Cloud ||
                    n=="Trees" && room==Set.Field || n=="Column" && room==Set.Field ||
                    (n=="Aircraft" || n=="Tail" || n=="Rotor") && episode==5 && (room==Set.Cloud || room==Set.Bank);
                m.enabled=show;
                if(n=="Column")convoy=m.transform;
                if(n=="Aircraft")skyBody=m.transform;
                if(n=="Tail")skyTail=m.transform;
                if(n=="Rotor")skyRotor=m.transform;
            }
            if(room==Set.Field)
            {
                convoy.localPosition=Pos(5,0,14);convoy.localRotation=Quaternion.Euler(0,-114,0);
                for(int j=0;j<2;j++)
                {
                    var next=Object.Instantiate(convoy,root.transform,false);
                    next.localPosition=Pos(-7+6*j,0,19+j*3);next.localRotation=Quaternion.Euler(0,145+j*37,0);
                }
            }
        }
        void ConsoleBay(float x,float z,bool monitor)
        {
            Part(x,.43f,z,1.51f,.86f,.73f,Metal);Part(x,.88f,z,1.59f,.065f,.78f,Maple);
            for(int j=0;j<3;j++)
            {
                Part(x,.19f+j*.25f,z-.37f,1.46f,.235f,.025f,0x516263);
                Part(x,.25f+j*.25f,z-.405f,.25f,.035f,.045f,Steel);
            }
            if(!monitor)
            {
                Book(x-.37f,.942f,z,-13);
                for(int i=0;i<9;i++)Part(x+.17f,.92f+i*.003f,z,.26f,.003f,.31f,Paper,Random(-18,18));
                return;
            }
            Part(x,1.27f,z+.12f,1.26f,.73f,.25f,Ink);
            Part(x,1.28f,z-.01f,1.11f,.586f,.018f,0x20404a);
            for(int j=0;j<11;j++)
            {
                Part(x-.5f+j*.1f,1.28f,z-.022f,.003f,.56f,.004f,0x6f9792);
                Part(x,1.03f+j*.05f,z-.023f,1.06f,.003f,.004f,0x6f9792);
                Part(x-.47f+j*.09f,1.2f+Random(-.09f,.2f),z-.036f,.029f,.024f,.006f,Amber);
                for(int k=0;k<3;k++)Part(x-.43f+j*.081f,.94f,z-.13f-k*.077f,.069f,.033f,.063f,k==1?Metal:Steel);
            }
        }
        void Interior()
        {
            // Search starts at z=1 and the tracking eye is 2.15 m behind.
            // Leave space before the very first input, including after a retry.
            Shell(4,15,-1.8f);
            Part(0,1.8f,14.78f,8,3.6f,.2f,0x627071);
            for(int k=-1;k<=1;k+=2)
            {
                Part(.78f*k,1.36f,14.61f,1.53f,2.72f,.2f,Metal);
                Part(.78f*k,1.73f,14.48f,.72f,.75f,.04f,Ink);
                for(int i=0;i<5;i++)
                {
                    float z=i*2.7f+1.86f;
                    if(room==Set.Clinic)
                    {
                        float x=2.8f*k;
                        Part(x,.54f,z,1.66f,.18f,.92f,Paper);
                        Part(x+k*.58f,.69f,z,.45f,.11f,.78f,Chalk);
                        Part(x-k*.21f,.685f,z,1.04f,.12f,.956f,0x405854);
                        Pipe(Pos(x-k*.55f,.1f,z+.52f),Pos(x-k*.55f,2,z+.52f),.026f,Steel);
                        Part(x-k*.55f,1.72f,z+.52f,.14f,.23f,.07f,Light);
                        for(int b=-1;b<=1;b+=2)for(int c=-1;c<=1;c+=2)
                            Part(x+b*.76f,.27f,z+c*.39f,.05f,.54f,.05f,Steel);
                        Part(x,2.01f,z+1.18f,2,2.87f,.029f,0x769091);
                        for(int j=0;j<17;j++)Part(x-.91f+j*.115f,2.01f,z+1.145f,.048f,2.87f,.06f,0x839699);
                    }
                    if(room==Set.Cabin)
                    {
                        Part(2.94f*k,1.8f,z,1.67f,3.65f,2.67f,0x35474c);
                        Part(2.07f*k,1.59f,z,.082f,.66f,1.18f,Glass);
                        Part(1.84f*k,.37f,z,.61f,.63f,2.12f,0x293839);
                        Pipe(Pos(1.79f*k,0,z+1.21f),Pos(1.79f*k,3.6f,z+1.21f),.062f,Steel);
                    }
                    if(room==Set.Yellow)
                    {
                        Part(k*3.37f,1.81f,z,.71f,3.65f,.53f,0x967242,0,Random(-12,12));
                        Part(k*2.55f,3.22f,z,2.71f,.29f,.52f,Wall,0,Random(-24,24));
                    }
                }
            }
            if(room==Set.RadioRoom)
            {
                for(int i=-2;i<=2;i++)ConsoleBay(i*1.59f,11,true);
                for(int j=-1;j<=1;j+=2)for(int i=0;i<5;i++)
                    Part(3.84f*j,1.42f,2+i*2.54f,.15f,3,2.51f,Metal);
            }
            if(room==Set.Gallery){Plant(-3,12,1);Cabinet(3.41f,10,1.76f);}
            if(room==Set.Cabin || room==Set.RadioRoom)
            {
                for(int j=0;j<8;j++)
                {
                    float z=1+j*1.84f;
                    Part(0,3.28f,z,8,.61f,.16f,Ink);
                    Part(0,3.54f,z,8,.22f,1.83f,Metal);
                    Part(0,.012f,z,8,.024f,1.81f,0x343a3c);
                    if(j%2==0)Box(0,2.952f,z,1.26f,.034f,.15f,Light,true);
                    for(int k=-1;k<=1;k+=2)
                    {
                        for(int q=0;q<5;q++)Pipe(Pos(k*(1.1f+q*.115f),3.06f,z-1),Pos(k*(1.1f+q*.115f),3.06f,z+1),.079f,q==1?0x8d4823:Steel);
                        Part(.96f*k,.032f,z,.065f,.007f,1.76f,0xc69546);
                    }
                }
                if(room==Set.RadioRoom)
                    for(int i=0;i<3;i++)ConsoleBay((i-1)*1.68f,8.84f,true);
            }
            if(room==Set.Yellow)
            {
                for(int i=0;i<235;i++)
                {
                    int side=i%2==0?1:-1;
                    Part(side*Random(1.47f,3.91f),Random(0,.47f),Random(2,15),Random(.2f,1.1f),
                        Random(.1f,.56f),Random(.22f,.83f),i%3==0?0x9f6636:Wall,Random(-90,90),Random(-34,34));
                }
                for(int i=0;i<61;i++)Pipe(Pos(Random(-2.6f,2.6f),3.6f,Random(10.8f,14)),Pos(Random(-2.6f,2.6f),Random(1.6f,3.13f),12),.026f,Metal);
            }
            if(room!=Set.Yellow && room!=Set.Clinic)
            {
                ConsoleBay(-2.53f,4.52f,room==Set.RadioRoom);
                ConsoleBay(2.53f,7.56f,room!=Set.Cabin);
            }
        }
        void AboveClouds(int episode)
        {
            if(episode==7)
            {
                wing=Anchor("230731");
                int start=root.transform.childCount;
                Add(ball,Pos(0,0,0),Pos(1.41f,1.36f,10),Quaternion.identity,Steel);
                Add(ball,Pos(0,.42f,2.25f),Pos(.96f,1,3.34f),Quaternion.identity,Ink);
                for(int k=-1;k<=1;k+=2)
                {
                    for(int j=0;j<40;j++)Part(k*(.45f+j*.101f),0,-.5f-.055f*j,.14f,.139f,5.36f-.119f*j,Steel);
                    Part(1.08f*k,.06f,1.64f,1.37f,.083f,.72f,Metal,k*31);
                }
                for(int j=0;j<17;j++)Part(0,.31f+j*.132f,-3.41f-j*.081f,.116f,.16f,2.43f-j*.1f,Steel);
                Bundle(start,wing);
                beacon=Box(0,0,0,.49f,.49f,.27f,Amber,true);
            }
            for(int i=0;i<105;i++)
                Add(ball,Pos(Random(-60,60),Random(10,15),Random(8,64)),Pos(Random(12,31),Random(3,10),Random(15,30)),Quaternion.identity,i%2==0?0xb9c2c8:0xa1acbb);
            // Curved windshield braces with inset bolts.
            for(int i=-1;i<=1;i+=2)for(int j=0;j<20;j++)
            {
                float a=j*.077f;
                Pipe(Pos(i*1.22f*Mathf.Cos(a),22+1.34f*Mathf.Sin(a),2.44f),
                    Pos(i*1.22f*Mathf.Cos(a+.08f),22+1.34f*Mathf.Sin(a+.08f),2.44f),.089f,Ink);
            }
            Part(0,21.29f,2.12f,3,.65f,.98f,Ink);
        }
        void Outside()
        {
            if(room==Set.Spire)
            {
                for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2)
                {
                    float x=-3+k*2,z=12+j*2;
                    Part(x,5,z,.21f,10,.21f,0x773f2c);
                    for(int i=0;i<3;i++)Pipe(Pos(x,i*3,z),Pos(-3-k*2,i*3+3,z),.084f,Metal);
                }
                Add(drum,Pos(-3,11,12),Pos(7,2.6f,7),Quaternion.identity,0x6f4840);
                for(int i=0;i<6;i++)Add(drum,Pos(-3,8.6f+i*.94f,12),Pos(7.15f,.051f,7.15f),Quaternion.identity,Metal);
                ConsoleBay(-2.58f,4.51f,false);ConsoleBay(2.53f,7.48f,true);
            }
            if(room==Set.Bank)
            {
                Part(0,.017f,35,54,.035f,36,0x456b80);
                for(int i=0;i<200;i++)Part(Random(-15,15),.047f,Random(17,40),Random(.2f,2),.02f,.065f,i%2==0?Light:Steel);
                for(int j=0;j<20;j++)Part(-8+j*.8f,.063f,15,.76f,.13f,3,Wood);
            }
            if(room==Set.Deck || room==Set.Bank)
            {
                for(int i=0;i<7;i++)for(int k=-1;k<=1;k+=2)
                {
                    float x=6*k,z=1+i*3;
                    Part(x,1.48f,z,4,2.96f,2.92f,i%2==0?0x753e30:0x385261);
                    for(int j=0;j<15;j++)Part(x-k*2,1.45f,z-1.39f+j*.197f,.11f,2.76f,.087f,Metal);
                    Part(k*.97f,.02f,z,.08f,.014f,1.5f,Paper);
                }
            }
            if(room==Set.Field)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    for(int j=0;j<8;j++)
                    {
                        float z=1+j*1.8f;
                        Part(k*3.34f,.54f,z,.17f,1.15f,1.73f,Wood,0,Random(-6,6));
                        for(int a=0;a<4;a++)Part(k*3.22f,1.22f+a*.193f,z,.65f,.19f,1.55f,0x706248,Random(-12,12),Random(-6,6));
                    }
                }
                for(int i=0;i<450;i++)
                {
                    float x=Random(-11,11),z=Random(0,18);
                    if(Mathf.Abs(x)<3)continue;
                    Part(x,Random(-.18f,.42f),z,Random(.2f,1.54f),Random(.13f,.85f),Random(.22f,1.6f),
                        i%3==0?0x854437:i%3==1?Metal:0x666564,Random(-90,90),Random(-35,35));
                }
        }
        }
        void BuildChronicle(int episode)
        {
            openAir=room==Set.Cloud || room==Set.Field || room==Set.Spire || room==Set.Deck || room==Set.Bank;
            if(openAir)
            {
                Landscape(episode);
                if(room!=Set.Cloud)
                {
                    for(int i=0;i<94;i++)
                        Part(Random(-9,9),.031f,Random(0,19),Random(.06f,.51f),.025f,Random(.04f,.18f),
                            i%3==0?0x87523b:Metal,Random(-90,90));
                }
                if(room==Set.Cloud)AboveClouds(episode);else Outside();
            }
            else Interior();
            if(room!=Set.Cloud)
            {
                // Bundle() drains all pending parts into a wearable's bone.
                // Flush scenery before any wardrobe or hair assembly.
                foreach(int color in pieces.Keys)fixedBatchNames.Add(color.ToString("x6"));
                fixedBatches=fixedBatchNames.Count;
                Finish();
                if(episode==4 || episode==6 || episode==5)
                {
                    foreach(var clip in Resources.LoadAll<AnimationClip>("StoryQu"))
                    {
                        if(clip.name=="Rest")rest=clip;
                        if(clip.name=="Walk")walk=clip;
                    }
                    if(episode==5){ming=Cast(2);huang=Cast(1);}
                    else
                    {
                        qu=Cast(7);cai=Cast(4);li=Cast(5);fan=Cast(6);
                        Wrist(8);
                        if(room==Set.Field && episode==6)
                        {
                            sled=Box(0,0,0,.84f,.051f,1.98f,Steel);
                            strap=Box(0,0,0,.027f,1.35f,.027f,Paper);
                        }
                    }
                }
                BuildExtras(true);
                for(int i=0;i<154;i++)
                    Part(Random(-3.7f,3.7f),.018f,Random(.2f,14),Random(.015f,.13f),.006f,Random(.02f,.16f),
                        i%4==0?Paper:Metal,Random(-90,90));
                flurry=new Transform[24];
                for(int i=0;i<flurry.Length;i++)flurry[i]=Box(Random(-3,3),Random(.1f,3),Random(2,11),.014f,.006f,.016f,Paper,true);
            }
            Finish();ShadeSet(openAir?Set.Track:room,15);
        }
    }
}
