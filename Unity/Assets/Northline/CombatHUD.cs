using UnityEngine;

namespace Northline
{
    public sealed partial class MatchSession
    {
        static readonly Color Ink=new Color(.025f,.051f,.073f,.91f);
        static readonly Color Warning=new Color(1,.35f,.24f);
        static readonly Color Gold=new Color(1,.76f,.38f);
        static readonly Color Medic=new Color(.43f,1,.73f);
        static string Actor(int id) => (id%2==0?"蓝队 ":"橙队 ")+(id/2+1).ToString("00");
        static string Cause(int code) => code==MatchState.Touch?"触碰":
            code==MatchState.Knife?"短刀":code==MatchState.Explosion?"手雷":MatchState.Weapons[Mathf.Clamp(code,0,4)];
        static string ActionName(MatchState.Outcome type) => type==MatchState.Outcome.Down?"击倒":
            type==MatchState.Outcome.Tagged?"触碰":"淘汰";

        static void Stroke(Vector2 center,float angle,float radius,float length,float width,Color color)
        {
            var saved=GUI.matrix;
            GUI.matrix=saved*Matrix4x4.TRS(center,Quaternion.Euler(0,0,angle),Vector3.one);
            Panel(new Rect(-width*.5f,-radius-length,width,length),color);
            GUI.matrix=saved;
        }

        void CombatHUD(MatchState s,Member me,float w,float h)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Vector2 c=new Vector2(w/2,h/2);
            if(!MobilePad.Active && me.Up && (drawing.HitTime>0 || drawing.DownTime>0))
            {
                bool down=drawing.DownTime>0;
                float t=down?drawing.DownTime/.33f:drawing.HitTime/.18f;
                float length=down?12:7, inner=(down?10:6)+t*5;
                var tint=down?Gold:Color.white;
                tint.a=Mathf.Clamp01(t*3);
                for(int j=0;j<4;j++)
                {
                    Stroke(c,45+90*j,inner-1,length+2,down?5:4,new Color(0,0,0,.64f*tint.a));
                    Stroke(c,45+90*j,inner,length,down?3:2,tint);
                }
            }
            if(!MobilePad.Active && me.Up && me.lastAttacker>=0 && me.sinceHit<.87f)
            {
                float alpha=1-Mathf.SmoothStep(0,1,me.sinceHit/.87f);
                float bearing=Mathf.DeltaAngle(yaw,me.damageBearing);
                for(int j=-9;j<=9;j++)
                {
                    var tint=Warning;
                    tint.a=alpha*(1-Mathf.Abs(j)*.086f);
                    Stroke(c,bearing+j*2.9f,90,10-.72f*Mathf.Abs(j),6,tint);
                }
                Text(c.x-55,c.y+109,17,new Color(1,.52f,.42f,alpha),$"−{me.lastDamage:F0}",110,TextAnchor.MiddleCenter);
            }
            // Both feed and centre notices use authoritative events, including delayed respawns.
            bool banner=false;
            int rows=0;
            for(int i=0;i<Mathf.Min(s.events.Length,s.eventCount);i++)
            {
                var report=s.events[(s.eventCount-1-i)%s.events.Length];
                float age=s.time-report.time;
                if(age>4.2f) break;
                bool mine=report.attacker==local;
                bool self=report.victim==local;
                string action=s.Defuse?"淘汰":ActionName(report.outcome);
                if(mine && me.Up && !banner && age<1.65f)
                {
                    banner=true;
                    bool confirmed=s.Defuse || report.outcome==MatchState.Outcome.Eliminated;
                    var tint=confirmed?Medic:Gold;
                    float y=c.y+(MobilePad.Active?125:54)+5*Mathf.Clamp01(age*8);
                    Panel(new Rect(c.x-157,y,314,36),Ink);
                    Panel(new Rect(c.x-157,y,3,36),tint);
                    Text(c.x-144,y+5,18,tint,confirmed?"确认淘汰":action);
                    Text(c.x-54,y+6,16,Color.white,Actor(report.victim));
                    Text(c.x+23,y+6,16,tint,confirmed?$"{report.distance:F0} m":$"{report.distance:F0} m    +100",118,TextAnchor.MiddleRight);
                }
                if((MobilePad.Active && (MobilePad.Expanded || rows>=1)) || rows==3 || (!mine && !self && report.attacker/6!=local/6)) continue;
                float top=(MobilePad.Active?110:80)+rows++*31;
                float x=w-310;
                Panel(new Rect(x,top,288,28),new Color(.025f,.051f,.073f,mine||self?.91f:.66f));
                if(mine || self) Panel(new Rect(x,top,3,28),mine?Gold:Warning);
                Text(x+11,top+4,14,MatchView.Team(report.attacker%2),mine?"你":Actor(report.attacker));
                Text(x+77,top+4,14,Color.white,Cause(report.cause)+"  "+action,132,TextAnchor.MiddleCenter);
                Text(x+207,top+4,14,MatchView.Team(report.victim%2),self?"你":Actor(report.victim),70,TextAnchor.MiddleRight);
            }
            if(me.Up)
            {
                foreach(var q in s.players)
                {
                    if(q.Up || q.rescuer!=local) continue;
                    Text(c.x-138,c.y+145,17,Medic,"正在救援   "+Actor(q.slot),276,TextAnchor.MiddleCenter);
                    Bar(c.x-118,c.y+174,236,8,q.revive,Medic);
                    break;
                }
                return;
            }
            if(s.Defuse)return;
            bool rescue=me.rescuer>=0 && !s.Sport;
            Color accent=rescue?Medic:Warning;
            float left=c.x-241, y0=c.y+48;
            Panel(new Rect(0,0,w,h),new Color(.08f,.025f,.02f,.20f));
            Panel(new Rect(left,y0,482,128),Ink);
            Panel(new Rect(left,y0,4,128),accent);
            string status=s.Sport?"触碰离场":rescue?"队友正在救援":"倒地等待救援";
            Text(left+19,y0+10,22,accent,status);
            Text(left+317,y0+11,20,Color.white,$"{me.down:F1} s",144,TextAnchor.MiddleRight);
            string detail=me.lastAttacker<0?"":$"{Actor(me.lastAttacker)}     /     {Cause(me.hitBy)}     /     {me.hitRange:F0} m";
            Text(left+20,y0+45,16,Color.white,detail);
            Bar(left+19,y0+75,444,7,rescue?me.revive:me.down/(s.Sport?4:9),accent);
            string hint=s.Sport?"倒计时结束后自动返回基地":rescue?Actor(me.rescuer)+$"    救援进度 {me.revive:P0}":
                (me.down>=7?"等待救援    /    倒计时结束后打开部署地图":
                 MobilePad.Active?"等待救援，或点下方重新部署":"空格  放弃救援并选择部署点");
            Text(left+20,y0+92,15,new Color(.81f,.87f,.91f),hint);
        }
    }
}
