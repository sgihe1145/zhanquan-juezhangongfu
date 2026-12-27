using System;
using M=Northline.StoryRun.Moment;

namespace Northline.Import
{
    public static class ShieldChecks
    {
        static void Require(bool test,string what)
        {
            if(!test)throw new InvalidOperationException("Shield: "+what);
        }
        static StoryRun At(M m)
        {
            var r=new StoryRun(0,false,true);
            while(r.M<m)r.Next();
            return r;
        }
        static void Play(StoryRun r,float dt,bool touch)
        {
            bool recall=false,reality=false,door=false;int shots=0;
            for(int k=0;k<25000 && r.M!=M.End;k++)
            {
                var m=r.M;float yaw=0,pitch=0;
                if(r.Combat)
                    for(int i=0;i<r.Opponents;i++)if(r.Strength[i]>0)
                    {
                        yaw=r.AimYaw(i);pitch=r.AimPitch(i);break;
                    }
                if(m==M.Pace)recall=r.Memory;
                if(m==M.Cold)reality=!r.Memory;
                if(m==M.Seal)door=true;
                r.ShieldTick(dt,0,1,yaw,pitch,false,m==M.Barrage && !r.Low,!r.Running || r.Exhale,
                    r.Combat,false,true,touch);
                if(r.Fired)shots++;
                Require(!r.Failed,"auto replay "+m);
                Require(r.M==m || (int)r.M==(int)m+1,"linear order");
            }
            Require(r.M==M.End && recall && reality && door && shots==14,"story and combat");
        }
        public static void Verify()
        {
            Play(At(M.Chalk),1f/60,false);
            Play(At(M.Chalk),1f/15,true);
            for(int i=0;i<5;i++)
            {
                var r=new StoryRun(i,false,true);
                Require(r.Third && !r.Second && r.Now.part==i && r.Place.Length>0,"resume "+i);
            }
            foreach(var m in new[]{M.Contact,M.SecondLine,M.Barrage,M.Rear,M.Escape,M.Door})
            {
                var r=At(m);
                for(int i=0;i<400;i++)r.ShieldTick(.1f,0,0,0,30,false,false,false,r.Combat,false,true,false);
                Require(r.Failed && r.M==m && r.Failures==1,"failure "+m);
                r.Retry();
                Require(!r.Failed && r.Time==0 && r.M==(m==M.Door?M.Escape:m),"retry "+m);
                r.Assist=true;
                for(int i=0;i<420;i++)r.ShieldTick(.1f,0,0,0,30,false,false,false,false,false,false,false);
                Require(!r.Failed,"assist "+m);
            }
            var still=At(M.Chalk);
            for(int i=0;i<90;i++)still.ShieldTick(.1f,0,0,0,0,false,false,false,false,false,false,false);
            Require(still.M==M.Chalk,"manual read");
            var fire=At(M.SecondLine);
            for(int i=0;i<50;i++)fire.ShieldTick(.05f,0,0,0,0,false,i==0,false,true,false,false,false);
            Require(fire.Rounds==fire.Capacity && fire.Alert==0,"covered");
            var miss=At(M.Contact);
            for(int i=0;i<54;i++)miss.ShieldTick(.05f,0,0,0,32,false,false,false,true,false,false,false);
            Require(miss.Reload>0 && miss.Strength[0]==2 && miss.Strength[1]==2,"miss and reload");
        }
    }
}
