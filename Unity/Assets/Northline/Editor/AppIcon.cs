using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Northline.Import
{
    // Sets the Windows player icon (embedded in the .exe) from Assets/Northline/Icon/AppIcon.png.
    // Standalone expects one texture per size slot (PlayerSettings.GetIconSizes); we ship AppIcon_<size>.png for each.
    public static class AppIcon
    {
        public const string IconDir = "Assets/Northline/Icon";
        public const string IconPath = IconDir + "/AppIcon.png";

        public static void Apply()
        {
            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (baseTex == null) throw new System.Exception("icon texture missing: " + IconPath);
            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
            var list = new List<Texture2D>();
            Debug.Log("NLBUILD icon sizes: " + string.Join(",", sizes));
            foreach (var s in sizes)
            {
                var p = IconDir + "/AppIcon_" + s + ".png";
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                list.Add(t != null ? t : baseTex);
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, list.ToArray(), IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("NLBUILD app icon set: count=" + list.Count + " sizes=" + string.Join(",", sizes));
        }
    }
}
