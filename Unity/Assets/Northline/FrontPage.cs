using UnityEngine;
using static Northline.FieldUI;

namespace Northline
{
    public sealed partial class CampusTour
    {
        static readonly int[] Locations={0,3,5,7};
        int location;
        bool MenuAction(float x,float y,float width,float height,string title,string key,bool primary=false)
        {
            var r=new Rect(x,y,width,height);
            bool hover=r.Contains(Event.current.mousePosition);
            var fill=primary?(hover?new Color(1,.84f,.53f):Amber):hover?new Color(.19f,.32f,.39f):new Color(.10f,.18f,.23f,.87f);
            var ink=primary?Navy:Color.white;
            Panel(r,fill);
            if(!primary) RectAt(x,y,width,1,hover?Amber:Rule);
            if(hover || primary) RectAt(x,y,4,height,primary?Color.white:Amber);
            TextAt(x+17,y+height*.5f-15,primary && height>50?21:17,ink,title,width-23);
            if(!MobilePad.Active && key.Length>0)
            {
                var k=primary?new Color(.05f,.08f,.10f,.84f):new Color(.04f,.075f,.1f,.73f);
                float kw=key.Length>2?59:32;
                RectAt(x+width-kw-14,y+height*.5f-13,kw,26,k);
                TextAt(x+width-kw-14,y+height*.5f-15,14,primary?Amber:Pale,key,kw,TextAnchor.MiddleCenter);
            }
            return MobilePad.ButtonAt(r,GUIContent.none,GUIStyle.none);
        }

        void FrontPage(float w,float h)
        {
            var ink=new Color(.022f,.047f,.071f,.985f);
            Gradient(new Rect(0,0,Mathf.Max(815,w*.7f),h),ink);
            Gradient(new Rect(0,0,590,h),new Color(.02f,.049f,.063f,.67f));
            float x=Mathf.Max(58,w*.05f),y=h*.5f-276;
            Badge(x-3,y,68,Amber);
            TextAt(x+81,y+4,19,Color.white,"W A R   D O G");
            TextAt(x+82,y+30,12,Pale,"战  犬     /     工  附  校  区");
            RectAt(x,y+85,396,1,Rule);
            RectAt(x,y+84,51,3,Amber);
            TextAt(x-3,y+99,55,Color.white,"战犬：决战工附");
            TextAt(x,y+187,14,Amber,"人 机 对 战      /      "+(chosen==GameMode.Flags || chosen==GameMode.Defusal?"3   VS   3":"6   VS   6"));
            string brief=chosen==GameMode.Defusal?"二号院 · 购置装备，攻守 A / B 区。先赢七局。":
                chosen==GameMode.Flags?"夺取对方队旗并带回基地，先得三分获胜。":
                chosen==GameMode.Conquest?"争夺三处据点，耗尽对方兵力。":
                side==0?"进攻方   /   依次攻下 A、B、C 三个区域。":"防守方   /   守住区域，耗尽蓝队增援。";
            TextAt(x,y+216,16,Pale,brief);
            if(MenuAction(x,y+267,218,53,MatchState.Modes[(int)chosen],"M")) chosen=(GameMode)(((int)chosen+1)%MatchState.Modes.Length);
            if(MenuAction(x+228,y+267,168,53,side==0?"蓝队":"橙队","N")) side=1-side;
            RectAt(x+301,y+290,8,8,MatchView.Team(side));
            if(MenuAction(x,y+331,396,65,"开始对战","B",true)){StartMatch(chosen,false,20,false,side);return;}
            for(int j=0;j<3;j++) Chevron(x+275+j*12,y+364,7,new Color(.06f,.1f,.14f,.25f+j*.29f));
            if(MenuAction(x,y+406,396,50,"剧情模式   /   两章故事","C")){OpenStory();return;}
            if(MenuAction(x,y+466,188,50,"联机大厅","L")){screen=1;status="";return;}
            if(MenuAction(x+198,y+466,198,50,"自由漫游","Enter")){SelectView(0);return;}
            TextAt(x,y+537,13,Pale,MobilePad.Active?"左侧移动    /    右侧转向    /    推满摇杆疾跑":"1 – 7   切换机位       0   步行       F11   全屏");
            if(MenuAction(w-485,32,151,40,"自定义键位",""))Bindings.open=true;
            if(MenuAction(w-322,32,160,40,"画质  "+NorthlineQuality.Names[NorthlineQuality.Mode],"F3")) NorthlineQuality.Next();
            if(MenuAction(w-152,32,94,40,"退出","")) Application.Quit();

            float edge=w-58;
            Gradient(new Rect(edge-390,h-131,390,80),ink,true);
            RectAt(edge-3,h-131,3,80,Amber);
            TextAt(edge-298,h-123,12,Amber,"C A M P U S     /     0"+(location+1),218,TextAnchor.MiddleRight);
            TextAt(edge-298,h-95,20,Color.white,location==0?"旧城校区  ·  全景":Names[Locations[location]],218,TextAnchor.MiddleRight);
            for(int j=0;j<4;j++) RectAt(edge-63+j*11,h-76,7,3,location==j?Amber:Rule);
            Chevron(edge-44,h-102,8,Amber);
            if(MobilePad.ButtonAt(new Rect(edge-302,h-131,302,80),GUIContent.none,GUIStyle.none))
            {
                location=(location+1)%Locations.Length;
                Place(Locations[location]);
            }
        }
    }
}
