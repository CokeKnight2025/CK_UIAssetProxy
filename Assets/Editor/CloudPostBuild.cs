using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class CloudPostBuild
{
    [MenuItem("Tools/CK/Cloud Post/Build Windows")]
    public static void BuildWindows()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            throw new InvalidOperationException("Select Windows x86_64, then build the Windows cargo.");
        const string atlas = "Assets/StreamingAssets/Atlas";
        var index = File.ReadAllLines(atlas + "/AtlasManifest.txt");
        if (!index.Contains("skin") || !File.Exists(atlas + "/skin.sasdata") ||
            !File.Exists("Assets/Resources/CKSpriteMetadata.json"))
            throw new InvalidOperationException("Rebuild the UI skin and cargo first.");
        for (int i = 0; i < 64; ++i)
        {
            string group = $"post{i:00}";
            var path = atlas + "/" + group;
            if (!index.Contains(group) || !File.Exists(path + ".sasdata") ||
                File.ReadAllLines(path + ".txt").Length != 64)
                throw new InvalidOperationException("Rebuild cargo for " + group);
        }
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/CloudPost.unity" },
            target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/CloudPost/CloudPost.exe",
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[CloudPost] Windows {report.summary.result}, errors={report.summary.totalErrors} size={report.summary.totalSize}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Cloud Post build failed");
    }
}
