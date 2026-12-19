using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Northline.Import
{
    public static class ViewModelProbe
    {
        static string Bounds(Component[] rr)
        {
            if (rr.Length == 0) return "none";
            var b = rr[0].GetComponent<Renderer>().bounds;
            foreach (var r in rr) b.Encapsulate(r.GetComponent<Renderer>().bounds);
            return "c=" + b.center.ToString("F3") + " s=" + b.size.ToString("F3");
        }
        public static void Run()
        {
            var names = new[] { "AK47", "AWP", "Glock18", "MP9", "HK416", "Frag" };
            foreach (var n in names)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Resources/" + n + ".glb");
                if (!asset) { Debug.Log("NLPROBE " + n + " missing"); continue; }
                var obj = Object.Instantiate(asset);
                var sb = new StringBuilder();
                sb.Append("NLPROBE " + n + " " + Bounds(obj.GetComponentsInChildren<Renderer>()));
                foreach (var t in obj.GetComponentsInChildren<Transform>())
                    sb.Append("\n  node " + t.name + " wpos=" + t.position.ToString("F3") + " lrot=" + t.localRotation.eulerAngles.ToString("F0") + " ls=" + t.localScale.ToString("F3"));
                foreach (var r in obj.GetComponentsInChildren<Renderer>())
                    sb.Append("\n  render " + r.name + " mat=" + string.Join("+", r.sharedMaterials.Select(m => m.name)) + " b=" + r.bounds.center.ToString("F3") + "/" + r.bounds.size.ToString("F3"));
                var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/Generated/Resources/" + n + ".glb").OfType<AnimationClip>().ToArray();
                foreach (var clip in clips)
                {
                    sb.Append("\n  clip " + clip.name + " len=" + clip.length.ToString("F3"));
                    if (clip.length <= 0) continue;
                    foreach (var frac in new[] { 0f, .25f, .5f, .75f, 1f })
                    {
                        float t = clip.length * frac;
                        clip.SampleAnimation(obj, t);
                        sb.Append("\n    " + clip.name + " t=" + t.ToString("F2") + " " + Bounds(obj.GetComponentsInChildren<Renderer>()));
                        foreach (var key in new[] { "clip", "bolt", "slide", "magazine", "chargehandle", "trigger", "ag1_hand_r", "weapon", "weapon_offset", "rail", "bolt_action", "cliprelease" })
                        {
                            var tr = obj.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == key);
                            if (tr != null) sb.Append(" " + key + "=" + tr.position.ToString("F3"));
                        }
                    }
                }
                Debug.Log(sb.ToString());
                Object.DestroyImmediate(obj);
            }
        }
    }
}
