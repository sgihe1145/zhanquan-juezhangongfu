using UnityEngine;
using static Northline.FieldUI;

namespace Northline
{
    internal static partial class MobilePad
    {
        [System.Serializable] sealed class LayoutData
        {
            // Two banks for Defusal and standard play. The second fire button has its own ID.
            public Vector3[] slots=new Vector3[64];
        }
        const string LayoutPref="Northline.Hud3";
        static LayoutData offsets;
        static LayoutData Data
        {
            get
            {
                if(offsets==null)
                {
                    string json=PlayerPrefs.GetString(LayoutPref,"");
                    if(!string.IsNullOrEmpty(json))
                        try{offsets=JsonUtility.FromJson<LayoutData>(json);}catch(System.ArgumentException){}
                    if(offsets?.slots?.Length!=64)offsets=new LayoutData();
                }
                return offsets;
            }
        }
        static readonly Rect[] defaults=new Rect[20];
        static readonly int[] indexes=new int[20];
        static readonly bool[] collision=new bool[20];
        static bool editRound=true,valid;
        static int chosen=-1,finger=-1;
        static Vector2 offset;
        internal static int EditCount=>count;
        internal static Rect EditBox(int i)=>keys[i].box;
        internal static bool EditSelected(int i)=>i==chosen;
        internal static bool Overlap(int i)=>collision[i];
        internal static bool RoundLayout=>editRound;
        internal static bool ValidLayout=>valid;
#if UNITY_ANDROID && !UNITY_EDITOR
        // Match HUD only. Keep the projected bearing, sliding labels vertically
        // before moving them sideways within the same half of the display.
        static readonly Rect[] placedLabels=new Rect[3];
        static int labelCount;
        internal static void BeginSiteLabels(){labelCount=0;}
        internal static void PlaceSiteLabel(ref float x,ref float y)
        {
            var stick=new Vector2(161,h-211);
            for(int i=0;i<N;i++)if(owners[i]==Key.Move){stick=starts[i];break;}
            var pad=new Rect(stick.x-102,stick.y-102,204,204);
            var radar=new Rect(26,88,174,134);
            var centre=new Rect(w/2-55,h/2-54,110,108);
            var pickup=new Rect(w/2-155,h/2+76,310,36);
            float direction=x<w/2?1:-1;
            for(int column=0;column<3;column++)
            {
                float dx=direction*156*column;
                float cx=x+dx;
                if((cx-w/2)*direction>0)cx=x-dx;
                cx=Mathf.Clamp(cx,86,w-86);
                for(int k=0;k<h/5;k++)
                {
                    float cy=y+(k%2==0?1:-1)*((k+1)/2)*10;
                    if(cy<128 || cy>h-176)continue;
                    var box=new Rect(cx-74,cy-18,148,36);
                    if(box.Overlaps(pad) || box.Overlaps(radar) || box.Overlaps(centre) || box.Overlaps(pickup))continue;
                    bool busy=false;
                    for(int j=0;j<count && !busy;j++)busy=box.Overlaps(keys[j].box);
                    for(int j=0;j<labelCount && !busy;j++)busy=box.Overlaps(placedLabels[j]);
                    if(busy)continue;
                    x=cx;y=cy;
                    if(labelCount<placedLabels.Length)placedLabels[labelCount++]=box;
                    return;
                }
            }
        }
#endif
        internal static int Size=>chosen<0?100:Mathf.RoundToInt(100*keys[chosen].box.width/defaults[chosen].width);
        internal static bool Editable(int i)
        {
            var key=keys[i].key;
            return key!=Key.Swap && key!=Key.Pause && key!=Key.Inspect && key!=Key.Table &&
                key!=Key.More && key!=Key.Mark && key!=Key.Request && key!=Key.Role;
        }
        internal static string EditName(int i)
        {
            switch(keys[i].key)
            {
                case Key.Fire:return indexes[i]%32==31?"左开火":"开火";
                case Key.Aim:return "瞄准";
                case Key.Jump:return "跳跃";
                case Key.Crouch:return "蹲起";
                case Key.Reload:return "换弹";
                case Key.Grenade:return "手雷";
                case Key.Kit:return "装备";
                case Key.Aid:return editRound?"安装 / 拆除":"救援";
                case Key.Swap:return "武器栏";
                default:return keys[i].name;
            }
        }
        static void ApplyLayout(bool preview=false)
        {
            bool second=false;
            var slots=Data.slots;
            for(int i=0;i<count;i++)
            {
                var r=defaults[i]=keys[i].box;
                int id=(int)keys[i].key;
                if(keys[i].key==Key.Fire){if(second)id=31;second=true;}
                indexes[i]=id+(defuse?32:0);
                if(!Editable(i))continue;
                Vector3 a=slots[indexes[i]];
                if(a.z<=0)continue;
                float zoom=Mathf.Clamp(a.z,.7f,1.45f);
                r.size*=zoom;
                r.center=new Vector2(Mathf.Clamp(a.x*w,r.width/2,w-r.width/2),Mathf.Clamp(a.y*h,100+r.height/2,h-r.height/2));
                keys[i].box=r;
            }
            valid=true;
            System.Array.Clear(collision,0,count);
            for(int i=0;i<count;i++)
            {
                var r=keys[i].box;
                if(Editable(i) && (r.Overlaps(new Rect(20,h-90,259,72)) ||
                    r.Overlaps(defuse?new Rect(26,88,174,134):new Rect(18,18,253,141)) ||
                    r.Overlaps(new Rect(w/2-185,75,370,34)) ||
                    (defuse && r.Overlaps(new Rect(w/2-155,h/2+76,310,36))) ||
                    r.Overlaps(new Rect(w/2-150,h-154,300,57)) ||
                    r.Overlaps(new Rect(w/2-52,h/2-50,104,100))))
                {collision[i]=true;valid=false;}
                for(int j=0;j<i;j++)if(r.Overlaps(keys[j].box))
                {collision[i]=collision[j]=true;valid=false;}
            }
            // A different aspect ratio must not make a control unreachable.
            if(!valid && !preview)for(int i=0;i<count;i++)keys[i].box=defaults[i];
        }
        internal static void SaveLayout(){PlayerPrefs.SetString(LayoutPref,JsonUtility.ToJson(Data));chosen=finger=-1;}
        internal static void CancelLayout(){offsets=null;chosen=finger=-1;}
        internal static void ResetLayout(){System.Array.Clear(Data.slots,editRound?32:0,32);chosen=finger=-1;}
        internal static void ToggleLayout(){if(valid){editRound=!editRound;chosen=finger=-1;}}
        // Used by the Windows verification player, never by ordinary matches.
        // Include non-integral GUI scaling, and keep the user's settings untouched.
        internal static void VerifyLayouts()
        {
            var previousData=offsets;
            bool previousMode=editRound;
            float oldW=w,oldH=h;
            try
            {
                offsets=new LayoutData();
                int[] widths={1280,1366,1440,1920,2340,2400,3200};
                int[] heights={720,768,1080,1080,1080,1080,1440};
                for(int i=0;i<widths.Length;i++)
                {
                    float factor=Mathf.Min(widths[i]/1280f,heights[i]/720f);
                    w=widths[i]/factor;h=heights[i]/factor;
                    for(int layout=0;layout<2;layout++)
                    {
                        editRound=layout==0;
                        EditFrame();
                        if(!valid)throw new System.Exception("Overlapping default touch layout at "+widths[i]+"x"+heights[i]);
                    }
                }
            }
            finally
            {
                offsets=previousData;editRound=previousMode;w=oldW;h=oldH;
                Layout();
            }
        }
        internal static void EditFrame()
        {
            var oldMode=mode;
            bool oldRound=defuse,oldRescue=rescue,oldExpanded=expanded;
            mode=Page.Match;defuse=editRound;rescue=true;expanded=!editRound;
            Defaults();ApplyLayout(true);
            mode=oldMode;defuse=oldRound;rescue=oldRescue;expanded=oldExpanded;
        }
        static void Place(Vector2 centre,float zoom)
        {
            Data.slots[indexes[chosen]]=new Vector3(centre.x/w,centre.y/h,Mathf.Clamp(zoom,.7f,1.45f));
        }
        internal static void Resize(float delta)
        {
            if(chosen>=0)Place(keys[chosen].box.center,Size*.01f+delta);
        }
        static bool EditTouch(int i,Vector2 pos,bool begin,bool finish,bool cancel)
        {
            if(begin && finger<0 && pos.y>=99)
            {
                EditFrame();
                for(int j=count-1;j>=0;j--)
                {
                    if(!Editable(j) || !keys[j].box.Contains(pos))continue;
                    chosen=j;finger=i;offset=keys[j].box.center-pos;break;
                }
            }
            if(finger!=i)return false;
            EditFrame();
            if(!cancel)Place(pos+offset,Size*.01f);
            if(cancel || finish)finger=-1;
            return true;
        }
    }

    public sealed partial class CampusTour
    {
        void TouchEditor(float w,float h)
        {
            MobilePad.EditFrame();
            RectAt(0,0,w,h,new Color(.01f,.034f,.053f,.73f));
            RectAt(0,0,w,93,Navy);
            bool ok=MobilePad.ValidLayout;
            if(MenuAction(20,17,170,58,MobilePad.RoundLayout?"爆破  /  切换":"征服突破  /  切换",""))MobilePad.ToggleLayout();
            if(MenuAction(205,17,76,58,"缩小",""))MobilePad.Resize(-.05f);
            TextAt(284,30,20,Amber,MobilePad.Size+"%",82,TextAnchor.MiddleCenter);
            if(MenuAction(371,17,76,58,"放大",""))MobilePad.Resize(.05f);
            TextAt(470,31,17,ok?Pale:new Color(1,.44f,.33f),ok?"拖动按钮调整位置，选中后可缩放":"红色按钮重叠，请移开后保存",330);
            if(MenuAction(w-427,17,139,58,"恢复默认",""))MobilePad.ResetLayout();
            if(MenuAction(w-277,17,106,58,"取消",""))Bindings.Close(false);
            if(MenuAction(w-160,17,140,58,"保存返回","",ok) && ok)Bindings.Close(true);
            RectAt(20,h-90,259,72,Rule);TextAt(36,h-73,16,Pale,"生命值");
            var radar=MobilePad.RoundLayout?new Rect(26,98,174,124):new Rect(18,98,253,61);
            RectAt(radar.x,radar.y,radar.width,radar.height,Rule);
            TextAt(radar.x,radar.center.y-15,16,Pale,"雷达",radar.width,TextAnchor.MiddleCenter);
            if(MobilePad.RoundLayout)
            {
                RectAt(w/2-155,h/2+76,310,36,Rule);
                TextAt(w/2-155,h/2+79,16,Pale,"拾取提示",310,TextAnchor.MiddleCenter);
            }
            RectAt(w/2-150,h-154,300,57,Rule);TextAt(w/2-150,h-142,16,Pale,"交互进度",300,TextAnchor.MiddleCenter);
            TextAt(w/2-50,h/2-15,19,Pale,"准星",100,TextAnchor.MiddleCenter);
            for(int i=0;i<MobilePad.EditCount;i++)
            {
                var r=MobilePad.EditBox(i);
                if(r.y<98)continue;
                bool chosen=MobilePad.EditSelected(i);
                var fill=MobilePad.Overlap(i)?new Color(.79f,.18f,.12f,.92f):chosen?Amber:MobilePad.Editable(i)?new Color(.10f,.28f,.34f,.94f):Rule;
                RectAt(r.x,r.y,r.width,r.height,fill);
                RectAt(r.x,r.y,r.width,2,chosen?Color.white:Rule);
                TextAt(r.x,r.center.y-15,16,chosen?Navy:Color.white,MobilePad.EditName(i),r.width,TextAnchor.MiddleCenter);
            }
        }
    }
}
