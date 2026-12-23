using System.IO;
using Middlearth.Presentation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Middlearth.EditorTools
{
    /// <summary>Creates the scene and the Windows build, from the menu or from the command line.</summary>
    public static class ProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/ForestBattle.unity";

        [MenuItem("Middlearth/Rebuild scene")]
        public static void CreateScene()
        {
            PlayerSettings.companyName = "Middlearth";
            PlayerSettings.productName = "Middlearth Wars - Forest Battle";
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.3f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.05f, .08f, .03f);
            camera.transform.position = new Vector3(0, 0, -10);
            new GameObject("Battle", typeof(BattleDirector));

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Middlearth/Build for Windows")]
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/MiddlearthForest.exe",
                target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Build {report.summary.result}: {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
