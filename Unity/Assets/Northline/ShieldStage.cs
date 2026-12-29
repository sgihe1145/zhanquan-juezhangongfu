using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using Set=Northline.StoryRun.Set;
using M=Northline.StoryRun.Moment;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        Transform damage, slideL, slideR, slab, roll, blade, dial, watch, vehicle, turret, clouds, barrier, twin, chalk;
        Transform[] flecks;
        GameObject firstPerson;
        AnimationClip shoot,magazine;
        BladeArt knifeArt;
        int lastShield=-1;
        readonly Transform[] shade=new Transform[9];
        readonly SkinnedMeshRenderer[] jackets=new SkinnedMeshRenderer[9];
        readonly MaterialPropertyBlock blockShield=new MaterialPropertyBlock();
        readonly Color[] coats={
            new Color(.125f,.11f,.092f),new Color(.12f,.274f,.48f),new Color(.146f,.25f,.19f),
            new Color(.275f,.223f,.151f),new Color(.235f,.28f,.241f),new Color(.266f,.23f,.176f),
            new Color(.266f,.23f,.176f),new Color(.266f,.23f,.176f),new Color(.15f,.22f,.35f)};
        void TintCoat(Renderer skin,Color color)
        {
            blockShield.SetColor("baseColorFactor",color);
            blockShield.SetColor("_BaseColor",color);
            skin.SetPropertyBlock(blockShield);
        }
        void DressGuard(Extra a,int i)
        {
            a.root.name=new[]{"迟洪渤","闫铭一","李鹏宇","任禹翰","警卫","分队甲","分队乙","分队丙","林立"}[i];
            float h=new[]{.96f,.914f,.9f,1.045f,.98f,.962f,.98f,.95f,.89f}[i];
            float w=(i==0?1.31f:i==8?1.23f:i==3?1.12f:1)*h;
            a.root.localScale=Pos(w,h,w);
            foreach(var skin in a.model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(skin.name!="StudentHead"){TintCoat(skin,coats[i]);jackets[i]=skin;}
                skin.shadowCastingMode=ShadowCastingMode.Off;
            }
            float face=i==0?1.155f:i==1?.99f:i==2?.971f:i==3?1.069f:1;
            a.head.localScale=Pos(h/w*face,i==1?.985f:i==0?.965f:1,h/w);
            if(i<=3 || i==8)Hair(a,i);
            else Gear(a,i);
            if(i==0)
            {
                // Thin oval brass frames centred on the eye line. Parent to the head after posing.
                glasses=new GameObject("Brass").transform;
                glasses.SetParent(root.transform,false);
                int first=root.transform.childCount;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 prev=Pos(.039f*side+.032f,0,0);
                    for(int j=1;j<=16;j++)
                    {
                        var next=Pos(.039f*side+.032f*Mathf.Cos(j*.392699f),.021f*Mathf.Sin(j*.392699f),0);
                        Pipe(prev,next,.0028f,0xdab266);prev=next;
                    }
                    Pipe(Pos(side*.071f,0,0),Pos(side*.084f,0,-.107f),.003f,0xdab266);
                }
                Part(0,.003f,0,.018f,.002f,.003f,0xdab266);
                Bundle(first,glasses);
                Pin(glasses,a.head,Pos(0,.164f,.151f));
            }
            if(i>=3 && i<=7 && room!=Set.Meeting && room<Set.RadioRoom)
            {
                var gun=Model("HK416",0,0,0);
                a.weapon=gun.transform;a.weapon.SetParent(a.root,false);a.weapon.localScale=Vector3.one*.411f;
                Resources.LoadAll<AnimationClip>("HK416")[0].SampleAnimation(gun,2.04f);
                foreach(var skin in gun.GetComponentsInChildren<Renderer>())
                {
                    skin.shadowCastingMode=ShadowCastingMode.Off;
                    if(skin.name=="Object_51" || skin.sharedMaterial.name=="TEXTURA")skin.enabled=false;
                }
            }
            shade[i]=Disc(0,0,0,.63f,.005f,.48f,0x343535);
        }
        Transform Disc(float x,float y,float z,float w,float height,float depth,int color)
        {
            var t=Box(x,y,z,w,height*.5f,depth,color);
            t.GetComponent<MeshFilter>().sharedMesh=drum;return t;
        }
        Transform Anchor(string title)
        {
            var t=new GameObject(title).transform;t.SetParent(root.transform,false);return t;
        }
        void Bundle(int first,Transform parent)
        {
            Finish();
            while(root.transform.childCount>first)root.transform.GetChild(first).SetParent(parent,false);
        }
        void BuildShield()
        {
            BuildExtras(true);
            damage=Anchor("Aftermath");
            if(room==Set.Track)TrackAxis(false);
            if(room==Set.Meeting)MeetingRoom();
            if(room==Set.Lobby)Arrival();
            if(room==Set.Passage)Shell(2.34f,31.6f);
            if(room==Set.Track)TwoHundred();
            if(room==Set.Vault)InnerDoor();
            int n=room==Set.Passage?0:room==Set.Track?28:43;
            flecks=new Transform[n];
            for(int i=0;i<n;i++)
                flecks[i]=Box(Random(-3.2f,3.2f),Random(.1f,3),Random(.4f,9),.011f,.004f,.015f,Paper,true);
            Finish();
            ShadeSet(room,room==Set.Passage?31.6f:room==Set.Track?46:room==Set.Lobby?20:10);
            if(fill && room==Set.Vault)fill.color=new Color(.68f,.82f,1);
        }
        void MeetingRoom()
        {
            Shell(4.8f,10.6f);
            // Half-drawn fabric, a drawing board, afternoon clock, long walnut table.
            for(int bay=0;bay<3;bay++)for(int k=0;k<22;k++)
                Part(-4.37f+.049f*Mathf.Sin(k*1.7f),2.01f,bay*3+.4f+k*.047f,.057f,2.55f,.06f,k%3==0?0x8f7862:0xb2987a,12);
            Part(0,1.75f,9.38f,5.22f,2.16f,.16f,Maple);
            Part(0,1.75f,9.27f,5.08f,2.03f,.08f,Green);
            Part(0,.73f,9.18f,5.19f,.07f,.21f,Wood);
            for(int k=0;k<6;k++){
                float a=k*Mathf.PI/3;
                Pipe(Pos(.11f+.48f*Mathf.Sin(a),1.79f+.48f*Mathf.Cos(a),9.21f),
                     Pos(.11f+.48f*Mathf.Sin(a+Mathf.PI/3),1.79f+.48f*Mathf.Cos(a+Mathf.PI/3),9.21f),.021f,Chalk);
            }
            for(int j=0;j<22;j++){
                float a=j*Mathf.PI/11;
                Pipe(Pos(.11f+.27f*Mathf.Sin(a),1.79f+.27f*Mathf.Cos(a),9.21f),
                    Pos(.11f+.27f*Mathf.Sin(a+Mathf.PI/11),1.79f+.27f*Mathf.Cos(a+Mathf.PI/11),9.21f),.011f,Chalk);
            }
            dial=Disc(2.97f,2.51f,9.43f,.64f,.083f,.64f,Metal);dial.Rotate(90,0,0);
            Disc(2.97f,2.51f,9.37f,.58f,.039f,.58f,Chalk).Rotate(90,0,0);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;
                Part(2.97f+.25f*Mathf.Sin(a),2.51f+.25f*Mathf.Cos(a),9.34f,.012f,.038f,.012f,Ink,0,-30*i);
            }
            Part(3.09f,2.51f,9.32f,.26f,.015f,.021f,Ink);
            Part(3.04f,2.54f,9.32f,.15f,.024f,.018f,Ink,0,23);
            chalk=Box(0,0,0,.013f,.013f,.085f,Chalk,true);
            Part(0,.79f,4.28f,2.67f,.142f,5.11f,Wood);
            Part(0,.697f,4.28f,2.56f,.05f,5,Maple);
            for(int i=0;i<4;i++)for(int d=-1;d<=1;d+=2)
            {
                float z=2.61f+i*1.15f;
                if(i%2==0)Part(d*.94f,.348f,z,.144f,.69f,.62f,Wood);
                Part(d*1.63f,.457f,z,.6f,.122f,.62f,Ink);
                Part(d*1.93f,.74f,z,.121f,.77f,.62f,Ink,0,d*7);
                Part(d*1.63f,.204f,z,.086f,.41f,.086f,Steel);
                Part(d*1.63f,.04f,z,.49f,.06f,.53f,Metal);
                Book(d*.964f,.88f,z,Random(-21,21));
                Part(d*.94f,.899f,z+.17f,.156f,.009f,.01f,Ink,31);
                Pipe(Pos(d*1.1f,.86f,z+.32f),Pos(d*1.1f,1.02f,z+.32f),.085f,Paper);
            }
            Plant(-3.6f,8.9f,1);
            Finish();
            int first=root.transform.childCount;
            slab=Box(-.87f,.74f,7.54f,2.48f,.279f,1.18f,Tile);
            for(int i=0;i<162;i++)
            {
                float x=Random(-4.18f,4.18f),z=Random(2.4f,9);
                float y=Mathf.Abs(x)<1.31f && z<6.8f?.93f:.09f;
                Part(x,y,z,Random(.07f,.61f),Random(.04f,.31f),Random(.08f,.48f),i%3==0?Tile:Wall,Random(-75,75),Random(-25,27));
            }
            for(int i=0;i<8;i++)Pipe(Pos(3.6f,3.55f,4+i*.44f),Pos(1.42f,1.76f+i*.13f,4.48f+i*.42f),.031f,Metal);
            Part(-1.13f,2.96f,7.51f,3.6f,.32f,2.7f,Tile,12,-21);
            Bundle(first,damage);
        }
        void Arrival()
        {
            halfWidth=7;
            Part(0,-.11f,9,15,.22f,26,Tile);
            Part(0,4.67f,9,15,.27f,23,Wall);
            Part(0,2, -1,15,5,.27f,Wall);
            for(int k=-1;k<=1;k+=2)
            {
                Part(6.95f*k,2,10,.26f,5,22,Wall);
                Part(6.8f*k,.72f,10,.16f,1.44f,22,Tile);
                Part(6.71f*k,1.45f,10,.11f,.08f,22,Metal);
                for(int i=0;i<4;i++)
                {
                    float z=4.9f+i*4.18f;
                    Pipe(Pos(4.27f*k,0,z),Pos(4.27f*k,4.5f,z),.88f,Wall);
                    for(int j=0;j<4;j++)Part(k*4.27f,j*.119f,z,1.31f-j*.087f,.12f,1.31f-j*.087f,j==2?Metal:Tile);
                    Part(k*4.27f,4.3f,z,1.22f,.46f,1.22f,Paper);
                    Part(k*2.37f,4.46f,z,.43f,.07f,2.04f,Light);
                    Plant(k*5.42f,z+.61f,.84f);
                }
                Pipe(Pos(k*2.15f,2.38f,0),Pos(k*2.15f,1,4),.063f,Metal);
                Part(k*4.9f,2.3f,19.84f,4.27f,4.6f,.21f,Glass);
                for(int i=0;i<5;i++)Part(k*(2.93f+i*.95f),2.3f,19.69f,.067f,4.6f,.15f,Metal);
            }
            for(int i=0;i<12;i++)
            {
                float y=(12-i)*.112f,z=i*.337f;
                Part(0,y*.5f,z,4.42f,y,.341f,Tile);
                Part(0,y,z+.15f,4.42f,.015f,.036f,Ink);
                for(int d=-1;d<=1;d+=2)Part(d*2.15f,y+.49f,z,.04f,1,.04f,Steel);
            }
            Part(0,2.51f,25,29,7,.15f,Glass);
            Part(0,3.84f,19.76f,14,.21f,.27f,Metal);
            Part(0,.54f,9.54f,5.53f,1.08f,1,Tile);
            Part(0,1.115f,9.54f,5.72f,.12f,1.11f,Chalk);
            for(int k=0;k<31;k++)Part(-2.6f+k*.17f,.52f,9.028f,.028f,.98f,.041f,Metal);
            Part(0,1.05f,9.005f,5.5f,.026f,.029f,Maple);
            barrier=Box(0,0,0,.73f,1.18f,.08f,Ink);
            twin=Box(0,0,0,.73f,1.18f,.08f,Ink);
            Finish();
            int first=root.transform.childCount;
            for(int i=0;i<135;i++)Part(Random(-5,5),.058f,Random(6,17),Random(.045f,.36f),Random(.02f,.115f),.18f,i%3==0?Wall:Tile,Random(-80,80),14);
            Bundle(first,damage);
            var scene=Model("DefenceSet",0,0,0);
            finish=new Material(Resources.Load<Shader>("DefenceSurface"));
            finish.SetTexture("_Grain",Resources.Load<Texture2D>("dirty_concrete_diff"));
            finish.SetTexture("_LightField",Resources.Load<Texture2D>("DefenceLight"));
            foreach(var piece in scene.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(piece.name=="Relief")vehicle=piece.transform;
                else if(piece.name=="ReliefTop")turret=piece.transform;
                else {piece.enabled=false;continue;}
                piece.sharedMaterial=finish;piece.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        void SteelGate(float z,float top)
        {
            for(int k=-1;k<=1;k+=2)
            {
                var leaf=Anchor("Sliding door");
                if(k<0)slideL=leaf;else slideR=leaf;
                int first=root.transform.childCount;
                Part(0,1.72f,z,1.94f,3.44f,.235f,Metal);
                Part(0,1.71f,z-.127f,1.7f,3.18f,.069f,0x515c5c);
                for(int i=0;i<6;i++)
                {
                    Part(0,.29f+i*.55f,z-.198f,1.69f,.079f,.078f,Ink);
                    for(int d=-1;d<=1;d+=2)Part(.79f*d,.29f+i*.55f,z-.248f,.06f,.06f,.04f,Steel);
                }
                for(int d=-1;d<=1;d+=2)Part(d*.91f,1.73f,z-.164f,.041f,3.36f,.03f,Steel);
                Part(-.58f*k,1.52f,z-.198f,.091f,.68f,.09f,Maple);
                Bundle(first,leaf);
                Part(k*2.07f,1.8f,z,.27f,3.6f,.46f,Ink);
                Part(k*4.66f,1.84f,z+.18f,5,3.68f,.21f,Tile);
            }
            Part(0,3.74f,z,14.5f,.55f,1,Tile);
            Part(0,3.42f,z-.17f,4.58f,.093f,.24f,Steel);
            Part(0,2,z+top,14,5,.2f,Ink);
            if(room==Set.Track)
            {
                Part(0,4.12f,z-.49f,15.12f,.25f,2.24f,Wall);
                for(int k=-1;k<=1;k+=2)
                {
                    for(int j=0;j<3;j++)
                    {
                        Part(k*(3.42f+j*1.32f),2.04f,z-.01f,1.19f,1.91f,.24f,Metal);
                        Part(k*(3.42f+j*1.32f),2.04f,z-.15f,1.07f,1.76f,.07f,Glass);
                    }
                    Part(2.48f*k,2,z-.64f,.55f,4,.56f,Wall);
                    for(int j=0;j<7;j++)Part(2.48f*k,.55f*j+.32f,z-.64f,.568f,.052f,.57f,Tile);
                }
                // Shallow concrete ramp into the recessed steel entrance.
                Part(0,.059f,z-1.21f,4.32f,.117f,2.92f,Tile);
            }
            Box(0,3.68f,z-.52f,1.46f,.065f,.051f,0xc0e6e9,true);
        }
        void TrackAxis(bool memory)
        {
            // Match the cut on the helpers. Use the long straight for the school race,
            // then return to the original oval and the facade bordering its south end.
            root.transform.SetPositionAndRotation(memory?Pos(28,.073f,19.36f):Pos(-24.4f,.073f,13),
                Quaternion.Euler(0,memory?-90:180,0));
        }
        void TwoHundred()
        {
            halfWidth=14;
            int first=root.transform.childCount;
            SteelGate(42.8f,3.8f);
            Part(0,1.83f,43.34f,4.43f,3.66f,.058f,Ink);
            for(int d=-1;d<=1;d+=2)
            {
                Part(1.87f*d,1.78f,43.22f,.074f,3.57f,.07f,Steel);
                Box(1.78f*d,2.58f,43.17f,.08f,.88f,.072f,Light,true);
            }
            for(int i=0;i<63;i++)
            {
                float z=Random(0,40),x=(i%2==0?1:-1)*Random(2.88f,7.28f);
                Part(x,.07f,z,Random(.18f,1.46f),Random(.1f,.38f),Random(.21f,.8f),i%2==0?Tile:Metal,Random(0,170),9);
            }
            for(int k=-1;k<=1;k+=2)
            {
                var trunk=Pos(5*k,.32f,17+k*6);
                Pipe(trunk,trunk+Pos(k*5.2f,.54f,5),.46f,0x574233);
                for(int j=0;j<14;j++)
                    Pipe(trunk+Pos(4*k,.69f,3.9f),trunk+Pos(k*Random(2,6),Random(.35f,1.98f),Random(4.2f,7.2f)),.058f,0x574233);
            }
            Bundle(first,damage);
            Part(0,.015f,39.72f,8,.018f,.16f,Chalk);
            for(int j=-3;j<=3;j++)Part(j*1.15f,.01f,39.64f,.038f,.013f,1.4f,Chalk);
            watch=Disc(0,0,0,.069f,.027f,.069f,Metal);
            Disc(0,0,0,.06f,.029f,.06f,Chalk).SetParent(watch,true);
        }
        void InnerDoor()
        {
            halfWidth=4.33f;
            Part(0,-.11f,4,9,.22f,15,Tile);
            Part(0,3.93f,4,9,.23f,15,0x636967);
            SteelGate(8.37f,3);
            Part(0,2,-1,10,5,.3f,Metal);
            for(int d=-1;d<=1;d+=2)
            {
                Part(4.33f*d,2,4,.3f,4.1f,14,Tile);
                Part(4.1f*d,1.09f,4,.14f,.11f,14,Ink);
                Part(4.1f*d,.127f,4,.22f,.25f,14,Metal);
                for(int i=0;i<7;i++)
                {
                    float z=i*1.5f;
                    Part(d*2.11f,3.79f,z,4,.073f,.067f,Ink);
                    Part(d*4.1f,2,z,.1f,4,.104f,Metal);
                    Part(d*1.45f,3.72f,z,.27f,.033f,1.07f,Light);
                }
                for(int j=0;j<4;j++)Pipe(Pos(d*(3.19f+j*.23f),3.52f,0),Pos(d*(3.19f+j*.23f),3.52f,8.18f),.175f,Metal);
                Part(d*1.66f,.006f,4,.093f,.009f,8.4f,Maple);
            }
            Part(2.45f,1.35f,8,.38f,.64f,.19f,Ink);
            for(int i=0;i<12;i++)Part(2.36f+(i%3)*.091f,1.48f-i/3*.093f,7.87f,.071f,.061f,.017f,Steel);
            Box(2.45f,1.57f,7.89f,.25f,.038f,.02f,Green,true);
            roll=Disc(0,0,0,.136f,.121f,.136f,0xe3dfcb);
            var middle=Disc(0,0,0,.064f,.125f,.064f,Wood);
            middle.SetParent(roll,true);
            var hole=Disc(0,0,0,.048f,.127f,.048f,Ink);
            hole.SetParent(roll,true);
            knifeArt=new BladeArt();blade=knifeArt.Create(root.transform).transform;
            Part(0,-.15f,14,16,.3f,8,Tile);
            Part(0,1.75f,11.47f,11,3.6f,.32f,Metal);
            Part(0,3.59f,11.48f,11.43f,.22f,.84f,Ink);
            for(int i=-4;i<=4;i++)Part(i*1.19f,1.85f,11.69f,.05f,3.46f,.08f,Steel);
            clouds=Box(0,7.2f,14,39,.09f,42,Glass);
        }
    }
}
