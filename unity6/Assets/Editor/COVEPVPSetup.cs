#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>工程自动配置：建主场景、加 Build Settings、写安卓包名/横屏/架构。批处理和编辑器都可用。</summary>
[InitializeOnLoad]
public static class COVEPVPSetup
{
    public const string ScenePath = "Assets/Scenes/Main.unity";
    public const string PackageName = "com.xiyu.covepvp";

    static COVEPVPSetup()
    {
        EditorApplication.delayCall += AutoConfigure;
    }

    static void AutoConfigure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Application.isBatchMode) return; // 批处理由 BuildAndroid.Build 显式调用
        try
        {
            EnsureScene();
            ApplyAndroidSettings();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[COVEPVP] 自动配置提醒：" + e.Message);
        }
    }

    public static void EnsureScene()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("[COVEPVP] 已创建主场景 " + ScenePath);
        }

        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath))
        {
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }

    public static void ApplyAndroidSettings()
    {
        PlayerSettings.companyName = "Xiyu";
        PlayerSettings.productName = "COVEPVP";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        try { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 包名设置：" + e.Message); }

        try { PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] minSdk：" + e.Message); }

        try { PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34; }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] targetSdk：" + e.Message); }

        try { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.Mono2x); }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 脚本后端：" + e.Message); }

        try { PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7; }
        catch (System.Exception e) { Debug.LogWarning("[COVEPVP] 目标架构：" + e.Message); }

        try { PlayerSettings.colorSpace = ColorSpace.Gamma; } catch { }
        try { PlayerSettings.stripEngineCode = true; } catch { }
    }

    [MenuItem("COVEPVP/打开主场景")]
    static void OpenMainScene()
    {
        EnsureScene();
        EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("COVEPVP/打包 Android APK")]
    static void BuildApk()
    {
        BuildAndroid.Build();
    }
}
#endif
