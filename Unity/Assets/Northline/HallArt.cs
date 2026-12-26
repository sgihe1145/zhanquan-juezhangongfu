using System.Collections.Generic;
using UnityEngine;

namespace Northline
{
    // Single static draw for the hall. Decorations use the same world space as DefusalHall.Parts.
    sealed class HallArt
    {
        readonly GameObject root=new GameObject("Relay | twin galleries");
        readonly Material paint;
        readonly Mesh shell,pack;
        readonly Transform beacon;
        sealed class Batch
        {
            readonly List<Vector3> p=new List<Vector3>();
            readonly List<Vector3> n=new List<Vector3>();
            readonly List<Color32> rgb=new List<Color32>();
            readonly List<int> indices=new List<int>();
            readonly Vector3[] vertices,normals;
            readonly int[] faces;
            public Batch()
            {
                var source=GameObject.CreatePrimitive(PrimitiveType.Cube);
                source.SetActive(false);
                Mesh box=source.GetComponent<MeshFilter>().sharedMesh;
                vertices=box.vertices;normals=box.normals;faces=box.triangles;
                Object.Destroy(source);
            }
            public void Add(Vector3 center,Vector3 scale,Quaternion orientation,int color,byte kind=0)
            {
                int offset=p.Count;
                var value=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,kind);
                for(int i=0;i<vertices.Length;i++)
                {
                    p.Add(center+orientation*Vector3.Scale(vertices[i],scale));
                    n.Add(orientation*normals[i]);rgb.Add(value);
                }
                foreach(int i in faces)indices.Add(offset+i);
            }
            public void Box(float x,float y,float z,float w,float h,float d,int c,byte kind=0)=>
                Add(new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity,c,kind);
            public Mesh Bake(GameObject go,Material mat)
            {
                var m=new Mesh{name=go.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                m.SetVertices(p);m.SetNormals(n);m.SetColors(rgb);m.SetTriangles(indices,0);
                go.AddComponent<MeshFilter>().sharedMesh=m;
                go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                m.UploadMeshData(true);
                p.Clear();n.Clear();rgb.Clear();indices.Clear();
                return m;
            }
        }
        const int Steel=0x283945,Trim=0x536975,Sun=0xffa639,Blue=0x57d9eb,Light=0xfff4d1;
        static void Sign(Batch b,bool lower,float x,float y,float z,int side,float scale)
        {
            string[] glyph=lower?new[]{"11110","10001","10001","11110","10001","10001","11110"}:
                new[]{"01110","11011","10001","10001","11111","10001","10001"};
            b.Box(x,y,z,scale*8,scale*9,.05f,lower?0x156278:0xbc561e);
            for(int j=0;j<7;j++)for(int i=0;i<5;i++)if(glyph[j][i]=='1')
                b.Box(x+side*(i-2)*scale,y+(3-j)*scale,z-side*.04f,scale,scale,.04f,0xfff9de,4);
        }
        public HallArt()
        {
            paint=new Material(Resources.Load<Shader>("RelayHall"));
            root.transform.position=DefusalHall.At(0,0,0);
            var b=new Batch();
            int[] colors={0xcba377,0xc2bcb0,0x586b78,0x50626e,0x68808b,0x4b605e,0x514b47};
            foreach(var panel in DefusalHall.Parts)
            {
                Vector3 v=panel.pos-root.transform.position,s=panel.size;
                b.Add(v,s,Quaternion.Euler(panel.tilt,0,0),colors[panel.finish],
                    (byte)(panel.finish==0?1:panel.finish==3?2:panel.finish==2?5:0));
                if(panel.finish!=5)continue;
                float x=v.x,y=v.y,z=v.z;
                foreach(int side in new[]{-1,1})
                {
                    b.Box(x,y+side*(s.y/2-.09f),z,s.x+.05f,.12f,s.z+.05f,Steel);
                    b.Box(x+side*s.x*.29f,y,z,.11f,s.y+.025f,s.z+.05f,0x83928a);
                    b.Box(x,y+.12f,z+side*s.z*.5f,.57f,.22f,.06f,Steel);
                    b.Box(x,y+.12f,z+side*(s.z*.5f+.04f),.34f,.05f,.03f,Sun);
                    for(int j=-2;j<=2;j++)
                        b.Box(x+side*s.x*.5f,y,z+j*s.z*.18f,.06f,s.y-.32f,.09f,Trim);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                for(int i=-28;i<=28;i+=4)
                {
                    b.Box(side*20.94f,6.64f,i,.06f,4.35f,3.78f,0xffefd1,3);
                    b.Box(side*20.87f,6.63f,i,.1f,4.42f,.074f,Steel);
                    b.Box(side*20.86f,6.77f,i,.1f,.08f,4,Steel);
                    b.Box(side*20.95f,2.04f,i,.08f,3.95f,3.93f,0x98806b);
                }
                b.Box(side*20.86f,1.1f,0,.14f,2.2f,60,Steel);
                b.Box(side*20.77f,2.21f,0,.07f,.14f,60,Sun);
                b.Box(0,1.24f,side*29.92f,42,2.48f,.11f,Steel);
                b.Box(0,2.55f,side*29.9f,42,.14f,.15f,Sun);
                b.Box(0,2,side*19,8.06f,.36f,1.04f,Steel);
                b.Box(0,3.53f,side*19,8.1f,.14f,1.08f,Trim);
                Sign(b,false,2.55f,1.85f,side*19.56f,-side,.24f);
                Sign(b,true,-2.55f,1.85f,side*19.56f,-side,.24f);
                Sign(b,false,11,5.2f,side*29.85f,side,.51f);
                Sign(b,true,-12,5.2f,side*29.85f,side,.51f);
                Sign(b,true,-6,-3.5f,side*7.9f,side,.37f);
                b.Box(-12,2.97f,side*7.8f,6.72f,.13f,.44f,Blue,4);
                foreach(float x in new[]{-15.18f,-8.82f})
                {
                    b.Box(x,3.02f,side*15,.41f,.16f,14,Blue,4);
                    b.Box(x,-.15f,side*15,.4f,.27f,14,Steel);
                    for(int j=9;j<22;j+=3)b.Box(x,.8f,side*j,.39f,4.3f,.18f,Trim);
                }
                for(int i=-19;i<21;i+=3)
                {
                    if(i>=-15 && i< -8)continue;
                    b.Box(i,-3.1f,side*7.96f,.18f,5.3f,.12f,Steel);
                    b.Box(i+1,-4.55f,side*7.88f,2.5f,.12f,.1f,Blue,4);
                }
                for(int i=-20;i<=20;i+=4)
                {
                    b.Box(i,-.74f,0,.28f,.47f,16,Steel);
                    b.Box(i,-1.04f,side*3,.83f,.14f,3.7f,Trim);
                    b.Box(i,-1.13f,side*3,.54f,.06f,3.34f,0xc0f7ff,4);
                }
                for(int j=0;j<4;j++)b.Box(0,-.86f,side*(6.3f+.38f*j),42,.23f,.22f,j==2?Sun:Trim);
            }
            for(int j=-27;j<=27;j+=6)
            {
                b.Box(0,9.38f,j,42,1.19f,.34f,Steel);
                b.Box(0,8.77f,j,42,.14f,.52f,Trim);
                for(int x=-16;x<=16;x+=8)b.Box(x,8.61f,j,4,.13f,.38f,Light,4);
            }
            for(int i=-20;i<=20;i+=2)b.Box(i,9.84f,0,.1f,.26f,60,0x766356);
            shell=b.Bake(root,paint);
            beacon=new GameObject("Objective").transform;beacon.SetParent(root.transform,false);
            b.Box(0,.13f,0,.62f,.26f,.46f,Steel);
            b.Box(0,.27f,0,.54f,.04f,.39f,Sun);
            b.Box(0,.3f,0,.23f,.04f,.14f,0xff5836,4);
            foreach(int dir in new[]{-1,1})b.Box(dir*.2f,.15f,0,.045f,.32f,.49f,Trim);
            pack=b.Bake(beacon.gameObject,paint);
        }
        public void Update(DefusalRound r)
        {
            bool show=r.carrier<0 && (r.phase==DefusalRound.Phase.Live || r.phase==DefusalRound.Phase.Armed);
            if(show!=beacon.gameObject.activeSelf)beacon.gameObject.SetActive(show);
            if(show)beacon.position=r.device;
        }
        public void Dispose()
        {
            root.SetActive(false);Object.Destroy(root);
            Object.Destroy(paint);Object.Destroy(shell);Object.Destroy(pack);
        }
    }
}
