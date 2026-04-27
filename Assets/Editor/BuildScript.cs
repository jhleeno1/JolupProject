using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    private const string DefaultLinuxBuildPath = "Builds/Linux/JolupProject.x86_64";

    public static void CompileCheck()
    {
        Debug.Log("Compile check completed.");
    }

    public static void BuildLinux()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Fail("No enabled scenes found in EditorBuildSettings.");
            return;
        }

        string buildPath = ResolveProjectPath(GetEnvironmentValue("BUILD_PATH", DefaultLinuxBuildPath));
        string buildDirectory = Path.GetDirectoryName(buildPath);
        if (!string.IsNullOrEmpty(buildDirectory))
        {
            Directory.CreateDirectory(buildDirectory);
        }

        BuildOptions options = BuildOptions.None;
        if (IsTruthy(GetEnvironmentValue("DEVELOPMENT_BUILD", string.Empty)))
        {
            options |= BuildOptions.Development;
        }

        var buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = buildPath,
            target = BuildTarget.StandaloneLinux64,
            options = options
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        Debug.Log($"Linux build result: {summary.result}, size: {summary.totalSize} bytes, output: {buildPath}");

        if (summary.result != BuildResult.Succeeded)
        {
            Fail($"Linux build failed with result: {summary.result}");
        }
    }

    private static string GetEnvironmentValue(string name, string fallback)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string ResolveProjectPath(string path)
    {
        if (Path.IsPathRooted(path))
        {
            return path;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.Combine(projectRoot, path);
    }

    private static bool IsTruthy(string value)
    {
        return value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }

    private static void Fail(string message)
    {
        Debug.LogError(message);
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(1);
        }

        throw new InvalidOperationException(message);
    }
}
