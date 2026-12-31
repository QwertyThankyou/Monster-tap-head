using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Garden;

public static class GardenChecks
{
    const string Key = "Garden.Checks";
    const string Scene = "Assets/Scenes/SampleScene.unity";

    // Unity.exe -batchmode -projectPath ... -executeMethod GardenChecks.Play
    public static void Play()
    {
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(Key, true);
        Watch();
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Watch()
    {
        if (!SessionState.GetBool(Key, false)) return;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount < 5) return;
        EditorApplication.update -= Tick;
        SessionState.SetBool(Key, false);
        try
        {
            var game = UnityEngine.Object.FindFirstObjectByType<GardenGame>();
            if (!game) throw new Exception("SampleScene: запуск игры не состоялся");
            game.CheckRun();
            Debug.Log("GARDEN PLAY PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void Windows()
    {
        var path = Environment.GetEnvironmentVariable("GARDEN_BUILD_PATH");
        if (string.IsNullOrEmpty(path)) throw new ArgumentException("GARDEN_BUILD_PATH");
        var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { Scene }, target = BuildTarget.StandaloneWindows64,
            locationPathName = path, options = BuildOptions.None
        });
        if (build.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new Exception(build.summary.result.ToString());
    }

    public static void WebGL()
    {
        var path = Environment.GetEnvironmentVariable("GARDEN_BUILD_PATH");
        if (string.IsNullOrEmpty(path)) throw new ArgumentException("GARDEN_BUILD_PATH");
        var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { Scene }, target = BuildTarget.WebGL,
            locationPathName = path, options = BuildOptions.None
        });
        if (build.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new Exception(build.summary.result.ToString());
        Debug.Log("GARDEN WEBGL PASS");
    }
}
