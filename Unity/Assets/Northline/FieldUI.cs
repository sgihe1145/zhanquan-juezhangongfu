using UnityEngine;

namespace Northline
{
    internal static class FieldUI
    {
        public static readonly Color Navy=new Color(.031f,.061f,.085f,.91f);
        public static readonly Color Pale=new Color(.80f,.87f,.9f);
        public static readonly Color Amber=new Color(1,.715f,.27f);
        public static readonly Color Rule=new Color(.78f,.89f,.96f,.26f);
        static Texture2D fade, crest;

        public static void RectAt(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        public static void Gradient(Rect rect, Color shade, bool mirror=false)
        {
            if(!fade)
            {
                fade=new Texture2D(256,1,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<256;i++) fade.SetPixel(i,0,new Color(1,1,1,1-Mathf.SmoothStep(0,1,i/255f)));
                fade.Apply(false,true);
            }
            GUI.color=shade;
            GUI.DrawTextureWithTexCoords(rect,fade,mirror?new Rect(1,0,-1,1):new Rect(0,0,1,1));
            GUI.color=Color.white;
        }
        public static void Stroke(Vector2 a,Vector2 b,float width,Color color)
        {
            Matrix4x4 save=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
            RectAt(a.x,a.y-width*.5f,(b-a).magnitude,width,color);
            GUI.matrix=save;
        }
        public static void Chevron(float x,float y,float d,Color c)
        {
            Stroke(new Vector2(x,y-d),new Vector2(x+d,y),2,c);
            Stroke(new Vector2(x+d,y),new Vector2(x,y+d),2,c);
        }

        // Symmetric cut-paper dog emblem. The gaps between facets form the eyes and muzzle.
        static Texture2D MakeCrest()
        {
            const int n=192;
            var pixels=new Color32[n*n];
            void Triangle(Vector2 a,Vector2 b,Vector2 c,byte shade)
            {
                float Cross(Vector2 p,Vector2 q)=>p.x*q.y-q.x*p.y;
                for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                {
                    var p=new Vector2(Mathf.Abs((x+.5f)/n-.5f)*100,(y+.5f)/n*100);
                    float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);
                    if(u>=0 && v>=0 && w>=0 || u<=0 && v<=0 && w<=0)
                        pixels[(n-y-1)*n+x]=new Color32(shade,shade,shade,255);
                }
            }
            Triangle(new Vector2(44,3),new Vector2(19,23),new Vector2(37,39),255);
            Triangle(new Vector2(0,20),new Vector2(14,20),new Vector2(0,68),246);
            Triangle(new Vector2(0,68),new Vector2(14,20),new Vector2(21,34),246);
            Triangle(new Vector2(14,20),new Vector2(41,44),new Vector2(7,53),255);
            Triangle(new Vector2(39,43),new Vector2(45,61),new Vector2(23,48),255);
            Triangle(new Vector2(34,51),new Vector2(9,88),new Vector2(16,59),181);
            Triangle(new Vector2(34,51),new Vector2(40,62),new Vector2(11,83),242);
            Triangle(new Vector2(0,73),new Vector2(10,49),new Vector2(12,74),255);
            Triangle(new Vector2(0,64),new Vector2(0,74),new Vector2(12,74),255);
            Triangle(new Vector2(0,96),new Vector2(0,85),new Vector2(11,79),215);
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){hideFlags=HideFlags.HideAndDontSave};
            t.SetPixels32(pixels);t.Apply(true,true);return t;
        }
        public static void Badge(float x,float y,float size,Color c)
        {
            if(!crest) crest=MakeCrest();
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,size,size),crest);GUI.color=Color.white;
        }
    }
}
