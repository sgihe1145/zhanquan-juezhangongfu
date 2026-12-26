using UnityEngine;
using static Northline.FieldUI;
using Phase=Northline.DefusalRound.Phase;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Northline
{
    public sealed partial class MatchSession
    {
        DefusalHall guestHall;
        int seenRound;
        bool shop,roundOver,table;
        string transferLabel;
        void SyncRound(MatchState s)
        {
            var r=s.mission;
            bool newRound=r.number!=seenRound;
            if(newRound)
            {
                seenRound=r.number;
                yaw=s.players[local].yaw;pitch=0;
                aim=examine=grenadeKey=crouchLatch=table=false;
                shop=r.phase==Phase.Buy;
            }
            bool close=shop && r.phase!=Phase.Buy;
            if(close)shop=false;
            if(newRound || close || roundOver!=s.finished){roundOver=s.finished;SetCursor();}
        }
        void Purchase(int index)
        {
            var c=new Controls{buy=index+1,yaw=yaw};
            if(online)room.Submit(c);else sim.Input[local].Append(c);
        }
#if ENABLE_INPUT_SYSTEM
        bool RoundKeys(MatchState s,Keyboard keys)
        {
            table=Bindings.Held("Tab");
            if(s.mission.phase!=Phase.Buy)return !s.players[local].Up || s.mission.phase==Phase.Result;
            if(Bindings.Down("B")){shop=!shop;SetCursor();}
            if(shop && !table)for(int i=0;i<7;i++)
                if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)Purchase(i);
            return true;
        }
#endif
        void ShopPanel(float cx,float cy,Member me,DefusalRound r)
        {
            float x=cx-400,y=cy-188;
            RectAt(x,y,800,392,Ink);RectAt(x,y,800,3,Amber);
            Text(x+30,y+20,26,Color.white,"回合补给");
            Text(x+220,y+26,16,Pale,MobilePad.Active?"点按购买    /    倒计时结束自动关闭":"数字键或点击购买     /     "+KeyHint("B")+" 收起");
            Text(x+530,y+17,27,Medic,"$ "+r.money[local],236,End);
            Text(x+30,y+70,14,Amber,"主武器     /     换购按原价抵扣");
            Text(x+410,y+70,14,Amber,"装备");
            for(int i=0;i<7;i++)
            {
                float px=x+30+(i/4)*380,py=y+98+(i%4)*54;
                var rect=new Rect(px,py,356,47);
                int net=r.Cost(me,i);bool valid=r.Eligible(me,i),can=valid && r.money[local]>=net;
                bool hot=can && rect.Contains(Event.current.mousePosition);
                RectAt(px,py,356,47,hot?new Color(.24f,.37f,.4f):new Color(.11f,.17f,.20f));
                RectAt(px,py,3,47,can?Medic:Rule);
                Text(px+15,py+12,16,can?Gold:Pale,(i+1).ToString());
                Text(px+52,py+10,19,can?Color.white:Pale,DefusalRound.Goods[i]);
                bool trade=i<4 && r.primary[local]>=0;
                string cost=!valid?(i==5 && me.Side==r.attack?"防守方专属":"已装备"):
                    net<0?"返还 $ "+(-net):net==0?"余额已满":(trade?"补差 $ ":"$ ")+net;
                Text(px+175,py+12,16,can?Medic:valid?Warning:Pale,cost,163,End);
                if(can && MobilePad.ButtonAt(rect,GUIContent.none,GUIStyle.none))Purchase(i);
            }
            Text(x+412,y+265,15,Pale,"拆除工具将拆除时间从 6 秒缩短到 4 秒");
            Text(x+30,y+325,16,Color.white,"每回合一条命    /    存活保留装备    /    第七回合换边，重置装备和资金");
            Text(x+30,y+353,15,Gold,"胜方 +3250     败方 +1400 至 3400     淘汰或完成目标 +300     上限 12000");
        }
        void RoundTable(MatchState s,float cx,float cy)
        {
            float x=cx-340,y=cy-178;
            RectAt(x,y,680,356,Ink);
            Text(x+24,y+16,20,Gold,"本场战绩");
            string[] names={"存活","淘汰","阵亡","目标","资金"};
            for(int i=0;i<5;i++)Text(x+179+i*94,y+19,15,Pale,names[i],85,End);
            foreach(var p in s.players)
            {
                float py=y+59+42*(p.slot/2)+149*p.Side;
                if(p.slot==local)RectAt(x+14,py-4,652,34,Rule);
                Text(x+24,py,17,MatchView.Team(p.Side),Actor(p.slot)+(p.slot==local?"  ·  你":""));
                Text(x+179,py,17,Pale,p.Up?"在场":"出局",85,End);
                Text(x+273,py,17,Pale,p.tags.ToString(),85,End);
                Text(x+367,py,17,Pale,p.deaths.ToString(),85,End);
                Text(x+461,py,17,Pale,p.captures.ToString(),85,End);
                if(p.Side==local%2)Text(x+555,py,17,Medic,"$"+s.mission.money[p.slot],85,End);
            }
        }
        void SiteLabel(Vector3 point,string title,Color tint,float w,float h,float row)
        {
            var v=view.WorldToViewportPoint(point);
            float x=v.z>.01f?v.x*w:v.x>.5f?0:w;
            float y=Mathf.Clamp(v.z>.01f?(1-v.y)*h:h*.42f,140,h-235)+row;
            x=Mathf.Clamp(x,86,w-86);
            if(Mathf.Abs(x-w*.5f)<105 && Mathf.Abs(y-h*.5f)<58)y=h*.5f-106+row;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Event.current.type!=EventType.Repaint)return;
            MobilePad.PlaceSiteLabel(ref x,ref y);
#endif
            RectAt(x-70,y-15,140,30,Shadow);RectAt(x-70,y-15,3,30,tint);
            Text(x-68,y-11,15,tint,title+"   "+Mathf.RoundToInt(Vector3.Distance(point,view.transform.position))+" m",136,Middle);
        }
        // Fixed north and shared geometry so the down ramps line up on both floors.
        void RoundRadar(MatchState s,Member me)
        {
            bool lower=DefusalHall.Below(me.position);
            float zoom=MobilePad.Active?2f:2.55f,oy=MobilePad.Active?157:204;
            float ox=113+(lower?-3:2)*zoom;
            RectAt(26,88,174,MobilePad.Active?134:232,Ink);
            RectAt(ox-(lower?21:34)*zoom,oy-(lower?8:28)*zoom,(lower?48:64)*zoom,(lower?16:56)*zoom,new Color(.18f,.245f,.28f));
            foreach(var part in DefusalHall.Parts)
            {
                if(part.finish==2)
                {
                    float rampX=ox+(part.pos.x-DefusalHall.Origin)*zoom;
                    RectAt(rampX-3*zoom,oy-part.pos.z*zoom-7*zoom,6*zoom,14*zoom,new Color(.11f,.48f,.61f));
                    Text(rampX-4*zoom,oy-part.pos.z*zoom-10,14,Color.white,lower?"上":"下",8*zoom,Middle);
                    continue;
                }
                if(part.finish!=1 && part.finish!=4 && part.finish!=5)continue;
                float foot=lower?-6:0;
                if(part.pos.y+part.size.y*.5f<foot+.08f || part.pos.y-part.size.y*.5f>foot+1.9f)continue;
                float x=ox+(part.pos.x-DefusalHall.Origin)*zoom,y=oy-part.pos.z*zoom;
                RectAt(x-part.size.x*zoom*.5f,y-part.size.z*zoom*.5f,part.size.x*zoom,part.size.z*zoom,Rule);
            }
            float sx=ox+(lower?-6:11)*zoom;
            Text(sx-12,oy-15,20,lower?Ice:Gold,lower?"B":"A",24,Middle);
            foreach(var p in s.players)
            {
                if(!p.Up || p.Side!=me.Side || DefusalHall.Below(p.position)!=lower)continue;
                float x=ox+(p.position.x-DefusalHall.Origin)*zoom,y=oy-p.position.z*zoom;
                Color c=p==me?Color.white:p.slot==s.mission.carrier?Gold:MatchView.Team(p.Side);
                Diamond(x,y,p==me?8:5,c);
                if(p==me)
                {
                    Stroke(new Vector2(x,y),yaw,4,12,2,c);
                }
            }
        }
        void RoundHUD(MatchState s,Member me,float w,float h,bool scoped)
        {
            var r=s.mission;float cx=w*.5f,cy=h*.5f;
            transferLabel=null;
            bool armed=r.phase==Phase.Armed,attack=r.attack==me.Side;
            int sec=Mathf.CeilToInt(r.left),blue=0,orange=0;
            foreach(var p in s.players)if(p.Up){if(p.Side==0)blue++;else orange++;}
            RectAt(cx-211,10,422,62,Ink);
            RectAt(cx-211,10,128,3,Ice);RectAt(cx+83,10,128,3,Ember);
            Text(cx-198,22,17,Ice,"蓝  "+blue+" 人");
            Text(cx-134,18,28,Ice,s.score[0].ToString(),60,Middle);
            Text(cx-74,13,25,armed || sec<=10?Warning:Color.white,$"{sec/60:00}:{sec%60:00}",148,Middle);
            Text(cx-94,48,12,Pale,"第 "+r.number+" 回合   /   先胜 7 局",188,Middle);
            Text(cx+74,18,28,Ember,s.score[1].ToString(),60,Middle);
            Text(cx+120,22,17,Ember,"橙  "+orange+" 人",78,End);
            bool touch=MobilePad.Active;
            string task=r.phase==Phase.Result?r.reason:r.phase==Phase.Buy?(touch?"准备阶段   ·   点击购买":"准备阶段   ·   "+KeyHint("B")+"  购买"):armed?(attack?"守住 ":"拆除 ")+Letters[r.site]+" 区装置":
                !attack?"防守 A、B 两区":r.carrier==local?(touch?"你携带装置   ·   到区后长按安装":"你携带装置   ·   进入目标区按住 "+KeyHint("E")):r.carrier<0?"装置掉落   ·   靠近拾取":"护送 "+Actor(r.carrier)+" 安装装置";
            RectAt(cx-185,75,370,34,Shadow);
            Text(cx-185,80,17,armed?Warning:Gold,task,370,Middle);
            Gradient(new Rect(0,18,306,69),Ink);
            Text(26,25,19,me.Side==0?Ice:Ember,(attack?"进攻":"防守")+"    /    折翼之盾");
            Text(26,55,14,Pale,"二号院     "+(DefusalHall.Below(me.position)?"安全屋":"操场")+(touch?"    $"+r.money[local]+(r.tools[local]?"   拆除工具":""):"     "+KeyHint("Tab")+"  战绩"));
            if(table){RoundTable(s,cx,cy);return;}
            if(shop){ShopPanel(cx,cy,me,r);return;}
            if(r.phase==Phase.Result)
            {
                RectAt(cx-263,cy-76,526,152,Ink);
                Text(cx-260,cy-56,32,MatchView.Team(r.lastWinner),r.lastWinner==me.Side?"回合胜利":"回合失利",520,Middle);
                Text(cx-260,cy+6,17,Pale,r.reason+"    /    "+(r.number==6?"即将换边":"下一回合")+"   "+sec+" s",520,Middle);
                return;
            }
            if(touch)TouchCombat(s,me,w,h);
            else CombatHUD(s,me,w,h);
            if(!me.Up)
            {
                RectAt(cx-200,h-102,400,50,Ink);
                Text(cx-200,h-90,18,Ice,drawing.watch<0?"已出局    /    等待下一回合":"正在观战    /    "+Actor(drawing.watch),400,Middle);
                return;
            }
            if(!scoped && r.phase!=Phase.Buy)
            {
                RoundRadar(s,me);
#if UNITY_ANDROID && !UNITY_EDITOR
                MobilePad.BeginSiteLabels();
#endif
                if(armed)SiteLabel(r.device,"装置 "+Letters[r.site],Warning,w,h,0);
                else
                {
                    SiteLabel(DefusalRound.Point(0)+Vector3.up*2,"A  操场",Gold,w,h,-23);
                    SiteLabel(DefusalRound.Point(1)+Vector3.up*2,"B  安全屋",Ice,w,h,17);
                    if(attack && r.carrier<0)SiteLabel(r.device,"拾取",Medic,w,h,54);
                }
                if(!touch)foreach(var q in s.players)
                {
                    if(!q.Up || q==me || q.Side!=me.Side)continue;
                    var v=view.WorldToViewportPoint(q.position+Vector3.up*(q.Height+.3f));
                    if(v.z>.2f && v.y>.16f && v.y<.82f)
                        Diamond(v.x*w,(1-v.y)*h,10,q.slot==r.carrier?Gold:MatchView.Team(q.Side));
                }
            }
            int nearby=r.Nearby(me);
            if(nearby>=0)transferLabel=r.ReplacesGun(local,nearby)?"换枪":"拾取";
            else if(!me.blade)transferLabel="丢枪";
            if(touch)
            {
                Identify(s,me,w,h,scoped);
                Vitals(s,me,w,h);
            }
            else
            {
                RectAt(22,h-96,268,76,Ink);
                Text(38,h-89,25,me.health<31?Warning:Color.white,"+ "+Mathf.CeilToInt(me.health));
                Text(142,h-83,17,Ice,"护甲  "+r.armor[local]);
                Text(38,h-51,16,Medic,"$ "+r.money[local]+(r.tools[local]?"     拆除工具":"")+(local==r.carrier?"     携带装置":""));
                RectAt(w-290,h-96,268,76,Ink);
                Text(w-272,h-85,18,Color.white,me.blade?"短刀":MatchState.Weapons[me.weapon]);
                Text(w-183,h-91,24,me.rounds<=5?Gold:Color.white,me.blade?"轻装":me.rounds+" / "+me.reserve,142,End);
                string hint=me.blade?(r.HasGun(local)?KeyHint("T")+" 收刀":"仅剩短刀"):KeyHint("T")+" 切刀";
                if(transferLabel!=null)hint+="   "+KeyHint("J")+" "+transferLabel;
                if(!me.blade && me.stowed!=me.weapon)hint+="   "+KeyHint("V")+" 切枪";
                Text(w-271,h-51,hint.Length>25?12:15,Pale,hint,238);
            }
            if(nearby>=0)
            {
                var item=r.loose[nearby];
                RectAt(cx-155,cy+76,310,36,Shadow);
                Text(cx-155,cy+82,17,Gold,(touch?"点":KeyHint("J")+"  ")+transferLabel+"   "+MatchState.Weapons[item.id-1]+"   "+item.mag+" / "+item.reserve,310,Middle);
            }
            if(r.worker==local || r.CanUse(me)>=0)
            {
                RectAt(cx-150,h-153,300,53,Ink);
                Text(cx-150,h-146,17,Gold,me.reload>0?"等待换弹结束":(touch?"停稳并长按   /   ":"停稳并按住 "+KeyHint("E")+"   /   ")+(armed?"拆除":"安装"),300,Middle);
                Bar(cx-130,h-114,260,7,r.worker==local?r.progress:0,Medic);
            }
            else if(s.time<s.messageUntil)Text(cx-210,h-137,17,Gold,s.message,420,Middle);
        }
    }
}
