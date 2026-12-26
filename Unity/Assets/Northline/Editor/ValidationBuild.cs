using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Northline.Import
{
    public static class ValidationBuild
    {
        // GameCI calls a single editor entry point per activation. A failed check stops the build.
        public static void CheckAndBuild()
        {
            MatchChecks.Verify();
            Build();
        }

#if UNITY_ANDROID
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3});
            if (!File.Exists(CampusBuilder.ScenePath)) CampusBuilder.Generate();
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Front/Android"));
            Directory.CreateDirectory(folder);
            // CI generates a temporary signing identity. The 1.1 package has
            // its own launcher name and app ID so 1.0 and its saves can stay installed.
            string product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            BuildReport report;
            try
            {
                PlayerSettings.productName="战犬 1.1";
                PlayerSettings.bundleVersion="1.1";
                report=BuildPipeline.BuildPlayer(new[] {CampusBuilder.ScenePath},
                    Path.Combine(folder, "Northline-Android-arm64.apk"), BuildTarget.Android, BuildOptions.None);
            }
            finally
            {
                PlayerSettings.productName=product;
                PlayerSettings.bundleVersion=version;
            }
            Debug.Log("NLANDROID " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Android build failed");
        }
#endif
        public static void Build()
        {
            if (!File.Exists(CampusBuilder.ScenePath)) CampusBuilder.Generate();
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Front/Unity-Wardog"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new[] { CampusBuilder.ScenePath },
                Path.Combine(folder, "战犬：决战工附.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("NLBUILD " + report.summary.result + " size=" + report.summary.totalSize + " time=" + report.summary.totalTime + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors!=0)
                throw new Exception("NLBUILD failed, errors="+report.summary.totalErrors);
        }
    }
}
