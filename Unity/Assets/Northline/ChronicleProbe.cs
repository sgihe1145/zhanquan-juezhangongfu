using System;
using K=Northline.StoryRun.PlayKind;

namespace Northline
{
    // Both the headless checks and graphical player feed ordinary controls.
    public static class ChronicleProbe
    {
        internal static void Input(StoryRun r,bool reverse,out float x,out float z,out bool use)
        {
            x=0;z=0;use=false;
            switch(r.Kind)
            {
                case K.Listen:
                case K.Manifest:
                    if(r.Found==7 && r.Channel==1)use=((int)(r.Time*5)%2)==0;
                    else if(r.Found==7 || (r.Found&(1<<r.Channel))!=0)
                        x=((int)(r.Time*5)%2)==0?0:reverse?-1:1;
                    else use=true;
                    break;
                case K.Bell:use=r.Progress<2.4f;break;
                case K.Search:
                    int i=r.Found==0?(reverse?1:0):r.Found==1?1:0;
                    x=Math.Sign(StoryRun.ClueX(i)-r.X);z=Math.Sign(StoryRun.ClueZ(i)-r.Z);
                    use=r.Inspect==i;break;
                case K.Reply:x=reverse?1:-1;use=r.Answer>=0;break;
                case K.Passage:z=1;use=r.Warn;break;
                case K.Tow:z=1;use=r.Load<.8f;break;
                case K.Pulse:use=r.Wave>.82f;break;
                case K.Tune:
                case K.Steer:x=r.Aligned?0:Math.Sign(r.Signal-r.Dial);use=r.Aligned;break;
            }
        }
        public static void Verify()
        {
            foreach(int id in StoryRun.Order)
            {
                if(id<=3)continue;
                var r=new StoryRun(episode:id);
                for(int i=0;i<r.Sections.Length;i++)
                {
                    var checkpoint=new StoryRun(i,episode:id);
                    if(checkpoint.Now.part!=i || !checkpoint.ShotPlan.first)throw new Exception("Checkpoint "+id+"."+i);
                }
                for(int variant=0;variant<3;variant++)
                {
                    r=new StoryRun(episode:id){Assist=variant==2};
                    float dt=variant==0?.083f:variant==1?.016f:.033f;
                    int tasks=0;
                    while(r.Kind!=K.Finish)
                    {
                        int beat=r.Index;
                        if(!r.Now.Scene)
                        {
                            tasks++;
                            for(int f=0;f<23;f++)r.AdvanceFrame(.1f,0,0,false,true,true);
                            if(r.Index!=beat || r.Progress!=0)throw new Exception("Unattended action "+id+"."+beat);
                            r.Retry();
                        }
                        while(r.Index==beat)
                        {
                            if(r.Time>35)throw new Exception("Stalled "+id+"."+beat+" "+r.Kind);
                            Input(r,variant==1,out var x,out var z,out var use);
                            r.AdvanceFrame(dt,x,z,use,variant!=1,variant==1);
                        }
                    }
                    if(tasks<6)throw new Exception("Missing interactions");
                }
            }
        }
    }
}
