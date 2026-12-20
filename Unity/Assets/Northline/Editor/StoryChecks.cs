using System;
using System.IO;
using Act=Northline.StoryRun.Action;
namespace Northline.Import
{
    public static class StoryChecks
    {
        static void Require(bool ok,string what)
        {
            if(!ok)throw new InvalidDataException("Story: "+what);
        }

        public static void Verify()
        {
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
        }
    }
}
