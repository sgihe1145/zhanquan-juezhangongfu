using System;
using System.IO;
using Shot=Northline.StoryRun.Shot;
using Act=Northline.StoryRun.Action;
namespace Northline.Import
{
    public static class StoryChecks
    {
        static void Require(bool ok,string what)
        {
            if(!ok)throw new InvalidDataException("Story: "+what);
        }

        static void DefenceRoute(int part,float dt,bool autoRead)
        {
            var r=new StoryRun(part,true);
            Require(r.Second && r.Now.part==part,"defence section "+part);
            int start=r.Index,advanced=0;
            bool sheltered=false,recovered=false;
            for(int step=0;step<80000 && r.Now.action!=Act.End;step++)
            {
                var b=r.Now;
                bool low=b.action==Act.Brace || r.WantsLow;
                if(b.action==Act.Defend)
                {
                    if(r.WantsLow && r.Low)sheltered=true;
                    if(sheltered && !r.Low && r.Progress>4.1f)recovered=true;
                }
                float dx=r.GuideX-r.X,dz=r.GuideZ-r.Z;
                float length=(float)Math.Sqrt(dx*dx+dz*dz);
                if(b.Scene || r.Brief || r.Near || length<.0001f)dx=dz=0;
                else {dx/=length;dz/=length;}
                r.Step(dt,dx,dz,true,low!=r.Low,r.Near && !r.Brief,r.ReturningFire,
                    !autoRead && r.Time>.45f,autoRead);
                Require(!r.Failed,"defence route "+r.Now.shot);
                if(r.Now!=b)
                {
                    advanced++;
                    Require(r.Index==start+advanced,"nonlinear progression");
                }
                if(b.shot==Shot.Gate || b.shot==Shot.Withdraw)
                    Require(r.Z<=7.69f || r.Z>=10.35f || (r.X>=1.74f && r.X<=4.68f),"sandbag contact");
                if(b.shot==Shot.Retreat)
                    Require(r.Z<=.77f || r.Z>=1.9f || r.X<=-.31f,"broken wall");
                if(b.shot==Shot.Entrance && r.Z< -7.65f)
                    Require(r.X>=.13f && r.X<=2.74f,"doorway");
            }
            Require(r.Now.shot==Shot.End && r.Z< -10,"blocked at "+r.Now.shot+" section "+part);
            Require(r.Script.Length==start+advanced+1,"incomplete defence");
            if(part<=1)Require(sheltered && recovered,"missed a phase of defence");
        }

        static void DefenceChecks()
        {
            var seen=new System.Collections.Generic.HashSet<Shot>();
            int previous=0;
            foreach(var b in StoryRun.Defence)
            {
                Require(b.shot!=Shot.None && seen.Add(b.shot),"missing or duplicate shot "+b.shot);
                Require(b.part>=previous && b.part<=previous+1,"section order");
                Require(b.Scene?b.line.Length>0 && b.duration>0:b.action==Act.End||b.goal.Length>0,"empty dialogue or task");
                Require(b.line.Length<=56,"caption length "+b.shot);
                previous=b.part;
            }
            Require(seen.Count==Enum.GetValues(typeof(Shot)).Length-1,"missing shot");
            for(int part=0;part<StoryRun.DefenceTitles.Length;part++)
            {
                DefenceRoute(part,1f/60,false);
                DefenceRoute(part,1f/24,true);
                DefenceRoute(part,.083f,false);
            }
            foreach(Shot shot in new[]{Shot.Down,Shot.Salvo,Shot.Shelter,Shot.Grapple})
            {
                var r=new StoryRun(0,true);
                while(r.Now.shot!=shot && r.Now.action!=Act.End)r.Next();
                Require(r.Now.shot==shot && r.Brief,"no briefing at "+shot);
                float x=r.X,z=r.Z;
                for(int j=0;j<320;j++)r.Step(.05f,0,1,true,false,true,true,false,false);
                Require(r.Brief && !r.Failed && r.Progress==0 && r.X==x && r.Z==z,"briefing moved");
                r.Step(.05f,0,0,false,false,false,false,true,false);
                for(int j=0;j<150;j++)r.Step(.05f,0,0,false,false,false,false,false,false);
                Require(r.Failed && r.Failures==1,"unreachable failure at "+shot);
                r.Retry();
                Require(r.Brief && !r.Failed && r.Now.shot==shot && r.X==x && r.Z==z,"defence retry "+shot);
                r.Assist=true;
                for(int j=0;j<300;j++)r.Step(.05f,0,0,false,false,false,false,true,false);
                Require(!r.Failed && r.Now.shot==shot,"defence assist "+shot);
            }
            var manual=new StoryRun(0,true);
            for(int i=0;i<1400;i++)manual.Step(.05f,1,1,true,true,true,true,false,false);
            Require(manual.Now.shot==Shot.Patrol && manual.X==11.5f,"manual patrol");
        }

        public static void Verify()
        {
            ChronicleProbe.Verify();
            int count=0;
            for(int part=0;part<StoryRun.Titles.Length;part++)
            {
                var story=new StoryRun(part);
                Require(story.Now.part==part,"chapter select "+part);
                for(int i=0;i<24000 && story.Now.action!=Act.End;i++)
                {
                    float x=story.GuideX-story.X,z=story.GuideZ-story.Z;
                    float length=(float)Math.Sqrt(x*x+z*z);
                    bool crouch=story.Now.action==Act.Hide||story.Now.action==Act.Brace||story.Now.action==Act.Cross;
                    if(story.Now.action==Act.Hide) Require(story.X>4,"come inside before hiding");
                    var before=story.Index;
                    story.Step(1f/30,x/Math.Max(length,1),z/Math.Max(length,1),true,crouch!=story.Low,true,true,true,false);
                    Require(!story.Failed,"safe path "+story.Index);
                    if(part==0 && story.Index!=before)count++;
                }
                Require(story.Now.action==Act.End,"unreachable ending from "+part+" at "+story.Index);
            }
            Require(count==StoryRun.Book.Length-1,"missed a beat");
            var hiding=new StoryRun(2);
            while(hiding.Now.action!=Act.Hide) hiding.Next();
            for(int j=0;j<125;j++)hiding.Step(.1f,0,0,false,false,false,false,false,false);
            Require(hiding.Brief && !hiding.Failed,"no danger while reading");
            for(int j=0;j<55;j++)hiding.Step(.1f,0,0,false,false,false,false,true,false);
            Require(hiding.Failed,"failure when exposed");
            hiding.Retry();
            Require(!hiding.Failed && hiding.Index==StoryRun.StartOf(2),"retry point");
            hiding.Assist=true;
            while(hiding.Now.action!=Act.Hide) hiding.Next();
            for(int j=0;j<150;j++)hiding.Step(.1f,0,0,false,false,false,false,true,false);
            Require(!hiding.Failed,"assist");
            var read=new StoryRun();
            for(int i=0;i<900;i++)read.Step(.05f,0,0,false,false,false,false,false,false);
            Require(read.Index==0,"manual text should wait");
            read.Step(.05f,0,0,false,false,false,false,false,true);
            Require(read.Index==1,"autoplay");
            DefenceChecks();
        }
    }
}
