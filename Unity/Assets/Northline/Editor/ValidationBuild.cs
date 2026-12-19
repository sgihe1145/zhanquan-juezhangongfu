using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Northline.Import
{
    public static class ValidationBuild
    {
        public static void Build()
        {
            if (!File.Exists(CampusBuilder.ScenePath)) CampusBuilder.Generate();
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Front/Unity-Wardog"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new[] { CampusBuilder.ScenePath },
                Path.Combine(folder, "战犬：决战工附.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("NLBUILD " + report.summary.result + " size=" + report.summary.totalSize + " time=" + report.summary.totalTime + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("NLBUILD failed " + report.summary.result);
        }
    }
}
