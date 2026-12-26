using System;
using UnityEngine;

namespace Northline
{
    public enum GameMode { Flags, Conquest, Breakthrough, Defusal }

    [Serializable]
    public sealed class Member
    {
        public int slot, role, nextRole, tags, captures, revives, points, deaths;
        public bool blade;
        public float slash;
        public int weapon, stowed, grenades;
        public int[] mag = new int[5], pool = new int[5];
        public bool staging, holding;
        public int rejected;
        public int rounds { get => mag[weapon]; set => mag[weapon] = value; }
        public int reserve { get => pool[weapon]; set => pool[weapon] = value; }
        public float yaw, pitch, health = 100, down, cooldown, safe = 2, reload, sinceHit, kit, revive, flash, marked, swap, toss, burst;
        public Vector3 position, box;
        public Vector3 travel;
        public Vector3 shotEnd, surfaceNormal;
        public bool airborne;
        public float stance;
        public float Low => stance*stance*(3-2*stance);
        public float EyeHeight => 1.63f-.56f*Low;
        public float Height => 1.83f-.56f*Low;
        public float kickUp,kickSide,bloom,focus;
        public float damageBearing, hitRange, lastDamage;
        public int hitBy=-1, received;
        public int deployment, rescuer=-1, assists, supplies, lastAttacker=-1, shots, hits, boxType;
        public float request, boxLife, supplyTick, speed;
        public int Side => slot & 1;
        public int Squad => (slot / 6)*2 + Side;
        public bool Up => !staging && down <= 0;
        public void Equip()
        {
            weapon = MatchState.RoleWeapon[Mathf.Clamp(role, 0, 3)];
            stowed = 3;
            for (int i = 0; i < mag.Length; i++) { mag[i] = 0; pool[i] = 0; }
            mag[weapon] = MatchState.Mag[weapon]; pool[weapon] = MatchState.Pool[weapon];
            mag[3] = MatchState.Mag[3]; pool[3] = MatchState.Pool[3];
            grenades = 2; holding = blade = false;slash=0;
            WeaponHandling.Reset(this);
            reload = swap = toss = burst = 0;
        }
        public void Reload()
        {
            if (Up && rounds < MatchState.Mag[weapon] && reserve > 0 && reload <= 0) reload = MatchState.Load[weapon];
        }
    }

    // Sole owner of objective/score transitions. Presentation and transport read the same state.
    [Serializable]
    public sealed class MatchState
    {
        public const int Knife=-3, Touch=-2, Explosion=-1;
        public enum Outcome { Down, Eliminated, Tagged }
        [Serializable]
        public struct Report
        {
            public int attacker, victim, cause;
            public Outcome outcome;
            public float time, distance;
        }
        public Report[] events=new Report[12];
        public int eventCount;

        void ReportResult(Member p,Outcome kind)
        {
            if(p.lastAttacker<0) return;
            events[eventCount++%events.Length]=new Report{
                attacker=p.lastAttacker, victim=p.slot, cause=p.hitBy, time=time,
                outcome=kind, distance=p.hitRange
            };
        }
        public static readonly Vector3[] Bases = {new Vector3(13,0,-7),new Vector3(-23,0,104)};
        public static readonly Vector3[] Nodes = {new Vector3(-6,0,0),new Vector3(24,0,53),new Vector3(-22.3f,0,109)};
        public static readonly string[] Labels = {"环形跑道","中央广场","三联球场"};
        public static readonly string[] Roles = {"突击","医疗","支援","侦察"};
        public static readonly string[] Modes = {"运动夺旗","据点征服","分区突破","爆破行动"};
        // Slot 3 is the common sidearm.
        public static readonly string[] Weapons = {"AK-47","MP9","AWP","Glock-18","HK416"};
        public static readonly int[] Mag = {30,30,10,20,40}, Pool = {90,120,30,120,160};
        public static readonly float[] Load = {2.43f,2.17f,3.67f,1.80f,2.81f}, Beat = {.10f,.07f,1.46f,.15f,.083f};
        public static readonly float[] Power = {36f,26f,115f,30f,29f}, Limit = {59f,35f,108f,30f,64f};
        public static readonly bool[] Semi = {false,false,true,true,false};
        public static readonly int[] RoleWeapon = {0,1,4,2};
        public const float CaptureRadius=8.5f;
        // Each side owns a permanent home. Forward deployment is an explicit selection.
        static readonly Vector3[] Starts={new Vector3(-5,0,-18),new Vector3(-23,0,129)};
        public Member[] players;
        public GameMode mode;
        public DefusalRound mission;
        public bool Defuse => mode==GameMode.Defusal;
        public bool Sport => mode == GameMode.Flags;
        public bool Assault => mode == GameMode.Breakthrough;
        public float Duration => Sport ? 300 : 420;
        public float time, unlock, income;
        public bool finished, overtime;
        public int stage, winner = -1;
        public int[] score = new int[2], owner = {-1,-1,-1}, holder = {-1,-1}, orders = {-1,-1,-1,-1};
        public float[] progress = new float[3], dropped = new float[2], expires = new float[4];
        public Vector3[] flags = (Vector3[])Bases.Clone();
        public Vector3[] nades = new Vector3[0];
        public Vector3 blastPos;
        public Vector3[] blastHistory=new Vector3[8];
        public int blasts;
        public string message;
        public float messageUntil;

        public MatchState(GameMode mode)
        {
            this.mode = mode;
            if(Defuse)
            {
                players=new Member[6];
                for(int k=0;k<6;k++)players[k]=new Member{slot=k};
                mission=new DefusalRound();mission.Begin(this);
                return;
            }
            players = new Member[Sport ? 6 : 12];
            time = Sport ? -3 : -6;
            if (Assault)
            {
                score[0] = 50;
                for(int j=0;j<3;j++) {owner[j]=1;progress[j]=-1;}
            }
            else if (!Sport) score[0] = score[1] = 155;
            for(int i=0;i<players.Length;i++)
            {
                var p = players[i] = new Member{slot=i, nextRole=(i/2)%4};
                Deploy(p);
            }
        }

        public void Notice(string text) {message=text;messageUntil=time+2.6f;}
        public Vector3 Spawn(int slot)
        {
            if(Defuse)return mission.Home(slot);
            int side=slot%2, i=slot/2;
            if (Sport) return Bases[side]+new Vector3(i==0?0:i==1?-3:3,.01f,(side==0?-1:1)*(i==0?5:1));
            return Starts[side]+new Vector3((i%3-1)*3,.01f,(side==0?-1:1)*(i/3)*3.2f);
        }

        public void LeaveField(Member p)
        {
            if(p.staging) return;
            if (!Defuse && p.health<=0)
            {
                if(!Sport) ReportResult(p,Outcome.Eliminated);
                p.deaths++;
                if (!Sport && (!Assault || p.Side==0)) score[p.Side]=Mathf.Max(0,score[p.Side]-1);
            }
            p.staging=true;
            WeaponHandling.Reset(p);
            p.down=p.speed=p.revive=0;
            p.travel=Vector3.zero;
            p.holding=false;p.rescuer=-1;
        }

        public void Deploy(Member p)
        {
            LeaveField(p);
            p.staging=false;
            p.position=Spawn(p.slot);
            p.travel=Vector3.zero;p.airborne=false;p.stance=0;
            Vector3 goal=Sport ? Bases[1-p.Side] : Nodes[Assault ? Mathf.Min(stage,2) : p.Side*2];
            p.yaw=Quaternion.LookRotation(goal-p.position).eulerAngles.y;
            p.role=p.nextRole;
            p.health=100;
            p.safe=2f;
            p.down=p.revive=p.cooldown=p.kit=p.sinceHit=p.marked=p.flash=p.pitch=p.speed=p.request=0;
            p.Equip();
            p.rescuer=p.lastAttacker=-1;
        }

        public void Hit(Member source,Member target,float amount,Vector3? explosion=null)
        {
            if (finished || time<0 || source.Side==target.Side || !source.Up || target.safe>0 || !target.Up) return;
            if(Defuse)
            {
                if(mission.phase!=DefusalRound.Phase.Live && mission.phase!=DefusalRound.Phase.Armed)return;
                amount=mission.Reduce(target,amount);
            }
            source.hits++;
            int previous=target.sinceHit<6?target.lastAttacker:-1;
            target.lastAttacker=source.slot;
            var delta=(explosion??source.position)-target.position;
            target.received++;
            target.damageBearing=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            target.hitRange=Vector3.Distance(source.position,target.position);
            target.hitBy=Sport?Touch:explosion.HasValue?Explosion:source.blade?Knife:source.weapon;
            target.lastDamage=Mathf.Min(target.health,amount);
            target.health=Mathf.Max(0,target.health-amount);
            target.sinceHit=0;
            if (target.health>0) return;
            target.holding=false;
            WeaponHandling.Reset(target);
            target.down=Sport ? 4 : 9;
            if(Defuse){target.down=999;target.deaths++;mission.Credit(source.slot,300);}
            ReportResult(target,Sport?Outcome.Tagged:Outcome.Down);
            target.speed=0;target.travel=Vector3.zero;target.airborne=false;
            source.tags++;
            source.points+=100;
            if(previous>=0 && previous!=source.slot){players[previous].assists++;players[previous].points+=50;}
            int flag=source.Side;
            if (Sport && holder[flag]==target.slot)
            {
                holder[flag]=-1;
                dropped[flag]=12;
                flags[flag]=new Vector3(target.position.x,0,target.position.z);
                Notice("队旗掉落");
            }
        }

        public void Finish(int side)
        {
            if (finished) return;
            winner=side;
            finished=true;
            foreach(var p in players) p.points+=p.Side==side?200:60;
        }
        int Leader => score[0]==score[1] ? -1 : score[0]>score[1] ? 0 : 1;
        public bool Home(int t) => holder[t]<0 && dropped[t]<=0;
        void Return(int t) {holder[t]=-1; dropped[t]=0; flags[t]=Bases[t];}
        void Flags(float dt)
        {
            if (time>=Duration) {Finish(Leader);return;}
            for(int t=0;t<2;t++)
            {
                if (holder[t]>=0) flags[t]=players[holder[t]].position;
                else if (dropped[t]>0)
                {
                    dropped[t]-=dt;
                    if (dropped[t]<=0) Return(t);
                    else foreach(var p in players)
                        if (p.Side==t && p.Up && Vector3.Distance(p.position,flags[t])<2.2f)
                        { Return(t); Notice("队旗已追回");break; }
                }
                if (holder[t]<0) foreach(var p in players)
                    if (p.Side!=t && p.Up && Vector3.Distance(p.position,flags[t])<=2.12f)
                    {
                        holder[t]=p.slot; dropped[t]=0; p.safe=0;
                        Notice(p.Side==0?"蓝队取得橙旗":"橙队取得蓝旗");break;
                    }
            }
            for(int t=0;t<2;t++)
            {
                if (holder[t]<0) continue;
                var p=players[holder[t]];
                if (Home(p.Side) && Vector3.Distance(p.position,Bases[p.Side])<=2.8f)
                {
                    p.captures++;p.points+=200;
                    Return(t);
                    Notice("夺旗成功");
                    if (++score[p.Side]>=3) Finish(p.Side);
                }
            }
        }

        public static bool Inside(Member p,int j) => p.Up && (p.position-Nodes[j]).sqrMagnitude<=CaptureRadius*CaptureRadius;
        int Capture(int j,float dt)
        {
            int blue=0,orange=0;
            foreach(var p in players) if (Inside(p,j)) {if(p.Side==0) blue++;else orange++;}
            if (blue==orange)
            {
                if (blue==0) progress[j]=Mathf.MoveTowards(progress[j],owner[j]<0?0:owner[j]==0?1:-1,.065f*dt);
                return blue;
            }
            int side=blue>orange?0:1;
            float dir=side==0?1:-1;
            float speed=(1+.2f*Mathf.Min(3,Mathf.Abs(blue-orange)-1))/(Assault?16:8);
            if (Assault) speed*=side==0?1.32f:.81f;
            progress[j]=Mathf.MoveTowards(progress[j],dir,dt*speed);
            if (owner[j]==1-side && progress[j]*dir>=0) owner[j]=-1;
            if (owner[j]==side || progress[j]!=dir) return blue;
            owner[j]=side;
            foreach (var p in players) if (p.Side==side && Inside(p,j))
            {
                p.captures++;
                p.points+=orders[p.Squad]==j?250:200;
            }
            Notice((side==0?"蓝队控制 ":"橙队控制 ")+Labels[j]);
            if (Assault && side==0)
            {
                score[1]=++stage;
                for(int i=0;i<4;i++) orders[i]=-1;
                if (stage==3) Finish(0);
                else {unlock=time+10;score[0]+=12;Notice("区域突破    增援 +12");}
            }
            return blue;
        }

        public void Step(float dt)
        {
            if (finished) return;
            time+=dt;
            if(time<0) return;
            if(Sport) {Flags(dt);return;}
            for(int i=0;i<4;i++) if(time>=expires[i]) orders[i]=-1;
            if(Assault)
            {
                int attackers=time>=unlock ? Capture(stage,dt) : 0;
                if(!finished && (time>=Duration || score[0]<=0))
                {
                    overtime=stage==2 && attackers>0 && progress[stage]>-1;
                    if(!overtime) Finish(1);
                }
                return;
            }
            for(int i=0;i<3;i++) Capture(i,dt);
            income+=dt;
            while(income>=3)
            {
                income-=3;
                int lead=0;
                foreach(int side in owner) lead+=side==0?1:side==1?-1:0;
                int loser=lead>0?1:0;
                score[loser]=Mathf.Max(0,score[loser]-Mathf.Abs(lead));
            }
            if(time>=Duration || Mathf.Min(score[0],score[1])<=0) Finish(Leader);
        }
    }
}
