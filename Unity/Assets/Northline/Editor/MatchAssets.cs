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
        // Old Library caches can retain a Built-in forward pass that URP only draws in shadow maps.
        static void CheckMaterials(string path)
        {
            Material[] Read() => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToArray();
            bool Invalid(Material m) => !m.shader || m.shader.name.StartsWith("glTF/",StringComparison.Ordinal)
                || m.shader.name == "Hidden/InternalErrorShader";
            var materials = Read();
            if (materials.Any(Invalid))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                materials = Read();
            }
            if (materials.Length == 0 || materials.Any(Invalid))
                throw new InvalidDataException("Missing or incompatible URP material in " + path);
            Debug.Log("Northline render " + path + " " + string.Join(",",materials.Select(m=>m.shader.name).Distinct()));
        }

        public static void Prepare()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets","Generated");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Generated","Resources");
            CheckMaterials("Assets/Northline/Resources/Soldier.glb");
            CheckMaterials("Assets/Northline/Resources/Student.glb");
            CheckMaterials("Assets/Northline/Resources/DefenceSet.glb");
            CheckMaterials("Assets/Northline/Resources/AutumnYard.glb");
            foreach(var role in StoryRoster.Roles)
                CheckMaterials("Assets/Northline/Resources/"+role.resource+".glb");
            var paths = new[] { "art/Courier.glb", "art/Varsity.glb", "interior/Desk.glb", "interior/Palm.glb",
                "surfaces/WinterSky1.png", "interior/tile_diff.jpg", "world/dirty_concrete_diff.jpg",
                "world/rubberized_track_diff.jpg","world/rubberized_track_nor_gl.jpg","world/painted_worn_brick_diff.jpg",
                "surfaces/rusty_painted_metal_diff.jpg","surfaces/peeling_painted_wall_diff.jpg",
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
                if (p.EndsWith("_nor_gl.jpg") && AssetImporter.GetAtPath(dest) is TextureImporter height && height.sRGBTexture)
                {
                    height.sRGBTexture=false;
                    height.anisoLevel=4;
                    height.SaveAndReimport();
                }
                if (!dest.EndsWith(".glb")) continue;
                CheckMaterials(dest);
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
