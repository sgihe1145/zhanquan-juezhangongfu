using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Northline.Import
{
    public static class CampusChecks
    {
        static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidDataException("Northline: " + label);
        }

        public static void Verify()
        {
            if (!File.Exists(CampusBuilder.ScenePath)) CampusBuilder.Generate();
            EditorSceneManager.OpenScene(CampusBuilder.ScenePath);
            var meshes = GameObject.Find("旧城校区").GetComponentsInChildren<MeshFilter>();
            var boxes = GameObject.Find("Campus collision").GetComponentsInChildren<BoxCollider>();
            var tour = UnityEngine.Object.FindFirstObjectByType<CampusTour>();
            var view = tour.view;
            Require(meshes.Length == 44 && meshes.Select(m => m.sharedMesh).Distinct().Count() == 35, "campus instances");
            long tris = 0;
            foreach (var m in meshes)
            {
                var mats = m.GetComponent<MeshRenderer>().sharedMaterials;
                Require(mats.Length == m.sharedMesh.subMeshCount, m.name);
                for (int i=0; i<mats.Length; i++)
                {
                    Require(mats[i] && mats[i].shader.isSupported && !ShaderUtil.ShaderHasError(mats[i].shader), "material " + m.name);
                    tris += m.sharedMesh.GetIndexCount(i) / 3;
                }
            }
            Require(tris==1169395 && boxes.Length==215, "geometry totals");
            Require(boxes.Count(b => Mathf.Abs(b.transform.rotation.x)>.001f)==4, "ramp slopes");
            Physics.SyncTransforms();
            Vector3 pos = CampusTour.StartPoint;
            Require(Physics.RaycastAll(pos + Vector3.up*2, Vector3.down, 3, 1)
                .Any(hit => hit.collider is BoxCollider && Mathf.Abs(hit.point.y)<.03f), "spawn floor");
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "URP");
            ShaderUtil.allowAsyncCompilation = false;
            ShaderUtil.CompilePass(RenderSettings.skybox,0,true);
            foreach (var effect in new[] { RenderSettings.skybox.shader, Shader.Find("Northline/Surface") })
            {
                bool errors = ShaderUtil.ShaderHasError(effect);
                foreach (var message in ShaderUtil.GetShaderMessages(effect))
                    Debug.Log($"Northline shader {effect.name} ({message.line}): {message.message}");
                Debug.Log($"Northline shader {effect.name} supported {effect.isSupported}, errors {errors}");
            }
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath,"../../Front/Review/Unity"));
            Directory.CreateDirectory(folder);
            var target = RenderTexture.GetTemporary(1152,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var image = new Texture2D(1152,720,TextureFormat.RGB24,false);
            var oldRT = RenderTexture.active;
            try
            {
                view.targetTexture = target;
                view.aspect = 1.6f;
                foreach(int id in new[] {3,5,6,7,1,2,4,0})
                {
                    tour.SelectView(id);
                    if (id==5) Require(view.transform.position == new Vector3(50,1.72f,87.3f) &&
                        view.transform.right.y < -.1f, "blue roof pose");
                    if (id==0) Require((view.transform.position-pos-Vector3.up*1.63f).magnitude<.001f, "walk restored");
                    view.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0,0,1152,720),0,0);
                    image.Apply();
                    var pixels = image.GetPixels32();
                    Require(pixels.Count(p => p.r>240 && p.g<15 && p.b>230)<300, "missing shader " + id);
                    Require(pixels.Count(p => p.r+p.g+p.b>60)>100000, "empty frame " + id);
                    File.WriteAllBytes(Path.Combine(folder,"view"+id+".png"),image.EncodeToPNG());
                }
            }
            finally
            {
                view.targetTexture = null;
                RenderTexture.active = oldRT;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
            Require(!ShaderUtil.ShaderHasError(RenderSettings.skybox.shader), "sky render");
            Require(!ShaderUtil.ShaderHasError(Shader.Find("Northline/Surface")), "surface render");
            Debug.Log("Northline checks passed. 44 instances, 35 meshes, 1169395 triangles, 215 boxes, 8 views.");
        }

        public static void RegenerateAndVerify()
        {
            CampusBuilder.Generate();
            Verify();
        }

        public static void BuildWindows()
        {
            Verify();
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath,"../../Front/Unity-Windows"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new[] {CampusBuilder.ScenePath},
                Path.Combine(folder,"NorthlineTour.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            Require(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded, report.summary.result.ToString());
        }
    }
}
