using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildAndroidApkMenu
{
    const string DefaultIconPath = "Assets/Resources/UI/MoonIcon.png";

    [MenuItem("Tower of Desire/Build Android APK (Unlocked FPS)")]
    public static void BuildApk()
    {
        string savePath = EditorUtility.SaveFilePanel(
            "Save Tower of Desire APK",
            System.IO.Path.GetFullPath(".."),
            "TowerOfDesire",
            "apk");
        if (string.IsNullOrEmpty(savePath)) return;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultIconPath);
        if (icon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Android Build Error",
                    "Не удалось переключить платформу на Android. Проверь, установлен ли модуль Android Build Support в Unity Hub.",
                    "OK");
                return;
            }
        }

        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        var scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();
        if (scenes.Length == 0)
            scenes = new[] { "Assets/Scenes/Prototype.unity" };

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = savePath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("APK built successfully: " + savePath);
            EditorUtility.RevealInFinder(savePath);
        }
        else
        {
            EditorUtility.DisplayDialog(
                "APK Build Failed",
                "Сборка APK завершилась со статусом: " + report.summary.result + ". Подробности смотри в Console.",
                "OK");
        }
    }
}
