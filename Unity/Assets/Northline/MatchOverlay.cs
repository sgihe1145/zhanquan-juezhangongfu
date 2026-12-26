using UnityEngine;
using static Northline.FieldUI;

namespace Northline
{
    public sealed partial class MatchSession
    {
        static readonly Color Ice=new Color(.45f,.84f,1);
        static readonly Color Ember=new Color(1,.63f,.36f);
        static readonly Color Shadow=new Color(.012f,.033f,.057f,.80f);
        static readonly string[] Kits={"绷带","医疗箱","弹药箱","观察镜"};
        static readonly string[] Letters={"A","B","C"};
        const TextAnchor Middle=TextAnchor.MiddleCenter,End=TextAnchor.MiddleRight;
        void Diamond(float x,float y,float size,Color c)
        {
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);
            RectAt(-size/2,-size/2,size,size,c);
            GUI.matrix=old;
        }

        void Reticle(float x,float y,Member p,bool sport)
        {
            if(Event.current.type!=EventType.Repaint) return;
            float bloom=sport ? 0 : p.bloom;
            float focus=drawing?.Ads??0;
            // y is half the viewport height in scaled GUI units.
            float gap=sport ? 5+Mathf.Min(p.speed,9)*.74f :
                Mathf.Max(3,y*Mathf.Tan(WeaponHandling.Cone(p)*Mathf.Deg2Rad)/Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad));
            float size=sport?3:6+bloom*2;
            for(int j=0;j<4;j++)
            {
                var c=new Vector2(x,y);
                Stroke(c,j*90,gap-1,size+2,3,new Color(0,0,0,.6f*(1-.65f*focus)));
                Stroke(c,j*90,gap,size,1.45f,new Color(1,1,1,1-.65f*focus));
            }
            RectAt(x-2,y-2,4,4,Shadow);
            RectAt(x-1,y-1,2,2,Color.white);
        }

        void Header(MatchState s,float w)
        {
            float cx=w*.5f;
            int seconds=Mathf.CeilToInt(Mathf.Max(0,s.Duration-s.time));
            string timer=s.time<0?"准备 "+Mathf.CeilToInt(-s.time):s.overtime?"加时":$"{seconds/60:00}:{seconds%60:00}";
            RectAt(cx-217,20,434,42,Shadow);
            RectAt(cx-52,16,104,50,Navy);
            Text(cx-52,24,23,s.time<0 || s.overtime?Amber:Color.white,timer,104,Middle);
            for(int j=0;j<2;j++)
            {
                bool blue=j==0;
                Color tone=blue?Ice:Ember;
                float x=blue?cx-217:cx+52;
                int score=s.score[j];
                float fraction=s.Sport?score/3f:s.Assault?(blue?score/50f:(3-s.stage)/3f):score/155f;
                RectAt(x,59,165,3,Rule);
                float length=165*Mathf.Clamp01(fraction);
                RectAt(x+(blue?165-length:0),59,length,3,tone);
                string team=s.Assault?(blue?"蓝方增援":"橙方守区"):(blue?"蓝队":"橙队");
                Text(x+(blue?13:82),30,14,tone,team,70,blue?TextAnchor.MiddleLeft:End);
                Text(x+(blue?84:10),21,25,Color.white,s.Assault && !blue?(3-s.stage)+"/3":score.ToString(),71,blue?End:TextAnchor.MiddleLeft);
            }
            if(s.Sport)
            {
                for(int j=0;j<2;j++)
                {
                    float x=cx-130+j*135;
                    RectAt(x,72,125,27,Shadow);
                    string info=s.holder[j]==local?"携带中":s.holder[j]>=0?"被夺":s.dropped[j]>0?"掉落":"在基地";
                    Text(x,75,14,j==0?Ice:Ember,(j==0?"蓝旗   ":"橙旗   ")+info,125,Middle);
                }
                return;
            }
            for(int j=0;j<3;j++)
            {
                bool active=!s.Assault || s.stage==j;
                float x=cx+(j-1)*119;
                Color tone=s.owner[j]<0?Pale:s.owner[j]==0?Ice:Ember;
                RectAt(x-55,76,110,26,Shadow);
                Diamond(x-37,89,21,active?tone:new Color(.7f,.73f,.78f));
                Text(x-52,78,15,Navy,Letters[j],30,Middle);
                Text(x-18,78,14,active?Color.white:new Color(.78f,.82f,.86f),MatchState.Labels[j],70,Middle);
                float value=s.progress[j];
                RectAt(x-55,103,110*Mathf.Abs(value),2,value>0?Ice:Ember);
            }
        }

        void Markers(MatchState s,Member me,float w,float h)
        {
            if(Event.current.type!=EventType.Repaint) return;
            // Use one destination marker, plus unobstructed friendly and spotted-player pips.
            int goal=-1;
            float best=float.MaxValue;
            for(int i=0;i<3 && !s.Sport;i++)
            {
                if(s.Assault && i!=s.stage) continue;
                float d=(MatchState.Nodes[i]-me.position).magnitude;
                if(!s.Assault && s.owner[i]==me.Side) d+=72;
                if(d<best){goal=i;best=d;}
            }
            if(!s.Sport && s.orders[me.Squad]>=0) goal=s.orders[me.Squad];
            int other=1-me.Side;
            bool carrying=s.holder[other]==local;
            if(s.Sport || goal>=0)
            {
                Vector3 targetPos=s.Sport?(carrying?MatchState.Bases[me.Side]:s.flags[other]):MatchState.Nodes[goal];
                var dest=view.WorldToViewportPoint(targetPos+Vector3.up*3.3f);
                float x=dest.x*w, y=(1-dest.y)*h;
                float d=(targetPos-me.position).magnitude;
                if(dest.z>0 && x>55 && x<w-55 && y>143 && y<h-170 && d>8.5f)
                {
                    y=Mathf.Min(y,h*.5f-92);
                    Diamond(x,y,23,Shadow);
                    Text(x-20,y-11,15,Amber,s.Sport?(carrying?"家":"旗"):Letters[goal],40,Middle);
                    Text(x-35,y+16,13,Shadow,$"{d:F0} m",70,Middle);
                    Text(x-35,y+15,13,Color.white,$"{d:F0} m",70,Middle);
                }
            }
            foreach(var p in s.players)
            {
                if(p==me || p.staging || p.Side!=me.Side && (p.marked<=0 || !p.Up)) continue;
                var head=p.position+Vector3.up*(p.Up?2.06f:.89f);
                var v=view.WorldToViewportPoint(head);
                float x=v.x*w,y=(1-v.y)*h;
                if(v.z<1 || v.z>65 || x<22 || x>w-22 || y<135 || y>h-142 ||
                    Mathf.Abs(x-w*.5f)<34 && Mathf.Abs(y-h*.5f)<34 ||
                    Physics.Linecast(view.transform.position,head,1,QueryTriggerInteraction.Ignore)) continue;
                if(!p.Up && !s.Sport)
                {
                    RectAt(x-10,y-10,20,20,Shadow);
                    RectAt(x-6,y-2,12,4,Medic);RectAt(x-2,y-6,4,12,Medic);
                    if((me.position-p.position).magnitude<3.15f && p.rescuer<0)
                        Text(x-100,y+12,15,Medic,"按住 "+KeyHint("E")+" 救援",200,Middle);
                }
                else if(p.Up)
                {
                    Color tint=p.Side!=me.Side?Warning:p.Squad==me.Squad?Medic:MatchView.Team(p.Side);
                    Diamond(x,y,10,Shadow);Diamond(x,y,6,tint);
                }
            }
        }
        void PlayerBars(MatchState s,Member me,float w,float h)
        {
            float y=h-110,x=31;
            var ally=me.Side==0?Ice:Ember;
            Gradient(new Rect(0,y-30,340,140),Navy);
            RectAt(x,y,3,73,ally);
            Text(x+13,y,14,ally,Actor(me.slot)+"    /    "+(s.Sport?"运动员":MatchState.Roles[me.role]));
            Text(x+143,y,14,Pale,me.points+"  分",80,End);
            var health=me.health<35?Warning:Color.white;
            RectAt(x+15,y+39,16,5,health);RectAt(x+20.5f,y+33,5,17,health);
            Text(x+38,y+18,31,health,$"{Mathf.CeilToInt(me.health):000}");
            if(!s.Sport) Text(x+105,y+32,14,me.kit>0?Pale:Medic,me.kit>0?$"{Kits[me.role]}  {me.kit:F0}s":"[ "+KeyHint("X")+" ]  "+Kits[me.role],118,End);
            for(int i=0;i<10;i++)
            {
                RectAt(x+14+i*21,y+66,19,6,Rule);
                RectAt(x+14+i*21,y+66,19*Mathf.Clamp01(me.health/10-i),6,health);
            }
            Gradient(new Rect(w-351,y-30,351,140),Navy,true);
            float right=w-35;
            if(s.Sport)
            {
                Text(right-224,y,17,Pale,"运动夺旗   /   先得 3 分",224,End);
                Text(right-224,y+25,23,Color.white,$"触碰 {me.tags}   夺旗 {me.captures}",224,End);
                return;
            }
            if(me.blade){Text(right-224,y,20,Gold,"短刀    /    "+KeyHint("T")+" 切回");return;}
            int mag=MatchState.Mag[me.weapon];
            Color ammo=me.rounds<=mag*.25f?Amber:Color.white;
            string weapon=MatchState.Weapons[me.weapon];
            Text(right-227,y,15,Pale,me.weapon==3?"副武器    /    单发":MatchState.Semi[me.weapon]?"主武器    /    单发":"主武器    /    自动");
            Text(right-112,y-2,18,Amber,weapon,112,End);
            Text(right-229,y+26,16,Color.white,"[ "+KeyHint("G")+" ]   × "+me.grenades);
            Text(right-142,y+12,36,ammo,me.rounds.ToString("D2"),76,End);
            Text(right-63,y+29,17,Pale,"/ "+me.reserve,63,End);
            float stride=228f/mag;
            for(int j=0;j<mag;j++) RectAt(right-228+j*stride,y+66,stride-1.5f,7,j<me.rounds?ammo:Rule);
            if(me.holding)
            {
                RectAt(w*.5f-130,h-127,260,36,Navy);
                Text(w*.5f-126,h-121,16,Amber,"手雷就绪    /    松开 "+KeyHint("G")+" 投掷",252,Middle);
                return;
            }
            if(me.Up && (me.reload>0 || me.rounds==0 || me.rounds<=mag*.25f))
            {
                string prompt=me.reload>0?"换弹中":me.reserve>0?"[ "+KeyHint("R")+" ]  换弹":"[ "+KeyHint("V")+" ]  切换武器";
                RectAt(right-152,y-36,152,28,Shadow);
                Text(right-146,y-33,15,Amber,prompt,138,Middle);
                if(me.reload>0) RectAt(right-152,y-10,152*(1-me.reload/MatchState.Load[me.weapon]),2,Amber);
            }
        }
        void Overlay(MatchState s,Member me,float w,float h,bool scoped)
        {
            if(paused || s.finished) {RectAt(0,0,w,h,new Color(.012f,.032f,.046f,.63f));return;}
            if(s.Defuse){RoundHUD(s,me,w,h,scoped);return;}
            if(MobilePad.Active)
            {
                if(Event.current.type==EventType.Repaint)HandsetOverlay(s,me,w,h,scoped);
                return;
            }
            if(me.Up && !scoped) Markers(s,me,w,h);
            if(me.Up && me.lastAttacker>=0 && me.sinceHit<.6f)
            {
                Color red=new Color(.64f,.02f,.013f,.48f*(1-me.sinceHit/.6f));
                Gradient(new Rect(0,0,w*.25f,h),red);Gradient(new Rect(w*.75f,0,w*.25f,h),red,true);
            }
            Header(s,w);
            PlayerBars(s,me,w,h);
            Gradient(new Rect(0,15,285,55),Shadow);
            Badge(26,22,38,Amber);
            Text(76,19,17,Color.white,MatchState.Modes[(int)s.mode]);
            Text(76,44,12,Pale,"工附校区   /   "+(online?(room.Hosting?"房主":"联机"):"人机对战"));
            if(s.time<0)
            {
                RectAt(w*.5f-236,h-104,472,58,Navy);
                Text(w*.5f-230,h-99,16,Amber,s.Sport?"夺取对方旗帜并带回基地":s.Assault?(me.Side==0?"进攻   /   依次攻占 A、B、C":"防守   /   阻止对方推进"):"控制更多据点，消耗对方兵力",460,Middle);
                Text(w*.5f-230,h-73,14,Pale,s.Sport?KeyHint("Mouse1")+" 触碰     "+KeyHint("LeftShift")+" 疾跑     Esc 菜单":
                    "1–4 切换兵种     /     按住 "+KeyHint("G")+" 备雷，松开投掷",460,Middle);
            }
            string info=qualityToast>0?qualityText:s.time<s.messageUntil?s.message:null;
            if(!string.IsNullOrEmpty(info))
            {
                RectAt(w*.5f-163,118,326,34,Shadow);
                Text(w*.5f-163,123,16,Amber,info,326,Middle);
            }
            CombatHUD(s,me,w,h);
        }
    }
}
