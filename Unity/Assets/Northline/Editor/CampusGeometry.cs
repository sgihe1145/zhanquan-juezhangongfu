using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Part=Northline.Import.DistrictSource.Part;

namespace Northline.Import
{
    // Import only. Frustum and shadow culling work per Renderer. In the source, e.g.,
    // one Renderer covers every street and tree in the district. Keep the named
    // transforms (including repeated instances), and partition only wide, dense parts.
    public static partial class CampusBuilder
    {
        sealed class Section
        {
            public Mesh mesh;
            public string[] finishes;
        }

        readonly struct Vertex : IEquatable<Vertex>
        {
            readonly Vector3 position,normal;
            readonly Vector4 tangent;
            readonly Vector2 uv;
            readonly Color32 tint;

            public Vertex(Part p,int i,Vector4 t)
            {
                position=Vec(p.Position,i*3);
                normal=Vec(p.Normal,i*3);
                tangent=t;
                uv=new Vector2(p.UV[2*i],p.UV[2*i+1]);
                tint=new Color(p.Color[3*i],p.Color[3*i+1],p.Color[3*i+2],1);
            }
            // Never weld a UV seam, hard edge, mirrored tangent or change of tint.
            public bool Equals(Vertex v) => position.Equals(v.position) && normal.Equals(v.normal)
                && tangent.Equals(v.tangent) && uv.Equals(v.uv) && tint.Equals(v.tint);
            public override bool Equals(object other) => other is Vertex v && Equals(v);
            public override int GetHashCode() => unchecked((position.GetHashCode()*397 ^ normal.GetHashCode())*397 ^ uv.GetHashCode());
            public void Write(Packed dst)
            {
                dst.points.Add(position);dst.normals.Add(normal);dst.tangents.Add(tangent);
                dst.colors.Add(tint);dst.uv.Add(uv);
            }
        }

        sealed class Packed
        {
            public readonly List<Vector3> points=new List<Vector3>(),normals=new List<Vector3>();
            public readonly List<Vector4> tangents=new List<Vector4>();
            public readonly List<Vector2> uv=new List<Vector2>();
            public readonly List<Color32> colors=new List<Color32>();
            public readonly List<string> finishes=new List<string>();
            readonly List<int[]> indices=new List<int[]>();
            public void Append(Part p,Vector4[] tangents,int[] source)
            {
                var map=new Dictionary<Vertex,int>();
                var remapped=new int[source.Length];
                for(int i=0;i<source.Length;i++)
                {
                    int k=source[i];
                    var v=new Vertex(p,k,tangents[k]);
                    if(!map.TryGetValue(v,out int index))
                    {
                        index=points.Count;map.Add(v,index);v.Write(this);
                    }
                    remapped[i]=index;
                }
                indices.Add(remapped);finishes.Add(p.Finish);
            }
            public Section Save(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=points.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};
                mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetTangents(tangents);
                mesh.SetColors(colors);mesh.SetUVs(0,uv);
                mesh.subMeshCount=indices.Count;
                for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i,false);
                mesh.RecalculateBounds();
                // Vertex fetch order can change without reordering coplanar or transparent faces.
                mesh.OptimizeReorderVertexBuffer();
                return new Section{mesh=Store(mesh,name+".asset"),finishes=finishes.ToArray()};
            }
        }

        static Vector4[] OriginalTangents(Part p)
        {
            int count=p.Position.Length/3;
            var positions=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                positions[i]=Vec(p.Position,3*i);normals[i]=Vec(p.Normal,3*i);
                uv[i]=new Vector2(p.UV[i*2],p.UV[i*2+1]);
            }
            var temp=new Mesh{indexFormat=IndexFormat.UInt32};
            try
            {
                temp.vertices=positions;temp.normals=normals;temp.uv=uv;temp.triangles=p.Triangles;
                temp.RecalculateTangents();return temp.tangents;
            }
            finally { UnityEngine.Object.DestroyImmediate(temp); }
        }

        // Bisect by centroid without clipping triangles. Use each final mesh's actual
        // bounds for culling, including long faces that reach beyond the split plane.
        static void Partition(Part part,int[] triangles,List<int[]> leaves,int depth=0)
        {
            if(triangles.Length<3*4608 || depth>=9){leaves.Add(triangles);return;}
            var pos=part.Position;
            Func<int,int,float> Center=(i,axis)=>(pos[3*triangles[i]+axis]+pos[3*triangles[i+1]+axis]+pos[3*triangles[i+2]+axis])*(1f/3);
            float x0=float.MaxValue,z0=float.MaxValue,x1=float.MinValue,z1=float.MinValue;
            for(int i=0;i<triangles.Length;i+=3)
            {
                float x=Center(i,0),z=Center(i,2);
                x0=Math.Min(x0,x);x1=Math.Max(x1,x);z0=Math.Min(z0,z);z1=Math.Max(z1,z);
            }
            int split=x1-x0>z1-z0?0:2;
            if(Math.Max(x1-x0,z1-z0)<55 && triangles.Length<3*16000){leaves.Add(triangles);return;}
            float middle=split==0?(x0+x1)*.5f:(z0+z1)*.5f;
            var lo=new List<int>();var hi=new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                var dst=Center(i,split)<middle?lo:hi;
                dst.Add(triangles[i]);dst.Add(triangles[i+1]);dst.Add(triangles[i+2]);
            }
            if(lo.Count==0 || hi.Count==0){leaves.Add(triangles);return;}
            Partition(part,lo.ToArray(),leaves,depth+1);Partition(part,hi.ToArray(),leaves,depth+1);
        }

        static Section[] CreateMesh(Part[] parts,int index)
        {
            var sections=new List<Section>();
            var local=new Packed();
            string name="District_"+index;
            foreach(var part in parts)
            {
                var tangents=OriginalTangents(part);
                var leaves=new List<int[]>();
                Partition(part,part.Triangles,leaves);
                if(leaves.Count==1) local.Append(part,tangents,part.Triangles);
                else foreach(var leaf in leaves)
                {
                    var chunk=new Packed();chunk.Append(part,tangents,leaf);
                    sections.Add(chunk.Save(name+"_cell"+sections.Count));
                }
            }
            if(local.finishes.Count!=0)sections.Add(local.Save(name));
            return sections.ToArray();
        }
    }
}
