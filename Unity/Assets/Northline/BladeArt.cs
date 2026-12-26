using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Northline
{
    // One shared draw per blade, with separate bevel, spine, rubber and brass surfaces.
    sealed class BladeArt
    {
        readonly Material finish=new Material(Resources.Load<Shader>("BrushedSteel"));
        readonly Mesh mesh=new Mesh{name="October | field knife"};
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Color> palette=new List<Color>();
        readonly List<int> faces=new List<int>();
        static readonly Color Grip=new Color(.023f,.031f,.029f,.03f);
        static readonly Color Band=new Color(.062f,.07f,.065f,.14f);
        static readonly Color Mark=new Color(.6f,.234f,.026f,.22f);
        static readonly Color Steel=new Color(.169f,.19f,.212f,.71f);
        static readonly Color Edge=new Color(.51f,.565f,.58f,.94f);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {
            int k=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            for(int i=0;i<4;i++)palette.Add(color);
            faces.Add(k);faces.Add(k+1);faces.Add(k+2);
            faces.Add(k+2);faces.Add(k+3);faces.Add(k);
        }
        static Vector3 Ring(float z,float x,float y,int i)
        {
            float a=i*Mathf.PI/8;
            return new Vector3(Mathf.Cos(a)*x,Mathf.Sin(a)*y,z);
        }
        void Sleeve(float z,float high,float x,float y,Color c)
        {
            for(int i=0;i<16;i++)
            {
                var a=Ring(z,x,y,i);var b=Ring(z,x,y,i+1);
                var h=Vector3.forward*high;
                Quad(a,b,b+h,a+h,c);
                var m=Vector3.forward*z;
                Quad(m,m,b,a,c);Quad(m+h,m+h,a+h,b+h,c);
            }
        }
        public BladeArt()
        {
            Sleeve(-.141f,.133f,.0135f,.017f,Grip);
            Sleeve(-.145f,.008f,.0145f,.018f,Band);
            Sleeve(-.137f,.003f,.014f,.0176f,Mark);
            for(int i=0;i<18;i++)Sleeve(-.129f+i*.0064f,.0037f,.014f,.0178f,Band);
            Sleeve(-.017f,.004f,.014f,.018f,Mark);
            Sleeve(-.013f,.012f,.015f,.025f,Band);
            Sleeve(-.001f,.003f,.013f,.023f,Steel);
            float[] z={0,.021f,.116f,.149f,.174f,.193f};
            float[] up={.018f,.018f,.018f,.016f,.012f,.006f};
            float[] low={-.013f,-.019f,-.019f,-.016f,-.008f,.0059f};
            float[] thick={.0036f,.0036f,.0036f,.003f,.0018f,.0001f};
            for(int side=-1;side<=1;side+=2)
            {
                Vector3[] prev=null;
                for(int i=0;i<z.Length;i++)
                {
                    float x=side*thick[i],h=up[i]-low[i];
                    var a=new[]{new Vector3(0,up[i],z[i]),new Vector3(x,up[i]-.07f*h,z[i]),
                        new Vector3(x,low[i]+.39f*h,z[i]),new Vector3(x*.23f,low[i]+.062f*h,z[i]),
                        new Vector3(0,low[i],z[i])};
                    if(prev!=null)for(int j=0;j<4;j++)
                        Quad(prev[j],prev[j+1],a[j+1],a[j],j==3?Edge:j==1?Steel:new Color(.27f,.31f,.326f,.88f));
                    prev=a;
                }
            }
            mesh.SetVertices(points);mesh.SetColors(palette);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();mesh.UploadMeshData(true);
        }
        public GameObject Create(Transform parent)
        {
            var o=new GameObject("Short blade");
            o.transform.SetParent(parent,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=finish;r.shadowCastingMode=ShadowCastingMode.Off;
            return o;
        }
        public void Dispose(){Object.Destroy(finish);Object.Destroy(mesh);}
    }
}
