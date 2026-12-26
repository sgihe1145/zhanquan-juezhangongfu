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
            Mode = Mathf.Clamp(PlayerPrefs.GetInt("Northline.Quality", MobilePad.Active && (SystemInfo.systemMemorySize<=4608 || SystemInfo.processorCount<=4)?0:1), 0, 2);
            Apply(Mode);
        }

        public static void Next()
        {
            if (!loaded) loaded = true;
            Apply((Mode + 1) % Names.Length);
            PlayerPrefs.SetInt("Northline.Quality", Mode);
            PlayerPrefs.Save();
        }

        static UniversalRenderPipelineAsset handset;
        static float ceiling,render,window;
        static int frames,fast;
        public static void MobileFrameRate(bool idle)
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=idle?24:Mode==2?60:30;
        }
        public static void Budget()
        {
            if(!MobilePad.Active || !handset || Mode==2)return;
            float dt=Time.unscaledDeltaTime;
            if(dt<=0 || dt>.2f)return;
            window+=dt;frames++;
            if(window<2.4f)return;
            float fps=frames/window;
            frames=0;window=0;
            fast=fps>28?fast+1:0;
            float next=fps<24?render-.05f:fast>=3?render+.025f:render;
            next=Mathf.Clamp(next,ceiling*.82f,ceiling);
            if(Mathf.Abs(next-render)<.001f)return;
            fast=0;render=next;handset.renderScale=render;
        }
        public static void Apply(int mode)
        {
            Mode = Mathf.Clamp(mode, 0, Names.Length - 1);
            var urp = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if(MobilePad.Active && urp!=null)
            {
                handset=urp;
                float height=Mode==0?640:Mode==1?800:1080;
                ceiling=render=Mathf.Clamp(height/Mathf.Max(1,Screen.height),.35f,1f);
                window=0;frames=fast=0;
                urp.renderScale=render;
                urp.supportsHDR=false;
                urp.msaaSampleCount=Mode==2?4:Mode==1?2:1;
                urp.shadowDistance=Mode==0?27:Mode==1?44:75;
                urp.shadowCascadeCount=Mode==0?1:2;
                urp.mainLightShadowmapResolution=Mode==2?2048:1024;
                QualitySettings.shadowDistance=urp.shadowDistance;
                QualitySettings.antiAliasing=urp.msaaSampleCount;
                MobileFrameRate(false);
                return;
            }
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
