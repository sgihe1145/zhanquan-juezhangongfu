using System;

namespace Northline
{
    // A parallel viewpoint. Markers are also used by the director and the sound mix.
    // No scene depends on a numbered line, so editing a line never retimes another shot.
    public sealed partial class StoryRun
    {
        public enum Shot
        {
            None, Patrol, Tower, Qu, Cai, Approach, Yard, Ask, Orders, Gate, Street, Ambush,
            Down, Count, Covering, Wounded, Support, Withdraw,
            Alarm, Gun, Salvo, Shout, Quiet, Rotors, Above, Shelter, Veteran, Blast, Ring, Rise, Loss,
            Tracks, NoMatch, Chief, Counter, Stop, Last, Bayonets, Grapple, Saved, PickUp, Basketball,
            Cornered, Breach, Reply, Li, Fan, Retreat, Hit, Jump, Wreck, TurnBack, Help, Pair,
            Lift, Entrance, Hall, Five, Watch, End
        }
        public static readonly string[] DefenceTitles={
            "奔赴火场与后门伏击","四号院工事与死神降临","钢铁碾压与刺刀肉搏","钢铁奇兵与撤入四号楼"
        };
        public readonly bool Second;
        public Beat[] Script => Extended?Get(Episode).beats:Third?ShieldBook:Second ? Defence : Book;
        public string[] Sections => Extended?Get(Episode).titles:Third?ShieldTitles:Second ? DefenceTitles : Titles;
        public string Place
        {
            get
            {
                if(Extended)return ShotPlan.location;if(Third)return ShieldPlace;
                if(!Second)return Places[(int)Now.room];
                var shot=Now.shot;
                if(shot<=Shot.Approach)return "林荫道";
                if(shot>=Shot.Gate && shot<=Shot.Support)return "后门";
                if(shot==Shot.Withdraw)return "返回四号院";
                if(shot>=Shot.Hall)return "四号楼内";
                if(shot>=Shot.Retreat && shot<=Shot.Wreck)return "四号楼门前";
                return "四号院";
            }
        }

        static Beat Cut(int n,Shot id,string speaker,string line,float time,Sound sound=Sound.None)
            => new Beat(n,Set.Perimeter,Action.Hear,speaker,line,"",0,0,time,-1,sound,id);
        static Beat Task(int n,Shot id,Action action,string goal,float x,float z,float time,
                         string speaker="",string line="",Sound sound=Sound.None)
            => new Beat(n,Set.Perimeter,action,speaker,line,goal,x,z,time,-1,sound,id);

        // The player is the unnamed sixth member of the patrol, not the student from chapter one.
        public static readonly Beat[] Defence={
            Cut(0,Shot.Patrol,"与第一章同时    /    迟帮巡逻队","我们一共六个人。曲以达、才盛杰、三个巡逻队员，还有我。刚才，脚下只有踩碎落叶的声音。",7.2f),
            Cut(0,Shot.Tower,"我","脚下猛地一震。那边是二号楼。黑烟里，半张课本的纸打着旋飘了下来。",5.9f,Sound.Blast),
            Cut(0,Shot.Qu,"曲以达","二号楼炸了！",3.2f),
            Cut(0,Shot.Cai,"才盛杰","别废话了，那绝对不是煤气爆炸，是导弹！二号楼肯定出大事了！",5.4f),
            Task(0,Shot.Approach,Action.Walk,"跟上曲以达和才盛杰",7.5f,6.45f,0,"我","我们六个沿着红砖墙跑，拐过去就是四号院。"),
            Cut(0,Shot.Yard,"迟帮排长","快！沙袋再堆高两层！王帮的先头部队已经突破外围封锁线了，马上就到后门！",6.4f,Sound.Clang),
            Cut(0,Shot.Ask,"我","排长！二号楼那边怎么样了？",3.5f),
            Cut(0,Shot.Orders,"迟帮排长","联系不上了！电台全被干扰了！你们六个赶紧去后门侦察一下敌情，如果顶不住立刻撤回四号院！",7.8f,Sound.Radio),
            Task(0,Shot.Gate,Action.Walk,"跟随巡逻队走到半开的铁门",2.8f,28.85f,0),
            Cut(0,Shot.Street,"我","车门全开着。街上一个人也看不见。走在最前面的两个队员刚跨过门槛。",5.6f),
            Cut(0,Shot.Ambush,"才盛杰","隐蔽！是伏击！！",2.9f,Sound.Shots),
            Task(0,Shot.Down,Action.Brace,"伏在砖垛后面",1.27f,26.65f,2.15f,"我","才盛杰一把将我拽了回来。砖屑落了满脸。",Sound.Crack),
            Cut(0,Shot.Count,"我","再数一遍。曲以达、才盛杰、我，还有一个捂着胳膊的队员。最前面那两个人没能回来。",7.1f),
            Cut(0,Shot.Covering,"曲以达","快撤回四号院！我掩护！",3.7f,Sound.Shots),
            Cut(0,Shot.Wounded,"才盛杰","走！往回撤！",3.1f,Sound.Crack),
            Task(0,Shot.Support,Action.Aid,"帮才盛杰扶起受伤的队员",4.25f,26.5f,1.45f),
            Task(0,Shot.Withdraw,Action.Walk,"和剩下的队员一起退回沙袋后",3.2f,6.85f,0,"我","来时没觉得这条路有多长。现在，每走一步，脚边的水泥地上就多一个白点。",Sound.Shots),

            Cut(1,Shot.Alarm,"四号院    /    民兵","来了！他们冲进来了！全员准备战斗！",4.2f,Sound.Clang),
            Cut(1,Shot.Gun,"我","我翻进沙袋后面。身旁那挺刚架好的重机枪响了，震得胸口发麻。",5.4f,Sound.Shots),
            Task(1,Shot.Salvo,Action.Defend,"和曲以达一起守住防线",.1f,7.44f,6,"迟帮排长","打！给我狠狠地打！"),
            Cut(1,Shot.Shout,"曲以达","来啊！刚才不是挺嚣张吗！",3.8f,Sound.Crack),
            Cut(1,Shot.Quiet,"我","他们退回了街上。工事里有人在欢呼。我手心里全是汗，连弹匣都拿不稳。",6.5f),
            Cut(1,Shot.Rotors,"我","突、突、突……欢呼声停了。所有人都在抬头。",4.7f),
            Cut(1,Shot.Above,"四号院    /    上空","一架阿帕奇从屋顶后面升了起来，正悬在我们头顶。",4.7f),
            Task(1,Shot.Shelter,Action.Brace,"伏低，等冲击过去",.1f,7.44f,1.55f,"民兵","是武装直升机！！快散开！卧倒！！"),
            Cut(1,Shot.Veteran,"我","有人猛地扑过来，把我压到泥水里。是刚才和我们挤在一起的老兵。",4.9f),
            Cut(1,Shot.Blast,"我","一下，又一下。课桌、沙袋和那挺重机枪，全被掀了起来。",4.7f,Sound.Blast),
            Cut(1,Shot.Ring,"我","什么都听不见了。只有一声很长、很细的嗡鸣。",5.4f,Sound.Ring),
            Task(1,Shot.Rise,Action.Free,"撑住地面，慢慢坐起",.1f,7.44f,2.5f),
            Cut(1,Shot.Loss,"我","压在我身上的人不动了。他还睁着眼睛，望着天。是他救了我。",6.8f),

            Cut(2,Shot.Tracks,"几分钟后    /    四号院","旋翼声远了。水洼又在发抖。这回，声音是从地面传来的。铁门倒了。",6.1f),
            Cut(2,Shot.NoMatch,"幸存的队员","完了……我们没有坦克……这拿什么打啊……拿步枪打吗……",5.4f),
            Cut(2,Shot.Chief,"迟帮排长","拿命打！！想活命的都别缩着了！反坦克组！跟我上！",4.9f),
            Cut(2,Shot.Counter,"我","排长从废墟里爬出来，一条胳膊垂着。几个跟我差不多大的人跟着他冲进了烟里。",6.2f,Sound.Shots),
            Cut(2,Shot.Stop,"我","一辆坦克停下了，两辆步兵战车也烧了起来。我们能挡住它们的东西，已经全用完了。",6.7f,Sound.Blast),
            Task(2,Shot.Last,Action.Walk,"退到曲以达身边",.35f,3.1f,0,"我","工事塌了。王帮的步兵已经冲进来了。",Sound.Shots),
            Cut(2,Shot.Bayonets,"曲以达","子弹快没了！上刺刀！！",3.5f,Sound.Clang),
            Task(2,Shot.Grapple,Action.Resist,"撑住，别松手",.35f,3.1f,3,"我","枪被踢飞了。背后是断墙，面前那个人把我摁住。我只能拼命抓紧他的手腕。",Sound.Knock),
            Cut(2,Shot.Saved,"才盛杰","发什么呆，捡枪！",3.8f,Sound.Crack),
            Task(2,Shot.PickUp,Action.Interact,"捡回掉在地上的枪",-1.48f,4.65f,1.12f),
            Cut(2,Shot.Basketball,"曲以达","子弹快打光了。看来今天真要交代在这儿了……哥几个，下辈子再一起打球吧。",7.9f),

            Cut(3,Shot.Cornered,"我","只剩下我们三个，背靠着背。两辆坦克的炮塔慢慢转了过来。",5.1f),
            Cut(3,Shot.Breach,"我","西边的红砖墙，突然被撞开了。",4.7f,Sound.Blast),
            Cut(3,Shot.Reply,"曲以达","是99A！！咱们有坦克了！！",4.9f,Sound.Clang),
            Cut(3,Shot.Li,"李佳铮","别愣着了哥几个！快往四号楼撤！我这儿还有最新款的高级急救包和止血凝胶，管够！",6.6f),
            Cut(3,Shot.Fan,"樊宗希","别管这败家玩意儿了！王帮的侦察无人机和反坦克小组已经锁定我们了，这辆坦克撑不了多久！快往四号楼退！",8.3f,Sound.Radio),
            Task(3,Shot.Retreat,Action.Walk,"和曲以达、才盛杰撤向四号楼门口",1.45f,-7.35f,0,"我","李佳铮脖子上还挂着耳机。樊宗希紧抱着那块平板。他们俩在车上，替我们争取时间。",Sound.Shots),
            Cut(3,Shot.Hit,"我","就差一步就进门了。身后传来几声巨响。回头一看，99A着火了。",5.4f,Sound.Blast),
            Cut(3,Shot.Jump,"车上    /    呼喊声","跳车！快跳车！！",3.7f,Sound.Clang),
            Cut(3,Shot.Wreck,"我","李佳铮和樊宗希摔了下来。气浪把两人掀出去好远。车里其余的人，没能出来。",6.5f,Sound.Blast),
            Task(3,Shot.TurnBack,Action.Walk,"折返回去，找到李佳铮",-3.54f,.17f,0,"我和曲以达","救人！！"),
            Task(3,Shot.Help,Action.Aid,"把李佳铮架到肩上",-3.54f,.17f,2.15f),
            Cut(3,Shot.Pair,"我","曲以达已经拖起了樊宗希。他连摔下来的时候，都没松开怀里的平板。",5.6f),
            Cut(3,Shot.Lift,"我","才盛杰还在台阶上等我们。他只剩最后几发子弹了。",4.5f,Sound.Crack),
            Task(3,Shot.Entrance,Action.Escort,"扶着李佳铮，五个人一起进楼",1.48f,-11.8f,0),
            Cut(3,Shot.Hall,"四号楼    /    门内","我们跌进门里，摔在冰冷的水泥地上。刚一进来，迫击炮声就在身后响了。",5.1f,Sound.Door),
            Cut(3,Shot.Five,"我","曲以达，才盛杰，李佳铮，樊宗希。算上我，五个。我们靠着墙，谁也没说话。",7.3f),
            Cut(3,Shot.Watch,"楼道里","嘀。嘀。嘀。李佳铮手腕上，八块表挨得紧紧的。心率警告还在响。",7.2f),
            Task(3,Shot.End,Action.End,"",0,0,0)
        };

        // Coordinates are local to an independent, compressed stage. Keep the endpoints
        // consistent across cut transitions, direct chapter starts and checkpoint retries.
        void SetPosition(float x,float z,bool low=false) { X=x;Z=z;Low=low; }
        void PlaceDefence()
        {
            switch(Now.shot)
            {
                case Shot.Patrol:SetPosition(11.5f,-5.5f);break;
                case Shot.Gate:SetPosition(7.4f,6.35f);break;
                case Shot.Down:SetPosition(Now.x,Now.z);break;
                case Shot.Support:SetPosition(1.2f,28.35f,true);break;
                case Shot.Withdraw:SetPosition(4.2f,26.25f);break;
                case Shot.Alarm:case Shot.Salvo:case Shot.Shelter:SetPosition(.1f,7.44f);break;
                case Shot.Rise:SetPosition(.1f,7.44f,true);break;
                case Shot.Tracks:SetPosition(.1f,6.95f);break;
                case Shot.Grapple:SetPosition(.35f,3.1f);break;
                case Shot.PickUp:SetPosition(.35f,3.1f,true);break;
                case Shot.Cornered:SetPosition(-.9f,3.8f);break;
                case Shot.Retreat:SetPosition(-1.35f,3.3f);break;
                case Shot.TurnBack:SetPosition(1.46f,-7.1f);break;
                case Shot.Help:SetPosition(-3.01f,-.74f);break;
                case Shot.Entrance:SetPosition(-3.02f,-.72f);break;
            }
        }

        public bool Fixed => Now.action==Action.Hide || Now.action==Action.Cover || Now.action==Action.Brace ||
            Now.action==Action.Farewell || Now.action==Action.Free || Now.action==Action.Defend || Now.action==Action.Resist;
        public bool WantsLow => Now.action==Action.Defend && Progress>=2.4f && Progress<3.9f;
        public bool ReturningFire => Now.action==Action.Cover || (Now.action==Action.Defend && !WantsLow && !Low);
        bool NeedDoor => Now.shot==Shot.Entrance && Z> -7.38f && (X<.23f || X>2.72f);
        bool NeedPassage => Now.shot==Shot.Gate && Z<10.5f && (X<1.91f || X>4.49f);
        bool NeedReturn => Now.shot==Shot.Withdraw && Z>7.69f && (X<1.91f || X>4.49f);
        bool NeedCorner => Now.shot==Shot.Retreat && Z>.71f;
        float PathX => NeedDoor?1.45f:NeedCorner?-.97f:NeedPassage || NeedReturn?3.28f:Now.x;
        float PathZ => NeedDoor?-7.18f:NeedCorner?.36f:NeedPassage?7.1f:NeedReturn?11.14f:Now.z;

        void MoveDefence(float x,float z)
        {
            var p=Now.shot;
            float xmin=-5,xmax=6,zmin=-7.63f,zmax=7.58f;
            if(p==Shot.Approach) {xmin=6.6f;xmax=13.5f;zmin=-6.35f;}
            if(p==Shot.Gate || p==Shot.Withdraw || p==Shot.Support)
            {
                xmin=.6f;xmax=7.9f;zmin=5.5f;zmax=29.28f;
                if(p==Shot.Support)zmin=24;
                float trialZ=Clamp(Z+z,zmin,zmax);
                // Open gap in the desk barricade. Slide along the sandbags, never through them.
                if(trialZ>7.69f && trialZ<10.35f && (X<1.74f || X>4.68f))trialZ=Z;
                if(trialZ>7.69f && trialZ<10.35f){xmin=1.74f;xmax=4.68f;}
                if(trialZ>25.8f)xmax=5.75f;
                Z=trialZ;
            }
            else if(p==Shot.Entrance)
            {
                float trialZ=Clamp(Z+z,-13.3f,.73f);
                if(trialZ< -7.65f && (X<.13f || X>2.74f))trialZ=Z;
                if(trialZ< -7.65f){xmin=.13f;xmax=2.74f;}
                Z=trialZ;
            }
            else
            {
                if(p==Shot.Last || p==Shot.PickUp){xmin=-2.6f;xmax=3.6f;zmin=2.1f;}
                if(p==Shot.Retreat || p==Shot.TurnBack || p==Shot.Help)
                {xmin=-4.8f;xmax=4.55f;zmax=p==Shot.Retreat?3.5f:1.7f;}
                float trialZ=Clamp(Z+z,zmin,zmax);
                // A remnant of brick wall beside the trench blocks the direct line.
                if(p==Shot.Retreat || p==Shot.TurnBack || p==Shot.Help)
                {
                    if(trialZ>.77f && trialZ<1.9f && X>-.31f)trialZ=Z;
                    if(trialZ>.77f && trialZ<1.9f)xmax=-.31f;
                }
                Z=trialZ;
            }
            X=Clamp(X+x,xmin,xmax);
        }
    }
}
