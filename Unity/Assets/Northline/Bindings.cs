using UnityEngine;
using static Northline.FieldUI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace Northline
{
    // Rebinding is local to the device. Game packets always carry actions.
    internal static class Bindings
    {
        internal static readonly string[] Keys="W S A D LeftShift Space C LeftCtrl Mouse1 Mouse2 R V T J E G F Q X H B Tab".Split(' ');
        internal static readonly string[] Titles="前进 后退 左移 右移 疾跑 跳跃 切换蹲姿 按住蹲下 开火或挥刀 瞄准 换弹 切枪 切刀 丢弃或拾取 互动 手雷 检视 标记 装备 请求 商店 战绩".Split(' ');
        internal const string Pref="Northline.Keys3";
        internal static bool open;
        internal static int selected=-1;
        static string[] values;
        static string[] Values
        {
            get
            {
                if(values!=null)return values;
                values=(string[])Keys.Clone();
                var raw=PlayerPrefs.GetString(Pref,"").Split(' ');
                if(raw.Length==Keys.Length)
                {
                    for(int i=0;i<raw.Length;i++)
                        if(!Allowed(raw[i]) || System.Array.IndexOf(raw,raw[i])!=i)return values;
                    values=raw;
                }
                return values;
            }
        }
        internal static string Name(string action)
        {
            if(MobilePad.Active)return action;
            int i=System.Array.IndexOf(Keys,action);
            return i<0?action:Values[i];
        }
        // The secondary sprint shortcut must yield to an explicit assignment.
        internal static bool BothShift=>Name("LeftShift")=="LeftShift" && System.Array.IndexOf(Values,"RightShift")<0;
        internal static string Label(string value)
        {
            switch(value)
            {
                case "Mouse1":return "鼠标左键";
                case "Mouse2":return "鼠标右键";
                case "Mouse3":return "鼠标中键";
                case "Mouse4":return "鼠标侧键 1";
                case "Mouse5":return "鼠标侧键 2";
                case "LeftShift":return "左 Shift";
                case "LeftCtrl":return "左 Ctrl";
                case "Space":return "空格";
                default:return value;
            }
        }
        static bool Allowed(string value)
        {
            if(value=="Mouse1" || value=="Mouse2" || value=="Mouse3" || value=="Mouse4" || value=="Mouse5")return true;
#if ENABLE_INPUT_SYSTEM
            Key id;
            return System.Enum.TryParse(value,out id) && System.Enum.IsDefined(typeof(Key),id) &&
                id!=Key.None && id!=Key.F3 && id!=Key.Escape && id!=Key.F11 && !value.StartsWith("Digit");
#else
            return value.Length>0;
#endif
        }
        internal static void Assign(string k)
        {
            if(selected<0 || !Allowed(k))return;
            int old=System.Array.IndexOf(Values,k);
            if(old>=0)Values[old]=Values[selected];
            Values[selected]=k;selected=-1;
            Invalidate();
        }
        internal static void Close(bool save)
        {
            if(save)
            {
                if(MobilePad.Active)MobilePad.SaveLayout();
                else PlayerPrefs.SetString(Pref,string.Join(" ",Values));
                PlayerPrefs.Save();
            }
            else {values=null;MobilePad.CancelLayout();Invalidate();}
            open=false;selected=-1;
        }
        internal static void Reset(){values=(string[])Keys.Clone();selected=-1;Invalidate();}
        static void Invalidate()
        {
#if ENABLE_INPUT_SYSTEM
            System.Array.Clear(controls,0,controls.Length);
#endif
        }
#if ENABLE_INPUT_SYSTEM
        static Keyboard boundKeyboard;
        static Mouse boundMouse;
        static readonly ButtonControl[] controls=new ButtonControl[Keys.Length];
        static ButtonControl Control(string action)
        {
            var kb=Keyboard.current;var m=Mouse.current;
            if(boundKeyboard!=kb || boundMouse!=m)
            {boundKeyboard=kb;boundMouse=m;Invalidate();}
            int i=System.Array.IndexOf(Keys,action);
            if(controls[i]!=null)return controls[i];
            string key=Values[i];
            switch(key)
            {
                case "Mouse1":return controls[i]=m?.leftButton;
                case "Mouse2":return controls[i]=m?.rightButton;
                case "Mouse3":return controls[i]=m?.middleButton;
                case "Mouse4":return controls[i]=m?.backButton;
                case "Mouse5":return controls[i]=m?.forwardButton;
                default:return controls[i]=kb==null?null:kb[(Key)System.Enum.Parse(typeof(Key),key)];
            }
        }
        internal static bool Down(string k)=>Control(k)?.wasPressedThisFrame==true;
        internal static bool Held(string k)=>Control(k)?.isPressed==true;
        internal static bool Released(string k)=>Control(k)?.wasReleasedThisFrame==true;
        internal static bool Capturing=>selected>=0 || Time.frameCount<=ignoreThrough;
        static int ignoreThrough=-1;
        internal static void Capture()
        {
            var kb=Keyboard.current;
            if(kb==null)return;
            if(kb.escapeKey.wasPressedThisFrame){if(selected>=0)selected=-1;else Close(false);return;}
            if(selected<0)return;
            foreach(var key in kb.allKeys)
            {
                if(!key.wasPressedThisFrame)continue;
                Assign(key.keyCode.ToString());return;
            }
            var m=Mouse.current;
            if(m==null)return;
            string input=m.leftButton.wasPressedThisFrame?"Mouse1":m.rightButton.wasPressedThisFrame?"Mouse2":
                m.middleButton.wasPressedThisFrame?"Mouse3":m.backButton.wasPressedThisFrame?"Mouse4":m.forwardButton.wasPressedThisFrame?"Mouse5":null;
            if(input!=null){Assign(input);ignoreThrough=Time.frameCount+1;}
        }
#endif
    }
    public sealed partial class CampusTour
    {
        internal void BindMenu(float w,float h)
        {
            if(label==null)label=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset()};
            if(MobilePad.Active){TouchEditor(w,h);return;}
            float x=w/2-492,y=h/2-322;
            RectAt(0,0,w,h,new Color(.01f,.025f,.04f,.86f));
            RectAt(x,y,984,644,Navy);RectAt(x,y,984,3,Amber);
            TextAt(x+30,y+17,30,Color.white,"对战键位    /    键盘与鼠标");
            TextAt(x+30,y+65,17,Amber,"点选动作后按新键，重复键位会自动交换。Esc 取消，数字键、F3、F11 保留。");
#if ENABLE_INPUT_SYSTEM
            GUI.enabled=!Bindings.Capturing;
#endif
            for(int i=0;i<Bindings.Titles.Length;i++)
            {
                int col=i%2,row=i/2;
                string title=Bindings.Titles[i]+"    /    "+(Bindings.selected==i?"请按新键":Bindings.Label(Bindings.Name(Bindings.Keys[i])));
                if(MenuAction(x+30+470*col,y+104+row*41,452,37,title,"",Bindings.selected==i))Bindings.selected=i;
            }
            if(MenuAction(x+30,y+570,220,52,"恢复默认",""))Bindings.Reset();
            if(MenuAction(x+459,y+570,220,52,"取消",""))Bindings.Close(false);
            if(MenuAction(x+700,y+570,252,52,"保存并返回","",true))Bindings.Close(true);
            GUI.enabled=true;
        }
    }
}
