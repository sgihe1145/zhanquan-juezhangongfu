using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Northline.Import
{
    public static class InspectAsset
    {
        public static void Run()
        {
            string path = "Assets/Northline/Resources/Soldier.glb";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var contents = AssetDatabase.LoadAllAssetsAtPath(path);
            Debug.Log("NLINSPECT obj=" + (obj != null));
            if (obj == null) return;
            foreach (var c in contents.OfType<AnimationClip>())
                Debug.Log("NLINSPECT clip [" + c.name + "] len=" + c.length.ToString("F3") + " legacy=" + c.legacy + " humanoid=" + c.humanMotion);
            foreach (var m in contents.OfType<Material>())
                Debug.Log("NLINSPECT mat [" + m.name + "] shader=" + m.shader.name);
            foreach (var t in obj.GetComponentsInChildren<Transform>())
                Debug.Log("NLINSPECT node " + t.name + " parent=" + (t.parent ? t.parent.name : "-") + " lp=" + t.localPosition.ToString("F2") + " ls=" + t.localScale.ToString("F2") + " lr=" + t.localEulerAngles.ToString("F0"));
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
            {
                var smr = r as SkinnedMeshRenderer;
                string extra = "";
                if (smr && smr.sharedMesh)
                    extra = " meshSize=" + smr.sharedMesh.bounds.size.ToString("F2") + " meshCenter=" + smr.sharedMesh.bounds.center.ToString("F2") + " tris=" + (smr.sharedMesh.triangles.Length / 3) + " bones=" + smr.bones.Length + " root=" + (smr.rootBone ? smr.rootBone.name : "-");
                Debug.Log("NLINSPECT renderer " + r.name + " type=" + r.GetType().Name + " boundsCenter=" + r.bounds.center.ToString("F2") + " size=" + r.bounds.size.ToString("F2") + extra + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null")));
            }
        }
    }
}
