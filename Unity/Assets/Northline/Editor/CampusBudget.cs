using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Northline.Import
{
    // Compare the exact same geometry and camera planes. These are frustum candidates,
    // not GPU timings: objects occluded by other meshes or repeated by shadow passes
    // are deliberately not inferred here.
    static class CampusBudget
    {
        public static void Verify()
        {
            var campus=GameObject.Find("旧城校区").transform;
            var tour=Object.FindAnyObjectByType<CampusTour>();
            var source=new DistrictSource(Path.GetFullPath(Path.Combine(Application.dataPath,"../..")));
            var distinct=new HashSet<Mesh>();
            long packedBytes=0,sourceBytes=0;
            foreach(var parts in source.Meshes)
                foreach(var p in parts)sourceBytes+=64L*(p.Position.Length/3)+4L*p.Triangles.Length;
            if(campus.childCount!=source.Nodes.Count)throw new InvalidDataException("Missing campus node");
            long oldTris=0,newTris=0,oldBatches=0,newBatches=0;
            for(int shot=0;shot<8;shot++)
            {
                if(shot!=0)tour.SelectView(shot);
                var planes=GeometryUtility.CalculateFrustumPlanes(tour.view);
                long before=0,after=0,draws=0,prior=0;
                for(int id=0;id<campus.childCount;id++)
                {
                    var node=campus.GetChild(id);
                    var filters=node.GetComponentsInChildren<MeshFilter>();
                    var combined=filters[0].GetComponent<MeshRenderer>().bounds;
                    var original=source.Meshes[source.Nodes[id].Mesh];
                    long count=0;
                    var needed=new Dictionary<string,long>();
                    foreach(var p in original)
                    {
                        needed.TryGetValue(p.Finish,out long previous);
                        needed[p.Finish]=previous+p.Triangles.Length/3;
                    }
                    foreach(var f in filters)
                    {
                        var mesh=f.sharedMesh;
                        var renderer=f.GetComponent<MeshRenderer>();
                        combined.Encapsulate(renderer.bounds);
                        var materials=renderer.sharedMaterials;
                        if(mesh.subMeshCount!=materials.Length)throw new InvalidDataException("Submesh count "+f.name);
                        long tris=0;
                        for(int k=0;k<mesh.subMeshCount;k++)
                        {
                            long group=mesh.GetIndexCount(k)/3;
                            needed[materials[k].name]-=group;
                            tris+=group;
                        }
                        count+=tris;
                        if(distinct.Add(mesh))
                        {
                            for(int i=0;i<mesh.vertexBufferCount;i++)
                                packedBytes+=(long)mesh.vertexCount*mesh.GetVertexBufferStride(i);
                            packedBytes+=(mesh.indexFormat==IndexFormat.UInt16?2:4)*tris*3;
                        }
                        if(!GeometryUtility.TestPlanesAABB(planes,renderer.bounds))continue;
                        after+=tris;draws+=mesh.subMeshCount;
                    }
                    foreach(var n in needed.Values)if(n!=0)throw new InvalidDataException("Changed geometry "+node.name);
                    if(GeometryUtility.TestPlanesAABB(planes,combined)){before+=count;prior+=original.Length;}
                }
                Debug.Log($"NLBUDGET shot={shot} candidates={before}/{after} parts={prior}/{draws}");
                oldTris+=before;newTris+=after;oldBatches+=prior;newBatches+=draws;
            }
            Debug.Log($"NLBUDGET total={source.TriangleCount} unique={distinct.Count} buffers={sourceBytes}/{packedBytes} candidates={oldTris}/{newTris} parts={oldBatches}/{newBatches}");
            if(packedBytes>=sourceBytes || newTris>=oldTris || newTris==0)
                throw new InvalidDataException("Rebuild generated campus to apply spatial packing");
        }
    }
}
