using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Northline.Import
{
    public static partial class CampusBuilder
    {
        // Clip once at import time, including depth/shadow geometry and long
        // triangles whose three vertices all lie outside the opening.
        sealed class FloorCut
        {
            readonly List<Vector3> position,normal;
            readonly List<Vector4> tangent;
            readonly List<Vector2> uv;
            readonly List<Color32> color;
            readonly List<Rect> holes=new List<Rect>();
            readonly List<int[]> submeshes=new List<int[]>();
            bool changed;

            public FloorCut(Mesh source)
            {
                position=source.vertices.ToList();
                normal=source.normals.ToList();
                tangent=source.tangents.ToList();
                uv=source.uv.ToList();
                color=source.colors32.ToList();
                foreach(var part in DefusalHall.Parts)
                    if(part.finish==2)
                        holes.Add(new Rect(part.pos.x-DefusalHall.Origin-3,part.pos.z-7,6,14));
                // No part of the original foundation may sit below the shelter ceiling.
                for(int s=0;s<source.subMeshCount;s++)
                {
                    var src=source.GetTriangles(s);
                    var dst=new List<int>(src.Length);
                    for(int t=0;t<src.Length;t+=3)
                    {
                        int a=src[t],b=src[t+1],c=src[t+2];
                        var lo=Vector3.Min(Vector3.Min(position[a],position[b]),position[c]);
                        var hi=Vector3.Max(Vector3.Max(position[a],position[b]),position[c]);
                        if(hi.y<-.5f && lo.x<27 && hi.x> -21 && lo.z<8 && hi.z> -8)
                        {
                            changed=true;
                            Subtract(new List<int>{a,b,c},new Rect(-21,-8,48,16),0,dst);
                        }
                        else if(lo.y<.25f && hi.z> -22 && lo.z<22 && lo.x<26 && hi.x> -15)
                            Cut(new List<int>{a,b,c},0,dst);
                        else { dst.Add(a);dst.Add(b);dst.Add(c); }
                    }
                    submeshes.Add(dst.ToArray());
                }
            }
            int AddVertex(int i,int j,float t)
            {
                if(t<=0)return i;
                if(t>=1)return j;
                int n=position.Count;
                position.Add(Vector3.Lerp(position[i],position[j],t));
                normal.Add(Vector3.Lerp(normal[i],normal[j],t).normalized);
                uv.Add(Vector2.Lerp(uv[i],uv[j],t));
                tangent.Add(Vector4.Lerp(tangent[i],tangent[j],t));
                color.Add(Color32.Lerp(color[i],color[j],t));
                return n;
            }
            void Cut(List<int> poly,int start,List<int> dst)
            {
                if(poly.Count<3)return;
                Vector3 lo=position[poly[0]],hi=lo;
                foreach(int v in poly){lo=Vector3.Min(lo,position[v]);hi=Vector3.Max(hi,position[v]);}
                for(int h=start;h<holes.Count;h++)
                {
                    var r=holes[h];
                    if(hi.x<=r.xMin || lo.x>=r.xMax || hi.z<=r.yMin || lo.z>=r.yMax)continue;
                    changed=true;
                    Subtract(poly,r,h+1,dst);
                    return;
                }
                for(int i=2;i<poly.Count;i++)
                {
                    int a=poly[0],b=poly[i-1],c=poly[i];
                    if(a==b || b==c || c==a)continue;
                    dst.Add(a);dst.Add(b);dst.Add(c);
                }
            }
            void Subtract(List<int> poly,Rect r,int next,List<int> dst)
            {
                for(int side=0;side<4 && poly.Count>=3;side++)
                {
                    int axis=side<2?0:2;
                    float edge=side==0?r.xMin:side==1?r.xMax:side==2?r.yMin:r.yMax;
                    var inside=new List<int>();var outside=new List<int>();
                    int a=poly[poly.Count-1];
                    foreach(int b in poly)
                    {
                        float u=position[a][axis]-edge,v=position[b][axis]-edge;
                        bool keepA=side%2==0?u>=0:u<=0;
                        bool keepB=side%2==0?v>=0:v<=0;
                        if(keepA!=keepB)
                        {
                            int idx=AddVertex(a,b,u/(u-v));
                            inside.Add(idx);outside.Add(idx);
                        }
                        (keepB?inside:outside).Add(b);
                        a=b;
                    }
                    Cut(outside,next,dst);
                    poly=inside;
                }
            }
            public Mesh Save(string name)
            {
                if(!changed)return null;
                var mesh=new Mesh{name=name,indexFormat=position.Count<65535? IndexFormat.UInt16:IndexFormat.UInt32};
                mesh.SetVertices(position);mesh.SetNormals(normal);mesh.SetColors(color);
                mesh.SetUVs(0,uv);mesh.SetTangents(tangent);
                mesh.subMeshCount=submeshes.Count;
                for(int i=0;i<submeshes.Count;i++)mesh.SetTriangles(submeshes[i],i,false);
                mesh.RecalculateBounds();
                return Store(mesh,name+".asset");
            }
        }
        static void PrepareCourtyard(GameObject district)
        {
            var surfaces=district.AddComponent<DefusalSurface>();
            var parts=new List<MeshFilter>();var cuts=new List<Mesh>();
            foreach(string key in new[]{"Foundation","Paving","Six lane oval","Infield letters HITFZ",
                "Jump strip and table tennis","Roads","Practice goals"})
            {
                var node=district.transform.Find(key);
                if(!node)throw new InvalidDataException("Missing district group "+key);
                foreach(var filter in node.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=filter.sharedMesh;
                    if(!mesh.bounds.Intersects(new Bounds(Vector3.zero,new Vector3(54,5,45))))continue;
                    var cut=new FloorCut(mesh).Save("Courtyard_"+mesh.name);
                    if(!cut)continue;
                    parts.Add(filter);cuts.Add(cut);
                }
            }
            if(parts.Count<4)throw new InvalidDataException("Missing district surface openings");
            surfaces.floors=parts.ToArray();surfaces.original=parts.Select(f=>f.sharedMesh).ToArray();
            surfaces.cut=cuts.ToArray();
            Debug.Log("NLDEF original district, alternate floor meshes="+parts.Count);
        }
    }
}
