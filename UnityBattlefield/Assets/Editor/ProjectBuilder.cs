using System.IO;
using System.Linq;
using Middlearth.Presentation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Middlearth.EditorTools
{
    /// <summary>Creates the scene and the Windows and Android builds, from the menu or from the command line.</summary>
    public static class ProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/ForestBattle.unity";
        private const string IconFolder = "Assets/Icon/";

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
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MiddlearthForest.exe");

        [MenuItem("Middlearth/Build for Android")]
        public static void BuildAndroid()
        {
            // Not the identifier of the MAUI game, so both can be installed on the same phone.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.andrewjey.middlearthforest");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; // Unity 6.7 no longer builds for x86_64
            PlayerSettings.Android.renderOutsideSafeArea = false; // keeps the health bars clear of the camera cutout
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // The icon of a phone has three layers and other kinds have two. The banner of a TV has one and is left alone.
            var layers = new[] { Icon("android_background"), Icon("android_foreground"), Icon("android_monochrome") };
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var icon in icons.Where(icon => icon.maxLayerCount > 1))
                    icon.SetTextures(layers.Take(icon.maxLayerCount).ToArray());
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            Build(BuildTarget.Android, "Builds/Android/MiddlearthForest.apk");
        }

        private static Texture2D Icon(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + name + ".png");

        private static void Build(BuildTarget target, string path)
        {
            // The same icon as the MAUI game.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Icon("app_icon") }, IconKind.Any);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target
            });
            Debug.Log($"Build {report.summary.result}: {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
