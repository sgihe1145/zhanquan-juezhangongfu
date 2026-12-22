using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using Shot=Northline.StoryRun.Shot;

namespace Northline
{
    // One stage persists for the entire chapter. Even after a skip or a section
    // restart, absolute shot time reconstructs the scenery without replaying events.
    internal sealed partial class StoryStage
    {
        readonly Dictionary<string,Transform> setParts=new Dictionary<string,Transform>();
        readonly Transform[] armour=new Transform[5];
        readonly Transform[] bricks=new Transform[27];
        readonly Transform[] pages=new Transform[19];
        readonly Vector3[] formation={
            new Vector3(3,0,16.2f),new Vector3(-4.3f,0,19.3f),new Vector3(7.7f,0,23),
            new Vector3(.63f,0,25),new Vector3(-6.83f,0,28.7f)
        };
        Material finish;
        ImpactCloud smoke;
        Vector3 relief;
        Quaternion ring;
        float smokeGap,impactGap;
        Shot previousShot;
        float previousTime;
        static Vector3 Pos(float x,float y,float z)=>new Vector3(x,y,z);
        static float Ease(float t,float start,float duration)=>Mathf.SmoothStep(0,1,(t-start)/duration);
        static float Angle(Vector3 d)=>Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        internal bool ReadyDefence=>qu!=null && cai!=null && li!=null && fan!=null &&
            rest && walk && run && soldierIdle && soldierWalk && soldierRun && finish &&
            setParts.ContainsKey("WestWall") && setParts.ContainsKey("ReliefTop") && setParts.ContainsKey("SleeveR");

        void BuildDefence()
        {
            var scenery=Model("DefenceSet",0,0,0);
            finish=new Material(Resources.Load<Shader>("DefenceSurface"));
            finish.SetTexture("_LightField",Resources.Load<Texture2D>("DefenceLight"));
            finish.SetTexture("_Grain",Resources.Load<Texture2D>("dirty_concrete_diff"));
            finish.SetTexture("_Plate",Resources.Load<Texture2D>("DefenceSign"));
            foreach(var m in scenery.GetComponentsInChildren<MeshRenderer>(true))
            {
                m.sharedMaterial=finish;
                m.shadowCastingMode=ShadowCastingMode.Off;m.receiveShadows=false;
                setParts.Add(m.name,m.transform);
            }
            armour[0]=setParts["Column"];
            for(int j=1;j<armour.Length;j++)
            {
                armour[j]=Object.Instantiate(armour[0],root.transform,false);
                if(j>=3)armour[j].localScale=new Vector3(.79f,.77f,.69f);
            }
            setParts["Brick"].gameObject.SetActive(false);
            for(int i=0;i<bricks.Length;i++)bricks[i]=Object.Instantiate(setParts["Brick"],root.transform,false);
            for(int i=0;i<pages.Length;i++)
            {
                var sheet=pages[i]=Object.Instantiate(setParts["Brick"],root.transform,false);
                sheet.localScale=new Vector3(.75f,.009f,1.76f);
                sheet.gameObject.SetActive(true);
            }
            BuildPatrol();
        }

        void ReleaseDefence()
        {
            if(finish)Object.Destroy(finish);
            smoke?.Dispose();
        }

        static void Show(Transform item,bool on)
        {
            if(item.gameObject.activeSelf!=on)item.gameObject.SetActive(on);
        }
        void Vehicles(Shot shot,float t,float clock)
        {
            bool damaged=shot>=Shot.Ring || (shot==Shot.Blast && t>.38f);
            bool breach=shot>Shot.Breach || (shot==Shot.Breach && t>.84f);
            Show(setParts["Sandbags"],!damaged);Show(setParts["Ruins"],damaged);
            Show(setParts["WestWall"],!breach);Show(setParts["BreachRubble"],breach);
            Show(setParts["Fallen"],shot==Shot.Grapple||shot==Shot.Saved||shot==Shot.PickUp);
            setParts["Fallen"].localPosition=Pos(-1.48f,.096f,4.65f);
            setParts["Fallen"].localRotation=Quaternion.Euler(0,61,90);
            var mount=setParts["Mount"];
            float fall=shot<Shot.Blast?0:shot>Shot.Blast?1:Ease(t,.18f,1.84f);
            mount.localPosition=Vector3.Lerp(Pos(-1.93f,0,7.71f),Pos(-4.33f,.42f,9.81f),fall)+Vector3.up*(12*fall*(1-fall));
            mount.localRotation=Quaternion.Euler(fall*263,11+fall*63,121*fall);

            float gateFall=shot<Shot.Tracks?0:shot>Shot.Tracks?1:Ease(t,1,1.05f);
            var gate=setParts["Gate"];
            gate.localRotation=Quaternion.Euler(-gateFall*88,0,0);
            var hinge=Pos(0,.08f,30);
            gate.localPosition=hinge-gate.localRotation*hinge;
            for(int i=0;i<armour.Length;i++)
            {
                var a=armour[i];Show(a,shot>=Shot.Tracks);
                if(shot<Shot.Tracks)continue;
                float approach=shot==Shot.Tracks?Ease(t,i*.65f,5.6f):1;
                Vector3 p=Vector3.Lerp(Pos(2.8f+(i%2)*1.31f,0,33+4.91f*i),formation[i],approach);
                if(i==1 && shot>=Shot.Reply)
                {
                    float l=shot==Shot.Reply?Ease(t,.55f,1.1f):1;
                    p.y+=.68f*l*(1-l);
                    a.localRotation=Quaternion.Euler(l*5,164-16*l,-l*9);
                }
                else a.localRotation=Quaternion.Euler(i==0 && shot>=Shot.Stop?4:0,
                    180+Mathf.Lerp(0,i==0?11:i%2==1?-17:18,approach),0);
                a.localPosition=p;
            }
            float entry=shot<Shot.Breach?0:shot==Shot.Breach?Ease(t,0,3.77f):1;
            relief=Vector3.Lerp(Pos(-21,0,4.76f),Pos(-6.48f,0,4.76f),entry);
            float yaw=shot<Shot.Reply?Mathf.Lerp(77,22,entry):shot==Shot.Reply?
                Mathf.Lerp(22,-9,Ease(t,1.29f,1.1f)):-9;
            ring=Quaternion.Euler(0,yaw,0);
            var chassis=setParts["Relief"];var top=setParts["ReliefTop"];
            Show(chassis,shot>=Shot.Breach);Show(top,shot>=Shot.Breach);
            float collapse=shot<Shot.Wreck?0:shot>Shot.Wreck?1:Ease(t,.1f,1.8f);
            chassis.localPosition=relief;
            chassis.localRotation=Quaternion.Euler(0,90,3*Mathf.Sin(entry*Mathf.PI*2));
            top.localPosition=relief+Pos(-.3f*collapse,collapse*(1-collapse)*3.2f,.34f*collapse);
            top.localRotation=ring*Quaternion.Euler(-4*collapse,14*collapse,6*collapse);
            for(int i=0;i<bricks.Length;i++)
            {
                float a=t-.84f-(i%6)*.031f;
                var brick=bricks[i];
                bool active=shot==Shot.Breach && a>=0 && a<2.63f;
                Show(brick,active);
                if(!active)continue;
                float y=.72f+(i%3)*.61f+a*(2.63f+i%5)-4.905f*a*a;
                brick.localPosition=Pos(-16.1f+Mathf.Min(a,1.52f)*(3.21f+i%6),Mathf.Max(.12f,y),
                    5f+Mathf.Sin(i*1.28f)*(1.55f+1.17f*a));
                brick.localRotation=Quaternion.Euler(a*163,i+a*277,i*18+a*364);
            }
            bool flying=shot>=Shot.Rotors && shot<=Shot.Loss;
            var helicopter=setParts["Aircraft"];var rotor=setParts["Rotor"];var tail=setParts["Tail"];
            Show(helicopter,flying);Show(rotor,flying);Show(tail,flying);
            if(!flying)return;
            float rise=shot==Shot.Rotors?Ease(t,1.35f,3.02f):1;
            float leave=shot==Shot.Loss?Ease(t,0,5):0;
            Vector3 air=Vector3.Lerp(Pos(-22,5.8f,32),Pos(-.96f,12.6f,19.83f),rise)+
                Pos(Mathf.Sin(clock*.65f)*.8f,.26f*Mathf.Cos(clock*1.7f),0)+Pos(-21,12,21)*leave;
            Quaternion axis=Quaternion.Euler(4+Mathf.Sin(clock),113-68*leave,-6+Mathf.Sin(clock*1.37f)*3);
            helicopter.localPosition=air;helicopter.localRotation=axis;
            rotor.localPosition=air+axis*Pos(0,1.77f,-.946f);
            rotor.localRotation=axis*Quaternion.Euler(0,clock*1361,0);
            tail.localPosition=air+axis*Pos(.18f,2.13f,-9.48f);
            tail.localRotation=axis*Quaternion.Euler(clock*2537,0,0);
        }

        void Burn(float x,float y,float z,float width,bool fill)
        {
            var point=World(x,y,z);
            if(fill)for(int j=1;j<14;j++)smoke.Smoulder(point,width,j*.29f);
            smoke.Smoulder(point,width);
        }

        void Ambience(Camera camera,Shot shot,float t,float clock,float dt,float flash)
        {
            if(smoke==null)smoke=new ImpactCloud(root.transform,camera,1200);
            bool cut=previousShot!=shot;
            float prior=cut?-1:previousTime;
            if(cut)impactGap=0;
            bool tower=shot>=Shot.Tower;
            bool ruins=shot>=Shot.Ring || (shot==Shot.Blast && t>.38f);
            bool fire=shot>=Shot.Hit;
            bool arrival=(shot==Shot.Tower||shot==Shot.Ring||shot==Shot.Tracks||shot==Shot.Stop||
                shot==Shot.Hit||shot==Shot.Wreck||shot==Shot.Cornered) && cut;
            if(tower && ((smokeGap-=dt)<=0 || arrival))
            {
                smokeGap=NorthlineQuality.Mode==0?.23f:.146f;
                Burn(-14,9.4f,28,4.3f,arrival);
                if(ruins)
                {
                    Burn(-4.2f,.2f,10.32f,1.45f,arrival);
                    Burn(8.11f,.14f,8.65f,1.69f,arrival);
                    Burn(-1.72f,.21f,13.65f,.69f,arrival);
                }
                if(shot>=Shot.Stop)
                {
                    Burn(4.23f,.75f,16.78f,1.23f,arrival);
                    Burn(1.46f,.74f,23.96f,1.94f,arrival);
                    Burn(-7.31f,1.02f,28.27f,1.88f,arrival);
                }
                if(shot>Shot.Reply || (shot==Shot.Reply && t>.45f))Burn(-4.32f,1.9f,19.3f,2.51f,false);
                if(fire)
                {
                    Burn(-8.16f,1.68f,4.64f,1.73f,arrival);
                    if(shot>=Shot.Wreck)Burn(-5.71f,1.41f,4.62f,2.19f,arrival);
                }
            }
            if(cut)
            {
                if(shot==Shot.Stop)smoke.Detonate(World(4,.29f,15.8f));
                if(shot==Shot.Hit)smoke.Detonate(World(-7.76f,2.41f,4.66f));
                if(shot==Shot.Wreck)smoke.Detonate(World(-5.27f,1.71f,4.72f));
                if(shot==Shot.Tower)smoke.Detonate(World(-14.1f,10.33f,26.47f));
            }
            if(shot==Shot.Blast || shot==Shot.Reply)
            {
                if(prior<.38f && t>=.38f)smoke.Detonate(shot==Shot.Reply?World(-4.01f,1.91f,19.38f):World(-1.65f,.88f,8.13f));
                if(prior<2.55f && t>=2.55f)smoke.Detonate(shot==Shot.Reply?World(1,.91f,23.9f):World(5.62f,.28f,8.9f));
            }
            if(shot==Shot.Breach && prior<.84f && t>=.84f)smoke.Detonate(World(-15.56f,1.01f,4.7f));
            if((impactGap-=dt)<=0)
            {
                impactGap=Random(.12f,.28f);
                if(shot==Shot.Ambush||shot==Shot.Down)
                    smoke.Strike(World(Random(-.25f,.3f),Random(.57f,2.09f),29.5f),Vector3.back);
                if(shot==Shot.Salvo || shot==Shot.Gun || shot==Shot.Shout)
                    smoke.Strike(World(Random(-3,6),Random(.65f,1.05f),8.51f),Vector3.up);
            }
            smoke.Update(dt);
            previousShot=shot;previousTime=t;
            for(int j=0;j<pages.Length;j++)
            {
                float a=clock+j*10.83f;
                var leaf=pages[j];Show(leaf,tower && shot<Shot.Watch);
                leaf.localPosition=Pos(Mathf.Repeat(a*1.62f,25)-12,Mathf.Repeat(17-a*.88f,16),
                    15.36f+Mathf.Sin(a*.5f)*2.28f+Mathf.Cos(j*83)*13);
                leaf.localRotation=Quaternion.Euler(a*67,124*a,j+a*82);
            }
            float flicker=shot==Shot.Reply||shot==Shot.Blast?
                Mathf.Max(0,1-5*Mathf.Min(Mathf.Abs(t-.38f),Mathf.Abs(t-2.55f))):0;
            float warm=ruins?1:0;
            float ash=ruins?.87f:shot>=Shot.Above?.57f:tower?.19f:0;
            finish.SetVector("_Atmosphere",new Vector4(clock,ash,warm,flash*3+flicker));
            finish.SetVector("_Relief",new Vector4(relief.x,0,relief.z,fire?1.74f:0));
            var headPosition=armour[0].localPosition;
            finish.SetVector("_Column",new Vector4(headPosition.x,0,headPosition.z,0));
            finish.SetVector("_FootA",Feet(qu,cai));
            finish.SetVector("_FootB",Feet(li,fan));
            wardrobe.Weather(ash,shot>=Shot.Hall?.18f:warm,flash*2+flicker);
        }
    }
}
