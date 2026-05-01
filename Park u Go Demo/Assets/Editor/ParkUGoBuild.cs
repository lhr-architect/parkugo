using System;
using System.IO;
using System.Linq;
using UnityEditor;

public static class ParkUGoBuild
{
    public static void BuildLinuxServer()
    {
        string outputDir = GetArg("-buildOutput", "Builds/LinuxServer");
        Directory.CreateDirectory(outputDir);

        string outputPath = Path.Combine(outputDir, "ParkUGoServer.x86_64");
        string[] scenes = GetEnabledScenes();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            throw new Exception($"Linux server build failed: {report.summary.result}");
        }
    }

    public static void BuildAndroidClient()
    {
        string outputPath = GetArg("-buildOutput", "Builds/Android/ParkUGoClient.apk");
        string outputDir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        string[] scenes = GetEnabledScenes();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            throw new Exception($"Android client build failed: {report.summary.result}");
        }
    }

    private static string[] GetEnabledScenes()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            scenes = new[] { "Assets/Scenes/BigMap.unity" };
        }

        return scenes;
    }

    private static string GetArg(string key, string defaultValue)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == key && i + 1 < args.Length)
            {
                return args[i + 1];
            }

            string prefix = key + "=";
            if (args[i].StartsWith(prefix, StringComparison.Ordinal))
            {
                return args[i].Substring(prefix.Length);
            }
        }

        return defaultValue;
    }
}
