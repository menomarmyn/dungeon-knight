using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Неделя 14–15: настройки релиза для Android и кнопки сборки.
// Keystore создаётся вручную в Player → Publishing Settings → Keystore Manager (пароли не храним в репозитории).
public static class ReleaseTools
{
    const string PackageName = "com.menomarmyn.dungeonknight";
    const string Version = "1.0.0";
    const int VersionCode = 2;   // +1 на каждую загрузку в Google Play.

    static readonly string[] Scenes =
    {
        "Assets/Scenes/Midterm/MainMenu.unity",
        "Assets/Scenes/Midterm/Game.unity",
        "Assets/Scenes/Midterm/Win.unity",
    };

    [MenuItem("Release/1. Apply Android Player Settings", priority = 0)]
    public static void ApplyAndroidSettings()
    {
        PlayerSettings.companyName = "menomarmyn";
        PlayerSettings.productName = "Dungeon Knight";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.Android.bundleVersionCode = VersionCode;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;   // Unity 6.6 не поддерживает ниже 26 (задание просит 24).
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Midterm/Store/Icon_512.png");
        if (icon != null)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        AssetDatabase.SaveAssets();
        Debug.Log($"[Release] Android: {PackageName} {Version} ({VersionCode}), API 26..36, IL2CPP ARM64");
    }

    [MenuItem("Release/2. Build APK (test on phone)", priority = 20)]
    public static void BuildApk() => BuildAndroid(false);

    [MenuItem("Release/3. Build AAB (Google Play)", priority = 21)]
    public static void BuildAab() => BuildAndroid(true);

    static void BuildAndroid(bool aab)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("Release", "Android Build Support не установлен (Unity Hub → Installs → Add modules).", "OK");
            return;
        }
        if (aab && string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
        {
            EditorUtility.DisplayDialog("Release", "Сначала создай keystore: Player → Publishing Settings → Keystore Manager → Create New → In Dedicated Location.", "OK");
            return;
        }
        ApplyAndroidSettings();
        EditorUserBuildSettings.buildAppBundle = aab;
        Directory.CreateDirectory("Builds/Android");
        string path = "Builds/Android/DungeonKnight-" + Version + "-" + VersionCode + (aab ? ".aab" : ".apk");
        Build(new BuildPlayerOptions { scenes = Scenes, locationPathName = path, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android });
    }

    [MenuItem("Release/4. Build WebGL (GitHub Pages)", priority = 40)]
    public static void BuildWebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        // Свой шаблон: согласие, тестовая реклама (H5 Games Ads), ссылка на политику конфиденциальности.
        PlayerSettings.WebGL.template = "PROJECT:DungeonKnight";
        if (Build(new BuildPlayerOptions { scenes = Scenes, locationPathName = "Builds/WebGL", target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL }))
        {
            if (File.Exists("docs/privacy.html")) File.Copy("docs/privacy.html", "Builds/WebGL/privacy.html", true);
            File.WriteAllText("Builds/WebGL/.nojekyll", "");
        }
    }

    static bool Build(BuildPlayerOptions options)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Release] Stop Play mode first.");
            return false;
        }
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        string msg = $"[Release] {options.target}: {s.result}, {s.totalSize / (1024f * 1024f):0.0} MB, errors {s.totalErrors} → {Path.GetFullPath(options.locationPathName)}";
        if (s.result == BuildResult.Succeeded) Debug.Log(msg); else Debug.LogError(msg);
        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/last_build.txt", msg);
        return s.result == BuildResult.Succeeded;
    }
}
