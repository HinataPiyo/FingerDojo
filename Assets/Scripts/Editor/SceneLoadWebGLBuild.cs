using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>シーン遷移をブラウザーで計測するためのローカル開発ビルドを作る。</summary>
public static class SceneLoadWebGLBuild
{
    /// <summary>既存のビルドを上書きせず、登録済みシーンをWebGL向けに出力する。</summary>
    [MenuItem("Tools/FingerDojo/Build WebGL Scene Load Check")]
    public static void Build()
    {
        const string output = "Builds/SceneLoadCheckWebGL";
        if (EditorApplication.isPlayingOrWillChangePlaymode || Directory.Exists(output))
        {
            Debug.LogError("Play Modeを終了してください。計測出力先が既にある場合は別の場所へ移してください。");
            return;
        }
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
            .Select(scene => scene.path).ToArray();
        // Unityの内部作業領域を避け、既存の出力を保護する専用フォルダーを使う。
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.Development
        });
        var summary = report.summary;
        Debug.Log($"WebGL scene load check: {summary.result}, {summary.totalSize} bytes, {summary.totalTime}");
        if (summary.result == BuildResult.Succeeded)
            File.WriteAllText(Path.Combine(output, "BuildSummary.txt"),
                $"Result: {summary.result}\nSize: {summary.totalSize} bytes\nBuild time: {summary.totalTime}\n");
    }
}
