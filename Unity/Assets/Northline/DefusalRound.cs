using System;
using UnityEngine;

namespace Northline
{
    // Only the host advances this clock. The entire small round state travels with the match.
    [Serializable]
    public sealed class DefusalRound
    {
        public enum Phase { Buy, Live, Armed, Result }
        public Phase phase;
        public float left,progress;
        public int number,carrier,site,worker,attack,lastWinner=-1;
        public string reason="";
        public Vector3 device;
        public int[] money=new int[6],primary=new int[6],armor=new int[6],losses=new int[2];
        public bool[] tools=new bool[6];
        public static readonly string[] Goods={"MP9","AK-47","HK416","AWP","护甲","拆除工具","手雷"};
        public static readonly int[] Price={1250,2650,2900,4450,650,400,300};
        static readonly int[] Gun={1,0,4,2};
        public const float BuySeconds=8, RoundSeconds=100, Fuse=40;
        public const int Cap=12000;
        public static Vector3 Point(int id)=>id==0?DefusalHall.At(11,0,0):DefusalHall.At(-6,-6,0);
        public Vector3 Home(int slot)=>DefusalHall.At((slot/2-1)*3,.04f,(slot%2==attack?-26:26));
        public void Begin(MatchState s)
        {
            Array.Clear(loose,0,loose.Length);
            number++;
            attack=number>6?1:0;
            phase=Phase.Buy;left=BuySeconds;progress=0;worker=site=-1;
            carrier=attack+2*((number-1)%3);
            bool reset=number==1 || number==7;
            if(reset)losses[0]=losses[1]=0;
            foreach(var p in s.players)
            {
                int k=p.slot;
                if(reset)money[k]=800;
                int nades=reset || !p.Up?0:p.grenades;
                if(reset || !p.Up){primary[k]=-1;armor[k]=0;tools[k]=false;}
                s.Deploy(p);
                hasPistol[k]=true;p.safe=0;p.lastDamage=0;p.yaw=p.Side==attack?0:180;
                p.weapon=primary[k]<0?3:primary[k];p.stowed=3;p.grenades=nades;
                p.rounds=MatchState.Mag[p.weapon];p.reserve=MatchState.Pool[p.weapon];
            }
            device=s.players[carrier].position;
            s.messageUntil=0;s.nades=Array.Empty<Vector3>();
        }
        [Serializable] public struct Loose {public int id,mag,reserve;public Vector3 pos;}
        public Loose[] loose=new Loose[12];
        public bool[] hasPistol=new bool[6];
        public bool HasGun(int k)=>hasPistol[k] || primary[k]>=0;
        public int Cost(Member p,int item)
        {
            int old=Array.IndexOf(Gun,primary[p.slot]);
            int price=Price[item]-(item<4 && old>=0?Price[old]:0);
            // Show only the part of a refund that actually fits in this wallet.
            return Math.Max(price,money[p.slot]-Cap);
        }
        public bool ReplacesGun(int k,int groundIndex)=>loose[groundIndex].id==4?hasPistol[k]:primary[k]>=0;
        public int Nearby(Member p)
        {
            int best=-1;float distance=3.24f;
            for(int i=0;i<loose.Length;i++)
            {
                if(loose[i].id==0)continue;
                float d=(p.position-loose[i].pos).sqrMagnitude;
                if(d>=distance || Physics.Linecast(p.position+Vector3.up,loose[i].pos+Vector3.up*.16f,1,QueryTriggerInteraction.Ignore))continue;
                best=i;distance=d;
            }
            return best;
        }
        public bool Exchange(Member p)
        {
            if(!p.Up || phase!=Phase.Live && phase!=Phase.Armed || p.swap>0 || p.toss>0 || p.holding || p.airborne || p.slash>0)return false;
            int k=p.slot,i=Nearby(p);
            bool take=i>=0;
            if(!take)
            {
                if(p.blade || !HasGun(k))return false;
                for(int j=0;j<loose.Length;j++)if(loose[j].id==0){i=j;break;}
            }
            if(i<0)return false;
            var item=loose[i];
            bool pistol=take?item.id==4:p.weapon==3;
            int give=pistol?(hasPistol[k]?3:-1):primary[k];
            // Exchange the matching slot atomically. Dropping the last firearm
            // leaves the player on the knife, even after a switch request.
            loose[i]=give<0?default:new Loose{id=give+1,mag=p.mag[give],reserve=p.pool[give],pos=p.position};
            if(give>=0)p.mag[give]=p.pool[give]=0;
            if(pistol)hasPistol[k]=take;
            else primary[k]=item.id-1;
            p.weapon=take?item.id-1:primary[k]>=0?primary[k]:3;
            p.stowed=hasPistol[k] && primary[k]>=0?(p.weapon==3?primary[k]:3):p.weapon;
            if(take){p.rounds=item.mag;p.reserve=item.reserve;}
            p.blade=!HasGun(k);p.reload=p.burst=p.slash=0;p.swap=.3f;
            WeaponHandling.Reset(p);return true;
        }
        public bool Eligible(Member p,int item)
        {
            int k=p.slot;
            if(phase!=Phase.Buy || !p.Up || item<0 || item>=Price.Length)return false;
            if(item<4)return primary[k]!=Gun[item];
            if(item==4)return armor[k]==0;
            if(item==5)return !tools[k] && p.Side!=attack;
            return p.grenades==0;
        }
        public bool Buy(Member p,int item)
        {
            int k=p.slot;
            if(!Eligible(p,item))return false;
            int cost=Cost(p,item);
            if(money[k]<cost)return false;
            money[k]=Math.Min(Cap,money[k]-cost);
            if(item<4)
            {
                primary[k]=p.weapon=Gun[item];p.stowed=3;
                p.rounds=MatchState.Mag[p.weapon];p.reserve=MatchState.Pool[p.weapon];
                WeaponHandling.Reset(p);
            }
            else if(item==4)armor[k]=50;
            else if(item==5)tools[k]=true;
            else p.grenades=1;
            return true;
        }
        public void AutoBuy(Member p)
        {
            if(primary[p.slot]<0 && !Buy(p,p.slot/2==2?3:1) && !Buy(p,1))Buy(p,0);
            if(p.Side!=attack && p.slot/2==0)Buy(p,5);
            Buy(p,4);Buy(p,5);
        }
        public void Credit(int slot,int sum){money[slot]=Mathf.Min(Cap,money[slot]+sum);}
        public float Reduce(Member p,float amount)
        {
            int absorbed=Mathf.Min(armor[p.slot],Mathf.RoundToInt(amount*.32f));
            armor[p.slot]-=absorbed;
            return amount-absorbed;
        }
        public int CanUse(Member p)
        {
            if(!p.Up || p.airborne)return -1;
            if(phase==Phase.Armed && p.Side!=attack && (device-p.position).sqrMagnitude<=2.15f*2.15f &&
               !Physics.Linecast(p.position+Vector3.up,device+Vector3.up*.24f,1,QueryTriggerInteraction.Ignore))return site;
            if(phase==Phase.Live && p.slot==carrier)
                for(int i=0;i<2;i++)if((Point(i)-p.position).sqrMagnitude<=3.6f*3.6f)return i;
            return -1;
        }
        void Close(MatchState s,int winner,string text)
        {
            if(phase==Phase.Result || s.finished)return;
            lastWinner=winner;reason=text;phase=Phase.Result;left=4;progress=0;worker=-1;
            losses[winner]=0;
            int payout=1400+500*Mathf.Min(4,losses[1-winner]++);
            foreach(var p in s.players)Credit(p.slot,p.Side==winner?3250:payout);
            s.score[winner]++;
            if(s.score[winner]>=7 || number>=12)
                s.Finish(s.score[0]==s.score[1]?-1:winner);
        }
        // Returns true when bodies must be reset to the next round's spawn positions.
        public bool Advance(MatchState s,Controls[] input,float dt)
        {
            if(s.finished)return false;
            s.time+=dt;left=Mathf.Max(0,left-dt);
            if(phase==Phase.Result)
            {
                if(left>0)return false;
                Begin(s);return true;
            }
            if(phase==Phase.Buy)
            {
                if(left<=0){phase=Phase.Live;left=RoundSeconds;}
                return false;
            }
            int a=0,b=0;
            foreach(var p in s.players)if(p.Up){if(p.Side==attack)a++;else b++;}
            if(phase==Phase.Live)
            {
                if(carrier>=0)
                {
                    var owner=s.players[carrier];device=owner.position;
                    if(!owner.Up)
                    {
                        carrier=-1;
                        if(Physics.Raycast(device+Vector3.up*.2f,Vector3.down,out var floor,3,1,QueryTriggerInteraction.Ignore))
                            device=floor.point+Vector3.up*.025f;
                        s.Notice("装置掉落");
                    }
                }
                if(carrier<0)foreach(var p in s.players)
                    if(p.Up && p.Side==attack && (device-p.position).sqrMagnitude<2.25f &&
                       !Physics.Linecast(p.position+Vector3.up,device+Vector3.up,1,QueryTriggerInteraction.Ignore))
                    {carrier=p.slot;s.Notice("装置已拾取");break;}
            }
            int actor=-1,zone=-1;
            foreach(var p in s.players)
            {
                var c=input[p.slot];
                if(!c.aid || c.fire || c.pressed || c.holdGrenade || p.reload>0 || p.toss>0 || p.swap>0 || p.speed>.65f)continue;
                int available=CanUse(p);
                if(available<0)continue;
                actor=p.slot;zone=available;
                if(actor==worker)break;
            }
            if(actor!=worker || actor<0){worker=actor;progress=0;}
            if(actor>=0)
            {
                float need=phase==Phase.Live?3:tools[actor]?4:6;
                progress+=dt/need;
                if(progress>=.99999f)
                {
                    Credit(actor,300);s.players[actor].captures++;
                    if(phase==Phase.Armed){Close(s,1-attack,"装置已解除");return false;}
                    site=zone;device=s.players[actor].position;
                    phase=Phase.Armed;left=Fuse;worker=carrier=-1;progress=0;
                    s.Notice((site==0?"A":"B")+" 区装置已启动");
                }
            }
            if(b==0)Close(s,attack,"防守方出局");
            else if(phase==Phase.Live && (a==0 || left<=0))Close(s,1-attack,a==0?"进攻方出局":"时间耗尽");
            else if(phase==Phase.Armed && left<=0)
            {
                s.blastPos=device;s.blastHistory[s.blasts++%s.blastHistory.Length]=device;
                Close(s,attack,"目标已引爆");
            }
            return false;
        }
    }
}
