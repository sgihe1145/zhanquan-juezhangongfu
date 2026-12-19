using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Northline
{
    // Runtime quality presets: rewrites the URP asset in place, so switching costs one frame without a scene reload.
    // Keys: F3 cycles 流畅 -> 均衡 -> 高画质. The choice is remembered in PlayerPrefs.
    public static class NorthlineQuality
    {
        public static readonly string[] Names = {"流畅", "均衡", "高画质"};
        static readonly float[] Scale = {.75f, 1f, 1f};
        static readonly int[] Msaa = {1, 2, 4};
        // 1080p on the 780M (2026-12-19, with the cheap pane shader): 流畅 133 fps, 均衡 90 fps.
        // 高画质 keeps 4x MSAA but no longer pays for a 4K shadow map / 4 cascades (was 58 fps).
        static readonly float[] ShadowDistance = {45f, 85f, 105f};
        static readonly int[] Cascades = {2, 3, 3};
        static readonly int[] ShadowRes = {1024, 2048, 2048};
        public static int Mode { get; private set; } = 1;
        static bool loaded;

        public static void Init()
        {
            if (loaded) return;
            loaded = true;
            Mode = Mathf.Clamp(PlayerPrefs.GetInt("Northline.Quality", 1), 0, 2);
            Apply(Mode);
        }

        public static void Next()
        {
            if (!loaded) loaded = true;
            Apply((Mode + 1) % Names.Length);
            PlayerPrefs.SetInt("Northline.Quality", Mode);
            PlayerPrefs.Save();
        }

        public static void Apply(int mode)
        {
            Mode = Mathf.Clamp(mode, 0, Names.Length - 1);
            var urp = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = Scale[Mode];
                urp.msaaSampleCount = Msaa[Mode];
                urp.shadowDistance = ShadowDistance[Mode];
                urp.shadowCascadeCount = Cascades[Mode];
                urp.mainLightShadowmapResolution = ShadowRes[Mode];
            }
            QualitySettings.shadowDistance = ShadowDistance[Mode];
            QualitySettings.shadowCascades = Cascades[Mode];
            QualitySettings.antiAliasing = Msaa[Mode];
        }
    }
}
