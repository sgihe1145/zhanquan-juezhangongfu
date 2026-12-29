using UnityEngine;
using K=Northline.StoryRun.PlayKind;
using Set=Northline.StoryRun.Set;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        int lastLine=-1;
        void AirFrame(StoryRun r,float t)
        {
            if(wing)
            {
                bool active=r.Now.part<4 || r.Now.part==4 && (r.ShotPlan.first || r.Now.speaker.StartsWith("任禹狗"));
                Show(wing,active);Show(beacon,active);
                var p=Pos(6*r.Signal,23+Mathf.Cos(t*.82f),21+3*Mathf.Sin(t*.4f));
                wing.localPosition=p;wing.localRotation=Quaternion.Euler(1,4,-14*r.Signal);
                beacon.localPosition=p+Vector3.back*5;
            }
            if(!skyBody || r.Episode!=5)return;
            bool down=room==Set.Bank && r.Now.part>=6;
            Vector3 air=room==Set.Cloud?Pos(6*r.Signal,24,23):down?Pos(4,.54f,10):Pos(0,3,19);
            var axis=Quaternion.Euler(2,down?-63:113,down?38:4);
            skyBody.localPosition=air;skyBody.localRotation=axis;
            float turn=down?0:t;
            skyRotor.localPosition=air+axis*Pos(0,1.77f,-.946f);
            skyRotor.localRotation=axis*Quaternion.Euler(0,turn*1361,0);
            skyTail.localPosition=air+axis*Pos(.18f,2.13f,-9.48f);
            skyTail.localRotation=axis*Quaternion.Euler(turn*2537,0,0);
        }
        Performer Principal(StoryRun r)
        {
            string who=r.Now.speaker;
            if(who=="王鸣谦")return ming;
            if(who=="黄梓轩")return huang;
            if(who=="樊宗希")return fan;
            if(who=="才盛杰")return cai;
            if(who=="李佳铮")return li;
            if(who=="曲以达")return qu;
            if(r.Episode==4 && r.Now.part>0)return r.Now.part==1?li:r.Now.part==2?cai:qu;
            if(r.Episode==6 && room==Set.Field)
                return r.Now.part==7 || r.Now.part==8?li:r.Now.part==3?fan:r.Now.part==6?null:cai;
            if(r.Episode==5 && r.Now.part==2)return ming;
            return null;
        }
        void HideOther(Performer a,Performer lead)
        {
            if(a!=null && a!=lead && a.model.activeSelf)a.model.SetActive(false);
        }
        void Resting(Performer a,float x,float y,float z,float yaw,float time,float dt)
        {
            Perform(a,Pos(x,y,z),yaw,0,time,dt);
            a.body.localRotation=Quaternion.Euler(-90,yaw,0);
            a.chest.Rotate(7+Mathf.Sin(time*2.9f),0,0);
            a.head.Rotate(10,16,0);
        }
        void RestWard(StoryRun r,float t,float dt)
        {
            Resting(fan,-1.97f,.834f,4.56f,90,t,dt);
            Resting(li,1.97f,.834f,7.26f,-90,t,dt);
            Resting(qu,-1.97f,.834f,7.26f,90,t,dt);
            Perform(cai,Pos(.66f,0,9.43f),199,0,t,dt);
            li.chest.Rotate(15,0,0);
            li.ReachLeft(World(2.84f,1.34f,7.38f),.91f);
            if(r.Now.speaker=="曲以达")qu.head.Rotate(23,7,0);
        }
        void Rescue(StoryRun r,float t,float dt)
        {
            float z=r.Z,sway=Mathf.Sin(z*3.53f)*.06f;
            var carrier=Actor(1,0,z,0,0,0,16+r.Load*10);
            Perform(qu,Pos(0,.4f,z-.6f),0,0,t,dt);
            qu.body.localRotation=Quaternion.Euler(24,0,0);
            qu.chest.Rotate(12,0,0);
            var support=carrier.chest.position-Vector3.forward*.255f+Vector3.up*(.075f+sway*.29f);
            qu.body.position+=support-qu.chest.position;
            qu.legs.Carried(World(0,.5f+sway,z-.51f),Vector3.right,Vector3.forward);
            qu.Reach(carrier.chest.position+Pos(.27f,.01f,.27f),1);
            qu.ReachLeft(carrier.chest.position+Pos(-.27f,.01f,.27f),1);
            Resting(fan,.17f,.28f,z-1.9f,0,t,dt);
            carrier.Reach(World(.39f,.81f,z-.37f),1);
            GroundedPose.Solve(carrier.left,carrier.fore,carrier.palm,World(-.29f,.82f,z-.31f),Vector3.down-Vector3.right);
            sled.localPosition=Pos(.16f,.092f,z-2.66f);
            sled.localRotation=Quaternion.Euler(0,3*Mathf.Sin(z*1.76f),1.2f);
            var hook=sled.TransformPoint(.36f,.5f,.5f);
            var delta=carrier.hand.position-hook;
            strap.position=hook+delta*.5f;
            strap.rotation=Quaternion.FromToRotation(Vector3.up,delta);
            strap.localScale=Pos(.027f,delta.magnitude,.027f);
        }
        void CastFrame(StoryRun r,float t,float dt,float walkZ)
        {
            ensembleTime=t;ensembleDt=dt;castMask=0;
            bool moving=r.Kind==K.Passage || r.Kind==K.Tow;
            bool searching=r.Kind==K.Search;
            float talk=Ease(r.Time,.2f,.76f)*(1-Ease(r.Time,1.85f,1.1f));
            var lead=Principal(r);
            HideOther(qu,lead);HideOther(cai,lead);HideOther(fan,lead);HideOther(li,lead);
            HideOther(ming,lead);HideOther(huang,lead);
            float x=searching?1.35f:moving?-.42f:-.56f;
            float z=searching?9.65f:moving?walkZ+1.85f:5.7f;
            float yaw=moving?0:154+9*talk;
            float low=r.Kind==K.Tow?.18f+r.Load*.28f:r.Low?.81f:r.Now.sound==StoryRun.Sound.Blast?.83f*Ease(r.Time,0,.4f):0;
            if(sled){Show(sled,DoubleCarry(r));Show(strap,DoubleCarry(r));}
            if(DoubleCarry(r))Rescue(r,t,dt);
            else if(room==Set.Clinic)RestWard(r,t,dt);
            else if(r.Episode==6 && r.Now.part==7)
            {
                Perform(cai,Pos(.29f,0,5.9f),84,1,t,dt);
                Perform(li,Pos(-.28f,0,5.9f),-85,1,t+.2f,dt);
                li.head.Rotate(19,0,0);
                li.ReachLeft(World(-.62f,.82f,5.74f),.9f);
                cai.head.Rotate(0,32*talk,0);
            }
            else
            {
                bool empty=r.Episode==8 && (r.Now.part==5 || r.Now.part==2) || r.Episode==7 && r.Now.speaker.StartsWith("高空") || r.Episode==5 && r.Now.part==7 && r.Kind!=K.Pulse;
                if(lead!=null)
                {
                    Perform(lead,Pos(x,0,z),yaw,low,t,dt);
                    if(r.Kind==K.Tow)
                    {
                        lead.chest.Rotate(24,0,0);
                        LinkArm(lead,World(.04f,1.29f-low,z-.42f));
                    }
                    else if(lead==li && r.Kind!=K.Passage)
                    {
                        lead.head.Rotate(17+talk*10,0,0);
                        lead.ReachLeft(lead.body.TransformPoint(.06f,1.15f,.27f),.91f);
                        lead.Reach(lead.body.TransformPoint(.02f,1.22f,.3f),.91f);
                    }
                    else if(!moving)LinkArm(lead,World(x+.26f,1.23f,z-.31f),talk);
                }
                else if(!empty)
                {
                    string who=r.Now.speaker;
                    int id=who.StartsWith("迟洪渤") || r.Episode==5 && r.Kind==K.Tow?0:
                        who.StartsWith("林立") || r.ShotPlan.role.StartsWith("林立")?8:
                        who.StartsWith("霍然") || room==Set.Spire?2:who.StartsWith("任")?3:
                        r.Episode==7 && room==Set.Deck?3:who.StartsWith("张")?4:5;
                    var a=Actor(id,x,z,yaw,low);
                    if(!moving)
                    {
                        a.head.Rotate(7*talk,9*Mathf.Sin(t*.84f),-4*talk);
                        if(r.Kind==K.Tune || r.Now.sound==StoryRun.Sound.Radio)a.Reach(a.head.position+a.root.right*.13f,.94f);
                        else a.Reach(a.root.TransformPoint(.11f,1.04f,.37f),talk);
                    }
                }
                if(!empty && !moving && !searching && room!=Set.Spire && room!=Set.Yellow && room!=Set.Bank)
                {
                    int id=r.Episode==5 && r.Now.part==0?0:1;
                    if((castMask&(1<<id))==0)Actor(id,.92f,6.4f,235,r.Now.sound==StoryRun.Sound.Blast?.88f:0);
                }
            }
            for(int j=0;j<background.Length;j++)
                if((castMask&(1<<j))==0){Show(background[j].root,false);Show(shade[j],false);}
        }
        public void DirectChronicle(Camera cam,StoryRun r,float t,float dt,float pan)
        {
            bool search=r.Kind==K.Search,move=r.Kind==K.Passage || r.Kind==K.Tow;
            float u=Mathf.Clamp01(r.Time/r.Now.duration);
            float shock=r.Now.sound==StoryRun.Sound.Blast?1-Ease(r.Time,0,.95f):r.Kind==K.Passage && r.Gust?.38f:0;
            float tilt=shock*Mathf.Sin(41*t)*2.1f;
            if(openAir)AirFrame(r,t);
            if(room==Set.Cloud)
            {
                Point(cam,Pos(0,22,1),Pos(r.Dial*5,22.5f,22),65,tilt+5*r.Dial+Mathf.Sin(t));
            }
            else
            {
                CastFrame(r,t,dt,r.Z);
                float sway=.027f*Mathf.Sin(t*1.6f);
                if(search)
                {
                    var eye=Pos(r.X*.43f,2.18f,r.Z-2.15f);
                    Point(cam,eye,Pos(r.X*.52f,.12f,r.Z+1.2f),67);
                }
                else if(DoubleCarry(r))
                    Point(cam,Pos(2.62f,2.42f,r.Z-5.66f),Pos(.04f,.36f,r.Z-1.44f),55,tilt+1.9f*r.Load);
                else if(room==Set.Clinic)
                {
                    int bed=r.Now.speaker=="曲以达"?-1:1;
                    Point(cam,Pos(-.43f*bed,1.69f,6.64f),Pos(2.89f*bed,.93f,7.26f),35);
                }
                else if(move)
                {
                    float height=(r.Low && r.Kind==K.Passage?.93f:1.64f)+.05f*Mathf.Sin(r.Z*6);
                    Point(cam,Pos(.32f,height,r.Z-.62f),Pos(pan,1.16f,r.Z+4),62,tilt+r.Load*3);
                }
                else if(room==Set.Spire && r.Now.speaker!="霍然")
                    Point(cam,Pos(1,1.14f,.45f+u*.36f),Pos(-1.64f,4.85f,10),66);
                else
                {
                    bool close=r.Now.Scene && StoryRoster.Speaker(r.Now.speaker)>=0;
                    bool wide=r.ShotPlan.first || r.Now.speaker=="我" || r.Kind==K.Tune;
                    float side=r.Index%2==0?-.13f:.64f;
                    Point(cam,Pos(side+sway,1.49f+sway+shock*.081f,wide?1.24f+u*.48f:3.36f+u*.19f),
                        Pos((wide?0:-.44f)+pan,1.33f,5.8f),wide?54:close?32:41,tilt);
                }
                if(fill){fill.transform.position=cam.transform.position+Vector3.up-cam.transform.right;fill.color=room==Set.Clinic?new Color(.68f,.83f,1):new Color(1,.84f,.74f);}
                for(int j=0;j<flurry.Length;j++)
                {
                    var f=flurry[j];var p=f.localPosition;
                    p.y=Mathf.Repeat(p.y-dt*(openAir?.29f:.085f),3.41f);p.x+=Mathf.Sin(t+j)*.16f*dt;f.localPosition=p;
                }
                if(openAir || room==Set.Yellow)
                {
                    bool init=smoke==null;
                    if(init)smoke=new ImpactCloud(root.transform,cam,1200);
                    if(lastLine!=r.Index && shock>0)smoke.Detonate(World(-2.7f,.4f,r.Z+6));
                    if((smokeGap-=dt)<=0 && room!=Set.Spire && !(room==Set.Deck && r.Episode==7))
                    {
                        if(room==Set.Yellow)Burn(3.26f,.09f,9.3f,.55f,init);
                        else
                        {
                            Burn(-8,.12f,19,.82f,init);
                            if(room==Set.Field)Burn(11,.11f,17,1.29f,init);
                        }
                        smokeGap=.25f;
                    }
                    smoke.Update(dt);
                }
            }
            if(finish)
            {
                finish.SetVector("_Atmosphere",new Vector4(t,room==Set.Field?.54f:0,room==Set.Spire?.14f:.45f,shock));
                if(room==Set.Field)finish.SetVector("_Column",new Vector4(5,0,14,0));
            }
            lastLine=r.Index;
            foreach(var pair in palette)
                pair.Value.SetVector("_Mist",new Vector4(-8,.05f+.35f*shock,openAir?.64f:0,t));
        }
    }
}
