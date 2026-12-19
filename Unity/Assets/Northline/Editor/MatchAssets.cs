using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Northline.Import
{
    public static class MatchAssets
    {
        const string Folder = "Assets/Generated/Resources";
        public static void Prepare()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets","Generated");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Generated","Resources");
            var paths = new[] { "art/Courier.glb", "art/Varsity.glb",
                "equipment/HK416.glb", "equipment/Frag.glb", "equipment/Compact.glb", "equipment/Scout.glb", "equipment/Pistol.glb",
                "equipment/cs2/AK47.glb", "equipment/cs2/AWP.glb", "equipment/cs2/Glock18.glb", "equipment/cs2/MP9.glb",
                "art/step.wav", "art/report.wav", "art/latch.wav", "art/pave.wav",
                "art/absorb.wav", "art/notice.wav", "art/cloth.wav" };
            foreach (var p in paths)
            {
                var src = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Client", p));
                var dest = Folder + "/" + Path.GetFileName(src);
                if (!File.Exists(dest) || File.GetLastWriteTimeUtc(src) != File.GetLastWriteTimeUtc(dest))
                    File.Copy(src, dest, true);
                AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceSynchronousImport);
                if (!dest.EndsWith(".glb")) continue;
                var obj = AssetDatabase.LoadAssetAtPath<GameObject>(dest);
                if (!obj) throw new IOException("Failed to import " + dest);
                var contents = AssetDatabase.LoadAllAssetsAtPath(dest);
                Debug.Log("Northline model " + p + " " + string.Join(" ", contents.OfType<AnimationClip>().Select(c=>c.name + "=" + c.length)) +
                    " materials " + string.Join(",", contents.OfType<Material>().Select(m=>m.name)) +
                    " bones " + string.Join(",",obj.GetComponentsInChildren<Transform>().Select(b=>b.name).Take(30)));
            }
        }
    }
}
