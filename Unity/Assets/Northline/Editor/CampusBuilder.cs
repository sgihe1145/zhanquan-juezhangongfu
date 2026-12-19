using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Northline.Import
{
    public static class CampusBuilder
    {
        const string Folder = "Assets/Generated";
        public const string ScenePath = Folder + "/WinterCourt.unity";
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));

        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            EditorApplication.delayCall += FirstImport;
        }

        static void FirstImport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += FirstImport;
                return;
            }
            if (!EditorSceneManager.GetActiveScene().isDirty) Generate();
        }

        [MenuItem("Northline/Open Winter Court")]
        static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Generate();
            else EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Northline/Rebuild generated campus")]
        static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("Northline", "重新生成 Assets/Generated 下的校区场景、网格和材质？请另存手工改动。", "重新生成", "取消")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Generate();
        }

        static T Store<T>(T value, string file) where T : UnityEngine.Object
        {
            string path = Folder + "/" + file;
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(value, path);
                return value;
            }
            EditorUtility.CopySerialized(value, existing);
            UnityEngine.Object.DestroyImmediate(value);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static void Pipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Folder + "/Afternoon.asset");
            if (!pipeline)
            {
                var renderer = Store(ScriptableObject.CreateInstance<UniversalRendererData>(), "Forward.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline = Store(pipeline, "Afternoon.asset");
            }
            pipeline.shadowDistance = 105f;
            pipeline.shadowCascadeCount = 3;
            pipeline.mainLightShadowmapResolution = 2048;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDepthBias = .65f;
            pipeline.shadowNormalBias = .62f;
            var options = new SerializedObject(pipeline);
            options.FindProperty("m_SoftShadowsSupported").boolValue = true;
            options.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        static T Import<T>(string source) where T : UnityEngine.Object
        {
            string path = Folder + "/" + Path.GetFileName(source);
            string target = Path.GetFullPath(path);
            string src = Path.Combine(Root, "Client", source);
            if (!File.Exists(target) || File.GetLastWriteTimeUtc(src) != File.GetLastWriteTimeUtc(target))
            {
                File.Copy(src, target, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            if (typeof(T) == typeof(Texture2D))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool srgb = source.EndsWith(".png");
                if (importer.sRGBTexture != srgb || importer.anisoLevel != 4)
                {
                    importer.sRGBTexture = srgb;
                    importer.anisoLevel = 4;
                    importer.SaveAndReimport();
                }
            }
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidDataException("Cannot import " + source);
            return asset;
        }

        static Dictionary<string, Material> Finishes(DistrictSource data)
        {
            var shader = Shader.Find("Northline/Surface");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Northline/Surface");
            var mats = new Dictionary<string, Material>();
            var patina = Import<Texture2D>("world/dirty_concrete_diff.jpg");
            var sky = Import<Texture2D>("surfaces/WinterSky1.png");
            foreach (var item in data.Finishes.Properties())
            {
                var spec = item.Value;
                var mat = new Material(shader) { name = item.Name };
                string file = item.Name == "Brick" ? "surfaces/painted_brick" : "world/" + (string)spec[0];
                mat.SetTexture("_BaseMap", Import<Texture2D>(file + "_diff.jpg"));
                mat.SetTexture("_Grain", Import<Texture2D>(file + "_nor_gl.jpg"));
                mat.SetTexture("_Patina", patina);
                mat.SetTexture("_Reflection", sky);
                mat.SetVector("_Surface", new Vector4((float)spec[1], (float)spec[2], (float)spec[3], (float)spec[4]));
                mat.SetVector("_Detail", new Vector4((float)spec[5], (float)spec[6], item.Name == "Curtain" ? 1 : 0, 0));
                mats.Add(item.Name, Store(mat, item.Name + ".mat"));
            }
            var twig = new Material(shader) { name = "Twig" };
            twig.SetVector("_Surface", new Vector4(1, 0, 0, .92f));
            twig.SetVector("_Detail", new Vector4(0, -1, 0, 0));
            mats.Add("Twig", Store(twig, "Twig.mat"));
            // Window panes used to be full URP Lit transparent materials. A light sheet with one
            // baked sky lookup looks the same from the yard and costs a fraction of the fill.
            var paneShader = Shader.Find("Northline/Pane");
            if (!paneShader || ShaderUtil.ShaderHasError(paneShader)) throw new InvalidDataException("Northline/Pane");
            var pane = new Material(paneShader) { name = "Acrylic" };
            pane.SetColor("_Color", new Color(.64f,.81f,.83f,.195f));
            pane.SetTexture("_Reflection", sky);
            pane.SetOverrideTag("RenderType", "Transparent");
            pane.renderQueue = (int)RenderQueue.Transparent;
            mats.Add("Acrylic", Store(pane, "Acrylic.mat"));
            return mats;
        }

        static Vector3 Vec(float[] a, int i = 0) => new Vector3(a[i], a[i+1], a[i+2]);

        static Mesh CreateMesh(DistrictSource.Part[] parts, int index)
        {
            int count = parts.Sum(p => p.Position.Length / 3);
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var colors = new Color[count];
            var uv = new Vector2[count];
            int offset = 0;
            foreach (var p in parts)
                for (int i = 0; i < p.UV.Length / 2; i++, offset++)
                {
                    vertices[offset] = Vec(p.Position, 3*i);
                    normals[offset] = Vec(p.Normal, 3*i);
                    colors[offset] = new Color(p.Color[3*i], p.Color[3*i+1], p.Color[3*i+2], 1);
                    uv[offset] = new Vector2(p.UV[2*i], p.UV[2*i+1]);
                }
            var mesh = new Mesh {
                name = "District_" + index, indexFormat = IndexFormat.UInt32,
                vertices = vertices, normals = normals, colors = colors, uv = uv, subMeshCount = parts.Length
            };
            offset = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                mesh.SetTriangles(parts[i].Triangles, i, false, offset);
                offset += parts[i].Position.Length / 3;
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return Store(mesh, mesh.name + ".asset");
        }

        public static void Generate()
        {
            var source = new DistrictSource(Root);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Generated");
            MatchAssets.Prepare();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Pipeline();
            var materials = Finishes(source);
            var meshes = source.Meshes.Select(CreateMesh).ToArray();
            var font = Import<Font>("art/Arena.otf");
            var sky = new Material(Shader.Find("Northline/Afternoon")) { name = "Sky" };
            ShaderUtil.CompilePass(sky,0,true);
            if (ShaderUtil.ShaderHasError(sky.shader)) throw new InvalidDataException("Northline/Afternoon");
            sky.SetTexture("_Winter", Import<Texture2D>("world/winter_light.hdr"));
            sky.SetTexture("_Cirrus", Import<Texture2D>("world/dirty_concrete_diff.jpg"));
            sky = Store(sky, "Sky.mat");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var campus = new GameObject("旧城校区");
            foreach (var n in source.Nodes)
            {
                var obj = new GameObject(n.Name);
                obj.transform.SetParent(campus.transform, false);
                obj.transform.localPosition = Vec(n.Position);
                var q = n.Rotation;
                obj.transform.localRotation = new Quaternion(q[0], q[1], q[2], q[3]);
                obj.AddComponent<MeshFilter>().sharedMesh = meshes[n.Mesh];
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.Meshes[n.Mesh].Select(p => materials[p.Finish]).ToArray();
                if (n.Name == "City silhouette" || n.Name == "Apartment district" || n.Name == "Civic spire")
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var colliders = new GameObject("Campus collision");
            foreach (var b in source.Boxes)
            {
                var obj = new GameObject("Box_" + colliders.transform.childCount.ToString("D3"));
                obj.transform.SetParent(colliders.transform, false);
                obj.transform.localPosition = Vec(b.Center);
                obj.transform.localRotation = Quaternion.Euler(b.Pitch * Mathf.Rad2Deg, b.Yaw * Mathf.Rad2Deg, 0);
                obj.AddComponent<BoxCollider>().size = Vec(b.Size);
            }
            var sun = new GameObject("Winter afternoon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(17, -112, 0);
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, .812f, .612f);
            sun.intensity = 1.91f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.47f, .54f, .635f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .00285f;
            RenderSettings.fogColor = new Color(.79f, .82f, .90f);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.nearClipPlane = .028f;
            cam.farClipPlane = 970;
            cam.gameObject.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData().renderShadows = true;
            var player = new GameObject("自由漫游");
            player.transform.position = CampusTour.StartPoint;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.83f;
            controller.radius = .34f;
            controller.center = Vector3.up * .915f;
            controller.stepOffset = .26f;
            controller.skinWidth = .025f;
            controller.minMoveDistance = 0;
            var tour = player.AddComponent<CampusTour>();
            tour.view = cam;
            tour.font = font;
            tour.ShowHome();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Northline generated {source.Meshes.Count} meshes, {source.Nodes.Count} instances, " +
                      $"{source.TriangleCount} triangles, {source.Boxes.Count} colliders.");
        }
    }
}
